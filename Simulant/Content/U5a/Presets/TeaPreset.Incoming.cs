// 繁中服分支新增（2026-12-19）：絕亞首領傷害（實驗性，先做 P1）的執行時元件。
// 照絕伊甸 U7a/Presets/U7aPreset.Incoming.cs 移植（護盾帳本、減傷相乘、出招計數與綁定、假隊友的狀態／演出／治療、坦克補滿、
// 護盾條、死亡說明、練習者治療量、同一個減傷不疊加、停止時清理），資料改讀 Data/TeaIncomingData.cs 與選到的那一組配置（TeaLineup）。
// 型別沿用 Simulant.Content.U7a.Data 的 IncomingPhase／IncomingAbility／PlannedStatus 等，純邏輯沿用 Simulation/Incoming。
// 設計見 docs/superpowers/specs/2026-12-19-tea-incoming-p1-design.md。
//
// 和絕伊甸不同的地方（繁中服分支，2026-12-19）：
// - 以「段落」為單位：P1A（開怪 → 限制器減檔）、P1B（限制器減檔 → P2），零點各自不同（TeaIncomingChoice.SegmentZero），
//   兩段各自數出招與綁定。絕伊甸的計畫一律從呼叫者的零點（Origin）排，這裡從段落的零點（IncomingState.Zero，排程器的絕對秒數）排。
// - 配置有五組（A～E），血量上限、職業、計畫都跟著選到的那一組；HpScale、示範替身的職業比對改讀那一組。
// - 不移植的：連鎖爆印銘刻的死刑那一組（IncomingBuster，絕伊甸 P1 專用）、光焰圓光的出血（IncomingBleed，絕伊甸 P1 專用）、
//   復樂園的隊友支援（WingSupportData，絕伊甸 P5 專用）、重播從段落接續的 SeekCut（絕亞不支援重播接續；改用「從哪裡開始」的段落，見 Cut）。
// - 資料裡沒有的招式（P2～P4 還沒有資料）不扣血也不算出招，只在詳細日誌記一次（絕伊甸是記在模擬日誌）。
// - 被首領傷害打死時不經過 Kill 的「失誤致死關閉時中斷模擬」：血量歸零是真的被打死，不是機制失誤（同絕伊甸的 Kill，見 KillByIncoming）。
//
// 繁中服分支（2026-12-19，審查修正）：資料多了只放圖示的狀態（團輔、持續回復），P1 勾選首領傷害時也會放。圖示會佔遊戲的狀態槽
// （前 30 格滿了 Character.SetStatus 會丟例外，機制的減益與真正的減傷就放不上去），所以放圖示之前先看空格（PlayIncomingStatus、
// TeaIncomingChoice.PlaceIconStatus），不夠就略過那一筆（只記一次）。起點之前略過的判斷改用 TeaIncomingChoice.SkippedByCut（行為不變）。
//
// 執行緒與鎖：同絕伊甸（見 U7aPreset.Incoming.cs 開頭的說明）。IncomingHit 與計畫播放在副本的排程執行緒；
// StatusApplied 的訂閱者只算護盾量並寫入帳本，不呼叫管理器；換段落時 token 加一，舊段落排好的動作看到 token 不同就不放。
// 繁中服分支（2026-12-20）：保底與責任歸屬（見 TeaIncomingDuty）。模擬隊員（含示範模式的替身）被首領傷害打死時，
// 只有「練習者照紀錄做好自己那一份也會死」才保底留 1 點血並記警告；差在練習者（沒補血、沒放減傷或護盾、沒進分攤）時照樣陣亡，
// 陣亡說明寫出照計畫的話還會剩多少血。練習者本人（非示範）照常會被打死。使用者 2026-12-20 決定。〔自訂〕
using Simulant.Content.U5a.Data;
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
using JobId = Simulant.Game.FFCS.Client.Game.Character.Job;
using StatusRow = Lumina.Excel.Sheets.Status;

namespace Simulant.Content.U5a.Presets
{
    internal abstract partial class TeaPreset
    {
        /// <summary>首領傷害（實驗性）。由最上層的預設決定，串接的子段落跟著最上層（同 DamageMode）；選項在 P1 完整與全程。</summary>
        [SimOption(IsOptional = true)]
        public bool IncomingMode { get; set; }

        /// <summary>首領傷害的假隊友配置（自動或 A～E）。由最上層的預設決定。</summary>
        [SimOption(IsOptional = true)]
        public TeaIncomingLineupChoice IncomingLineup { get; set; }

        /// <summary>首領傷害是否開啟（由最上層決定，同 DamageActive）。</summary>
        protected bool IncomingActive => Root.IncomingMode;

        protected static CheckBoxOption IncomingOption()
            => new CheckBoxOption(nameof(IncomingMode), "首領傷害（要自己開減傷，實驗性）", false,
                "勾選時，首領每一招照公開通關紀錄（FF Logs，7.3 版本）的數值扣隊員的血，減傷、護盾照狀態生效，血量歸零就陣亡。" +
                "假隊友照「假隊友配置」那一場的時間開減傷、上護盾、補血；你那個位置的減傷與治療要自己按（示範模式由替身照紀錄放）。" +
                "勾選時假隊友的職業與血量上限固定成那一場的值。目前只有 P1 有資料（全程在 P2 之後不扣血）。" +
                "等級 80 的部分減傷技能（例如暗影牆）外掛可能還認不得，你按了不一定有效果。" +
                "實驗性功能，尚未在遊戲內實測，數值是推論與統計，和實戰會有落差。");

        protected static ComboBoxOption<TeaIncomingLineupChoice> IncomingLineupOption()
        {
            var map = new Map<TeaIncomingLineupChoice>();
            foreach (TeaIncomingLineupChoice choice in Enum.GetValues(typeof(TeaIncomingLineupChoice)))
                map[choice] = TeaIncomingChoice.ChoiceLabel(TeaIncomingData.Lineups, choice);
            return new ComboBoxOption<TeaIncomingLineupChoice>(nameof(IncomingLineup), "假隊友配置", TeaIncomingLineupChoice.Auto, map,
                "首領傷害用的假隊友職業、血量上限與減傷、治療計畫，各取自 FF Logs 一場 7.3 版本的通關紀錄（坦克／補師／DPS，位置照 MT ST H1 H2 D1～D4）。" +
                "「自動」：你的職業和哪一組同位置的職業相同就用那一組，都不同時用 A。沒勾選「首領傷害」時沒有作用。");
        }

        /// <summary>
        /// 勾選首領傷害時，隊員的職業固定成選到的那一組（自己那一格永遠是本機角色的職業，由 GeneratePartyMembers 處理）；沒勾選時 null（行為不變）。
        /// 用 IncomingActive（由最上層決定），給 P1 完整與全程的 PartyRoles 覆寫用（同絕伊甸 P1 完整）。
        /// </summary>
        protected IReadOnlyList<AutoRole> IncomingPartyRoles()
            => IncomingActive ? IncomingLineupForRun().Jobs.Select(job => AutoRole.Fixed((JobId)job)).ToArray() : null;

        /// <summary>勾選首領傷害時，生成的隊員（含示範替身）的血量上限用那一組的值；練習者本人不是生成的，血量照遊戲裡的角色。沒勾選時 null。</summary>
        protected IReadOnlyList<uint> IncomingPartyMaxHp()
            => IncomingActive ? IncomingLineupForRun().MaxHp.Select(hp => (uint)Math.Round(hp)).ToArray() : null;

        /// <summary>
        /// 這一輪用的配置：最上層的「假隊友配置」；自動時看練習位置（PlayerSlot）與練習者的職業（重播時照紀錄的職業，同 GeneratePartyMembers）。
        /// 同一輪的輸入不變，所以建立小隊時與開始首領傷害時選到的是同一組。
        /// </summary>
        private TeaLineup IncomingLineupForRun()
        {
            var job = Simulant.SimReplay.ReplayPlayback.Current?.Job ?? _host?.EntityProvider?.GetMyself()?.Job;
            return TeaIncomingChoice.Resolve(TeaIncomingData.Lineups, Root.IncomingLineup, Self, job.HasValue ? (uint)job.Value : 0u);
        }

        // 狀態只放在最上層的預設上（串接的子段落經由 Root 共用同一份）。
        private IncomingState _incoming;

        private IncomingState Incoming
        {
            get
            {
                if (!IncomingActive)
                    return null;
                var state = Root._incoming;
                return state != null && state.Active ? state : null;
            }
        }

        /// <summary>
        /// 開始 segment 這一段的首領傷害（呼叫者是 P1 完整，段落的零點＝呼叫者的 Origin＋SegmentZero）。沒勾選時不做事；同一段重複呼叫不做事。
        /// cut：這一段計畫裡起點之前要略過的秒數（段落的時間；從「從哪裡開始」的後面段落開始時，見 TeaIncomingChoice.Cut），一般是 0。
        /// 第一次呼叫時開啟：設定掛鉤（護盾定量吸收、護盾登記、練習者的治療量）、建立護盾帳本、開始每秒的護盾條更新與假補師補坦克。
        /// 之後呼叫只換段落：新的 token（上一段還沒放的計畫不放）、出招計數與綁定重設、死亡回報的「計畫裡應該有」換成新的一段。
        /// </summary>
        protected void StartIncoming(TeaIncomingSegment segment, double cut = 0)
        {
            if (!IncomingActive)
                return;
            var root = Root;
            var existing = root._incoming;
            if (existing != null && existing.HasSegment && existing.Segment == segment)
                return;

            if (existing != null)
            {
                try
                {
                    BeginIncomingSegment(existing, segment, cut);
                }
                catch (Exception error)
                {
                    _host.LogWarning($"【首領傷害】{TeaIncomingChoice.SegmentLabel(segment)} 開始失敗：{error.Message}");
                    // 同開啟失敗：不留在半套用的狀態，整個關掉。
                    try
                    {
                        StopIncoming();
                    }
                    catch (Exception cleanup)
                    {
                        _host.LogWarning("【首領傷害】開始段落失敗後的清理也失敗：" + cleanup.Message);
                    }
                }
                return;
            }

            try
            {
                var lineup = IncomingLineupForRun();
                var party = Scene.Party.ToArray();
                var slotById = new Dictionary<uint, int>();
                for (var slot = 0; slot < party.Length; slot++)
                    if (party[slot] != null && party[slot].IsActive)
                        slotById[party[slot].Id] = slot;

                var demo = IsDemo;
                var self = Self;
                var standInJob = demo && self < party.Length && party[self] != null && party[self].IsActive
                    ? (uint)party[self].Entity.Job : 0u;
                var standInJobMatches = demo && self >= 0 && self < lineup.Jobs.Length && standInJob == lineup.Jobs[self];
                var practiceJob = !demo && self < party.Length && party[self] != null && party[self].IsActive
                    ? (uint)party[self].Entity.Job : 0u;

                var state = new IncomingState
                {
                    Owner = PluginHost.Instance?.PlayerActions.EncounterEntities ?? Scene.EntityManager,
                    Lineup = lineup,
                    SlotById = slotById,
                    PracticeSlot = self,
                    Demo = demo,
                    Replay = IsReplay,
                    StandInJobMatches = standInJobMatches,
                    PracticeJob = practiceJob,
                    PracticeId = !demo && self >= 0 && self < party.Length && party[self] != null && party[self].IsActive ? party[self].Id : 0u,
                };
                root._incoming = state;

                // 掛鉤設在副本那一邊的管理器上（讀取端照 damageOwner 的寫法讀 EncounterEntities ?? this）。
                var owner = state.Owner;
                owner.ShieldsAbsorbByAmount = true;
                owner.StatusApplied = (actor, statusId, source, breaksOnDamage) => OnIncomingStatusApplied(state, actor, statusId, source, breaksOnDamage);

                if (!demo)
                {
                    TeaIncomingData.PlayerHeal.TryGetValue(practiceJob, out var heals);
                    state.PracticeHeals = heals;
                    owner.PlayerHealResolver = (source, actionId, recipient, original) => ResolvePracticeHeal(state, actionId, recipient);
                    owner.PeriodicHealResolver = (source, target, statusId, original) => ResolvePracticeHeal(state, 1000000u + statusId, target);
                }

                ScheduleShieldBars(state);
                var choice = Root.IncomingLineup == TeaIncomingLineupChoice.Auto
                    ? "自動" + (lineup == TeaIncomingData.Lineups[0] && lineup.Jobs[self] != (demo ? standInJob : practiceJob)
                        ? "，沒有和你同職業的配置，用第一組" : "，和你同職業")
                    : "指定";
                _host.LogSim($"【首領傷害】假隊友配置 {TeaIncomingChoice.LineupLabel(lineup)}（{choice}）。");
                var practice = demo
                    ? "示範模式：替身照紀錄放" + (standInJobMatches ? "。" : FormattableString.Invariant($"，但替身職業（{standInJob}）和紀錄（{lineup.Jobs[self]}）不同，替身只放職能技能（鐵壁、雪仇、牽制、昏亂）。"))
                    : FormattableString.Invariant($"練習者職業編號 {practiceJob}，你那個位置的減傷與治療要自己按；") +
                      (state.PracticeHeals != null ? "治療量改用紀錄裡這個職業的平均。" : "紀錄裡沒有這個職業的治療量，維持外掛原本的量。");
                _host.LogSim("【首領傷害】開啟（實驗性）。" + practice);
                // 假補師在紀錄的治療之外盡量把坦克補滿（同絕伊甸，使用者 2026-12-16 決定）。
                ScheduleTankTopUp(state, 0);
                _host.LogSim(FormattableString.Invariant(
                    $"【首領傷害】假補師（H1、H2{(demo ? string.Empty : "，你那一格除外")}）在紀錄的治療之外，每 {IncomingTopUp.Interval / 2:0.##} 秒輪流補一次血量比例最低、沒滿血的坦克，每次最多補最大血量的 {IncomingTopUp.Fraction:0%}（自訂）。"));
                BeginIncomingSegment(state, segment, cut);
            }
            catch (Exception error)
            {
                _host.LogWarning("【首領傷害】開啟失敗：" + error.Message);
                // 失敗時帳本、掛鉤、部分計畫可能已經設好，整個關掉，不留在半啟動的狀態（已排程的計畫看 state.Active，關掉後不再執行）。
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
        /// 換到 segment 這一段（StartIncoming 用；呼叫者是這一段的預設）：token 加一，段落資料、零點、出招計數（用這一段的 HitGap）、
        /// 綁定與死亡回報的「計畫裡應該有」換成新的，再排這一段的計畫並寫日誌。
        /// </summary>
        private void BeginIncomingSegment(IncomingState state, TeaIncomingSegment segment, double cut)
        {
            var data = TeaIncomingChoice.SegmentData(state.Lineup, segment);
            if (data == null)
                throw new InvalidOperationException($"配置 {state.Lineup.Name} 沒有 {TeaIncomingChoice.SegmentLabel(segment)} 的資料。");
            int token;
            lock (state.AnchorGate)
            {
                token = ++state.Token;
                state.Segment = segment;
                state.HasSegment = true;
                state.PhaseData = data;
                state.PhasePreset = this;
                state.Zero = Origin + TeaIncomingChoice.SegmentZero(segment);
                state.Cut = cut;
                state.Hits = new IncomingHitCounter(data.HitGap);
                state.Anchors = new Dictionary<int, List<AnchoredItem>>();
                state.AnchoredCount = 0;
            }
            lock (state.Expected)
                state.Expected.Clear();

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
            _host.LogSim($"【首領傷害】{TeaIncomingChoice.SegmentLabel(segment)} 開始：" + FormattableString.Invariant(
                $"假隊友計畫：狀態 {counts.Statuses}、演出 {counts.Casts}、治療 {counts.Heals}（其中 {counts.Anchored} 項綁在首領出招上）") +
                (cut > 0 ? FormattableString.Invariant($"；從中途開始，這一段 {cut:0.0} 秒之前的計畫不放") : string.Empty) + "。");
            if (counts.SkippedSummary.Length != 0)
                _host.LogSim("【首領傷害】替身職業和紀錄不同，略過：" + counts.SkippedSummary);
        }

        /// <summary>關閉首領傷害：清掉掛鉤與帳本，已排程的計畫不再執行。P1 結束與 OnStop 呼叫；沒有開啟時不做事（重複呼叫安全）。</summary>
        protected void StopIncoming()
        {
            var root = Root;
            var state = root._incoming;
            if (state == null)
                return;
            state.Active = false;
            root._incoming = null;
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
            IncomingHit((uint)action, IncomingActionName((uint)action, action.ToString()), hit, source, shared);
        }

        /// <summary>
        /// 首領的一招打到 hit 裡的人（已陣亡、不在小隊裡的略過）。沒勾選、還沒開始、或資料裡沒有這一招時不做事；不會拋出例外。
        /// 沒有任何活著的隊員被打到時不算出招（紀錄裡沒有打到人就沒有傷害事件，產生器也不會算這一次）〔推論〕。
        /// source：出這一招的敵人，讀它身上的狀態當首領方的減傷（雪仇、牽制、昏亂…）；沒給時用目前段落的主要首領（第二個首領的規則見函式內的註解）。
        /// shared：分攤的招式。資料的比例是一個人單吃的量，被打到的（存活的）人數是 n 時每人扣 1/n。
        /// </summary>
        internal void IncomingHit(uint abilityId, string label, IEnumerable<SimActor> hit, SimActor source = null, bool shared = false)
        {
            var state = Incoming;
            if (state == null || hit == null)
                return;
            try
            {
                if (!TeaIncomingData.Abilities.TryGetValue(abilityId, out var ability))
                {
                    // 資料裡沒有的招式（P2～P4 還沒有資料）不扣血也不算出招，只在詳細日誌記一次。
                    if (state.UnknownAbilities.TryAdd(abilityId, 0))
                        _host.LogVerbose(FormattableString.Invariant($"【首領傷害】資料裡沒有技能 {abilityId}（{label}），不扣血。"));
                    return;
                }

                var targets = hit.Where(actor => actor != null).Distinct().ToArray();
                var aliveSlots = targets.Select(IncomingSlotOf).Where(s => s >= 0 && IsAlive(s)).ToArray();
                if (aliveSlots.Length == 0)
                    return;

                var hitNumber = CountIncomingHit(state, abilityId);
                if (hitNumber > 0)
                    RunAnchoredBefore(state, hitNumber);
                ApplyIncomingOverwrites(state);
                var main = PhaseBoss(state);
                var second = PhaseSecondBoss(state);
                var boss = source ?? main;
                // 繁中服分支（2026-12-19）：絕亞的資料把首領方的減傷（雪仇、牽制、昏亂）合成一個對象（Target −1＝P1 的敵人），計畫放在主要首領身上。
                // 出招的是主要首領、或和它共用計畫的第二個首領（P1A 的活水之手）時，兩隻身上的都算〔推論：雪仇是範圍技能，記錄檔的打法活水與手疊在一起〕；
                // 其他敵人（龍捲、人偶）只看它自己身上的，死亡回報也不列計畫裡首領身上的減傷（BossTarget 不是 −1）。
                var sharesPlan = source == null || (main != null && source.Id == main.Id) || (second != null && source.Id == second.Id);
                var bossTarget = sharesPlan ? -1 : int.MinValue;
                IncomingStatusSnapshot bossStatuses;
                if (ability.IgnoresBossMitigation)
                    bossStatuses = IncomingStatusSnapshot.Empty;
                else if (sharesPlan && main != null && boss != null && boss.Id != main.Id)
                    bossStatuses = IncomingStatusSnapshot.Union(ReadIncomingStatuses(state, main), ReadIncomingStatuses(state, boss));
                else
                    bossStatuses = ReadIncomingStatuses(state, boss);
                var outcomes = new List<IncomingOutcome>();
                var share = shared ? Math.Max(1, aliveSlots.Length) : 1;
                // 繁中服分支（2026-12-20）：照計畫時分幾份（練習者沒進分攤時算上練習者那一份），與計畫裡首領方減傷的對象（見 TeaIncomingDuty）。
                var practiceInHit = !state.Demo && aliveSlots.Contains(state.PracticeSlot);
                var idealShare = shared || TeaIncomingData.SharedAbilities.Contains(abilityId)
                    ? TeaIncomingDuty.IdealShare(abilityId, share, practiceInHit, state.Demo) : share;
                var bossPlanTarget = sharesPlan ? -1 : second != null && boss != null && boss.Id == second.Id ? -2 : int.MinValue;
                var tankRatio = ability.TankRatio(aliveSlots.Any(s => s >= 2), aliveSlots.Count(s => s < 2));
                foreach (var actor in targets)
                {
                    var slot = IncomingSlotOf(actor);
                    if (slot < 0 || !IsAlive(slot))
                        continue;
                    try
                    {
                        var statuses = ReadIncomingStatuses(state, actor);
                        var raw = (slot < 2 ? tankRatio : ability.NonTank) * actor.Entity.MaxHP / share;
                        var mitigation = IncomingMath.Mitigate(ability.Kind, statuses.Ids, bossStatuses.Ids, TeaIncomingData.Mitigations);
                        var outcome = ResolveIncoming(state, actor, slot, raw, mitigation, statuses, bossStatuses, 0, boss,
                            new IncomingIdeal(label, ability.Kind, raw * share / idealShare, bossPlanTarget, ability.IgnoresBossMitigation));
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

        // ── 結算 ──

        /// <summary>
        /// 對一個活著的目標結算一次傷害：無敵扣 0；其餘先由護盾帳本吸收（isActive 只查快照），用完的護盾在兩邊管理器打破；
        /// 剩下的傷害大於等於目前血量時，有保命狀態（HpFloor）扣到剩 1；否則看責任歸屬（TeaIncomingDuty.Settle）：
        /// 差在練習者或打到練習者本人時陣亡（KillByIncoming），照計畫也會死時保底留 1 點血並記警告。小於時照扣。
        /// ideal：照計畫的傷害要用的資料（見 IncomingIdeal）。
        /// </summary>
        private IncomingOutcome ResolveIncoming(IncomingState state, SimActor actor, int slot, double raw, MitigationResult mitigation,
            IncomingStatusSnapshot statuses, IncomingStatusSnapshot bossStatuses, ushort flyTextStatus, SimActor boss, IncomingIdeal ideal)
        {
            var outcome = new IncomingOutcome
            {
                Slot = slot,
                Raw = raw,
                Mitigation = mitigation,
                TargetStatuses = statuses,
                BossStatuses = bossStatuses,
                MaxHp = actor.Entity.MaxHP,
            };
            if (mitigation.Invulnerable)
            {
                outcome.HpAfter = actor.Entity.HP;
                return outcome;
            }

            var maxHp = actor.Entity.MaxHP;
            state.Duty.Sync(slot, actor.Entity.HP, maxHp);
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
            var hp = actor.Entity.HP;
            ShowIncomingNumber(state, actor, flyTextStatus, false, damage, boss?.Id ?? actor.Id);
            if (damage >= hp && hp != 0 && mitigation.HpFloor)
            {
                outcome.Dealt = hp - 1;
                if (hp > 1)
                    actor.TakeDamage(hp - 1);
                outcome.Floored = true;
                outcome.HpAfter = actor.Entity.HP;
                state.Duty.Mark(slot, outcome.HpAfter, maxHp);
                return outcome;
            }

            var idealDamage = state.Demo ? damage : IdealIncomingDamage(state, slot, ideal, statuses, bossStatuses, outcome.Absorbed, report);
            var practice = slot == state.PracticeSlot;
            var verdict = state.Duty.Settle(slot, practice, state.Demo, hp, maxHp, damage, idealDamage, out var idealAfter);
            outcome.IdealHpAfter = idealAfter;
            if (verdict == TeaDutyVerdict.Floor)
            {
                outcome.Dealt = hp > 1 ? hp - 1 : 0;
                if (hp > 1)
                    actor.TakeDamage(hp - 1);
                outcome.DutyFloored = true;
                outcome.HpAfter = actor.Entity.HP;
                state.Duty.Mark(slot, outcome.HpAfter, maxHp);
                _host.LogWarning($"【首領傷害】保底：「{ideal.Label}」會打死 {Roles[slot]}（剩 {IncomingNumber(hp)}、這一下 {IncomingNumber(damage)}；" +
                    $"照計畫打的話這一下後剩 {IncomingNumber(idealAfter)}，也會死），改成留 1 點血。這是資料或模擬的誤差，請回報這一行。");
            }
            else if (verdict == TeaDutyVerdict.Die)
            {
                outcome.Dealt = hp;
                outcome.Died = true;
                outcome.PracticeFault = !practice && !state.Demo;
                state.Duty.Clear(slot, 0);
                KillByIncoming(slot);
            }
            else
            {
                outcome.Dealt = damage > 0 ? actor.TakeDamage(damage) : 0;
                outcome.HpAfter = actor.Entity.HP;
                state.Duty.Mark(slot, outcome.HpAfter, maxHp);
            }
            return outcome;
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：練習者照紀錄做好時這一下要扣的血（見 TeaIncomingDuty）：
        /// 分攤照計畫的人數（ideal.Raw）；目標與首領身上去掉練習者本人放的狀態，加上練習者那一格在紀錄裡這時應該有的；
        /// 護盾去掉練習者本人的、加上練習者那一格在紀錄裡應該有的（從那些護盾剩下的量扣）。別人的護盾照實際吸收的量算〔推論：差異只在練習者那一格〕。
        /// </summary>
        private double IdealIncomingDamage(IncomingState state, int slot, IncomingIdeal ideal, IncomingStatusSnapshot statuses,
            IncomingStatusSnapshot bossStatuses, double absorbed, List<(ushort Status, uint Source, double Absorbed, bool Depleted)> report)
        {
            var now = Scheduler.ElapsedSeconds;
            var practiceId = state.PracticeId;
            var targetIds = new List<ushort>();
            foreach (var pair in statuses.Pairs)
                if (practiceId == 0 || pair.Item2 != practiceId)
                    targetIds.Add(pair.Item1);
            targetIds.AddRange(state.Duty.ActivePlanned(now, slot));
            var bossIds = new List<ushort>();
            if (!ideal.IgnoresBoss)
            {
                foreach (var pair in bossStatuses.Pairs)
                    if (practiceId == 0 || pair.Item2 != practiceId)
                        bossIds.Add(pair.Item1);
                if (ideal.BossPlanTarget != int.MinValue)
                    bossIds.AddRange(state.Duty.ActivePlanned(now, ideal.BossPlanTarget));
            }
            var mitigation = IncomingMath.Mitigate(ideal.Kind, targetIds, bossIds, TeaIncomingData.Mitigations);
            if (mitigation.Invulnerable)
                return 0;
            var practiceAbsorbed = practiceId == 0 ? 0 : report.Where(entry => entry.Source == practiceId).Sum(entry => entry.Absorbed);
            var left = Math.Max(0, ideal.Raw * mitigation.Multiplier - Math.Max(0, absorbed - practiceAbsorbed));
            left -= state.Duty.AbsorbPlanned(now, slot, left);
            return Math.Max(0, Math.Round(left));
        }

        /// <summary>
        /// 照計畫的傷害要用的資料：招式名稱（保底的警告用）、物理或魔法、照計畫分攤後的未減傷量、計畫裡首領方減傷的對象
        /// （−1 主要首領、−2 第二個首領、int.MinValue 不看計畫）、這一招是否不受首領身上的減傷影響。
        /// </summary>
        private sealed class IncomingIdeal
        {
            internal IncomingIdeal(string label, DamageKind kind, double raw, int bossPlanTarget, bool ignoresBoss)
            {
                Label = label;
                Kind = kind;
                Raw = raw;
                BossPlanTarget = bossPlanTarget;
                IgnoresBoss = ignoresBoss;
            }

            internal readonly string Label;
            internal readonly DamageKind Kind;
            internal readonly double Raw;
            internal readonly int BossPlanTarget;
            internal readonly bool IgnoresBoss;
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：機制直接設定隊員的血量（光子砲設成 1、之後補滿）後呼叫：理想血量也一樣被設定，欠量清掉（見 TeaIncomingDuty）。
        /// 沒開首領傷害時不做事。
        /// </summary>
        protected void IncomingHpSet(int slot)
        {
            var state = Incoming;
            if (state == null || slot < 0 || slot >= Scene.Party.Count || Scene.Party[slot] == null)
                return;
            state.Duty.Clear(slot, Scene.Party[slot].Entity.HP);
        }

        /// <summary>
        /// 被首領傷害打死：和 Kill 相同的陣亡處理（清狀態、日誌、全滅檢查），但不管「失誤致死」的設定——血量歸零是真的被打死，不是機制失誤，
        /// 不能照 Kill 在設定關閉時丟出例外（IncomingHit 會把例外當成結算失敗吞掉，人也不會死）。同絕伊甸 U7aPreset.Kill（不看設定）。〔自訂〕
        /// </summary>
        private void KillByIncoming(int slot) => KillNow(new[] { slot });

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

        // ── 同一個減傷不疊加（同絕伊甸 ApplyIncomingOverwrites）──

        /// <summary>
        /// 同一個減傷狀態被另一位玩家施放時，蓋掉前一位玩家的（例如兩位坦克的雪仇）。〔FF Logs〕絕伊甸 9 場紀錄裡沒有同時存在的情況，絕亞照同一個規則。
        /// 範圍：減傷表裡、不是護盾的狀態。StatusApplied 記下每一次施加；這裡在副本的排程執行緒依順序處理，同一個目標與狀態只看最後一次施放的人。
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
            // 目前段落的兩個首領都要找（P1A 對活水之手的雪仇也會互相蓋掉）。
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
                            $"【首領傷害】{IncomingStatusName(status)}：{IncomingActorLabel(state, keep)} 的蓋掉 {IncomingActorLabel(state, other)} 的（同一個減傷不疊加）。"));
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
            => state.SlotById.TryGetValue(id, out var slot) && slot >= 0 && slot < IncomingSlotLabels.Length
                ? IncomingSlotLabels[slot] : FormattableString.Invariant($"0x{id:X8}");

        private static readonly string[] IncomingSlotLabels = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };

        // ── 隊伍列表的護盾條（同絕伊甸 RefreshShieldBar）──

        /// <summary>
        /// 把目標還有效的護盾剩餘量（帳本）換成「占血量上限的百分比」送給遊戲，隊伍列表的血條上才會有黃色的護盾條。
        /// ActorControl 0x05FA（SetShieldPercent）〔推論：遊戲收到後會更新護盾條〕。只在副本的排程執行緒呼叫；和上次送的值相同就不送。
        /// </summary>
        private void RefreshShieldBar(IncomingState state, SimActor actor, IncomingStatusSnapshot statuses)
        {
            if (actor == null || !actor.IsActive)
                return;
            try
            {
                var maxHp = actor.Entity.MaxHP;
                var pairs = statuses.Pairs;
                var remaining = actor.Entity.HP == 0 ? 0 : state.Ledger.Remaining(actor.Id, (status, source) => pairs.Contains((status, source)));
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
            var parts = outcomes.Select(FormatOutcome);
            _host.LogSim($"【首領傷害】{label}（{IncomingKindName(kind)}）：" + string.Join("；", parts));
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

        private static string IncomingKindName(DamageKind kind) => kind == DamageKind.Physical ? "物理" : "魔法";

        private static string IncomingNumber(double value) => Math.Round(value).ToString("N0", CultureInfo.InvariantCulture);

        private string FormatOutcome(IncomingOutcome outcome)
        {
            var text = $"{Roles[outcome.Slot]} 未減傷 {IncomingNumber(outcome.Raw)}、";
            if (outcome.Mitigation.Invulnerable)
                return text + $"無敵、扣 0、剩 {IncomingNumber(outcome.HpAfter)}／{IncomingNumber(outcome.MaxHp)}";
            var vulnerability = VulnerabilityText(outcome.Mitigation);
            text += FormattableString.Invariant($"減傷 {(1 - MitigationProduct(outcome.Mitigation, false)) * 100:0}%") + AppliedList(outcome.Mitigation, "（", "）") +
                (vulnerability.Length == 0 ? string.Empty : "、" + vulnerability);
            text += $"、護盾 {IncomingNumber(outcome.Absorbed)}、扣 {IncomingNumber(outcome.Dealt)}、";
            if (outcome.Died)
                return text + "陣亡";
            return text + $"剩 {IncomingNumber(outcome.HpAfter)}／{IncomingNumber(outcome.MaxHp)}" + (outcome.Floored ? "（保命狀態，剩 1）" : string.Empty) +
                (outcome.DutyFloored ? FormattableString.Invariant($"（保底：照計畫打也會死，剩 1）") : string.Empty);
        }

        // 減傷表裡的易傷是負的比例（IncomingMath 照 1 − 比例相乘，所以加重傷害），日誌分開寫成「易傷 +100%（名稱）」。〔自訂〕（同絕伊甸）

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
                IncomingStatusName(applied.Status) + FormattableString.Invariant($" {applied.Percent * 100:0}%"))) + close;
        }

        /// <summary>生效的易傷：「易傷 +100%（名稱）」（加重的合計，名稱用遊戲的狀態表），沒有時回傳空字串。</summary>
        private string VulnerabilityText(MitigationResult mitigation)
        {
            if (mitigation.Applied == null || !mitigation.Applied.Any(applied => applied.Percent < 0))
                return string.Empty;
            var names = string.Join("、", mitigation.Applied.Where(applied => applied.Percent < 0).Select(applied => IncomingStatusName(applied.Status)));
            return FormattableString.Invariant($"易傷 +{(MitigationProduct(mitigation, true) - 1) * 100:0}%（{names}）");
        }

        /// <summary>被首領傷害打死時的說明：誰、哪一招、未減傷、生效的減傷（與易傷）、計畫裡這時應該在但目標或首領身上沒有的減傷。</summary>
        private string DeathMessage(IncomingState state, string label, IncomingOutcome outcome, bool ignoresBoss)
        {
            var who = Roles[outcome.Slot] + (outcome.Slot == state.PracticeSlot && !state.Demo ? "（你）" : string.Empty);
            var applied = AppliedList(outcome.Mitigation, string.Empty, string.Empty);
            var vulnerability = VulnerabilityText(outcome.Mitigation);
            var missing = MissingMitigations(state, outcome, ignoresBoss);
            return $"【首領傷害】{who}被「{label}」打死：未減傷 {IncomingNumber(outcome.Raw)}，生效的減傷 {(applied.Length == 0 ? "無" : applied)}" +
                (vulnerability.Length == 0 ? string.Empty : "，" + vulnerability) + "，" +
                $"護盾吸收 {IncomingNumber(outcome.Absorbed)}；計畫裡這時應該有但沒有：{(missing.Count == 0 ? "無" : string.Join("、", missing))}。" +
                (outcome.PracticeFault ? $"照紀錄做好你那一格（治療、減傷、護盾、分攤）的話，這一下後還會剩 {IncomingNumber(outcome.IdealHpAfter)} 點血。" : string.Empty);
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
                    // 首領身上的（雪仇、牽制、昏亂）看出這一招的那一個首領（−1 主要、−2 第二個）的計畫；這一招不受首領身上的減傷影響時不列。
                    var covered = window.Target < 0
                        ? window.Target != outcome.BossTarget || ignoresBoss || outcome.BossStatuses.Ids.Contains(window.Status)
                        : window.Target != outcome.Slot || outcome.TargetStatuses.Ids.Contains(window.Status);
                    if (!covered && !missing.Contains(window.Status))
                        missing.Add(window.Status);
                }
            }
            var names = missing.Select(IncomingStatusName).ToList();
            // 聊天欄一行有長度限制，只列前幾項。
            return names.Count > 8 ? names.Take(8).Concat(new[] { "等" }).ToList() : names;
        }

        // ── 掛鉤 ──

        /// <summary>
        /// StatusApplied 的訂閱者（同絕伊甸）：只收受傷就會打破的護盾，算出量寫入帳本，不做其他事（可能在管理器的鎖內執行）。
        /// 量＝ShieldSize × HpScale(目標)；表裡沒有的用目標血量上限的 10%〔自訂〕並記一次警告。
        /// 不是護盾、但受傷就消失的減傷狀態（在減傷表、不在護盾量表）登記量 0、不記警告。
        /// </summary>
        private void OnIncomingStatusApplied(IncomingState state, CharacterEntity actor, ushort statusId, CharacterEntity source, bool breaksOnDamage)
        {
            if (!state.Active || actor == null || source == null)
                return;
            // 同一個減傷不疊加：先記下，由排程執行緒的 ApplyIncomingOverwrites 移除別人施加的同一個狀態（這裡可能在管理器的鎖內，不能呼叫管理器）。
            if (!breaksOnDamage && TeaIncomingData.Mitigations.ContainsKey(statusId))
                state.PendingOverwrites.Enqueue((actor.Id, statusId, source.Id));
            if (!breaksOnDamage)
                return;
            if (!state.SlotById.TryGetValue(actor.Id, out var slot))
                return;
            double amount;
            if (TeaIncomingData.ShieldSize.TryGetValue(statusId, out var size))
                amount = size * HpScale(state, actor.MaxHP, slot);
            else if (TeaIncomingData.Mitigations.ContainsKey(statusId))
                amount = 0;
            else
            {
                amount = 0.10 * actor.MaxHP;
                if (state.WarnedShields.TryAdd(statusId, 0))
                    _host.LogWarning(FormattableString.Invariant($"【首領傷害】護盾量表裡沒有狀態 {statusId}，改用目標血量上限的 10%〔自訂〕。"));
            }
            state.Ledger.Add(actor.Id, statusId, source.Id, amount);
        }

        /// <summary>練習者本人的治療量：PlayerHeal[職業][鍵] × HpScale(受治療者)。鍵：直接治療是技能編號，持續回復是 1000000＋狀態編號。找不到時回傳 null（保留原本的量）。</summary>
        private static uint? ResolvePracticeHeal(IncomingState state, uint key, CharacterEntity recipient)
        {
            if (!state.Active || state.PracticeHeals == null || recipient == null || recipient.HP == 0)
                return null;
            if (!state.SlotById.TryGetValue(recipient.Id, out var slot) || !state.PracticeHeals.TryGetValue(key, out var amount))
                return null;
            return (uint)Math.Max(0, Math.Round(amount * HpScale(state, recipient.MaxHP, slot)));
        }

        /// <summary>目標的血量上限 ÷ 選到的那一組該位置的血量上限（資料的量都是那一場紀錄的血量單位）。</summary>
        private static double HpScale(IncomingState state, double maxHp, int slot)
        {
            var reference = state.Lineup.MaxHp;
            return slot >= 0 && slot < reference.Length && reference[slot] > 0 && maxHp > 0 ? maxHp / reference[slot] : 1;
        }

        // ── 假隊友的計畫 ──

        private struct PlanCounts
        {
            internal int Statuses, Casts, Heals, Anchored;
            internal string SkippedSummary;
        }

        /// <summary>
        /// 用 IncomingPlan.Regular 挑出這一段要放的狀態、演出、治療，同一時間的合成一個節點排程（段落的零點）。死亡回報用的「計畫裡應該有」也在這裡記下。
        /// 綁定項目登記在 anchors（由 BeginIncomingSegment 放進狀態）。每個排程的動作都帶著 token，執行時 token 已經換掉（換段落了）就不放。
        /// </summary>
        private PlanCounts ScheduleIncomingPlan(IncomingState state, IncomingPhase phase, int token, Dictionary<int, List<AnchoredItem>> anchors)
        {
            var counts = new PlanCounts { SkippedSummary = string.Empty };
            var byTime = new SortedDictionary<double, List<Action>>();
            var skipped = new List<string>();
            var zero = state.Zero;
            // 從段落中途開始時，起點之前的計畫不放（見 TeaIncomingChoice.Cut）。從頭開始是 0。
            var cut = state.Cut;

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
                // 死刑那一組（Buster ≠ 0）是絕伊甸 P1 專用，絕亞的資料沒有（有的話不放）。
                if (planned.Buster != 0)
                    continue;
                if (SkipPlannedStatus(phase, planned))
                    continue;
                AddExpected(state, zero + planned.At, planned.Seconds, planned.Target, planned.Status);
                if (!Allowed(ToPlanItem(planned), false, out var skippedStatus))
                {
                    if (skippedStatus)
                        skipped.Add(IncomingStatusName(planned.Status));
                    // 繁中服分支（2026-12-20）：練習者那一格（非示範）的減傷、護盾不放，但在同一時間登記到責任帳，算「照計畫」的傷害用。
                    if (!state.Demo && planned.Source == state.PracticeSlot)
                    {
                        var ghost = planned;
                        if (planned.Anchor.Hit > 0)
                            AddAnchored(state, anchors, token, planned.At, planned.Anchor, () => RecordDutyStatus(state, ghost));
                        else
                            Add(planned.At, () => RecordDutyStatus(state, ghost));
                    }
                    continue;
                }
                var copy = planned;
                if (planned.Anchor.Hit > 0)
                    AddAnchored(state, anchors, token, planned.At, planned.Anchor, () => PlayIncomingStatus(state, copy));
                else
                    Add(planned.At, () => PlayIncomingStatus(state, copy));
                counts.Statuses++;
            }

            foreach (var cast in phase.Casts)
            {
                // 職能技能的演出對應到它的狀態，替身職業不同時照樣放。
                if (SkipPlannedCast(phase, cast))
                    continue;
                var item = new PlanItem(cast.At, cast.Source, cast.Target, RoleActionStatus(cast.Action), 0);
                if (!Allowed(item, false, out var skippedCast))
                {
                    if (skippedCast)
                        skipped.Add(IncomingActionName(cast.Action, FormattableString.Invariant($"技能 {cast.Action}")));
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
                if (!IsReplayPracticeRegeneration(state, heal) && !Allowed(item, heal.Ability == TeaIncomingData.RegenerationAbility, out var skippedHeal))
                {
                    if (skippedHeal)
                        skippedHeals++;
                    // 繁中服分支（2026-12-20）：練習者那一格（非示範）補別人的治療不放，在同一時間記成練習者欠那位隊員的血（見 TeaIncomingDuty）。
                    if (!state.Demo && heal.Source == state.PracticeSlot && heal.Target != state.PracticeSlot && heal.Ability != TeaIncomingData.RegenerationAbility)
                    {
                        var ghost = heal;
                        if (heal.Anchor.Hit > 0)
                            AddAnchored(state, anchors, token, heal.At, heal.Anchor, () => OweDutyHeal(state, ghost));
                        else
                            Add(heal.At, () => OweDutyHeal(state, ghost));
                    }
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
                if (TeaIncomingChoice.SkippedByCut(entry.Key, cut))
                    continue;
                var actions = entry.Value;
                ScheduleInSegment(state, entry.Key, () =>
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

        /// <summary>在這一段的 at 秒（段落的時間）執行；已經過了就現在執行（同 ScheduleAtOrNow，但零點是段落的零點）。</summary>
        private void ScheduleInSegment(IncomingState state, double at, Action action, string name)
            => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, state.Zero + at), action, name);

        /// <summary>假隊友計畫裡這個預設決定不放的狀態（同絕伊甸的 SkipPlannedStatus）。呼叫 StartIncoming 的預設覆寫；預設全部照放。</summary>
        protected virtual bool SkipPlannedStatus(IncomingPhase phase, PlannedStatus planned) => false;

        /// <summary>假隊友計畫裡這個預設決定不放的技能演出，見 <see cref="SkipPlannedStatus"/>。</summary>
        protected virtual bool SkipPlannedCast(IncomingPhase phase, PlannedCast cast) => false;

        // ── 假補師把坦克補滿（同絕伊甸，使用者 2026-12-16 決定）──
        // 在紀錄的治療之外另外補，不分段落，一直跑到關閉；練習者本人是補師（不是示範模式）時那一位不代補。規則與數值見 IncomingTopUp（〔自訂〕）。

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
            if (!IncomingTopUp.Acts(healer, state.PracticeSlot, state.Demo))
            {
                OweTopUp(state);
                return;
            }
            if (!IsAlive(healer))
                return;
            var tanks = new List<TankHp>();
            foreach (var slot in IncomingTopUp.TankSlots)
            {
                var alive = IsAlive(slot);
                var entity = alive ? Scene.Party[slot].Entity : null;
                tanks.Add(new TankHp(slot, alive, alive ? entity.HP : 0, alive ? entity.MaxHP : 0));
            }
            var picked = IncomingTopUp.PickTank(tanks);
            if (picked < 0)
                return;
            var target = Scene.Party[picked];
            var amount = (uint)Math.Round(IncomingTopUp.Amount(target.Entity.HP, target.Entity.MaxHP));
            if (amount == 0)
                return;
            state.Duty.Sync(picked, target.Entity.HP, target.Entity.MaxHP);
            PlayerActionRules.RestoreHp(target.Entity, amount);
            state.Duty.Mark(picked, target.Entity.HP, target.Entity.MaxHP);
            ShowIncomingNumber(state, target, 0, true, amount, Scene.Party[healer].Id);
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：練習者是補師（非示範）、輪到練習者那一位補坦克時，不代補，改記成練習者欠那位坦克的血：
        /// 照計畫時的坦克血量（實際 ＋ 欠量）挑要補的坦克與量，規則同 TopUpTank（見 TeaIncomingDuty）。練習者已陣亡也一樣記。
        /// </summary>
        private void OweTopUp(IncomingState state)
        {
            var tanks = new List<TankHp>();
            foreach (var slot in IncomingTopUp.TankSlots)
            {
                var alive = IsAlive(slot);
                var entity = alive ? Scene.Party[slot].Entity : null;
                if (!alive)
                {
                    tanks.Add(new TankHp(slot, false, 0, 0));
                    continue;
                }
                state.Duty.Sync(slot, entity.HP, entity.MaxHP);
                tanks.Add(new TankHp(slot, true, entity.HP + state.Duty.Gap(slot, entity.HP, entity.MaxHP), entity.MaxHP));
            }
            var picked = IncomingTopUp.PickTank(tanks);
            if (picked < 0)
                return;
            var tank = tanks.First(entry => entry.Slot == picked);
            var target = Scene.Party[picked].Entity;
            state.Duty.Owe(picked, IncomingTopUp.Amount(tank.Hp, tank.MaxHp), target.HP, target.MaxHP);
        }

        /// <summary>繁中服分支（2026-12-20）：練習者那一格在紀錄裡這時補別人的量，記成練習者欠那位隊員的血（見 TeaIncomingDuty）。</summary>
        private void OweDutyHeal(IncomingState state, PlannedHeal heal)
        {
            if (!state.Active || !IsAlive(heal.Target))
                return;
            var target = Scene.Party[heal.Target].Entity;
            state.Duty.Sync(heal.Target, target.HP, target.MaxHP);
            state.Duty.Owe(heal.Target, heal.Amount * HpScale(state, target.MaxHP, heal.Target), target.HP, target.MaxHP);
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：練習者那一格在紀錄裡這時放的減傷、護盾登記到責任帳（不放在任何人身上），算「照計畫」的傷害用。
        /// 護盾的量同 PlayIncomingStatus：紀錄裡這一次的大小（沒有時用中位數）× HpScale(目標)。
        /// </summary>
        private void RecordDutyStatus(IncomingState state, PlannedStatus planned)
        {
            if (!state.Active)
                return;
            var now = Scheduler.ElapsedSeconds;
            var shield = 0.0;
            if (planned.Target >= 0 && planned.Target < Scene.Party.Count && TeaIncomingData.ShieldSize.TryGetValue(planned.Status, out var size))
            {
                var maxHp = Scene.Party[planned.Target]?.Entity?.MaxHP ?? 0;
                shield = (planned.Shield > 0 ? planned.Shield : size) * HpScale(state, maxHp, planned.Target);
            }
            state.Duty.AddPlanned(new TeaDutyStatus(now, now + planned.Seconds, planned.Target, planned.Status, shield));
        }

        // ── 綁定在首領出招上的計畫項目（同絕伊甸）──
        // 產生器把紀錄裡離某一次出招 2 秒內的狀態與治療綁在那一次上（IncomingAnchor），執行時看模擬實際打下來的那一次，不看秒數。
        // 出招的算法（不含普攻、不分技能、相隔超過 HitGap 秒算下一次）兩邊相同（IncomingHitCounter）；P1A、P1B 各自從 1 數起。〔自訂〕

        /// <summary>模擬的出招和紀錄的時間差超過這麼多秒時不信綁定（次數對不上），照紀錄的時間放。〔自訂〕</summary>
        private const double IncomingAnchorTolerance = 3.0;

        /// <summary>算這一下是第幾次出招：開始新的一次時回傳次數，同一次的後續、目前段落的普攻回傳 0。</summary>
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
        /// 登記一個綁定項目到 anchors（token：登記時的段落）。Offset ≤ 0：照紀錄的時間排一次（沒放過才放），第 Hit 次出招的第一下結算前再補放。
        /// Offset ＞ 0：等第 Hit 次出招；到紀錄的時間那一次還沒來就再等 IncomingAnchorTolerance 秒，之後照樣放。
        /// </summary>
        private void AddAnchored(IncomingState state, Dictionary<int, List<AnchoredItem>> anchors, int token, double at, IncomingAnchor anchor, Action run)
        {
            // 起點之前的不登記也不放（同 ScheduleIncomingPlan）。
            if (TeaIncomingChoice.SkippedByCut(at, state.Cut))
                return;
            var item = new AnchoredItem { Run = run, At = state.Zero + at, Offset = anchor.Offset, Token = token };
            if (!anchors.TryGetValue(anchor.Hit, out var list))
                anchors[anchor.Hit] = list = new List<AnchoredItem>();
            list.Add(item);
            ScheduleInSegment(state, at, () =>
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
                // token 由 RunAnchored 檢查（item.Token）：排好之後換了段落就不放。
                Scheduler.Schedule(first + item.Offset, () => RunAnchored(state, target), "首領傷害：假隊友計畫（出招後）");
            }
        }

        /// <summary>放一個綁定項目，每個只放一次；登記它的段落已經換掉（token 不同）時不放。</summary>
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
            if (planned.Target < 0)
            {
                // −1＝目前段落的主要首領，−2＝第二個首領；這一段沒有第二個首領時略過，每一段只記一次。
                target = planned.Target == -2 ? PhaseSecondBoss(state) : PhaseBoss(state);
                if (target == null && planned.Target == -2)
                {
                    if (state.SecondBossWarnedToken != state.Token)
                    {
                        state.SecondBossWarnedToken = state.Token;
                        _host.LogSim($"【首領傷害】{TeaIncomingChoice.SegmentLabel(state.Segment)} 沒有第二個首領，略過計畫裡對第二個首領的減傷。");
                    }
                    return;
                }
                if (target == null || !target.IsActive || target.Entity.HP == 0)
                    return;
            }
            else
            {
                if (!IsAlive(planned.Target))
                    return;
                target = Scene.Party[planned.Target];
            }
            var source = Scene.Party[planned.Source];
            if (planned.Target >= 0 && TeaIncomingData.ShieldSize.TryGetValue(planned.Status, out var size))
            {
                // 護盾用 SetShieldStatus（受傷就會打破的狀態），帳本吸收完時 BreakShields 才移除得掉。
                // StatusApplied 會先用中位數登記；這裡再寫一次，改成紀錄裡這一次的實際大小（有的話）。
                Scene.EntityManager.SetShieldStatus(target, planned.Status, planned.Seconds, IncomingStatusParam(planned.Status), source);
                var amount = planned.Shield > 0 ? planned.Shield : size;
                state.Ledger.Add(target.Id, planned.Status, source.Id, amount * HpScale(state, target.Entity.MaxHP, planned.Target));
                RefreshShieldBar(state, target, ReadIncomingStatuses(state, target));
            }
            else
            {
                // 繁中服分支（2026-12-19，審查修正）：只放圖示的狀態（團輔、持續回復）先看狀態槽的空格，不夠時不放（見檔頭）。
                if (TeaIncomingChoice.IsIconOnlyStatus(planned.Status) && !IconStatusFits(state, target, planned.Status, source))
                    return;
                target.SetStatus(planned.Status, planned.Seconds, 0, source);
                ApplyIncomingOverwrites(state);
            }
        }

        /// <summary>
        /// 只放圖示的狀態放得下嗎：同一來源的同一個狀態已經在身上（刷新，不佔新的格子），或前 30 格（Character.SetStatus 用的範圍）
        /// 至少還有 TeaIncomingChoice.IconStatusMinFreeSlots 格空的。讀不到狀態表時不放。放不下時記一次（每一輪首領傷害只記一次）。
        /// </summary>
        private bool IconStatusFits(IncomingState state, SimActor target, ushort status, SimActor source)
        {
            int free;
            bool refresh;
            try
            {
                var table = target.Entity.Native.StatusManager.ReadStatusTable();
                if (table == null)
                    return false;
                var size = Simulant.Game.FFCS.Client.Game.StatusManager.StatusSize;
                var slots = Math.Min(30, table.Length / size);
                free = 0;
                refresh = false;
                for (var slot = 0; slot < slots; slot++)
                {
                    var offset = slot * size;
                    var id = Simulant.Game.FFCS.Client.Game.StatusManager.ReadStatusId(table, offset);
                    if (id == 0)
                        free++;
                    else if (id == status && BitConverter.ToUInt32(table, offset + 8) == source.Id)
                        refresh = true;
                }
            }
            catch (Exception)
            {
                return false;
            }
            if (TeaIncomingChoice.PlaceIconStatus(free, refresh))
                return true;
            if (state.IconSkipWarned.TryAdd(0, 0))
            {
                var slot = IncomingSlotOf(target);
                var who = slot >= 0 ? Roles[slot] : "首領";
                _host.LogSim(FormattableString.Invariant($"【首領傷害】{who} 的狀態槽只剩 {free} 格，略過計畫裡只放圖示的狀態（團輔、持續回復），留給機制與減傷（之後不再記）。"));
            }
            return false;
        }

        /// <summary>假隊友加上狀態時的參數：血印（2642）、泛血印（2643）給 5 層（同絕伊甸〔記錄檔〕），其他給 0。</summary>
        private static ushort IncomingStatusParam(ushort status)
            => status == 2642 || status == 2643 ? (ushort)5 : (ushort)0;

        private void PlayIncomingCast(IncomingState state, PlannedCast cast)
        {
            if (!state.Active || !IsAlive(cast.Source))
                return;
            var source = Scene.Party[cast.Source];
            // 繁中服分支（2026-12-19）議題 12：隊員在停手時段（SimActor.HoldStill，P4 靜止命令前後）內不放計畫裡的技能。
            // 這裡直接 ExecuteActionEffect，不經過隊員的自動攻擊，停手時段擋不到，所以自己檢查（瞬發，讀條秒數 0）。
            // 目前首領傷害只有 P1，P4 還沒有隊友施放計畫；之後加進來時，靜止命令前後的施放會略過（狀態與減傷照計畫另外附加，不受影響）。
            if (source.HoldStillBlocksAction())
                return;
            SimActor target;
            if (cast.Target < 0)
            {
                // 紀錄的對象是首領或範圍技能：能對敵人用的朝首領（目前段落的主要首領）放，其他（團隊減傷等）對自己放。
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

        private void PlayIncomingHeal(IncomingState state, PlannedHeal heal)
        {
            if (!state.Active || (heal.Source >= 0 && !IsAlive(heal.Source)) || !IsAlive(heal.Target))
                return;
            // 練習者本人的自然回復不放：練習者用外掛自己的自然回復（同絕伊甸）。重播時例外，見 IsReplayPracticeRegeneration。
            var replayRegeneration = IsReplayPracticeRegeneration(state, heal);
            if (!replayRegeneration && heal.Ability == TeaIncomingData.RegenerationAbility && heal.Target == state.PracticeSlot && !state.Demo)
                return;
            var factor = replayRegeneration ? 1 : IncomingPlan.HealFactor(heal.Source, state.PracticeSlot, state.Demo);
            if (factor == 0)
                return;
            var target = Scene.Party[heal.Target];
            var amount = (uint)Math.Max(0, Math.Round(heal.Amount * factor * HpScale(state, target.Entity.MaxHP, heal.Target)));
            if (amount == 0)
                return;
            // 繁中服分支（2026-12-20）：模擬隊員的治療前後登記血量，這段變化不算練習者補的（見 TeaIncomingDuty）。
            state.Duty.Sync(heal.Target, target.Entity.HP, target.Entity.MaxHP);
            PlayerActionRules.RestoreHp(target.Entity, amount);
            state.Duty.Mark(heal.Target, target.Entity.HP, target.Entity.MaxHP);
            var status = heal.Tick && heal.Ability >= 1000000 ? (ushort)(heal.Ability - 1000000) : (ushort)0;
            ShowIncomingNumber(state, target, status, true, amount, heal.Source >= 0 ? Scene.Party[heal.Source].Id : target.Id);
        }

        /// <summary>
        /// 重播一場非示範的紀錄時，練習者那一格的自然回復照紀錄放（同絕伊甸）：重播時那一格由替身站位，外掛自己的自然回復只作用在本機角色。
        /// </summary>
        private static bool IsReplayPracticeRegeneration(IncomingState state, PlannedHeal heal)
            => state.Replay && !state.Demo && heal.Ability == TeaIncomingData.RegenerationAbility && heal.Target == state.PracticeSlot;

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

        /// <summary>記下計畫裡應該有的減傷（只收減傷表裡的；護盾常常已經吸收完，列出來會誤導）。start 是排程器的絕對秒數。</summary>
        private static void AddExpected(IncomingState state, double start, float seconds, int target, ushort status)
        {
            if (!TeaIncomingData.Mitigations.ContainsKey(status))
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

        /// <summary>首領傷害的主要首領（Target −1 的計畫、IncomingHit 沒給 source 時讀首領方減傷的對象）。呼叫 StartIncoming 的預設依段落覆寫；預設 null。</summary>
        protected virtual SimActor IncomingBoss => null;

        /// <summary>
        /// 首領傷害的第二個首領：和主要首領共用計畫裡首領方的減傷（Target −1），它出招時兩隻身上的都算（見 IncomingHit）；
        /// 計畫的 Target −2 也放在它身上（絕亞的資料目前沒有 −2）。沒有時 null。
        /// </summary>
        protected virtual SimActor IncomingSecondBoss => null;

        /// <summary>目前段落的主要首領：開始這一段的預設（PhasePreset）的 IncomingBoss；還沒有時用自己的。</summary>
        private SimActor PhaseBoss(IncomingState state) => state.PhasePreset?.IncomingBoss ?? IncomingBoss;

        /// <summary>目前段落的第二個首領（PhasePreset 的 IncomingSecondBoss）；沒有時 null。</summary>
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

        /// <summary>讀目標身上全部的狀態（不分哪個管理器加的）：狀態編號與施放者。直接讀遊戲的狀態表，不取任何管理器的鎖。讀不到時當成沒有狀態，並記一次警告。</summary>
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

        private static readonly ConcurrentDictionary<uint, string> IncomingActionNames = new ConcurrentDictionary<uint, string>();
        private static readonly ConcurrentDictionary<ushort, string> IncomingStatusNames = new ConcurrentDictionary<ushort, string>();
        private static readonly ConcurrentDictionary<uint, bool> IncomingHostileActions = new ConcurrentDictionary<uint, bool>();

        /// <summary>技能名稱（遊戲的技能表，繁中客戶端）；查不到時用 fallback。</summary>
        private static string IncomingActionName(uint id, string fallback)
            => IncomingActionNames.GetOrAdd(id, key =>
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
        private static string IncomingStatusName(ushort id)
            => IncomingStatusNames.GetOrAdd(id, key =>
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
            => IncomingHostileActions.GetOrAdd(id, key =>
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
            internal volatile bool Active = true;
            internal readonly ShieldLedger Ledger = new ShieldLedger();
            internal SimEntityManager Owner;
            /// <summary>這一輪的配置（開啟時決定，之後不變）。</summary>
            internal TeaLineup Lineup;
            /// <summary>小隊成員的實體編號 → 位置（開始時記下，之後不變，可以在任何執行緒讀）。</summary>
            internal IReadOnlyDictionary<uint, int> SlotById;
            internal int PracticeSlot;
            internal bool Demo;
            /// <summary>這一場是重播（開始時記下）。</summary>
            internal bool Replay;
            internal bool StandInJobMatches;
            internal uint PracticeJob;
            internal Dictionary<uint, double> PracticeHeals;
            /// <summary>繁中服分支（2026-12-20）：練習者本人的角色編號（非示範；示範模式 0），分辨狀態與護盾是不是練習者放的。</summary>
            internal uint PracticeId;
            /// <summary>繁中服分支（2026-12-20）：保底與責任歸屬（見 TeaIncomingDuty）。</summary>
            internal readonly TeaIncomingDuty Duty = new TeaIncomingDuty();
            internal readonly ConcurrentDictionary<ushort, byte> WarnedShields = new ConcurrentDictionary<ushort, byte>();
            internal readonly ConcurrentDictionary<uint, byte> UnknownAbilities = new ConcurrentDictionary<uint, byte>();
            internal readonly ConcurrentDictionary<int, byte> StatusReadWarned = new ConcurrentDictionary<int, byte>();
            internal readonly ConcurrentDictionary<int, byte> FlyTextWarned = new ConcurrentDictionary<int, byte>();
            internal readonly ConcurrentDictionary<int, byte> ShieldBarWarned = new ConcurrentDictionary<int, byte>();
            /// <summary>每個隊員上次送出的護盾百分比（實體編號 → 0～100）。</summary>
            internal readonly ConcurrentDictionary<uint, byte> ShieldBars = new ConcurrentDictionary<uint, byte>();
            /// <summary>StatusApplied 記下的減傷施加（目標、狀態、施放者），依順序由 ApplyIncomingOverwrites 處理。</summary>
            internal readonly ConcurrentQueue<(uint Target, ushort Status, uint Source)> PendingOverwrites = new ConcurrentQueue<(uint Target, ushort Status, uint Source)>();
            /// <summary>目前段落的計畫裡應該有的減傷與護盾（排程器的絕對秒數），死亡回報用；包含練習者自己該開的。換段落時清掉。</summary>
            internal readonly List<IncomingWindow> Expected = new List<IncomingWindow>();
            // ── 目前的段落：由 BeginIncomingSegment 在 AnchorGate 內換掉 ──
            /// <summary>段落的編號：每次開始一段加一。排程的計畫與綁定記下排程時的值，執行時不同就不放。</summary>
            internal volatile int Token;
            internal volatile bool HasSegment;
            internal TeaIncomingSegment Segment;
            internal volatile IncomingPhase PhaseData;
            /// <summary>呼叫 StartIncoming 開始目前段落的預設（用來找首領）。</summary>
            internal volatile TeaPreset PhasePreset;
            /// <summary>目前段落的零點（排程器的絕對秒數）。</summary>
            internal double Zero;
            /// <summary>目前段落起點之前要略過的秒數（段落的時間），見 TeaIncomingChoice.Cut。</summary>
            internal double Cut;
            /// <summary>綁定在目前段落第幾次出招上的計畫項目（每一段建好一份再整份換上，之後只讀）。</summary>
            internal volatile Dictionary<int, List<AnchoredItem>> Anchors = new Dictionary<int, List<AnchoredItem>>();
            internal int AnchoredCount;
            internal readonly object AnchorGate = new object();
            /// <summary>目前段落的出招計數（用該段的 HitGap），由 AnchorGate 保護。</summary>
            internal IncomingHitCounter Hits = new IncomingHitCounter(1.0);
            /// <summary>已經寫過「沒有第二個首領」的段落 token（每一段只記一次；只在排程器的執行緒讀寫）。</summary>
            internal int SecondBossWarnedToken;
            /// <summary>假補師補坦克失敗的警告只記一次。</summary>
            internal readonly ConcurrentDictionary<int, byte> TopUpWarned = new ConcurrentDictionary<int, byte>();
            /// <summary>狀態槽不夠、略過只放圖示的狀態，只記一次。</summary>
            internal readonly ConcurrentDictionary<int, byte> IconSkipWarned = new ConcurrentDictionary<int, byte>();
        }

        private sealed class AnchoredItem
        {
            internal const int Waiting = 0, Scheduled = 1, Done = 2;
            internal Action Run;
            /// <summary>紀錄的時間（排程器的絕對秒數）。</summary>
            internal double At;
            internal double Offset;
            internal int State;
            /// <summary>登記時的段落 token；和 IncomingState.Token 不同時不放。</summary>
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

            /// <summary>兩隻首領身上的狀態合起來（首領方的減傷用；同一個狀態編號只算一次，IncomingMath 照 Ids 算）。</summary>
            internal static IncomingStatusSnapshot Union(IncomingStatusSnapshot a, IncomingStatusSnapshot b)
            {
                var union = new IncomingStatusSnapshot();
                union.Ids.UnionWith(a.Ids);
                union.Ids.UnionWith(b.Ids);
                union.Pairs.UnionWith(a.Pairs);
                union.Pairs.UnionWith(b.Pairs);
                return union;
            }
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
            /// <summary>出這一招的首領：−1 主要、−2 第二個（死亡回報只列那一個首領身上該有的減傷）。</summary>
            internal int BossTarget = -1;
            /// <summary>繁中服分支（2026-12-20）：保底留 1 點血（照計畫打也會死，見 TeaIncomingDuty）。</summary>
            internal bool DutyFloored;
            /// <summary>繁中服分支（2026-12-20）：模擬隊員陣亡、照計畫的話會活著（差在練習者）。</summary>
            internal bool PracticeFault;
            /// <summary>繁中服分支（2026-12-20）：照計畫的話這一下後的血量。</summary>
            internal double IdealHpAfter = double.NaN;
        }
    }
}
