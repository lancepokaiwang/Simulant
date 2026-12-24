// 繁中服分支新增（2026-12-15）：首領傷害（實驗性）的執行時元件。先做 P1，同日改成以階段為單位（P1～P5 與全程，StartIncoming(階段)）。
// 首領每一招照紀錄的比例扣隊員的血，套用減傷、護盾；假隊友照參考那一場的計畫開減傷、上護盾、補血；練習者的治療量照紀錄改寫。
// 資料來源：Data/FruIncomingData.cs（〔FF Logs〕九場絕 光暗未來殲滅戰通關紀錄與參考那一場；減傷表〔攻略〕，例外標在各行），
// 純邏輯在 Simulation/Incoming（IncomingMath、ShieldLedger、IncomingPlan，有單元測試）。設計見 docs/superpowers/specs/2026-12-15-incoming-damage-p1-design.md。
//
// 執行緒與鎖（控制者裁定，2026-12-15）：
// - IncomingHit／IncomingBuster／IncomingBleed 與計畫播放都在副本的排程執行緒上執行。
// - StatusApplied 可能在任一邊管理器的 _gate 內觸發，訂閱者只算護盾量並寫入帳本，不呼叫任何管理器的方法。
// - ShieldLedger.Absorb 在帳本的鎖內呼叫 isActive，所以吸收前先讀好目標的狀態快照，isActive 只查快照；
//   用完的護盾等 Absorb 回傳（帳本的鎖已放開）後才呼叫兩邊管理器的 BreakShields。
// - 換階段（StartIncoming 第二次以後）也在排程執行緒；token、階段資料、出招計數、綁定在 AnchorGate 內換掉。
//   每個為某個階段排的動作（計畫、綁定、死刑、出血）都記下排程時的 token，執行時和 state.Token 不同就不放。
//   護盾條迴圈與覆蓋處理不分階段，一直跑到關閉。
using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Incoming;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using ActionRow = Lumina.Excel.Sheets.Action;
using CharacterEntity = Simulant.Core.Entity.Character;
using StatusRow = Lumina.Excel.Sheets.Status;

namespace Simulant.Content.U7a.Presets
{
    internal abstract partial class U7aPreset
    {
        /// <summary>首領傷害（實驗性）。由最上層的預設決定，串接的子段落跟著最上層（同 DamageMode）；選項在各階段完整與全程。</summary>
        [SimOption(IsOptional = true)]
        public bool IncomingMode { get; set; }

        /// <summary>首領傷害是否開啟（由最上層決定，同 DamageActive）。</summary>
        protected bool IncomingActive => (_root ?? this).IncomingMode;

        /// <summary>繁中服分支（2026-12-15）：給不是 U7aPreset 子類別的串接段落（P42）在建立時間軸時判斷首領傷害是否開啟。</summary>
        internal bool IncomingEnabled => IncomingActive;

        protected static CheckBoxOption IncomingOption()
            => new CheckBoxOption(nameof(IncomingMode), "首領傷害（要自己開減傷，實驗性）", false,
                "勾選時，首領每一招照公開通關紀錄（FF Logs）的數值扣隊員的血，減傷、護盾照狀態生效，血量歸零就陣亡。" +
                "假隊友照參考那一場的時間開減傷、上護盾、補血；你那個位置的減傷與治療要自己按（示範模式由替身照紀錄放）。" +
                "勾選時假隊友的職業固定成參考那一場的職業。實驗性功能，數值是推論與統計，和實戰會有落差。");

        // 狀態只放在最上層的預設上（串接的子段落經由 _root 共用同一份）。
        private IncomingState _incoming;

        private IncomingState Incoming
        {
            get
            {
                if (!IncomingActive)
                    return null;
                var state = (_root ?? this)._incoming;
                return state != null && state.Active ? state : null;
            }
        }

        /// <summary>出血在紀錄裡的狀態編號（技能編號 1000000＋狀態編號），跳字用。</summary>
        private const ushort BleedStatus = (ushort)(FruIncomingData.BleedAbility - 1000000);

        /// <summary>
        /// 開始第 phase 個階段（1～5）的首領傷害。各階段的預設在零點（Origin）設定好之後呼叫；沒勾選時不做事。
        /// 第一次呼叫時開啟首領傷害：設定掛鉤（護盾定量吸收、護盾登記、練習者的治療量）、建立護盾帳本、開始每秒的護盾條更新。
        /// 之後（全程的下一個階段）呼叫只換階段：新的 token（上一個階段還沒放的計畫看到 token 不同就不放）、
        /// 出招計數與綁定重設、死亡回報的「計畫裡應該有」換成新階段的；帳本、護盾條、覆蓋佇列、練習者治療量沿用。
        /// 兩種情況都用呼叫者（PhasePreset）的零點排新階段的計畫。同一個階段重複呼叫不做事。
        /// 繁中服分支（2026-12-15）：原本只有 P1 的 StartIncoming()，改成以階段為單位（全程從 P1 打到 P5、或從中間的階段開始）。
        /// </summary>
        protected void StartIncoming(int phase)
        {
            if (!IncomingActive)
                return;
            var root = _root ?? this;
            var existing = root._incoming;
            if (existing != null && existing.Phase == phase)
                return;
            var data = FruIncomingData.Phase(phase);
            if (data == null)
            {
                _host.LogWarning(FormattableString.Invariant($"【首領傷害】沒有 P{phase} 的資料，不開始這個階段。"));
                return;
            }

            if (existing != null)
            {
                try
                {
                    BeginIncomingPhase(existing, data);
                }
                catch (Exception error)
                {
                    _host.LogWarning(FormattableString.Invariant($"【首領傷害】P{phase} 開始失敗：{error.Message}"));
                    // 同開啟失敗：不留在半套用的狀態，整個關掉。
                    try
                    {
                        StopIncoming();
                    }
                    catch (Exception cleanup)
                    {
                        _host.LogWarning("【首領傷害】開始階段失敗後的清理也失敗：" + cleanup.Message);
                    }
                }
                return;
            }

            try
            {
                var party = Scene.Party.ToArray();
                var slotById = new Dictionary<uint, int>();
                for (var slot = 0; slot < party.Length; slot++)
                    if (party[slot] != null && party[slot].IsActive)
                        slotById[party[slot].Id] = slot;

                var demo = IsDemo;
                var self = Self;
                var standInJob = demo && self < party.Length && party[self] != null && party[self].IsActive
                    ? (uint)party[self].Entity.Job : 0u;
                var standInJobMatches = demo && self < FruDamageData.SlotJob.Length && standInJob == FruDamageData.SlotJob[self];
                var practiceJob = !demo && self < party.Length && party[self] != null && party[self].IsActive
                    ? (uint)party[self].Entity.Job : 0u;

                var state = new IncomingState
                {
                    Owner = PluginHost.Instance?.PlayerActions.EncounterEntities ?? Scene.EntityManager,
                    SlotById = slotById,
                    PracticeSlot = self,
                    Demo = demo,
                    Replay = IsReplay,
                    StandInJobMatches = standInJobMatches,
                    PracticeJob = practiceJob,
                };
                // 繁中服分支（2026-12-23）：改版前錄的重播沒有這個行為，不建立，減傷照舊無條件給。
                if (UptimePositioning)
                    state.Wings = new WingPlayback(Scene.EntityManager, Scene.Center, _host.LogSim, _host.LogWarning);
                root._incoming = state;

                // 掛鉤設在副本那一邊的管理器上（讀取端照 damageOwner 的寫法讀 EncounterEntities ?? this）。
                var owner = state.Owner;
                owner.ShieldsAbsorbByAmount = true;
                owner.StatusApplied = (actor, statusId, source, breaksOnDamage) => OnIncomingStatusApplied(state, actor, statusId, source, breaksOnDamage);

                if (!demo)
                {
                    FruIncomingData.PlayerHeal.TryGetValue(practiceJob, out var heals);
                    state.PracticeHeals = heals;
                    owner.PlayerHealResolver = (source, actionId, recipient, original) => ResolvePracticeHeal(state, actionId, recipient);
                    owner.PeriodicHealResolver = (source, target, statusId, original) => ResolvePracticeHeal(state, 1000000u + statusId, target);
                }

                ScheduleShieldBars(state);
                var practice = demo
                    ? "示範模式：替身照紀錄放" + (standInJobMatches ? "。" : FormattableString.Invariant($"，但替身職業（{standInJob}）和紀錄（{FruDamageData.SlotJob[self]}）不同，替身只放職能技能（鐵壁、雪仇、牽制、昏亂）。"))
                    : FormattableString.Invariant($"練習者職業編號 {practiceJob}，你那個位置的減傷與治療要自己按；") +
                      (state.PracticeHeals != null ? "治療量改用紀錄裡這個職業的平均。" : "紀錄裡沒有這個職業的治療量，維持外掛原本的量。");
                _host.LogSim("【首領傷害】開啟（實驗性）。" + practice);
                // 繁中服分支（2026-12-16）：假補師在紀錄的治療之外盡量把坦克補滿（使用者決定）。
                ScheduleTankTopUp(state, 0);
                _host.LogSim(FormattableString.Invariant(
                    $"【首領傷害】假補師（H1、H2{(demo ? string.Empty : "，你那一格除外")}）在紀錄的治療之外，每 {IncomingTopUp.Interval / 2:0.##} 秒輪流補一次血量比例最低、沒滿血的坦克，每次最多補最大血量的 {IncomingTopUp.Fraction:0%}（自訂）。"));
                BeginIncomingPhase(state, data);
            }
            catch (Exception error)
            {
                _host.LogWarning("【首領傷害】開啟失敗：" + error.Message);
                // 最終審查（2026-12-15）：失敗時帳本、掛鉤、部分計畫可能已經設好，整個關掉，不留在半啟動的狀態
                // （已排程的計畫看 state.Active，關掉後不再執行）。清理再失敗只記警告。
                try
                {
                    StopIncoming();
                }
                catch (Exception cleanup)
                {
                    _host.LogWarning("【首領傷害】開啟失敗後的清理也失敗：" + cleanup.Message);
                }
            }
        }

        /// <summary>
        /// 換到 data 這個階段（StartIncoming 用；呼叫者是該階段的預設）：token 加一，階段資料、出招計數（用這個階段的 HitGap）、
        /// 綁定與死亡回報的「計畫裡應該有」換成新的，再排這個階段的計畫並寫日誌。
        /// 綁定先建在新的字典裡，排完才放進狀態；這段期間打下來的出招找不到綁定，那些項目照紀錄的時間放（3 秒容許的退路）。
        /// </summary>
        private void BeginIncomingPhase(IncomingState state, IncomingPhase data)
        {
            int token;
            lock (state.AnchorGate)
            {
                token = ++state.Token;
                state.Phase = data.Number;
                state.PhaseData = data;
                state.PhasePreset = this;
                state.Hits = new IncomingHitCounter(data.HitGap);
                state.Anchors = new Dictionary<int, List<AnchoredItem>>();
                state.AnchoredCount = 0;
            }
            lock (state.Expected)
                state.Expected.Clear();

            BeginWings(state, data);
            var anchors = new Dictionary<int, List<AnchoredItem>>();
            var counts = ScheduleIncomingPlan(state, data, token, anchors);
            lock (state.AnchorGate)
            {
                if (state.Token == token)
                {
                    state.Anchors = anchors;
                    state.AnchoredCount = counts.Anchored;
                }
            }
            _host.LogSim(FormattableString.Invariant(
                $"【首領傷害】P{data.Number} 開始：假隊友計畫：狀態 {counts.Statuses}、演出 {counts.Casts}、治療 {counts.Heals}（其中 {counts.Anchored} 項綁在首領出招上）。") +
                (counts.Support == 0 ? string.Empty : FormattableString.Invariant(
                    $"復樂園隊友支援 {counts.Support} 項（紀錄裡開無敵的坦克這次不照紀錄放，那位坦克沒開無敵時才上）。")));
            if (counts.SkippedSummary.Length != 0)
                _host.LogSim("【首領傷害】替身職業和紀錄不同，略過：" + counts.SkippedSummary);
        }

        /// <summary>關閉首領傷害：清掉掛鉤與帳本，已排程的計畫不再執行。OnStop 呼叫；沒有開啟時不做事。</summary>
        protected void StopIncoming()
        {
            var root = _root ?? this;
            var state = root._incoming;
            if (state == null)
                return;
            state.Active = false;
            root._incoming = null;
            state.Wings?.Stop();
            try
            {
                ClearIncomingHooks(state.Owner);
                if (!ReferenceEquals(Scene?.EntityManager, state.Owner))
                    ClearIncomingHooks(Scene?.EntityManager);
            }
            catch (Exception error)
            {
                _host.LogWarning("【首領傷害】清除掛鉤失敗：" + error.Message);
            }
            state.Ledger.Clear();
            ClearShieldBars(state);
        }

        /// <summary>
        /// 各階段「完整」預設的 OnStop 用：單獨執行時關閉首領傷害；串接在全程裡時不關（狀態在最上層，要跨階段沿用，
        /// 由全程自己的 OnStop 關），否則換階段時帳本與掛鉤會被清掉重建，上一階段的計畫也會提早停。
        /// 繁中服分支（2026-12-15）。
        /// </summary>
        protected void StopIncomingOnEnd()
        {
            if (!Embedded)
                StopIncoming();
        }

        private static void ClearIncomingHooks(SimEntityManager manager)
        {
            if (manager == null)
                return;
            manager.ShieldsAbsorbByAmount = false;
            manager.StatusApplied = null;
            manager.PlayerHealResolver = null;
            manager.PeriodicHealResolver = null;
        }

        /// <summary>首領的一招打到 hit 裡的人。沒勾選、還沒開始、或資料裡沒有這一招時不做事。名稱用遊戲的技能表。source 見另一個多載。</summary>
        internal void IncomingHit(ActionId action, IEnumerable<SimActor> hit, SimActor source = null, bool shared = false)
        {
            if (Incoming == null)
                return;
            IncomingHit((uint)action, ActionName((uint)action, action.ToString()), hit, source, shared);
        }

        /// <summary>
        /// 首領的一招打到 hit 裡的人（已陣亡、不在小隊裡的略過）。沒勾選、還沒開始、或資料裡沒有這一招時不做事；不會拋出例外。
        /// source：出這一招的首領，讀它身上的狀態當首領方的減傷（雪仇、牽制、昏亂…）；沒給時用目前階段的主要首領。
        /// 繁中服分支（2026-12-15）：P4 有兩個首領，對暗之巫女的雪仇只減暗之巫女的招式，所以要能指定。
        /// shared：分攤的招式。資料的比例是一個人單吃的量，被打到的（存活的）人數是 n 時每人扣 1/n。
        /// 用在黑色光環（2026-12-15 使用者回報）：〔FF Logs〕9 場裡 8 場只有一位坦克吃，兩人一起吃的那一場未減傷約 34.9 萬，是單吃（55.8～74.4 萬）的一半左右。
        /// </summary>
        internal void IncomingHit(uint abilityId, string label, IEnumerable<SimActor> hit, SimActor source = null, bool shared = false)
        {
            var state = Incoming;
            if (state == null || hit == null)
                return;
            try
            {
                if (!FruIncomingData.Abilities.TryGetValue(abilityId, out var ability) && !FruFailureRules.TryEstimateExplosion(abilityId, out ability))
                {
                    if (state.UnknownAbilities.TryAdd(abilityId, 0))
                        _host.LogSim(FormattableString.Invariant($"【首領傷害】資料裡沒有技能 {abilityId}（{label}），不扣血。"));
                    return;
                }

                var hitNumber = CountIncomingHit(state, abilityId);
                if (hitNumber > 0)
                    RunAnchoredBefore(state, hitNumber);
                ApplyIncomingOverwrites(state);
                var boss = source ?? PhaseBoss(state);
                var second = PhaseSecondBoss(state);
                var bossTarget = source != null && second != null && source.Id == second.Id ? -2 : -1;
                var bossStatuses = ability.IgnoresBossMitigation ? IncomingStatusSnapshot.Empty : ReadIncomingStatuses(state, boss);
                var outcomes = new List<IncomingOutcome>();
                var targets = hit.Distinct().ToArray();
                var aliveSlots = targets.Select(IncomingSlotOf).Where(s => s >= 0 && IsAlive(s)).ToArray();
                var share = shared ? Math.Max(1, aliveSlots.Length) : 1;
                // 坦克單獨吃與和隊員一起吃分開的招式（死亡輪迴），見 IncomingAbility.TankRatio。
                var tankRatio = ability.TankRatio(aliveSlots.Any(s => s >= 2), aliveSlots.Count(s => s < 2));
                foreach (var actor in targets)
                {
                    var slot = IncomingSlotOf(actor);
                    if (slot < 0 || !IsAlive(slot))
                        continue;
                    try
                    {
                        var statuses = ReadIncomingStatuses(state, actor);
                        var raw = (slot < 2 ? tankRatio : ability.NonTank) * actor.Entity.MaxHp / share;
                        var mitigation = HitMitigation(ability.Kind, actor, statuses, bossStatuses);
                        var outcome = ResolveIncoming(state, actor, slot, raw, mitigation, statuses, bossStatuses, 0, boss);
                        outcome.BossTarget = bossTarget;
                        outcomes.Add(outcome);
                    }
                    catch (Exception error)
                    {
                        _host.LogWarning($"【首領傷害】{label}：{Roles[slot]} 結算失敗：{error.Message}");
                    }
                }
                ReportIncoming(state, label, ability.Kind, outcomes, ability.IgnoresBossMitigation);
            }
            catch (Exception error)
            {
                _host.LogWarning($"【首領傷害】{label} 結算失敗：{error.Message}");
            }
        }

        /// <summary>
        /// 連鎖爆印銘刻讀條開始時呼叫：照「實際被打的坦克」在紀錄裡被打的那一組（IncomingPlan.BusterSet），把那組減傷、護盾、無敵平移到這一次的命中時間播放。
        /// index：第幾次（1 或 2，只用在日誌）；hitAt：這一次命中的時間，用呼叫端這個預設的時間（Now 的單位）。沒勾選時不做事；不會拋出例外。
        /// 只在 P1 有效（資料的死刑那一組只有 P1）；排的減傷在換階段後不放（token）。
        /// </summary>
        protected void IncomingBuster(int index, SimActor target, double hitAt)
        {
            var state = Incoming;
            if (state == null || state.Phase != 1)
                return;
            var token = state.Token;
            try
            {
                var slot = IncomingSlotOf(target);
                if (slot < 0)
                {
                    _host.LogSim(FormattableString.Invariant($"【首領傷害】第 {index} 次連鎖爆印銘刻的目標不在小隊裡，不排死刑減傷。"));
                    return;
                }

                var played = 0;
                var skipped = new List<string>();
                var origin = Origin;
                foreach (var planned in state.PhaseData.Statuses)
                {
                    if (planned.Buster == 0)
                        continue;
                    var item = new[] { ToPlanItem(planned) };
                    // 計畫裡應該有的（不排除練習者），死亡回報用。
                    foreach (var expected in IncomingPlan.BusterSet(item, FruIncomingData.BusterHitAt, FruIncomingData.BusterTarget, slot, hitAt, -1, false, false))
                        AddExpected(state, origin + expected.At, planned.Seconds, expected.Target, expected.Status);

                    var shifted = IncomingPlan.BusterSet(item, FruIncomingData.BusterHitAt, FruIncomingData.BusterTarget, slot, hitAt,
                        state.PracticeSlot, state.Demo, state.StandInJobMatches).ToArray();
                    if (shifted.Length == 0)
                    {
                        if (state.Demo && !state.StandInJobMatches && IncomingPlan.BusterSet(item, FruIncomingData.BusterHitAt, FruIncomingData.BusterTarget,
                            slot, hitAt, state.PracticeSlot, true, true).Any())
                            skipped.Add(StatusName(planned.Status));
                        continue;
                    }
                    var copy = planned;
                    copy.At = shifted[0].At;
                    ScheduleAtOrNow(copy.At, () =>
                    {
                        if (state.Token == token)
                            PlayIncomingStatus(state, copy);
                    }, "首領傷害：死刑那一組的減傷");
                    played++;
                }

                var hit = Array.IndexOf(FruIncomingData.BusterTarget, slot);
                _host.LogSim(hit < 0
                    ? FormattableString.Invariant($"【首領傷害】第 {index} 次連鎖爆印銘刻打 {Roles[slot]}：紀錄裡 {Roles[slot]} 沒有被打過，不排死刑那一組的減傷。")
                    : FormattableString.Invariant($"【首領傷害】第 {index} 次連鎖爆印銘刻打 {Roles[slot]}：照紀錄第 {hit + 1} 次（{Roles[slot]} 被打）那一組排 {played} 項，時間平移 {hitAt - FruIncomingData.BusterHitAt[hit]:0.00} 秒。"));
                if (skipped.Count != 0)
                    _host.LogSim("【首領傷害】替身職業和紀錄不同，略過死刑減傷：" + Summarize(skipped));
            }
            catch (Exception error)
            {
                _host.LogWarning($"【首領傷害】第 {index} 次連鎖爆印銘刻的減傷排程失敗：{error.Message}");
            }
        }

        /// <summary>
        /// 光焰圓光的出血：在 gloryHitAt（呼叫端這個預設的時間）對當時活著的人記下減傷倍率（出血的減傷在命中時決定，見 FruIncomingData.BleedOffsets），
        /// 之後每一跳照 BleedOffsets 扣血。每一跳的護盾、無敵、保命（HpFloor）照當時的狀態；已陣亡的跳過。沒勾選時不做事；不會拋出例外。
        /// 只在 P1 有效；快照與每一跳在換階段後不放（token）。
        /// </summary>
        protected void IncomingBleed(double gloryHitAt)
        {
            var state = Incoming;
            if (state == null || state.Phase != 1)
                return;
            var token = state.Token;

            void Snapshot()
            {
                if (!state.Active || state.Token != token)
                    return;
                try
                {
                    if (!FruIncomingData.Abilities.TryGetValue(FruIncomingData.BleedAbility, out var ability))
                    {
                        _host.LogSim("【首領傷害】資料裡沒有出血，不扣血。");
                        return;
                    }
                    var bossStatuses = ability.IgnoresBossMitigation ? IncomingStatusSnapshot.Empty : ReadIncomingStatuses(state, PhaseBoss(state));
                    var snapshot = new Dictionary<int, double>();
                    for (var slot = 0; slot < Scene.Party.Count; slot++)
                    {
                        if (!IsAlive(slot))
                            continue;
                        var mitigation = HitMitigation(ability.Kind, Scene.Party[slot], ReadIncomingStatuses(state, Scene.Party[slot]), bossStatuses);
                        // 只記減傷的乘積；無敵與保命在每一跳照當時的狀態判斷。
                        var multiplier = 1.0;
                        foreach (var applied in mitigation.Applied)
                            multiplier *= 1 - applied.Percent;
                        snapshot[slot] = multiplier;
                    }
                    for (var tick = 0; tick < FruIncomingData.BleedOffsets.Length; tick++)
                    {
                        var number = tick + 1;
                        ScheduleAtOrNow(gloryHitAt + FruIncomingData.BleedOffsets[tick], () => BleedTick(state, ability, snapshot, number, token), "首領傷害：出血");
                    }
                }
                catch (Exception error)
                {
                    _host.LogWarning("【首領傷害】出血排程失敗：" + error.Message);
                }
            }

            try
            {
                // 在光焰圓光命中的那一刻（或已經過了）就地記下，否則排到命中時。
                if (Now >= gloryHitAt - 0.001)
                    Snapshot();
                else
                    ScheduleAtOrNow(gloryHitAt, Snapshot, "首領傷害：出血的減傷快照");
            }
            catch (Exception error)
            {
                _host.LogWarning("【首領傷害】出血排程失敗：" + error.Message);
            }
        }

        private void BleedTick(IncomingState state, IncomingAbility ability, Dictionary<int, double> snapshot, int number, int token)
        {
            if (!state.Active || state.Token != token)
                return;
            var label = FormattableString.Invariant($"光焰圓光的出血（第 {number} 跳）");
            try
            {
                ApplyIncomingOverwrites(state);
                var outcomes = new List<IncomingOutcome>();
                // 首領身上的狀態只用在陣亡說明（倍率已在光焰圓光命中時決定）。
                var bossStatuses = ability.IgnoresBossMitigation ? IncomingStatusSnapshot.Empty : ReadIncomingStatuses(state, PhaseBoss(state));
                foreach (var entry in snapshot)
                {
                    var slot = entry.Key;
                    if (!IsAlive(slot))
                        continue;
                    try
                    {
                        var actor = Scene.Party[slot];
                        var statuses = ReadIncomingStatuses(state, actor);
                        var now = IncomingMath.Mitigate(ability.Kind, statuses.Ids, null, FruIncomingData.Mitigations);
                        var mitigation = new MitigationResult
                        {
                            Multiplier = now.Invulnerable ? 0 : entry.Value,
                            Applied = Array.Empty<(ushort, double)>(),
                            Invulnerable = now.Invulnerable,
                            HpFloor = now.HpFloor,
                        };
                        var raw = (slot < 2 ? ability.Tank : ability.NonTank) * actor.Entity.MaxHp;
                        var outcome = ResolveIncoming(state, actor, slot, raw, mitigation, statuses, bossStatuses, BleedStatus, PhaseBoss(state));
                        outcome.SnapshotPercent = 1 - entry.Value;
                        outcomes.Add(outcome);
                    }
                    catch (Exception error)
                    {
                        _host.LogWarning($"【首領傷害】{label}：{Roles[slot]} 結算失敗：{error.Message}");
                    }
                }
                ReportIncoming(state, label, ability.Kind, outcomes, ability.IgnoresBossMitigation);
            }
            catch (Exception error)
            {
                _host.LogWarning($"【首領傷害】{label} 結算失敗：{error.Message}");
            }
        }

        // ── 結算 ──

        /// <summary>
        /// 對一個活著的目標結算一次傷害：無敵扣 0；其餘先由護盾帳本吸收（isActive 只查快照），用完的護盾在兩邊管理器打破；
        /// 剩下的傷害大於等於目前血量時，有保命狀態（HpFloor）扣到剩 1，否則陣亡（Kill）；小於時照扣。
        /// </summary>
        private IncomingOutcome ResolveIncoming(IncomingState state, SimActor actor, int slot, double raw, MitigationResult mitigation,
            IncomingStatusSnapshot statuses, IncomingStatusSnapshot bossStatuses, ushort flyTextStatus, SimActor boss)
        {
            var outcome = new IncomingOutcome
            {
                Slot = slot,
                Raw = raw,
                Mitigation = mitigation,
                TargetStatuses = statuses,
                BossStatuses = bossStatuses,
                MaxHp = actor.Entity.MaxHp,
            };
            if (mitigation.Invulnerable)
            {
                outcome.HpAfter = actor.Entity.Hp;
                return outcome;
            }

            var mitigated = raw * mitigation.Multiplier;
            var report = new List<(ushort Status, uint Source, double Absorbed, bool Depleted)>();
            var pairs = statuses.Pairs;
            var left = state.Ledger.Absorb(actor.Id, mitigated, (status, source) => pairs.Contains((status, source)), report);
            outcome.Absorbed = Math.Max(0, mitigated - left);

            // 帳本的鎖已放開，才可以呼叫管理器。同一個狀態編號只打破一次。
            foreach (var status in report.Where(entry => entry.Depleted).Select(entry => entry.Status).Distinct())
                BreakIncomingShield(actor, status);
            RefreshShieldBar(state, actor, statuses);

            var damage = (uint)Math.Max(0, Math.Round(left));
            var hp = actor.Entity.Hp;
            ShowIncomingNumber(state, actor, flyTextStatus, false, damage, boss?.Id ?? actor.Id);
            if (damage >= hp && hp != 0)
            {
                if (mitigation.HpFloor)
                {
                    outcome.Dealt = hp - 1;
                    if (hp > 1)
                        actor.TakeDamage(hp - 1);
                    outcome.Floored = true;
                    outcome.HpAfter = actor.Entity.Hp;
                }
                else
                {
                    outcome.Dealt = hp;
                    outcome.Died = true;
                    Kill(new[] { slot });
                }
            }
            else if (damage > 0)
            {
                outcome.Dealt = actor.TakeDamage(damage);
                outcome.HpAfter = actor.Entity.Hp;
            }
            else
                outcome.HpAfter = hp;
            return outcome;
        }

        private void BreakIncomingShield(SimActor actor, ushort status)
        {
            var encounter = Scene.EntityManager;
            try
            {
                encounter.BreakShields(actor.Entity, status);
            }
            catch (Exception error)
            {
                _host.LogWarning(FormattableString.Invariant($"【首領傷害】打破護盾 {status} 失敗：{error.Message}"));
            }
            var playerActions = PluginHost.Instance?.PlayerActions.Entities;
            if (playerActions == null || ReferenceEquals(playerActions, encounter))
                return;
            try
            {
                playerActions.BreakShields(actor.Entity, status);
            }
            catch (Exception error)
            {
                _host.LogWarning(FormattableString.Invariant($"【首領傷害】打破練習者的護盾 {status} 失敗：{error.Message}"));
            }
        }

        // ── 同一個減傷不疊加 ──

        /// <summary>
        /// 同一個減傷狀態被另一位玩家施放時，蓋掉前一位玩家的（例如兩位坦克的雪仇）。使用者回報（2026-12-15）。
        /// 證據〔FF Logs〕：9 場紀錄裡，另一人施放同一個減傷時，前一個人的會在同一時間提早移除（雪仇 23 次、牽制 11 次、昏亂 3 次），沒有同時存在的情況。
        /// 減傷計算本來就同一個狀態編號只算一次（IncomingMath），這裡處理的是身上同時有兩個的情況（圖示、到期時間、陣亡說明）。
        /// 範圍：減傷表裡、不是護盾的狀態。StatusApplied 記下每一次施加；這裡在副本的排程執行緒把它們依順序處理，
        /// 同一個目標與狀態只看最後一次施放的人，移除其他人的（兩邊的管理器都撤銷紀錄）。
        /// 呼叫時機：假隊友上狀態之後、每一招與每一跳出血結算之前、每秒的護盾條更新時，所以練習者自己的施放最多慢 1 秒才蓋掉，不影響傷害。
        /// </summary>
        private void ApplyIncomingOverwrites(IncomingState state)
        {
            if (state.PendingOverwrites.IsEmpty)
                return;
            var latest = new Dictionary<(uint Target, ushort Status), uint>();
            while (state.PendingOverwrites.TryDequeue(out var entry))
                latest[(entry.Target, entry.Status)] = entry.Source;
            if (!state.Active)
                return;
            // 目前階段的兩個首領都要找（P4 對暗之巫女的雪仇也會互相蓋掉）。
            var boss = PhaseBoss(state);
            var second = PhaseSecondBoss(state);
            foreach (var pair in latest)
            {
                try
                {
                    SimActor target = null;
                    if (state.SlotById.TryGetValue(pair.Key.Target, out var slot) && slot < Scene.Party.Count)
                        target = Scene.Party[slot];
                    else if (boss != null && boss.Id == pair.Key.Target)
                        target = boss;
                    else if (second != null && second.Id == pair.Key.Target)
                        target = second;
                    if (target == null || !target.IsActive)
                        continue;
                    var statuses = ReadIncomingStatuses(state, target);
                    var status = pair.Key.Status;
                    var keep = pair.Value;
                    if (!statuses.Pairs.Contains((status, keep)))
                        continue;
                    var others = statuses.Pairs.Where(p => p.Status == status && p.Source != keep).Select(p => p.Source).Distinct().ToArray();
                    foreach (var other in others)
                    {
                        Scene.EntityManager.RemoveStatus(target.Entity, status, other);
                        var playerActions = PluginHost.Instance?.PlayerActions.Entities;
                        if (playerActions != null && !ReferenceEquals(playerActions, Scene.EntityManager))
                            playerActions.ReconcileCancelledStatus(target.Entity, status, other);
                        _host.LogSim(FormattableString.Invariant(
                            $"【首領傷害】{StatusName(status)}：{IncomingActorLabel(state, keep)} 的蓋掉 {IncomingActorLabel(state, other)} 的（同一個減傷不疊加）。"));
                    }
                }
                catch (Exception error)
                {
                    _host.LogWarning(FormattableString.Invariant($"【首領傷害】移除重複的減傷 {pair.Key.Status} 失敗：{error.Message}"));
                }
            }
        }

        /// <summary>日誌用的位置名稱（MT、ST…），不在小隊裡的寫實體編號。</summary>
        private static string IncomingActorLabel(IncomingState state, uint id)
            => state.SlotById.TryGetValue(id, out var slot) && slot >= 0 && slot < SlotLabels.Length
                ? SlotLabels[slot] : FormattableString.Invariant($"0x{id:X8}");

        private static readonly string[] SlotLabels = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };

        // ── 隊伍列表的護盾條 ──

        /// <summary>
        /// 把目標還有效的護盾剩餘量（帳本）換成「占血量上限的百分比」送給遊戲，隊伍列表的血條上才會有黃色的護盾條。
        /// 使用者回報（2026-12-15）：原本完全沒有設定，看不到假隊友有沒有盾。遊戲用百分比記護盾〔FF Logs：targetResources.absorb〕；
        /// 用原作者定義、但沒有用過的 ActorControl 0x05FA（SetShieldPercent）〔推論：遊戲收到後會更新護盾條，未實測〕。
        /// 只在副本的排程執行緒呼叫；和上次送的值相同就不送。statuses 是呼叫前讀好的快照（到期的護盾順便從帳本丟掉）。
        /// </summary>
        private void RefreshShieldBar(IncomingState state, SimActor actor, IncomingStatusSnapshot statuses)
        {
            if (actor == null || !actor.IsActive)
                return;
            try
            {
                var maxHp = actor.Entity.MaxHp;
                var pairs = statuses.Pairs;
                var remaining = actor.Entity.Hp == 0 ? 0 : state.Ledger.Remaining(actor.Id, (status, source) => pairs.Contains((status, source)));
                var percent = maxHp == 0 ? (byte)0 : (byte)Math.Max(0, Math.Min(100, Math.Round(remaining * 100.0 / maxHp)));
                if (state.ShieldBars.TryGetValue(actor.Id, out var last) ? last == percent : percent == 0)
                    return;
                actor.ActorControl(ActorControlCategory.SetShieldPercent, percent);
                state.ShieldBars[actor.Id] = percent;
            }
            catch (Exception error)
            {
                if (state.ShieldBarWarned.TryAdd(0, 0))
                    _host.LogWarning("【首領傷害】更新護盾條失敗（只記一次）：" + error.Message);
            }
        }

        /// <summary>每秒更新一次全隊的護盾條（護盾到期、練習者自己開的盾都靠這裡反映）；關閉後不再排下一次。</summary>
        private void ScheduleShieldBars(IncomingState state)
        {
            Scheduler.Schedule(Scheduler.ElapsedSeconds + 1.0, () =>
            {
                if (!state.Active)
                    return;
                try
                {
                    ApplyIncomingOverwrites(state);
                }
                catch (Exception error)
                {
                    _host.LogWarning("【首領傷害】處理重複的減傷失敗：" + error.Message);
                }
                foreach (var slot in state.SlotById.Values)
                {
                    var actor = slot < Scene.Party.Count ? Scene.Party[slot] : null;
                    if (actor != null && actor.IsActive)
                        RefreshShieldBar(state, actor, ReadIncomingStatuses(state, actor));
                }
                ScheduleShieldBars(state);
            }, "首領傷害：護盾條");
        }

        /// <summary>關閉時把送過護盾條的隊員歸零（不留黃條）。</summary>
        private void ClearShieldBars(IncomingState state)
        {
            foreach (var entry in state.ShieldBars)
            {
                if (entry.Value == 0)
                    continue;
                try
                {
                    var actor = Scene?.Party?.FirstOrDefault(member => member != null && member.Id == entry.Key);
                    if (actor != null && actor.IsActive)
                        actor.ActorControl(ActorControlCategory.SetShieldPercent, 0);
                }
                catch (Exception error)
                {
                    _host.LogWarning("【首領傷害】清除護盾條失敗：" + error.Message);
                    return;
                }
            }
            state.ShieldBars.Clear();
        }

        /// <summary>跳字：用持續傷害／治療的 ActorControl（只顯示數字，不播技能動作）。〔推論〕狀態編號 0 和遊戲的合併持續效果相同。失敗只記一次警告。</summary>
        private void ShowIncomingNumber(IncomingState state, SimActor actor, ushort status, bool healing, uint amount, uint sourceId)
        {
            if (amount == 0)
                return;
            try
            {
                actor.Entity.ActorControl(ActorControlCategory.HotDot, status, healing ? 4u : 3u, amount, sourceId);
            }
            catch (Exception error)
            {
                if (state.FlyTextWarned.TryAdd(0, 0))
                    _host.LogWarning("【首領傷害】顯示傷害數字失敗（只記一次）：" + error.Message);
            }
        }

        // ── 回報 ──

        private void ReportIncoming(IncomingState state, string label, DamageKind kind, List<IncomingOutcome> outcomes, bool ignoresBoss)
        {
            if (outcomes.Count == 0)
                return;
            var parts = outcomes.Select(outcome => FormatOutcome(outcome));
            _host.LogSim($"【首領傷害】{label}（{KindName(kind)}）：" + string.Join("；", parts));
            foreach (var outcome in outcomes.Where(o => o.Died))
            {
                try
                {
                    DamageMessage(DeathMessage(state, label, outcome, ignoresBoss), echo: true);
                }
                catch (Exception error)
                {
                    _host.LogWarning("【首領傷害】送出陣亡說明失敗：" + error.Message);
                }
            }
        }

        private static string KindName(DamageKind kind) => kind == DamageKind.Physical ? "物理" : "魔法";

        private static string Number(double value) => Math.Round(value).ToString("N0", CultureInfo.InvariantCulture);

        private string FormatOutcome(IncomingOutcome outcome)
        {
            var text = $"{Roles[outcome.Slot]} 未減傷 {Number(outcome.Raw)}、";
            if (outcome.Mitigation.Invulnerable)
                return text + $"無敵、扣 0、剩 {Number(outcome.HpAfter)}／{Number(outcome.MaxHp)}";
            if (outcome.SnapshotPercent.HasValue)
                text += outcome.SnapshotPercent.Value < 0
                    ? FormattableString.Invariant($"易傷 +{-outcome.SnapshotPercent.Value * 100:0}%（光焰圓光命中時的倍率）")
                    : FormattableString.Invariant($"減傷 {outcome.SnapshotPercent.Value * 100:0}%（光焰圓光命中時的倍率）");
            else
            {
                var vulnerability = VulnerabilityText(outcome.Mitigation);
                text += FormattableString.Invariant($"減傷 {(1 - MitigationProduct(outcome.Mitigation, false)) * 100:0}%") + AppliedList(outcome.Mitigation, "（", "）") +
                    (vulnerability.Length == 0 ? string.Empty : "、" + vulnerability);
            }
            text += $"、護盾 {Number(outcome.Absorbed)}、扣 {Number(outcome.Dealt)}、";
            if (outcome.Died)
                return text + "陣亡";
            return text + $"剩 {Number(outcome.HpAfter)}／{Number(outcome.MaxHp)}" + (outcome.Floored ? "（保命狀態，剩 1）" : string.Empty);
        }

        // 繁中服分支（2026-12-15）：減傷表裡的易傷是負的比例（IncomingMath 照 1 − 比例相乘，所以加重傷害），
        // 日誌分開寫成「易傷 +100%（名稱）」，不寫成負的減傷。〔自訂〕

        /// <summary>減傷（vulnerability＝false，比例 ＞ 0）或易傷（true，比例 ＜ 0）各自的倍率乘積。</summary>
        private static double MitigationProduct(MitigationResult mitigation, bool vulnerability)
        {
            var product = 1.0;
            if (mitigation.Applied != null)
                foreach (var applied in mitigation.Applied)
                    if ((applied.Percent < 0) == vulnerability)
                        product *= 1 - applied.Percent;
            return product;
        }

        /// <summary>生效的減傷（不含易傷）：「名稱 10%、名稱 20%」，沒有時回傳空字串。</summary>
        private string AppliedList(MitigationResult mitigation, string open, string close)
        {
            if (mitigation.Applied == null || !mitigation.Applied.Any(applied => applied.Percent > 0))
                return string.Empty;
            return open + string.Join("、", mitigation.Applied.Where(applied => applied.Percent > 0).Select(applied =>
                StatusName(applied.Status) + FormattableString.Invariant($" {applied.Percent * 100:0}%"))) + close;
        }

        /// <summary>生效的易傷：「易傷 +100%（名稱）」（加重的合計，名稱用遊戲的狀態表），沒有時回傳空字串。</summary>
        private string VulnerabilityText(MitigationResult mitigation)
        {
            if (mitigation.Applied == null || !mitigation.Applied.Any(applied => applied.Percent < 0))
                return string.Empty;
            var names = string.Join("、", mitigation.Applied.Where(applied => applied.Percent < 0).Select(applied => StatusName(applied.Status)));
            return FormattableString.Invariant($"易傷 +{(MitigationProduct(mitigation, true) - 1) * 100:0}%（{names}）");
        }

        /// <summary>被首領傷害打死時的說明：誰、哪一招、未減傷、生效的減傷（與易傷）、計畫裡這時應該在但目標或首領身上沒有的減傷。</summary>
        private string DeathMessage(IncomingState state, string label, IncomingOutcome outcome, bool ignoresBoss)
        {
            var who = Roles[outcome.Slot] + (outcome.Slot == state.PracticeSlot && !state.Demo ? "（你）" : string.Empty);
            var applied = outcome.SnapshotPercent.HasValue
                ? FormattableString.Invariant($"光焰圓光命中時 {outcome.SnapshotPercent.Value * 100:0}%")
                : AppliedList(outcome.Mitigation, string.Empty, string.Empty);
            var vulnerability = outcome.SnapshotPercent.HasValue ? string.Empty : VulnerabilityText(outcome.Mitigation);
            var missing = MissingMitigations(state, outcome, ignoresBoss);
            return $"【首領傷害】{who}被「{label}」打死：未減傷 {Number(outcome.Raw)}，生效的減傷 {(applied.Length == 0 ? "無" : applied)}" +
                (vulnerability.Length == 0 ? string.Empty : "，" + vulnerability) + "，" +
                $"護盾吸收 {Number(outcome.Absorbed)}；計畫裡這時應該有但沒有：{(missing.Count == 0 ? "無" : string.Join("、", missing))}。";
        }

        private List<string> MissingMitigations(IncomingState state, IncomingOutcome outcome, bool ignoresBoss)
        {
            var now = Scheduler.ElapsedSeconds;
            var missing = new List<ushort>();
            lock (state.Expected)
            {
                foreach (var window in state.Expected)
                {
                    if (now < window.Start || now >= window.End)
                        continue;
                    // 首領身上的（雪仇、牽制、昏亂）看首領的狀態；這一招不受首領身上的減傷影響時不列。其他看目標自己的狀態。
                    // P4 兩個首領：只看出這一招的那一個首領（−1 主要、−2 第二個）的計畫，另一個首領身上的不列。
                    var covered = window.Target < 0
                        ? window.Target != outcome.BossTarget || ignoresBoss || outcome.BossStatuses.Ids.Contains(window.Status)
                        : window.Target != outcome.Slot || outcome.TargetStatuses.Ids.Contains(window.Status);
                    if (!covered && !missing.Contains(window.Status))
                        missing.Add(window.Status);
                }
            }
            var names = missing.Select(StatusName).ToList();
            // 聊天欄一行有長度限制，只列前幾項。
            return names.Count > 8 ? names.Take(8).Concat(new[] { "等" }).ToList() : names;
        }

        // ── 掛鉤 ──

        /// <summary>
        /// StatusApplied 的訂閱者：只收受傷就會打破的護盾，算出量寫入帳本，不做其他事（可能在管理器的鎖內執行）。
        /// 量＝ShieldSize × HpScale(目標)；表裡沒有的用目標血量上限的 10%〔自訂〕並記一次警告，讓每個護盾都有帳，吸收完才會被打破。
        /// 不是護盾、但受傷就消失的減傷狀態（在減傷表、不在護盾量表，例如侍的 3853）登記量 0、不記警告：
        /// 下一次被打到時帳本回報「用完」，由 BreakShields 移除，和遊戲裡「被打一下就消失」相同（最終審查，2026-12-15）。
        /// 同一個護盾再加上一次時重新登記（遊戲裡重新施放也會刷新護盾量，控制者裁定）。
        /// </summary>
        private void OnIncomingStatusApplied(IncomingState state, CharacterEntity actor, ushort statusId, CharacterEntity source, bool breaksOnDamage)
        {
            if (!state.Active || actor == null || source == null)
                return;
            // 同一個減傷不疊加：先記下，由排程執行緒的 ApplyIncomingOverwrites 移除別人施加的同一個狀態（這裡可能在管理器的鎖內，不能呼叫管理器）。
            if (!breaksOnDamage && FruIncomingData.Mitigations.ContainsKey(statusId))
                state.PendingOverwrites.Enqueue((actor.Id, statusId, source.Id));
            if (!breaksOnDamage)
                return;
            if (!state.SlotById.TryGetValue(actor.Id, out var slot))
                return;
            double amount;
            if (FruIncomingData.ShieldSize.TryGetValue(statusId, out var size))
                amount = size * HpScale(actor.MaxHp, slot);
            else if (FruIncomingData.Mitigations.ContainsKey(statusId))
                amount = 0;
            else
            {
                amount = 0.10 * actor.MaxHp;
                if (state.WarnedShields.TryAdd(statusId, 0))
                    _host.LogWarning(FormattableString.Invariant($"【首領傷害】護盾量表裡沒有狀態 {statusId}，改用目標血量上限的 10%〔自訂〕。"));
            }
            state.Ledger.Add(actor.Id, statusId, source.Id, amount);
        }

        /// <summary>練習者本人的治療量：PlayerHeal[職業][鍵] × HpScale(受治療者)。鍵：直接治療是技能編號，持續回復是 1000000＋狀態編號。找不到時回傳 null（保留原本的量）。</summary>
        private static uint? ResolvePracticeHeal(IncomingState state, uint key, CharacterEntity recipient)
        {
            if (!state.Active || state.PracticeHeals == null || recipient == null || recipient.Hp == 0)
                return null;
            if (!state.SlotById.TryGetValue(recipient.Id, out var slot) || !state.PracticeHeals.TryGetValue(key, out var amount))
                return null;
            return (uint)Math.Max(0, Math.Round(amount * HpScale(recipient.MaxHp, slot)));
        }

        /// <summary>目標的血量上限 ÷ 參考那一場該位置的血量上限（資料的量都是紀錄的血量單位）。</summary>
        private static double HpScale(double maxHp, int slot)
            => slot >= 0 && slot < FruIncomingData.MaxHp.Length && FruIncomingData.MaxHp[slot] > 0 && maxHp > 0
                ? maxHp / FruIncomingData.MaxHp[slot] : 1;

        // ── 假隊友的計畫 ──

        private struct PlanCounts
        {
            internal int Statuses, Casts, Heals, Anchored, Support;
            internal string SkippedSummary;
        }

        /// <summary>
        /// 用 IncomingPlan.Regular 挑出 phase 這個階段要放的狀態、演出、治療，同一時間的合成一個節點排程（呼叫者的零點）。死亡回報用的「計畫裡應該有」也在這裡記下。
        /// 綁定項目登記在 anchors（由 BeginIncomingPhase 放進狀態）。每個排程的動作都帶著 token，執行時 token 已經換掉（換階段了）就不放。
        /// </summary>
        private PlanCounts ScheduleIncomingPlan(IncomingState state, IncomingPhase phase, int token, Dictionary<int, List<AnchoredItem>> anchors)
        {
            var counts = new PlanCounts { SkippedSummary = string.Empty };
            var byTime = new SortedDictionary<double, List<Action>>();
            var skipped = new List<string>();
            var origin = Origin;
            // 繁中服分支（重播跳轉）：從階段中間接續時，起點之前的計畫不放（那時的狀態與血量已照紀錄還原），
            // 否則會在開始那一刻一次全部放出來。一般模擬是 0。
            var seekCut = SeekCut;

            void Add(double at, Action action)
            {
                if (!byTime.TryGetValue(at, out var list))
                    byTime[at] = list = new List<Action>();
                list.Add(action);
            }

            // 不放時 skippedByJob 表示「示範替身職業和紀錄不同」而略過（要寫日誌）；練習者本人的（非示範）不算。
            bool Allowed(PlanItem item, bool jobIndependent, out bool skippedByJob)
            {
                skippedByJob = false;
                if (IncomingPlan.Regular(new[] { item }, state.PracticeSlot, state.Demo, state.StandInJobMatches || jobIndependent).Any())
                    return true;
                skippedByJob = state.Demo && IncomingPlan.Regular(new[] { item }, state.PracticeSlot, true, true).Any();
                return false;
            }

            foreach (var planned in phase.Statuses)
            {
                if (planned.Buster != 0)
                    continue;
                // 繁中服分支（2026-12-18）：預設決定不放的項目（例如 P3 至黑之舞引導坦克開無敵時，他自己的減傷），死亡回報也不列。
                if (SkipPlannedStatus(phase, planned))
                    continue;
                AddExpected(state, origin + planned.At, planned.Seconds, planned.Target, planned.Status);
                if (!Allowed(ToPlanItem(planned), false, out var skippedStatus))
                {
                    if (skippedStatus)
                        skipped.Add(StatusName(planned.Status));
                    continue;
                }
                var copy = planned;
                if (planned.Anchor.Hit > 0)
                    AddAnchored(state, anchors, token, planned.At, planned.Anchor, () => PlayIncomingStatus(state, copy));
                else
                    Add(planned.At, () => PlayIncomingStatus(state, copy));
                counts.Statuses++;
            }

            // 繁中服分支（2026-12-16）：P5 復樂園，紀錄裡開無敵的那位坦克不照紀錄放時（練習者本人，或職業不符的示範替身），
            // 假隊友照另一輪的方式幫他上減傷和盾（WingSupportData）。上之前那位坦克已經有無敵或保命狀態就不上（PlayWingSupport）。
            if (phase.Number == 5)
            {
                foreach (var invuln in WingSupportData.Invulns)
                {
                    if (Allowed(new PlanItem(invuln.At, invuln.Tank, invuln.Tank, invuln.Status, 0), false, out _))
                        continue; // 紀錄的無敵會照放，和紀錄一樣不需要支援。
                    foreach (var item in WingSupportData.Items)
                    {
                        if (item.Tank != invuln.Tank || item.Hit != invuln.Hit)
                            continue;
                        var planned = WingSupportData.ToPlanned(item, phase.HitStarts);
                        if (!Allowed(ToPlanItem(planned), false, out _))
                            continue; // 來源是練習者本人：自己的技能自己按。
                        var copy = planned;
                        AddAnchored(state, anchors, token, planned.At, planned.Anchor, () => PlayWingSupport(state, copy));
                        counts.Support++;
                    }
                }
            }

            foreach (var cast in phase.Casts)
            {
                // 職能技能的演出對應到它的狀態，替身職業不同時照樣放。
                // 繁中服分支（2026-12-18）：同 SkipPlannedStatus，狀態不放時演出也不放。
                if (SkipPlannedCast(phase, cast))
                    continue;
                var item = new PlanItem(cast.At, cast.Source, cast.Target, RoleActionStatus(cast.Action), 0);
                if (!Allowed(item, false, out var skippedCast))
                {
                    if (skippedCast)
                        skipped.Add(ActionName(cast.Action, FormattableString.Invariant($"技能 {cast.Action}")));
                    continue;
                }
                var copy = cast;
                Add(cast.At, () => PlayIncomingCast(state, copy));
                counts.Casts++;
            }

            var skippedHeals = 0;
            foreach (var heal in phase.Heals)
            {
                // 自然回復不是職業技能，示範替身的職業和紀錄不同時也照放（練習者本人的在 PlayIncomingHeal 排除）。
                var item = new PlanItem(heal.At, heal.Source, heal.Target, 0, 0);
                if (!IsReplayPracticeRegeneration(state, heal) && !Allowed(item, heal.Ability == FruIncomingData.RegenerationAbility, out var skippedHeal))
                {
                    if (skippedHeal)
                        skippedHeals++;
                    continue;
                }
                var copy = heal;
                if (heal.Anchor.Hit > 0)
                    AddAnchored(state, anchors, token, heal.At, heal.Anchor, () => PlayIncomingHeal(state, copy));
                else
                    Add(heal.At, () => PlayIncomingHeal(state, copy));
                counts.Heals++;
            }

            foreach (var entry in byTime)
            {
                if (entry.Key < seekCut)
                    continue;
                var actions = entry.Value;
                ScheduleAtOrNow(entry.Key, () =>
                {
                    foreach (var action in actions)
                    {
                        if (!state.Active || state.Token != token)
                            return;
                        try
                        {
                            action();
                        }
                        catch (Exception error)
                        {
                            _host.LogWarning("【首領傷害】假隊友計畫執行失敗：" + error.Message);
                        }
                    }
                }, "首領傷害：假隊友計畫");
            }

            var summary = Summarize(skipped);
            if (skippedHeals != 0)
                summary += (summary.Length == 0 ? string.Empty : "；") + FormattableString.Invariant($"治療 {skippedHeals} 筆");
            counts.SkippedSummary = summary;
            counts.Anchored = anchors.Values.Sum(list => list.Count);
            return counts;
        }

        /// <summary>
        /// 假隊友計畫裡這個預設決定不放的狀態（繁中服分支，2026-12-18）。呼叫 StartIncoming 的預設（階段預設）覆寫；預設全部照放。
        /// 排計畫時（階段開始）就決定，所以只能看開始前已定的選項與分配。
        /// </summary>
        protected virtual bool SkipPlannedStatus(IncomingPhase phase, PlannedStatus planned) => false;

        /// <summary>假隊友計畫裡這個預設決定不放的技能演出（繁中服分支，2026-12-18），見 <see cref="SkipPlannedStatus"/>。</summary>
        protected virtual bool SkipPlannedCast(IncomingPhase phase, PlannedCast cast) => false;

        /// <summary>
        /// 復樂園的隊友支援（ScheduleIncomingPlan 排的）：目標坦克身上已經有無敵或保命狀態（自己開了）就不上；
        /// 每一輪第一次真的上的時候寫一行日誌。其餘同 PlayIncomingStatus。繁中服分支（2026-12-16）。
        /// </summary>
        private void PlayWingSupport(IncomingState state, PlannedStatus planned)
        {
            if (!state.Active || !IsAlive(planned.Target))
                return;
            var statuses = ReadIncomingStatuses(state, Scene.Party[planned.Target]);
            foreach (var id in statuses.Ids)
            {
                if (FruIncomingData.Mitigations.TryGetValue(id, out var entry) && entry.Special != MitigationSpecial.None)
                    return;
            }
            PlayIncomingStatus(state, planned);
            if (state.WingSupportLogged.TryAdd(planned.Anchor.Hit, 0))
            {
                var round = planned.Anchor.Hit == WingSupportData.FirstRoundHit ? "第一輪" : "第二輪";
                var other = planned.Anchor.Hit == WingSupportData.FirstRoundHit ? "第二輪" : "第一輪";
                var tank = SlotLabels[planned.Target];
                _host.LogSim($"【首領傷害】復樂園{round}：{tank} 沒有開無敵（紀錄裡這一輪 {tank} 開了），假隊友照{other}的方式幫 {tank} 上減傷和盾。");
            }
        }

        // ── 假補師把坦克補滿（繁中服分支，2026-12-16）──
        // 使用者回報：自己當 ST，復樂園第一輪開全減，吃完第一下後補師沒補，第二下當場死。假隊友的治療只照紀錄的時間和量重播，
        // 紀錄裡那位坦克開了無敵沒掉血，補師就沒補他。使用者決定：假補師盡量把坦克補滿。規則與數值見 IncomingTopUp（〔自訂〕）。
        // 在紀錄的治療之外另外補，不分階段，一直跑到關閉；練習者本人是補師（不是示範模式）時那一位不代補。

        /// <summary>每 IncomingTopUp.Interval ÷ 2 秒輪到下一位補師（H1、H2 交替），補血量比例最低、沒滿血的坦克；關閉後不再排下一次。</summary>
        private void ScheduleTankTopUp(IncomingState state, int healerIndex)
        {
            Scheduler.Schedule(Scheduler.ElapsedSeconds + IncomingTopUp.Interval / 2, () =>
            {
                if (!state.Active)
                    return;
                try
                {
                    TopUpTank(state, IncomingTopUp.HealerSlots[healerIndex]);
                }
                catch (Exception error)
                {
                    if (state.TopUpWarned.TryAdd(0, 0))
                        _host.LogWarning("【首領傷害】假補師補坦克失敗（只記一次）：" + error.Message);
                }
                ScheduleTankTopUp(state, (healerIndex + 1) % IncomingTopUp.HealerSlots.Length);
            }, "首領傷害：假補師補坦克");
        }

        private void TopUpTank(IncomingState state, int healer)
        {
            if (!IncomingTopUp.Acts(healer, state.PracticeSlot, state.Demo) || !IsAlive(healer))
                return;
            var tanks = new List<TankHp>();
            foreach (var slot in IncomingTopUp.TankSlots)
            {
                var alive = IsAlive(slot);
                var entity = alive ? Scene.Party[slot].Entity : null;
                tanks.Add(new TankHp(slot, alive, alive ? entity.Hp : 0, alive ? entity.MaxHp : 0));
            }
            var picked = IncomingTopUp.PickTank(tanks);
            if (picked < 0)
                return;
            var target = Scene.Party[picked];
            var amount = (uint)Math.Round(IncomingTopUp.Amount(target.Entity.Hp, target.Entity.MaxHp));
            if (amount == 0)
                return;
            PlayerActionRules.RestoreHp(target.Entity, amount);
            ShowIncomingNumber(state, target, 0, true, amount, Scene.Party[healer].Id);
        }

        // ── 綁定在首領出招上的計畫項目 ──
        // 使用者回報（2026-12-15）：光焰圓光感覺沒傷害。模擬的出招和紀錄的伺服器結算時間（calculateddamage）差零點幾秒，
        // 緊貼著某一招的盾和那一招的先後可能反過來（例：紀錄 78.92 秒結算罪煙、79.32 秒重上均衡預後，那個盾要留到光焰圓光）〔FF Logs〕〔記錄檔〕。
        // 所以產生器把紀錄裡離某一次出招 2 秒內的狀態與治療綁在那一次上（IncomingAnchor），執行時看模擬實際打下來的那一次，不看秒數。
        // 出招的算法（不含普攻與出血、不分技能、相隔超過 HitGap 秒算下一次）兩邊相同（IncomingHitCounter）；P1 兩邊都是 16 次、一一對應（2026-12-15 用使用者的日誌核對）。〔自訂〕
        // 繁中服分支（2026-12-15）：以階段為單位。出招間隔與普攻用目前階段的資料（IncomingPhase.HitGap／Autos，P1 是 1.0 秒與 40116），
        // 換階段時計數從 1 數起；每個綁定項目記下登記時的 token，換階段後舊階段的項目不再放。

        /// <summary>模擬的出招和紀錄的時間差超過這麼多秒時不信綁定（次數對不上），照紀錄的時間放。〔自訂〕</summary>
        private const double IncomingAnchorTolerance = 3.0;

        /// <summary>算這一下是第幾次出招：開始新的一次時回傳次數，同一次的後續、目前階段的普攻回傳 0。</summary>
        private int CountIncomingHit(IncomingState state, uint abilityId)
        {
            lock (state.AnchorGate)
            {
                var autos = state.PhaseData?.Autos;
                var isAuto = autos != null && Array.IndexOf(autos, abilityId) >= 0;
                var now = Scheduler.ElapsedSeconds;
                var hit = state.Hits.Register(now, isAuto);
                if (hit > 0)
                    ScheduleAnchoredAfter(state, hit, now);
                return hit;
            }
        }

        /// <summary>
        /// 登記一個綁定項目到 anchors（token：登記時的階段）。Offset ≤ 0：照紀錄的時間排一次（沒放過才放），第 Hit 次出招的第一下結算前再補放。
        /// Offset ＞ 0：等第 Hit 次出招；到紀錄的時間那一次還沒來就再等 IncomingAnchorTolerance 秒，之後照樣放。
        /// </summary>
        private void AddAnchored(IncomingState state, Dictionary<int, List<AnchoredItem>> anchors, int token, double at, IncomingAnchor anchor, Action run)
        {
            // 繁中服分支（重播跳轉）：起點之前的不登記也不放（同 ScheduleIncomingPlan）。
            if (at < SeekCut)
                return;
            var item = new AnchoredItem { Run = run, At = Origin + at, Offset = anchor.Offset, Token = token };
            if (!anchors.TryGetValue(anchor.Hit, out var list))
                anchors[anchor.Hit] = list = new List<AnchoredItem>();
            list.Add(item);
            ScheduleAtOrNow(at, () =>
            {
                if (state.Token != token)
                    return;
                if (anchor.Offset <= 0)
                {
                    RunAnchored(state, item);
                    return;
                }
                bool came;
                lock (state.AnchorGate)
                    came = state.Token == token && state.Hits.Count >= anchor.Hit;
                if (came)
                {
                    // 那一次已經來了：時間差在容許內時已經排好，這裡不做事；超過容許（次數對不上）就照紀錄的時間放。
                    if (Volatile.Read(ref item.State) == AnchoredItem.Waiting)
                        RunAnchored(state, item);
                    return;
                }
                Scheduler.Schedule(Scheduler.ElapsedSeconds + IncomingAnchorTolerance, () =>
                {
                    if (Volatile.Read(ref item.State) == AnchoredItem.Waiting)
                        RunAnchored(state, item);
                }, "首領傷害：假隊友計畫（等不到出招）");
            }, "首領傷害：假隊友計畫（綁定）");
        }

        /// <summary>第 hit 次出招的第一下結算前：放還沒放的「之前」項目（時間差在容許內的）。在排程器的執行緒呼叫。</summary>
        private void RunAnchoredBefore(IncomingState state, int hit)
        {
            if (!state.Anchors.TryGetValue(hit, out var list))
                return;
            var now = Scheduler.ElapsedSeconds;
            foreach (var item in list)
            {
                if (item.Offset <= 0 && Math.Abs(item.At - item.Offset - now) <= IncomingAnchorTolerance)
                    RunAnchored(state, item);
            }
        }

        /// <summary>第 hit 次出招的第一下在 first 打下來：把「之後」項目排在 first + Offset（時間差在容許內的）。呼叫端持有 AnchorGate。</summary>
        private void ScheduleAnchoredAfter(IncomingState state, int hit, double first)
        {
            if (!state.Anchors.TryGetValue(hit, out var list))
                return;
            foreach (var item in list)
            {
                if (item.Offset <= 0 || Math.Abs(item.At - item.Offset - first) > IncomingAnchorTolerance)
                    continue;
                if (Interlocked.CompareExchange(ref item.State, AnchoredItem.Scheduled, AnchoredItem.Waiting) != AnchoredItem.Waiting)
                    continue;
                var target = item;
                // token 由 RunAnchored 檢查（item.Token）：排好之後換了階段就不放。
                Scheduler.Schedule(first + item.Offset, () => RunAnchored(state, target), "首領傷害：假隊友計畫（出招後）");
            }
        }

        /// <summary>放一個綁定項目，每個只放一次；登記它的階段已經換掉（token 不同）時不放。</summary>
        private void RunAnchored(IncomingState state, AnchoredItem item)
        {
            if (!state.Active || state.Token != item.Token || Interlocked.Exchange(ref item.State, AnchoredItem.Done) == AnchoredItem.Done)
                return;
            try
            {
                item.Run();
            }
            catch (Exception error)
            {
                _host.LogWarning("【首領傷害】假隊友計畫執行失敗：" + error.Message);
            }
        }

        private void PlayIncomingStatus(IncomingState state, PlannedStatus planned)
        {
            if (!state.Active || !IsAlive(planned.Source))
                return;
            SimActor target;
            var slot = planned.Target;
            if (planned.Target < 0)
            {
                // −1＝目前階段的主要首領，−2＝第二個首領（P4 的暗之巫女）；這個階段沒有第二個首領時略過，每個階段只記一次。
                target = planned.Target == -2 ? PhaseSecondBoss(state) : PhaseBoss(state);
                if (target == null && planned.Target == -2)
                {
                    if (state.SecondBossWarnedToken != state.Token)
                    {
                        state.SecondBossWarnedToken = state.Token;
                        _host.LogSim(FormattableString.Invariant($"【首領傷害】P{state.Phase} 沒有第二個首領，略過計畫裡對第二個首領的減傷。"));
                    }
                    return;
                }
                if (target == null || !target.IsActive || target.Entity.Hp == 0)
                    return;
            }
            else
            {
                // 繁中服分支（2026-12-20）：隨機點名換對象（SwapIncomingTargets）。
                slot = state.PhaseData.StatusTarget(planned, ActiveTargetMap(state));
                if (!IsAlive(slot))
                    return;
                target = Scene.Party[slot];
            }
            var source = Scene.Party[planned.Source];
            if (planned.Target >= 0 && FruIncomingData.ShieldSize.TryGetValue(planned.Status, out var size))
            {
                // 護盾用 SetShieldStatus（受傷就會打破的狀態），帳本吸收完時 BreakShields 才移除得掉。
                // StatusApplied 會先用中位數登記；這裡再寫一次，改成紀錄裡這一次的實際大小（同一個目標、狀態、施放者只重設量，不會重複）。
                // 使用者回報（2026-12-15）：假隊友太不痛，原因是護盾量取 p90 偏大；紀錄裡這一次被打破時用實際大小〔FF Logs〕，否則用中位數。
                Scene.EntityManager.SetShieldStatus(target, planned.Status, planned.Seconds, IncomingStatusParam(planned.Status), source);
                var amount = planned.Shield > 0 ? planned.Shield : size;
                var basis = IncomingTargetSwap.SupportScaleSlot(planned.Target, slot);
                state.Ledger.Add(target.Id, planned.Status, source.Id, amount * HpScale(target.Entity.MaxHp, basis));
                RefreshShieldBar(state, target, ReadIncomingStatuses(state, target));
            }
            else
            {
                if (planned.Status == WingGather.AllyStatus && MissedWings(state, planned, slot))
                    return;
                target.SetStatus(planned.Status, planned.Seconds, 0, source ?? target);
                ApplyIncomingOverwrites(state);
            }
        }

        /// <summary>
        /// 假隊友加上狀態時的參數。血印（2642）、泛血印（2643）的參數是層數，遊戲依層數顯示圖示；給 0 時圖示不對（使用者回報，2026-12-15）。
        /// 〔記錄檔〕繁中服的記錄檔裡，這兩個狀態加上時一律是 5 層，護盾每用完一層減 1（5→1）。
        /// 首領傷害把整個護盾當成一筆帳，吸收的過程中不減層數，圖示維持 5 層，直到帳本用完被打破。其他狀態給 0（和原本相同）。
        /// </summary>
        private static ushort IncomingStatusParam(ushort status)
            => status == 2642 || status == 2643 ? (ushort)5 : (ushort)0;

        private void PlayIncomingCast(IncomingState state, PlannedCast cast)
        {
            if (!state.Active || !IsAlive(cast.Source))
                return;
            var source = Scene.Party[cast.Source];
            // 繁中服分支（2026-12-23）：騎士開著翅膀時不攻擊。這裡直接 ExecuteActionEffect，不經過隊員的自動攻擊，所以自己檢查。
            // 只略過演出，狀態、減傷與治療照計畫另外附加。
            if (state.Wings?.IsOpen(source) == true)
                return;
            SimActor target;
            if (cast.Target < 0)
            {
                // 紀錄的對象是首領或範圍技能：能對敵人用的朝首領（目前階段的主要首領）放，其他（團隊減傷等）對自己放。
                var boss = PhaseBoss(state);
                target = IsHostileAction(cast.Action) && boss != null && boss.IsActive ? boss : source;
            }
            else
            {
                if (!IsAlive(cast.Target))
                    return;
                target = Scene.Party[cast.Target];
            }
            source.ExecuteActionEffect(cast.Action, target);
        }

        /// <summary>目前有效的換對象對照表；不是這個階段設的或沒有設時回傳 null。</summary>
        private static int[] ActiveTargetMap(IncomingState state)
            => state.TargetMap != null && state.TargetMapToken == state.Token ? state.TargetMap : null;

        /// <summary>
        /// 隨機點名換對象（繁中服分支，2026-12-20，使用者決定）：紀錄裡被點的是 reference、這一場實際是 actual 時，
        /// 之後假隊友計畫裡「別人給 reference 的治療與狀態」改給對應的實際被點者，反之亦然（IncomingTargetSwap.Pair）；自己給自己的不換。
        /// 用在計畫照紀錄的對象補血、但機制隨機點人的地方（P2 光之暴走的光錘）。到 ClearIncomingTargetSwap 或換階段為止。沒勾選首領傷害時不做事。
        /// 死刑那一組另有 BusterSet，不經過這裡；死亡回報的「計畫裡應該有」仍照紀錄的對象。
        /// </summary>
        protected void SwapIncomingTargets(string what, IReadOnlyList<int> reference, IReadOnlyList<int> actual)
        {
            var state = Incoming;
            if (state == null)
                return;
            var map = IncomingTargetSwap.Pair(reference, actual, SlotLabels.Length);
            state.TargetMapToken = state.Token;
            state.TargetMap = map;
            var pairs = Enumerable.Range(0, map.Length).Where(slot => map[slot] > slot)
                .Select(slot => $"{SlotLabels[slot]} ↔ {SlotLabels[map[slot]]}").ToList();
            string Names(IReadOnlyList<int> slots) => string.Join("、", slots.Where(slot => slot >= 0 && slot < SlotLabels.Length).Select(slot => SlotLabels[slot]));
            _host.LogSim(pairs.Count == 0
                ? $"【首領傷害】{what}：點名 {Names(actual)}，和紀錄相同，假隊友的治療與護盾照紀錄。"
                : $"【首領傷害】{what}：點名 {Names(actual)}，紀錄是 {Names(reference)}；假隊友給這些人的治療與護盾互換（{string.Join("，", pairs)}）。");
        }

        /// <summary>結束 SwapIncomingTargets 的換對象。沒勾選首領傷害時不做事。</summary>
        protected void ClearIncomingTargetSwap()
        {
            var state = Incoming;
            if (state != null)
                state.TargetMap = null;
        }

        private void PlayIncomingHeal(IncomingState state, PlannedHeal heal)
        {
            // 繁中服分支（2026-12-20）：隨機點名換對象（SwapIncomingTargets）。
            var slot = IncomingTargetSwap.MapItem(ActiveTargetMap(state), heal.Source, heal.Target);
            if (!state.Active || (heal.Source >= 0 && !IsAlive(heal.Source)) || !IsAlive(slot))
                return;
            // 練習者本人的自然回復不放：練習者用外掛自己的自然回復（規格）。重播時例外，見 IsReplayPracticeRegeneration。
            var replayRegeneration = IsReplayPracticeRegeneration(state, heal);
            if (!replayRegeneration && heal.Ability == FruIncomingData.RegenerationAbility && heal.Target == state.PracticeSlot && !state.Demo)
                return;
            var factor = replayRegeneration ? 1 : IncomingPlan.HealFactor(heal.Source, state.PracticeSlot, state.Demo);
            if (factor == 0)
                return;
            var target = Scene.Party[slot];
            var basis = IncomingTargetSwap.SupportScaleSlot(heal.Target, slot);
            var amount = (uint)Math.Max(0, Math.Round(heal.Amount * factor * HpScale(target.Entity.MaxHp, basis)));
            if (amount == 0)
                return;
            PlayerActionRules.RestoreHp(target.Entity, amount);
            var status = heal.Tick && heal.Ability >= 1000000 ? (ushort)(heal.Ability - 1000000) : (ushort)0;
            ShowIncomingNumber(state, target, status, true, amount, heal.Source >= 0 ? Scene.Party[heal.Source].Id : target.Id);
        }

        /// <summary>
        /// 重播一場非示範的紀錄時，練習者那一格的自然回復照紀錄放（最終審查，2026-12-15）。
        /// 重播時那一格由替身站位、本人旁觀，外掛自己的自然回復（SimActionService.RecoverVitals）只作用在本機角色，替身完全沒有自然回復；
        /// 照紀錄放才和原本那一場（本人有外掛的自然回復，每 3 秒 1%）相近。即時練習（不是重播）時不放，維持規格。
        /// </summary>
        private static bool IsReplayPracticeRegeneration(IncomingState state, PlannedHeal heal)
            => state.Replay && !state.Demo && heal.Ability == FruIncomingData.RegenerationAbility && heal.Target == state.PracticeSlot;

        private static PlanItem ToPlanItem(PlannedStatus planned)
            => new PlanItem(planned.At, planned.Source, planned.Target, planned.Status, planned.Buster);

        /// <summary>職能技能（鐵壁、雪仇、牽制、昏亂）的技能編號對應到它的狀態，其他回傳 0。</summary>
        private static ushort RoleActionStatus(uint action)
        {
            switch (action)
            {
                case 7531: return 1191; // 鐵壁
                case 7535: return 1193; // 雪仇
                case 7549: return 1195; // 牽制
                case 7560: return 1203; // 昏亂
                default: return 0;
            }
        }

        /// <summary>記下計畫裡應該有的減傷（只收減傷表裡的；護盾常常已經吸收完，列出來會誤導）。</summary>
        private static void AddExpected(IncomingState state, double start, float seconds, int target, ushort status)
        {
            if (!FruIncomingData.Mitigations.ContainsKey(status))
                return;
            lock (state.Expected)
                state.Expected.Add(new IncomingWindow
                {
                    Start = start,
                    End = seconds > 0 ? start + seconds : double.PositiveInfinity,
                    Target = target,
                    Status = status,
                });
        }

        private static string Summarize(IEnumerable<string> names)
            => string.Join("、", names.Where(name => !string.IsNullOrEmpty(name)).GroupBy(name => name)
                .Select(group => group.Count() > 1 ? FormattableString.Invariant($"{group.Key}×{group.Count()}") : group.Key));

        // ── 狀態、名稱 ──

        /// <summary>
        /// 首領傷害的主要首領（Target −1 的計畫、IncomingHit 沒給 source 時讀首領方減傷的對象）。預設是本預設的 Boss。
        /// 繁中服分支（2026-12-15，Task 5）：改成可覆寫。P4 完整的 Boss 是暗之巫女（Scene.PrepareDarklit 交出暗之巫女），
        /// 但 P4 資料的 −1 是冰巫女（17833），所以 P4 完整覆寫成冰巫女。
        /// </summary>
        protected virtual SimActor IncomingBoss => Boss ?? (_root ?? this).Boss;

        /// <summary>
        /// 首領傷害的第二個首領（Target −2 的計畫、IncomingHit 的 source）；沒有時 null。P4 覆寫成暗之巫女。
        /// 繁中服分支（2026-12-15）：P4 有冰巫女與暗之巫女兩個首領，各自的雪仇等只減各自的招式。
        /// </summary>
        protected virtual SimActor IncomingSecondBoss => null;

        /// <summary>目前階段的主要首領：開始這個階段的預設（PhasePreset）的 IncomingBoss；還沒有時用自己的。</summary>
        private SimActor PhaseBoss(IncomingState state) => state.PhasePreset?.IncomingBoss ?? IncomingBoss;

        /// <summary>目前階段的第二個首領（PhasePreset 的 IncomingSecondBoss）；沒有時 null。</summary>
        private static SimActor PhaseSecondBoss(IncomingState state) => state.PhasePreset?.IncomingSecondBoss;

        /// <summary>小隊裡的位置；不在小隊裡（例如示範模式的本人）回傳 -1。</summary>
        private int IncomingSlotOf(SimActor actor)
        {
            if (actor == null)
                return -1;
            var party = Scene.Party;
            var slot = party.IndexOf(actor);
            if (slot >= 0)
                return slot;
            for (var i = 0; i < party.Count; i++)
                if (party[i] != null && party[i].Id == actor.Id)
                    return i;
            return -1;
        }

        private MitigationResult HitMitigation(DamageKind kind, SimActor actor, IncomingStatusSnapshot statuses, IncomingStatusSnapshot boss)
            => HitMitigationRules.Resolve(kind, actor, Scene.Party, statuses.Ids, statuses.Pairs, boss.Ids, FruIncomingData.Mitigations);

        /// <summary>
        /// 讀目標身上全部的狀態（不分哪個管理器加的）：狀態編號與施放者。直接讀遊戲的狀態表，不經過管理器（不取任何管理器的鎖）。
        /// 讀不到時當成沒有狀態，並記一次警告。
        /// </summary>
        private IncomingStatusSnapshot ReadIncomingStatuses(IncomingState state, SimActor actor)
        {
            if (actor == null || !actor.IsActive)
                return IncomingStatusSnapshot.Empty;
            try
            {
                var table = actor.Entity.Native.StatusManager.ReadStatusTable();
                if (table == null)
                    return IncomingStatusSnapshot.Empty;
                var snapshot = new IncomingStatusSnapshot();
                var size = Simulant.Game.FFCS.Client.Game.StatusManager.StatusSize;
                for (var offset = 0; offset + size <= table.Length; offset += size)
                {
                    var id = Simulant.Game.FFCS.Client.Game.StatusManager.ReadStatusId(table, offset);
                    if (id == 0)
                        continue;
                    snapshot.Ids.Add(id);
                    snapshot.Pairs.Add((id, BitConverter.ToUInt32(table, offset + 8)));
                }
                return snapshot;
            }
            catch (Exception error)
            {
                if (state.StatusReadWarned.TryAdd(0, 0))
                    _host.LogWarning("【首領傷害】讀取狀態失敗（只記一次），當成沒有減傷：" + error.Message);
                return IncomingStatusSnapshot.Empty;
            }
        }

        private static readonly ConcurrentDictionary<uint, string> ActionNames = new ConcurrentDictionary<uint, string>();
        private static readonly ConcurrentDictionary<ushort, string> StatusNames = new ConcurrentDictionary<ushort, string>();
        private static readonly ConcurrentDictionary<uint, bool> HostileActions = new ConcurrentDictionary<uint, bool>();

        /// <summary>技能名稱（遊戲的技能表，繁中客戶端）；查不到時用 fallback。</summary>
        private static string ActionName(uint id, string fallback)
            => ActionNames.GetOrAdd(id, key =>
            {
                try
                {
                    if (GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(key, out var row))
                    {
                        var name = row.Name.ExtractText();
                        if (!string.IsNullOrEmpty(name))
                            return name;
                    }
                }
                catch (Exception)
                { /* 查不到名稱時用備用名稱。 */
                }
                return fallback;
            });

        /// <summary>狀態名稱（遊戲的 Status 表，繁中客戶端）；查不到時用「狀態 編號」。</summary>
        private static string StatusName(ushort id)
            => StatusNames.GetOrAdd(id, key =>
            {
                try
                {
                    if (GameDataService.Instance.GetSheet<StatusRow>().TryGetRow(key, out var row))
                    {
                        var name = row.Name.ExtractText();
                        if (!string.IsNullOrEmpty(name))
                            return name;
                    }
                }
                catch (Exception)
                { /* 查不到名稱時用編號。 */
                }
                return FormattableString.Invariant($"狀態 {key}");
            });

        private static bool IsHostileAction(uint id)
            => HostileActions.GetOrAdd(id, key =>
            {
                try
                {
                    return GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(key, out var row) && row.CanTargetHostile;
                }
                catch (Exception)
                {
                    return false;
                }
            });

        // ── 資料型別 ──

        private sealed class IncomingState
        {
            /// <summary>模擬騎士開翅膀（繁中服分支，2026-12-23）；null＝改版前錄的重播。</summary>
            internal WingPlayback Wings;
            internal volatile bool Active = true;
            internal readonly ShieldLedger Ledger = new ShieldLedger();
            internal SimEntityManager Owner;
            /// <summary>小隊成員的實體編號 → 位置（開始時記下，之後不變，可以在任何執行緒讀）。</summary>
            internal IReadOnlyDictionary<uint, int> SlotById;
            internal int PracticeSlot;
            internal bool Demo;
            /// <summary>這一場是重播（開始時記下）。</summary>
            internal bool Replay;
            internal bool StandInJobMatches;
            internal uint PracticeJob;
            internal Dictionary<uint, double> PracticeHeals;
            internal readonly ConcurrentDictionary<ushort, byte> WarnedShields = new ConcurrentDictionary<ushort, byte>();
            internal readonly ConcurrentDictionary<uint, byte> UnknownAbilities = new ConcurrentDictionary<uint, byte>();
            internal readonly ConcurrentDictionary<int, byte> StatusReadWarned = new ConcurrentDictionary<int, byte>();
            internal readonly ConcurrentDictionary<int, byte> FlyTextWarned = new ConcurrentDictionary<int, byte>();
            internal readonly ConcurrentDictionary<int, byte> ShieldBarWarned = new ConcurrentDictionary<int, byte>();
            /// <summary>每個隊員上次送出的護盾百分比（實體編號 → 0～100）。</summary>
            internal readonly ConcurrentDictionary<uint, byte> ShieldBars = new ConcurrentDictionary<uint, byte>();
            /// <summary>StatusApplied 記下的減傷施加（目標、狀態、施放者），依順序由 ApplyIncomingOverwrites 處理。</summary>
            internal readonly ConcurrentQueue<(uint Target, ushort Status, uint Source)> PendingOverwrites = new ConcurrentQueue<(uint Target, ushort Status, uint Source)>();
            /// <summary>目前階段的計畫裡應該有的減傷與護盾（排程器的絕對秒數），死亡回報用；包含練習者自己該開的。換階段時清掉。</summary>
            internal readonly List<IncomingWindow> Expected = new List<IncomingWindow>();
            // ── 目前的階段（繁中服分支，2026-12-15）：由 BeginIncomingPhase 在 AnchorGate 內換掉 ──
            /// <summary>階段的編號：每次開始一個階段加一。排程的計畫、綁定、死刑、出血記下排程時的值，執行時不同就不放。</summary>
            internal volatile int Token;
            /// <summary>目前的階段（1～5；還沒開始任何階段時 0）。</summary>
            internal volatile int Phase;
            internal volatile IncomingPhase PhaseData;
            /// <summary>呼叫 StartIncoming 開始目前階段的預設（用來找首領）。</summary>
            internal volatile U7aPreset PhasePreset;
            /// <summary>綁定在目前階段第幾次出招上的計畫項目（每個階段建好一份再整份換上，之後只讀）。</summary>
            internal volatile Dictionary<int, List<AnchoredItem>> Anchors = new Dictionary<int, List<AnchoredItem>>();
            internal int AnchoredCount;
            internal readonly object AnchorGate = new object();
            /// <summary>目前階段的出招計數（用該階段的 HitGap），由 AnchorGate 保護。</summary>
            internal IncomingHitCounter Hits = new IncomingHitCounter(1.0);
            /// <summary>已經寫過「沒有第二個首領」的階段 token（每個階段只記一次；只在排程器的執行緒讀寫）。</summary>
            internal int SecondBossWarnedToken;
            /// <summary>
            /// 隨機點名換對象的位置對照表（SwapIncomingTargets，繁中服分支 2026-12-20）；null＝不換。
            /// 只在設定它的階段（TargetMapToken）有效，換階段後自動失效。只在排程器的執行緒讀寫。
            /// </summary>
            internal int[] TargetMap;
            internal int TargetMapToken;
            /// <summary>復樂園隊友支援已經寫過日誌的那一輪（孤翼的第一次出招編號）。繁中服分支（2026-12-16）。</summary>
            internal readonly ConcurrentDictionary<int, byte> WingSupportLogged = new ConcurrentDictionary<int, byte>();
            /// <summary>假補師補坦克失敗的警告只記一次。繁中服分支（2026-12-16）。</summary>
            internal readonly ConcurrentDictionary<int, byte> TopUpWarned = new ConcurrentDictionary<int, byte>();
        }

        private sealed class AnchoredItem
        {
            internal const int Waiting = 0, Scheduled = 1, Done = 2;
            internal Action Run;
            /// <summary>紀錄的時間（排程器的絕對秒數）。</summary>
            internal double At;
            internal double Offset;
            internal int State;
            /// <summary>登記時的階段 token；和 IncomingState.Token 不同時不放。</summary>
            internal int Token;
        }

        private struct IncomingWindow
        {
            internal double Start, End;
            internal int Target;
            internal ushort Status;
        }

        private sealed class IncomingStatusSnapshot
        {
            internal static readonly IncomingStatusSnapshot Empty = new IncomingStatusSnapshot();
            internal readonly HashSet<ushort> Ids = new HashSet<ushort>();
            internal readonly HashSet<(ushort Status, uint Source)> Pairs = new HashSet<(ushort Status, uint Source)>();
        }

        private sealed class IncomingOutcome
        {
            internal int Slot;
            internal double Raw;
            internal MitigationResult Mitigation;
            internal IncomingStatusSnapshot TargetStatuses;
            internal IncomingStatusSnapshot BossStatuses;
            internal double Absorbed;
            internal uint Dealt;
            internal uint HpAfter;
            internal uint MaxHp;
            internal bool Died;
            internal bool Floored;
            /// <summary>出血：光焰圓光命中時記下的減傷比例。</summary>
            internal double? SnapshotPercent;
            /// <summary>出這一招的首領：−1 主要、−2 第二個（死亡回報只列那一個首領身上該有的減傷）。</summary>
            internal int BossTarget = -1;
        }
    }
}
