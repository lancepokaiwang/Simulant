using Simulant.Content.U7a.Data;
using Simulant.Content.U7a.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.SimReplay;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>絕 光暗未來殲滅戰练习共用的小队、场景和判定演出；机制各自定义选项、解法与时间轴。</summary>
    internal abstract partial class U7aPreset : SimPresetBase<Scene>
    {
        // 繁中服分支：零點由 BeginTimeline／EmbedInto 設定，Now 與 Move 一律以它計時，不跟著子時間軸。
        private protected override bool ClockFollowsSubTimeline => false;

        public sealed override int TerritoryId => 1238;
        public sealed override int Level => 100;
        public override WaymarkLayout Waymarks => Scene.Waymarks;

        protected const StatusId DamageDown = StatusId.伤害降低;
        protected const ushort SpiritTakerKnockbackRow = 173;
        /// <summary>主坦克（MT）的小隊位置（繁中服分支：換 T 後挑釁拿回等處不再寫死 0）。</summary>
        protected const int MainTankSlot = 0;
        protected static Vector2 Center => Scene.Center;
        // 钻石星尘开场、光之失控灰九开场和后段强放逐共用的正八方，按 MT、ST、H1、H2、D1、D2、D3、D4 排列。
        protected static readonly IReadOnlyList<int> P2SpreadDir8 = new[] { 0, 6, 2, 4, 3, 5, 1, 7 };
        private readonly int _helperCount;
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        protected SimActor Boss { get; private set; }
        protected virtual bool IsP4 => false;
        protected uint HelperNameId { get; }
        protected virtual double OpeningAdvance => 0;
        protected virtual double OpeningLeadIn => 0;
        private readonly HashSet<int> _marked = new HashSet<int>();
        private readonly HashSet<MarkerType> _partyMarks = new HashSet<MarkerType>();
        private int _partyMarksWorld;
        private bool _failedSelf;
        private bool _complete;

        protected U7aPreset(int helperCount = 11, uint helperNameId = 0)
        {
            HelperNameId = helperNameId;
            _helperCount = helperCount;
        }

        // ── 作為「完整流程」的子段落執行（繁中服移植新增）──
        /// <summary>為 true 時本預設由另一個預設串接執行，不自行結束本輪。</summary>
        internal bool Embedded { get; private set; }

        internal void Embed(U7aPreset parent)
        {
            AdoptRuntime(parent);
            Embedded = true;
            _root = parent._root ?? parent;
            PlayerSlot = parent.PlayerSlot;
            PrepareExercise();
        }

        // P1、P2 舊重播沒有子機制選項，須保留原有父階段指定的行為。
        internal void EmbedMechanic(U7aPreset parent)
        {
            AdoptRuntime(parent);
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay == null || replay.TryGetSavedOptions(SegmentKey, Segment?.Occurrence ?? 0, out _))
                LoadSavedOptions();
            Embed(parent);
        }

        internal void EmbedActors(U7aPreset parent, Action ready)
        {
            Boss = parent.Boss;
            PrepareAdditionalActors(ready);
        }

        internal SimPosition EmbedInitialPosition(int slot) => InitialPartyPosition(slot);

        /// <summary>把子段落排進父時間軸：offset 為子段落零點相對父零點的秒數，preludeLead 為開場前置動作提前的秒數。</summary>
        internal void EmbedInto(SimTimeline timeline, U7aPreset parent, double offset, double preludeLead)
        {
            Origin = parent.Origin + offset;
            // 繁中服分支（重播跳轉）：重播從本段裡的段落接續時，補上起點之前的節點留下的狀態（例如全程裡的 P1 完整）。
            if (SeekCut > 0)
                PrepareReplaySeek(ReplayPlayback.Current.StartSegment);
            // 繁中服分支（重播跳轉）：本段的節點（含前置動作）包上段落閘門，執行時標記目前段落；
            // 重播從之後的段落接續時，整段不執行（SegmentGate）。一般模擬時閘門不略過任何節點，順序與時間不變。
            // 前置動作本身用 ScheduleAtOrNow 排程；起點早於父時間軸零點時直接排入。
            if (offset - preludeLead < 0)
                SegmentGate.Run(Segment, BeforeMainTimeline);
            else
                timeline.At(offset - preludeLead, SegmentGate.Wrap(new SimTimeline().At(0, BeforeMainTimeline, Name + "：前置動作"), Segment));
            timeline.At(offset, SegmentGate.Wrap(BuildExercise(), Segment));
        }

        internal void EmbedStop()
        {
            // 串接時已經排進時間軸、還沒執行的節點不再執行（見 Guard）。
            _embedCancelled = true;
            OnStop();
            // 繁中服分支：子段落收尾時清掉自己的標記（例如換階段時時間結晶還沒回返），放回示範替身的攻擊 1。
            RestoreStandInMark();
        }

        /// <summary>串接時採用使用者單獨練習本預設時存下的選項（職能與示範模式仍以父預設為準）。</summary>
        /// <param name="adjust">在讀入存下的選項之後、準備本段之前執行，用來改掉部分選項（例如全程的攻略方式）。</param>
        internal void EmbedWithSavedOptions(U7aPreset parent, Action adjust = null)
        {
            AdoptRuntime(parent);
            LoadSavedOptions();
            adjust?.Invoke();
            Embed(parent);
        }

        /// <summary>作為整個階段串接時，從本預設的零點算起到這個階段結束的秒數；不支援整階段串接的預設為 0。</summary>
        internal virtual double EmbedDuration => 0;
        /// <summary>整場串接時，下一個階段的零點相對本階段零點的秒數（依公開時間軸的階段間隔；沒有資料的階段用自訂的間隔）。</summary>
        internal virtual double EmbedNextPhaseAt => EmbedDuration + 6;
        /// <summary>整場串接時，本預設的零點前需要多少秒的開場動作。單獨執行時的等待（讓實體就定位）串接時不需要的階段可以覆寫成 0。</summary>
        internal virtual double EmbedLeadIn => OpeningLeadIn - OpeningAdvance;

        /// <summary>
        /// 把整個階段當成子段落，在父時間軸進行到一半時才開始（整場串接用）：
        /// 生成這個階段的首領與機制實體，就緒後照單獨執行時的順序開場。started 在零點決定後呼叫。
        /// originAt 是希望的零點（排程器的絕對秒數）；實體來不及就緒時零點順延。
        /// </summary>
        internal void EmbedPhase(U7aPreset parent, Action started, double originAt = 0)
        {
            // 先採用使用者單獨練習本預設時存下的選項，再由 Embed 把職能與示範模式改回父預設的值。
            AdoptRuntime(parent);
            LoadSavedOptions();
            Embed(parent);
            PrepareBosses(actor =>
            {
                Boss = actor;
                // 繁中服分支：串接時下一個階段的首領在上一個階段結束後先生成，生成時預設在場中、可以選中。
                // 實戰（FF Logs）首領要到該階段開始才出現、到各階段自己排的時間才可以選中，
                // 所以生成後先隱藏並設為不可選中，到階段的零點才顯示 TransitionRevealed 裡的實體；可選中的時間由各階段自己安排。
                ConcealForTransition();
                PrepareAdditionalActors(() => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, originAt - EmbedLeadIn), () =>
                {
                    // 與單獨執行時的 BeginExercise 相同，只是不重設父預設的時間軸與電網檢查。
                    // 繁中服分支（重播跳轉）：重播從本階段裡的段落接續時，零點往前平移 seekCut 秒，
                    // 起點之前的節點不執行，起點之前留下的狀態由 PrepareReplaySeek 補上。一般模擬時 seekCut 為 0。
                    var seekCut = ReplaySeekCut(Segment);
                    Origin = Scheduler.ElapsedSeconds + EmbedLeadIn - seekCut;
                    Scene.SetCombatTarget(IsP4 ? Scene.Shiva : Boss);
                    if (seekCut > 0)
                        PrepareReplaySeek(ReplayPlayback.Current.StartSegment);
                    SegmentGate.Run(Segment, BeforeMainTimeline);
                    foreach (var shown in TransitionRevealed())
                        if (shown != null && shown.IsActive)
                        {
                            // 轉場演出已經在零點前讓首領出場的話（P4→P5 的潘多拉）什麼都不做，免得打斷還在播的動作（2026-12-30）。
                            if (RevealedByTransition)
                                continue;
                            shown.EnableDraw();
                            // 繁中服分支（2026-12-15，轉場演出）：換階段時首領出場播 7747（warp_end）〔推論，同原作者冰巫女重新出現的做法〕。
                            Play(shown, TransitionData.AppearTimeline);
                        }
                    var exercise = FilterForReplaySeek(SegmentGate.Wrap(BuildExercise(), Segment), Segment, out _);
                    Scheduler.PlayAt(Guard(exercise, () => !_embedCancelled), Origin, Scheduler.ElapsedSeconds);
                    started?.Invoke();
                }, Name + "：階段開始"));
            });
        }

        /// <summary>
        /// 整場串接時，轉場演出已經在零點前把本階段的首領顯示出來（繁中服分支，2026-12-15：P4→P5 的潘多拉，見 全程.PlayP4ToP5）。
        /// 為 true 時零點不再顯示、也不播出場動作。
        /// </summary>
        internal bool RevealedByTransition { get; set; }

        /// <summary>整場串接時，本階段開始的那一刻要顯示的實體（其餘由本階段自己顯示）。預設是主首領。</summary>
        protected virtual IEnumerable<SimActor> TransitionRevealed()
        {
            yield return Boss;
        }

        /// <summary>
        /// 首領一開始停在場外（繁中服分支，使用者要求 2026-12-13，見 Scene.ParkedPosition）：PrepareBosses 以停放方式生成，
        /// BeforeMainTimeline 把首領移到出場位置，之後顯示 TransitionRevealed 裡的實體；可選中的時間由各階段自己安排。
        /// 只用於從階段開頭開始的「階段完整」預設；只練單一機制的預設從戰鬥中途開始，首領照舊在場上。
        /// </summary>
        protected virtual bool ParksBosses => false;

        private void ConcealForTransition()
        {
            foreach (var actor in new[] { Boss, Scene.Shiva, Scene.Oracle, Scene.Pandora, Scene.Wyrm }.Distinct())
            {
                if (actor == null || !actor.IsActive)
                    continue;
                actor.SetTargetable(false);
                actor.Entity.DisableDraw();
            }
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            PrepareExercise();
            timeline.At(0, () => PrepareParty(PrepareScene), "準備模擬小隊和場景");
        }

        protected virtual void PrepareExercise()
        {
        }

        protected abstract SimTimeline BuildExercise();
        protected virtual SimPosition InitialPartyPosition(int slot) => Spot(Center, 5);
        protected virtual void PrepareAdditionalActors(Action ready) => ready();
        protected virtual void BeforeMainTimeline()
        {
        }

        private void PrepareScene()
        {
            PlaceParty(InitialPartyPosition);

            var actorReady = SimScene.WhenAllActorsReady(_helperCount + 1, () =>
                PrepareAdditionalActors(() => Scheduler.ScheduleAfter(2, BeginExercise, "場景就緒後開始機制")));
            PrepareBosses(actor =>
            {
                Boss = actor;
                actorReady();
            });
            Scene.SpawnHelpers(_helperCount, new Vector3(Center, 0), actorReady, HelperNameId);
        }

        /// <summary>准备本段开场的首领。所需实体全部就绪后，将主首领交给 ready。</summary>
        protected abstract void PrepareBosses(Action<SimActor> ready);

        /// <summary>
        /// 重播從段落接續時（最上層預設），零點前等待的秒數（繁中服分支，重播跳轉）。
        /// 預設和單獨執行相同；開場倒數會拉長等待的預設覆寫成不含倒數的秒數。
        /// </summary>
        protected virtual double ReplaySeekLeadIn => OpeningLeadIn;

        /// <summary>重播從本預設的段落接續時，本預設時間軸被切掉的秒數；一般模擬與從頭重播為 0（繁中服分支，重播跳轉）。</summary>
        protected virtual double SeekCut => ReplaySeekCut(Segment);

        private void BeginExercise()
        {
            // 繁中服分支（重播跳轉）：重播從段落接續時零點往前平移 seekCut 秒（見 SimPresetBase.ReplaySeekCut），
            // 起點之前的節點不執行（FilterForReplaySeek），留下的狀態由 PrepareReplaySeek 補上。一般模擬時 seekCut 為 0，行為不變。
            var seekCut = SeekCut;
            BeginTimeline((IsReplaySeek ? ReplaySeekLeadIn : OpeningLeadIn) - OpeningAdvance - seekCut);
            Scene.SetCombatTarget(IsP4 ? Scene.Shiva : Boss);
            if (IsP4)
                Scene.PlayMapEffect(0x2E, 2);
            if (!IsSolo)
                Poll(0.1, CheckArena, "電網檢查");
            RestoreReplayEnmity();
            // 繁中服分支（2026-12-16，使用者回報選了食物沒有進食圖示）：依輸出扣血的屬性換算與進食圖示在開場就做，
            // 不等第一個要扣血的目標出現（P2-4 要等光水晶、整場要等首領可選中）。
            PreparePracticeStats();
            if (seekCut > 0)
                PrepareReplaySeek(ReplayPlayback.Current.StartSegment);
            BeforeMainTimeline();
            // 繁中服分支：停放的首領在 BeforeMainTimeline 移到出場位置後才顯示（整場串接時由 EmbedPhase 顯示）。
            if (ParksBosses)
                foreach (var shown in TransitionRevealed())
                    if (shown != null && shown.IsActive)
                        shown.EnableDraw();
            var exercise = FilterForReplaySeek(BuildExercise(), seekCut);
            // 繁中服分支（2026-12-19，使用者回報 P4-2 連續練習第一輪演完後遲遲沒有開始第二輪）：
            // 連續練習要等「這一輪已完成」（NotifyExerciseCompleted）才開始下一輪，但單一機制的預設大多演完不會呼叫 Complete()。
            // 自己不呼叫 Complete() 的預設，在最後一個節點後 AutoCompleteDelay 秒自動通知完成（中途失敗時模擬已終止，不會執行到這裡）。
            if (!CompletesItself)
            {
                var nodes = exercise.Snapshot();
                var end = nodes.Length == 0 ? 0 : nodes.Max(node => node.Seconds);
                exercise.At(end + AutoCompleteDelay, () =>
                {
                    if (!_complete)
                        Complete();
                }, "本輪演完，通知完成");
            }
            EnterCombatUnlessCountingDown();
            PlayFromOrigin(exercise);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：預設自己在流程結束時呼叫 <see cref="Complete"/>（首領倒下、過本演出等，可能比最後一個節點晚）時覆寫成 true，
        /// 基底就不在時間軸結束後自動通知完成。
        /// </summary>
        protected virtual bool CompletesItself => false;

        /// <summary>繁中服分支（2026-12-19）：最後一個節點後多等幾秒才自動通知完成，讓排在節點之後的判定與演出先結束〔自訂〕。</summary>
        private const double AutoCompleteDelay = 2;

        /// <summary>
        /// 繁中服分支：重播從段落開始時，照紀錄還原首領當時的仇恨順序（原本每段開場都是 MT 第一）。
        /// 開場動作（罪壤斷前的普攻、P1-5 零點鎖定死刑目標）要用還原後的仇恨，所以在 BeforeMainTimeline 之前呼叫。
        /// 紀錄只有順序，沒有數值，換算的百分比〔自訂〕（見 ReplayEnmity.Percentages）。
        /// 找不到順序時不還原（舊的重播檔沒有仇恨變化），但仍打開 KeepEnmity，開場沿用預設表（MT 第一），行為和舊版一致。
        /// </summary>
        private void RestoreReplayEnmity()
        {
            var playback = ReplayPlayback.Current;
            if (Embedded || playback?.StartSegment == null)
                return;
            Scene.KeepEnmity = true;
            var origin = playback.StartSegment.RecordedOrigin;
            foreach (var enemy in ReplayEnemies.ToList())
            {
                if (enemy == null || !enemy.IsActive)
                    continue;
                // 開場處理過的首領之後不再還原（不論有沒有找到紀錄的順序）。
                _enmityRestored.MarkRestored(enemy);
                RestoreEnemyEnmity(playback, enemy, origin);
            }
            // 繁中服分支：安全網。段落開始時還不在場的首領，第一次被 Scene.SetTankTarget 指定時照當時的紀錄時間補還原一次。
            // 繁中服分支（重播跳轉）：最上層預設從段落接續、播到紀錄結束時，之後階段的首領在中途才生成（例如全程的下一個階段），
            // 第一次被指定為坦克目標時由這裡照當時的紀錄時間還原。
            Scene.TankTargetSet += boss =>
            {
                var live = ReplayPlayback.Current;
                if (!_enmityRestored.NeedsRestoreWhenTargeted(boss, live != null, boss != null && boss.IsActive))
                    return;
                if (!RestoreEnemyEnmity(live, boss, live.RecordedNow))
                    return;
                try
                {
                    // 仇恨順序變了，首領的網路目標要跟著一仇（SetTankTarget 設定網路目標在還原之前）。
                    boss.Entity.SetNetworkTarget((boss.GetPartyEnmityOrder().FirstOrDefault() ?? Scene.Party[0]).Entity);
                }
                catch (Exception error)
                {
                    _host.LogWarning("重播：還原仇恨後更新首領目標失敗：" + error.Message);
                }
            };
        }

        private readonly ReplayEnmityRestoreSet _enmityRestored = new ReplayEnmityRestoreSet();

        /// <summary>照紀錄在 t 秒（紀錄時間）的仇恨順序還原一隻首領；換算與配對條件見 <see cref="RestoreReplayEnmity"/>。</summary>
        private bool RestoreEnemyEnmity(ReplayPlayback playback, SimActor enemy, double t)
        {
            try
            {
                // 和 ReplayDriver.DriveEnemy 同樣的配對條件，兩邊配到同一個參照。
                var reference = playback.Enemies.Match(enemy.Entity.Id, enemy.BNpcBaseId, enemy.BNpcNameId,
                    candidate => (playback.Track.EnemyLastSeen(candidate) ?? double.NegativeInfinity) >= t - 1);
                if (reference == null)
                    return false;
                var order = ReplayEnmity.OrderAt(playback.Record, reference, t);
                if (order == null)
                    return false;
                var percentages = ReplayEnmity.Percentages(order, Scene.Party.Count);
                // 繁中服分支：紀錄的順序裡沒有任何有效的隊員參照時，換算結果全為 0，套用會把仇恨清空；保留原本的仇恨表。
                if (percentages.All(value => value == 0))
                {
                    _host.LogSim("重播：紀錄的仇恨順序沒有可對應的隊員，保留原本的仇恨表（" + reference + "）。");
                    return false;
                }
                Scene.EntityManager.SetPartyEnmity(enemy, false, percentages);
                _host.LogSim("重播：還原仇恨順序 " + string.Join("、", order) + "（" + reference + "）。");
                return true;
            }
            catch (Exception error)
            {
                _host.LogWarning("重播：還原仇恨失敗：" + error.Message);
                return false;
            }
        }

        protected static SimPosition Spot(Vector2 position, float radius = 0.8f) => SimPosition.Ellipse(position, radius);

        /// <summary>已陣亡的隊員不受走位指揮（繁中服分支新增）。</summary>
        protected internal override bool CanDirect(int slot) => IsAlive(slot);

        // ── 陣亡隊員的處理（繁中服分支新增，依使用者說明：首領的機制不會對已陣亡的人使用）──

        /// <summary>隊員是否還活著（在場且血量不為零）。</summary>
        protected internal bool IsAlive(int slot)
            => slot >= 0 && slot < Scene.Party.Count && Scene.Party[slot].IsActive && Scene.Party[slot].Entity.Hp != 0;

        /// <summary>目前還活著的隊員，用於全體攻擊的命中名單。</summary>
        protected IEnumerable<SimActor> AliveParty => Scene.Party.Where(actor => actor.IsActive && actor.Entity.Hp != 0);

        /// <summary>
        /// 點名在開場就隨機決定好；輪到這個機制時原定目標若已陣亡，從還活著、符合條件的人裡隨機改選一位。
        /// 沒有人可選時回傳 -1，呼叫端應取消這個點名。
        /// </summary>
        protected internal int RetargetIfDead(int slot, Func<int, bool> eligible = null)
        {
            if (IsAlive(slot))
                return slot;

            var candidates = Enumerable.Range(0, Scene.Party.Count)
                .Where(candidate => IsAlive(candidate) && (eligible == null || eligible(candidate))).ToArray();
            var chosen = candidates.Length == 0 ? -1 : candidates[Random.Next(candidates.Length)];
            _host.LogSim(chosen < 0
                ? $"原定點名的 {Roles[slot]} 已陣亡，沒有其他人可以改選，取消這個點名。"
                : $"原定點名的 {Roles[slot]} 已陣亡，改為點名 {Roles[chosen]}。");
            return chosen;
        }

        /// <summary>找出身上帶有指定狀態、而且還活著的隊員；沒有時回傳 -1。陣亡者身上的狀態視為已消失。</summary>
        protected internal int FindAliveWithStatus(StatusId status)
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                if (IsAlive(slot) && Scene.Party[slot].Entity.HasStatus(status))
                    return slot;

            return -1;
        }

        protected void Status(int slot, StatusId status, float seconds, ushort param = 0)
        {
            // 已陣亡的人不會被附加機制狀態。
            if (IsAlive(slot))
                Scene.Party[slot].SetStatus(status, seconds, param, Boss);
        }

        protected void ClearStatus(int slot, StatusId status) => Scene.Party[slot].RemoveStatus(status);

        protected new void Icon(int slot, uint icon)
        {
            // 已陣亡的人不會被點名。
            if (IsAlive(slot))
                Scene.Party[slot].ActorControl(ActorControlCategory.TargetIcon, icon, Scene.Party[slot].Id);
        }

        protected void ApplyDelayedDarkWater(int slot, float duration, float markerDuration)
        {
            Status(slot, StatusId.延迟咏唱黑暗狂水, duration);
            // 无名状态的循环特效在最终分摊头标出现前显示延迟水。
            Status(slot, StatusId.黑暗狂水_头标, markerDuration);
        }

        protected void ShowDarkWaterStackMarker(int slot)
        {
            ClearStatus(slot, StatusId.黑暗狂水_头标);
            Icon(slot, 184);
        }

        protected void MarkPartyMember(int slot, MarkerType markType)
        {
            // 写入前登记标记，调用失败后仍可在停止时清除。
            if (_partyMarks.Count == 0)
                _partyMarksWorld = _host.WorldGeneration;
            _partyMarks.Add(markType);
            Scene.Mark(markType, Scene.Party[slot]);
        }

        protected void ClearPartyMarks()
        {
            if (_partyMarksWorld != _host.WorldGeneration)
            {
                _partyMarks.Clear();
                return;
            }

            var failures = new List<Exception>();
            foreach (var markType in _partyMarks.ToArray())
                try
                {
                    Scene.ClearMark(markType);
                    _partyMarks.Remove(markType);
                }
                catch (Exception ex)
                {
                    failures.Add(ex);
                }
            if (failures.Count != 0)
                throw new AggregateException("清除小隊頭標失敗。", failures);
        }

        protected internal AreaCheck Avoid(string name, ActionId action, Vector2 center, int? helper = null, ActionArea? area = null, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => new AreaCheck(name, area ?? ActionArea.FromAction(action), center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result =>
                {
                    if (helper.HasValue)
                        Scene.PointEffect(helper.Value, action, center, heading, result.HitActors);
                    else
                        Scene.Dummy(new Vector3(center, 0), heading,
                            actor => actor.ExecuteActionEffectAt(action, new Vector3(center, 0), heading, hitTargets: result.HitActors));
                },
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(p => p.Slot))
                    .WithAttribution(result.Participants.Select(p => p.Slot)), result)
            };

        // 繁中服分支（2026-12-15，Task 5）：DarkWaterStack、Stack、WithStackEffects 加上 incomingSource（首領傷害的出招首領，見 IncomingHit 的 source）。
        // P4 有冰巫女與暗之巫女兩個首領，暗之巫女的招式要讀她身上的雪仇等；沒給時（其他階段）照舊用該階段的主要首領，行為不變。
        // 繁中服分支（2026-12-23，使用者決定只改 P3）：resolvesOnDead＝被點名的人陣亡後，水照樣在他倒下的位置結算。
        // 〔記錄檔〕使用者的 ACT 記錄檔：忍者陣亡 0.6 秒後他的水照樣結算，只打到旁邊的騎士。其他階段沒有證據，照舊不發生。
        protected AreaCheck DarkWaterStack(string name, int target, IEnumerable<int> expected, SimActor incomingSource = null, bool resolvesOnDead = false)
        {
            var stack = 黑暗狂水.CreateStack(Scene, name, target, expected);
            stack.ResolvesOnDeadCenter = resolvesOnDead;
            return WithStackEffects(stack, ActionId.黑暗狂水_分摊, target, expected, incomingSource);
        }

        protected internal AreaCheck Stack(string name, int target, int minimum, IEnumerable<int> expected, ActionId action, SimActor incomingSource = null)
            => WithStackEffects(new AreaCheck(name, ActionArea.FromAction(action), centerSlot: target)
            {
                MinPlayers = minimum
            }, action, target, expected, incomingSource);

        private AreaCheck WithStackEffects(AreaCheck stack, ActionId action, int target, IEnumerable<int> expected, SimActor incomingSource = null)
        {
            stack.FailureSeverity = MechanicFailureSeverity.Warning;
            stack.Visual = result =>
            {
                // 陣亡的人不能當招式的目標，改在他倒下的位置播（只有 ResolvesOnDeadCenter 的分攤會走到這裡）。
                if (IsAlive(target))
                    Scene.TargetEffect(action, target, result.HitActors);
                else
                    Scene.GroundEffect(target, action, result.Center, result.HitActors);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事；資料裡沒有的招式（其他階段）不做事。
                IncomingHit(action, result.HitActors, incomingSource);
                // 其他分攤在啟用失誤致死時由 Report 統一附加刻印。
                if (action == ActionId.黑暗狂水_分摊 || action == ActionId.黑暗神圣)
                    死亡刻印.ApplyIfUnderfilled(result, stack.RequiredPlayers ?? stack.MinPlayers.Value, Boss);
            };
            stack.Failed = result => Report(result.DescribeFailure(stack.Name, expected, target)
                .WithAttribution(Responsible(result, expected, target), target == Self ? "可能是自身站歪了" : null), result);
            return ProtectCrystal(stack, target);
        }

        protected internal AreaCheck Spread(string name, int target, ActionId action = ActionId.暗炎喷发_结算, bool protectCrystal = true, ActionArea? area = null)
        {
            var mechanic = new AreaCheck(name, area ?? ActionArea.FromAction(action), centerSlot: target)
            {
                MaxPlayers = 1,
                Visual = result =>
                {
                    Scene.TargetEffect(action, target, result.HitActors);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事；資料裡沒有的招式（其他階段）不做事。
                    IncomingHit(action, result.HitActors);
                },
                Failed = result => Report(result.DescribeFailure(name, new[] { target }, target)
                    .WithAttribution(Responsible(result, new[] { target }, target), "可能是自身站歪了"), result)
            };
            return protectCrystal ? ProtectCrystal(mechanic, target) : mechanic;
        }

        private int[] Responsible(CheckResult result, IEnumerable<int> expected, int target)
            => target == Self || expected.Contains(Self) != result.Participants.Any(p => p.Slot == Self)
                ? new[] { Self } : Array.Empty<int>();

        protected AreaCheck ProtectCrystal(AreaCheck mechanic, int target)
            => Scene.Crystal?.Protect(mechanic, target, Self, Report) ?? mechanic;

        protected static bool FacingGaze(SimActor actor, Vector2 position, Vector2 source)
            => ActionArea.Cone(100, 90).Contains(source, position, actor.JudgementHeading);

        protected static Vector2 JumpLanding(SimActor actor, Vector2 target)
        {
            actor.Pos.MoveTowards(target, actor.Entity.HitboxRadius, out var landing);
            return landing;
        }

        protected void ResolveSpiritTaker(SimActor source)
        {
            var hit = new 碎灵一击(Scene, Self, Random);
            var target = hit.Target;
            var landing = JumpLanding(source, target.Position);
            var heading = (float)source.Pos.HeadingTo(target.Position);
            var mechanic = Spread(碎灵一击.Name, target.Slot, ActionId.碎灵一击_结算, protectCrystal: false, area: hit.Area);
            mechanic.Started = _ =>
            {
                source.ActorMove(source.Entity.Pos3D, heading, 0);
                source.ExecuteActionEffect(ActionId.碎灵一击_结算, target.Actor, heading);
                Scheduler.ScheduleRelativeToNode(0.716, () =>
                {
                    if (source.IsActive)
                        source.ActorMove(new Vector3(landing, 0), heading, 0);
                }, "碎靈一擊落點同步", finishOnMechanicFailure: true);
            };
            var knockback = hit.KnockbackFrom(target.Position);
            mechanic.Visual = result =>
            {
                knockback(result);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。這裡的 Visual 取代了 Spread 內建的那一份，所以要自己呼叫。〔FF Logs〕碎靈一擊（結算）40289。
                // 首領方的減傷讀 source（P3、P4 都是暗之巫女；P4 有兩個首領，不能用該階段的主要首領冰巫女）。
                IncomingHit(ActionId.碎灵一击_结算, result.HitActors, source);
            };
            hit.Resolve(ProtectCrystal(mechanic, target.Slot));
        }

        private bool CheckArena()
        {
            if (_complete)
                return false;
            var outside = Enumerable.Range(0, Scene.Party.Count).Where(i => Vector2.DistanceSquared(Scene.Party[i].JudgementPosition, Center) > 400).ToArray();
            if (DeathOnFailure)
            {
                // 碰到場外電網的人陣亡，模擬繼續；已陣亡的不重複處理。
                var alive = outside.Where(slot => Scene.Party[slot].IsActive && Scene.Party[slot].Entity.Hp != 0).ToArray();
                foreach (var slot in alive)
                    Report(MechanicError.Boundary("電網", slot));
                Kill(alive);
            }
            else
            {
                foreach (var slot in outside)
                    Report(MechanicError.Boundary("電網", slot));
                if (outside.Length != 0)
                    throw new SimMechanicFailedException("電網", "有人觸碰了場外電網。", alreadyReported: true);
            }
            return true;
        }

        // 本機角色若仍倒地，由 SimSession 在每輪結束時統一恢復。
        protected override void OnStop() => ClearPartyMarks();

        /// <summary>
        /// 繁中服分支：在讀條對象頭上顯示死刑等頭上標記（Lockon 表的列編號，見 HeadMarkerData）。
        /// 〔FF Logs〕讀條開始的同一刻標在讀條對象身上。對象為 null、不在場、已陣亡、表查不到或特效失敗時只記警告或略過，不中斷模擬。
        /// </summary>
        protected void ShowHeadMarker(SimActor target, uint lockonRow)
        {
            if (target == null || !target.IsActive || target.Entity.Hp == 0)
                return;
            try
            {
                var name = GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Lockon>().GetRow(lockonRow).IconName.ToString();
                if (string.IsNullOrEmpty(name))
                {
                    _host.LogWarning($"頭上標記 {lockonRow} 在 Lockon 表沒有特效名稱，已略過。");
                    return;
                }
                VfxManager.ShowLockOn(target.Address, name);
            }
            catch (Exception error)
            {
                _host.LogWarning($"頭上標記 {lockonRow} 顯示失敗：{error.Message}");
            }
        }

        protected void MarkOffender(int slot)
        {
            _failedSelf |= slot == Self;
            if (_marked.Add(slot))
                VfxManager.ShowLockOn(Scene.Party[slot].Address, "m0489trg_b0c");
        }

        internal new void Report(MechanicError error, CheckResult result = null)
        {
            foreach (var slot in error.Offenders)
                MarkOffender(slot);
            var message = FormattableString.Invariant($"[{_preset.Name}] {Now:0.000} 秒：") + error.Format(Self, s => Roles[s]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            if (result != null)
                result.FailureReported = true;
            if (DeathOnFailure && result != null && !result.Success)
                ApplyFailurePenalty(error, result);
        }

        /// <summary>
        /// 失誤的懲罰（繁中服分支新增，規則依使用者說明）：
        /// 致命失誤——吃到的人與造成失誤的人陣亡；
        /// 分攤類（要求兩人以上）人數不足——參與者附加死亡刻印（繁中服客戶端顯示為破滅刻印），第二層陣亡，不附加傷害降低；
        /// 分攤類人數足夠但名單不符——只提示，不處罰；
        /// 單體類的非致命失誤——吃到的人附加傷害降低。
        /// </summary>
        private void ApplyFailurePenalty(MechanicError error, CheckResult result)
        {
            // 規則本身在 Simulation/Mechanics/FailurePenalty.cs（有單元測試），這裡只負責執行。
            switch (FailurePenalty.Decide(result.Success, result.Skipped, result.FailureSeverity == MechanicFailureSeverity.Fatal,
                result.MinimumPlayers, result.Participants.Count))
            {
                case PenaltyKind.Death:
                    Kill(result.Participants.Select(member => member.Slot).Concat(error.Offenders).Distinct());
                    result.ContinueAfterFatal = true;
                    break;
                case PenaltyKind.MortalityMark:
                    死亡刻印.ApplyIfUnderfilled(result, result.MinimumPlayers.Value, Boss);
                    break;
                case PenaltyKind.DamageDown:
                    if (Boss != null)
                        ApplyDamageDown(result.Participants.Select(member => member.Slot)
                            .Where(slot => Scene.Party[slot].IsActive && Scene.Party[slot].Entity.Hp != 0), Boss);
                    break;
            }

            // 刻印疊到第二層的人（包含原作者在演出回呼裡附加的）在這裡統一陣亡。
            if (result.PenaltyDeaths.Count != 0)
                Kill(result.PenaltyDeaths.ToArray());
        }

        /// <summary>
        /// 致命失誤時讓吃到傷害或造成失誤的人陣亡，模擬繼續進行；全員陣亡才結束（繁中服移植新增，依使用者要求）。
        /// 設為 false 時恢復原作者的行為：致命失誤直接中斷模擬並保留現場。
        /// </summary>
        // 繁中服分支（模擬重播）：重播時用紀錄當時的設定。
        internal static bool DeathOnFailure => Simulant.SimReplay.ReplayPlayback.Current?.DeathOnFailure
            ?? PluginHost.Instance?.Configuration.DeathOnFailure ?? true;
        private bool _wipeScheduled;
        // 串接執行時各段共用最外層的全滅旗標，全滅只結束一次。
        private U7aPreset _root;

        /// <summary>繁中服分支（模擬重播）：從段落開始時，紀錄裡已陣亡的隊員走同一套陣亡處理（清狀態、全滅檢查）。</summary>
        internal override void ReplayRestoreDeath(int slot) => Kill(new[] { slot });

        /// <summary>
        /// 繁中服分支（模擬重播）：依輸出扣血由最上層決定（DamageActive），從段落開始時照紀錄最上層的值。
        /// 繁中服分支（2026-12-15）：首領傷害（IncomingActive）同樣由最上層決定，一起照紀錄最上層的值。
        /// </summary>
        internal override IEnumerable<string> RootGovernedOptions => new[] { nameof(DamageMode), nameof(Food), nameof(IncomingMode) };

        internal void Kill(IEnumerable<int> slots)
        {
            foreach (var slot in slots)
            {
                if (slot < 0 || slot >= Scene.Party.Count)
                    continue;
                var actor = Scene.Party[slot];
                if (!actor.IsActive || actor.Entity.Hp == 0)
                    continue;
                actor.TakeDamage(actor.Entity.Hp);
                // 死亡會清掉身上的狀態（繁中服分支 2026-12-12，使用者說明）：被復活後不會留著傷害降低、易傷等。
                try
                {
                    Scene.EntityManager.ClearStatusesOnDeath(actor);
                }
                catch (Exception error)
                {
                    _host.LogWarning($"{Roles[slot]} 陣亡時清除狀態失敗：{error.Message}");
                }
                var isMe = slot == Self && !IsDemo;
                var notice = $"{Roles[slot]} 陣亡。" + (isMe ? "（你已陣亡，模擬會繼續進行，可按「停止模擬」結束。）" : string.Empty);
                _host.LogSim(notice);
                if (isMe)
                    GameChat.SendEcho("【你已陣亡】模擬會繼續進行，可按「停止模擬」結束或重新開始。", playSound: true);
            }

            var root = _root ?? this;
            if (root._wipeScheduled || Scene.Party.Any(actor => actor.IsActive && actor.Entity.Hp != 0))
                return;
            root._wipeScheduled = true;
            Scheduler.ScheduleAfter(1.5, () => throw new SimMechanicFailedException("全滅", "全員陣亡。"), "全員陣亡，結束模擬");
        }

        protected new void Complete()
        {
            if (Embedded)
                return;

            _complete = true;
            if (!_failedSelf)
                VfxManager.ShowLockOn(Scene.Party[Self].Address, "m0489trg_a0c");
            _host.LogSim("本輪機制已結束。");
            NotifyExerciseCompleted();
        }

        internal static void CastFrom(SimActor actor, ActionId action, float duration, float? heading = null, Vector2? ground = null)
            => actor.Cast(action, target: ground.HasValue ? null : actor, castTime: duration, omenHeading: heading,
                omenPosition: ground.HasValue ? new Vector3(ground.Value, 0) : (Vector3?)null, executeOnFinish: false);

        /// <summary>
        /// 讀條後由施放者本人出招（繁中服分支，2026-12-15，讀條後的停頓）。〔FF Logs〕看得到的施放者讀條條結束後約 0.28 秒都會自己放這一招
        /// （播放招式本身的結束動作）；預設的判定另外由輔助角色或其他節點處理時，用這個方法補上本人出招。
        /// 讀條被取消、或施放者已經做了別的動作時不補（見 CastPoseHold.ShouldPlaySelfEffect）。
        /// </summary>
        protected void CastFromWithSelfEffect(SimActor actor, ActionId action, float castBar, float? heading = null)
        {
            CastFrom(actor, action, castBar, heading);
            Scheduler.ScheduleAfter(castBar + CastPoseHold.SelfEffectAfterBar, () =>
            {
                if (actor.IsActive && actor.IsHoldingCastPose((uint)action))
                    actor.ExecuteActionEffect((uint)action, actor, heading, null, 1, 0.6f);
            }, $"技能 {(uint)action} 施放者本人出招");
        }

        protected static void Play(SimActor actor, uint timeline) => actor.ActorControl(ActorControlCategory.PlayActionTimeline, timeline);
        internal static void Voice(SimActor actor, uint voice) => actor.ActorControl(ActorControlCategory.PlayVoiceLine, voice);
        /// <summary>設定開場仇恨，並讓首領平常面向仇恨第一位（繁中服移植新增，依使用者說明；需要固定方向的機制自行暫時鎖定）。</summary>
        protected void FaceTopEnmity(SimActor boss)
        {
            Scene.SetTankTarget(boss);
            boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        internal void RefreshStatus(CheckResult result, StatusId id, float duration, SimActor source, double delay = 0)
        {
            void Apply()
            {
                foreach (var member in result.Participants)
                    RefreshStatus(member.Slot, id, duration, source);
            }

            if (delay > 0)
                Scheduler.ScheduleRelativeToNode(delay, Apply, "結算機制狀態", finishOnMechanicFailure: true);
            else
                Apply();
        }

        internal void RefreshStatus(int slot, StatusId id, float duration, SimActor source, ushort param = 0)
        {
            if (!IsAlive(slot))
                return;

            ClearStatus(slot, id);
            Scene.Party[slot].SetStatus(id, duration, param, source ?? Scene.Party[slot]);
        }

        // 大爆炸、曝露光都是全場處罰。踩滿但帶易傷等其他錯誤仍交給原判定。
        internal void ReportTowerFailure(MechanicError error, CheckResult result, SimActor source)
        {
            if (!DeathOnFailure || !FruFailureRules.TowerExplodes(result.MinimumPlayers, result.Participants.Count))
            {
                Report(error, result);
                return;
            }

            Report(error);
            result.FailureReported = true;
            result.ContinueAfterFatal = true;
            ApplyDamageDown(result.Snapshot.Members.Select(member => member.Slot).Where(IsAlive), source);
        }

        protected void ApplyDamageDown(IEnumerable<int> hit, SimActor source)
        {
            foreach (var slot in hit)
                RefreshStatus(slot, DamageDown, FruFailureRules.PenaltySeconds, source, 0xA6);
        }

        /// <summary>
        /// 指定目標讀條的結算對象（繁中服分支，使用者說明 2026-12-13）：讀條開始時鎖定的人還活著就打他，即使讀條中途換 T 也一樣；
        /// 他在讀條中陣亡時，改打結算當下仇恨最高、還活著的人（二仇）。原本結算時才重抓一仇，讀條中途挑釁會讓死刑打到挑釁的人。
        /// </summary>
        internal static SimActor LockedCastTarget(SimActor locked, Func<SimActor> currentTop)
            => locked != null && locked.IsActive && locked.Entity.Hp != 0 ? locked : currentTop();

        /// <summary>
        /// P1 連鎖爆印銘刻讀條中換 T 的挑釁時間，以讀條開始為零點（繁中服分支，使用者要求 2026-12-14）。
        /// 〔FF Logs〕九場公開通關紀錄：開場那次有八場在讀條開始後 0.2～2.8 秒由另一位坦克挑釁，第二次有六場在 1.2～2.5 秒挑釁，
        /// 死刑都打在讀條開始時的那位坦克身上。取 1.2 秒：開場那次剛好在第四發扇形（讀條開始後 1.16 秒）之後。
        /// </summary>
        internal const double PowderMarkSwapDelay = 1.2;

        /// <summary>
        /// 讀條中換 T（繁中服分支，使用者要求 2026-12-14）：不是讀條目標的那位坦克挑釁，死刑仍打讀條開始時鎖定的人（見 LockedCastTarget）。
        /// 那位坦克是練習者本人時由練習者自己挑釁，這裡只在日誌提示；示範模式由替身挑釁。
        /// </summary>
        protected void SwapTanksDuringCast(SimActor boss, SimActor castTarget)
        {
            if (boss == null || !boss.IsActive || castTarget == null)
                return;
            for (var slot = 0; slot < 2 && slot < Scene.Party.Count; slot++)
            {
                var tank = Scene.Party[slot];
                if (ReferenceEquals(tank, castTarget) || !tank.IsActive || tank.Entity.Hp == 0)
                    continue;
                if (IsSimulated(slot))
                    Scene.EntityManager.UsePartyEnmityAction(tank, true, boss);
                else
                    _host.LogSim("換 T：死刑讀條中，輪到你挑釁接手首領。");
            }
        }

        /// <summary>
        /// 讓 slot 那位坦克挑釁拿回首領（繁中服分支，使用者要求 2026-12-14：換 T 後 MT 要拿回冰巫女，否則鏡中奇遇會跟著 ST）。
        /// 首領不在場、那人已是一仇或已陣亡時不做事。那人是練習者本人時只在日誌與聊天室提示；
        /// 重播時練習者本人的挑釁由 ReplayDriver 照紀錄重放，所以重播中只寫日誌、不送聊天室提示。
        /// </summary>
        protected void ProvokeBack(SimActor boss, int slot, string hint)
        {
            if (boss == null || !boss.IsActive || slot < 0 || slot >= Scene.Party.Count)
                return;
            var tank = Scene.Party[slot];
            if (!tank.IsActive || tank.Entity.Hp == 0 || ReferenceEquals(boss.GetPartyEnmityOrder().FirstOrDefault(), tank))
                return;
            if (IsSimulated(slot))
            {
                tank.Provoke(boss);
                return;
            }
            _host.LogSim(hint);
            // 繁中服分支：重播中練習者的挑釁由 ReplayDriver 照紀錄重放，提示只寫日誌，不送遊戲內訊息。
            if (ReplayPlayback.Current == null)
                GameChat.SendEcho(hint, playSound: false);
        }

        protected void AttackTopEnmity(ActionId action)
        {
            var target = Boss.GetPartyEnmityOrder().FirstOrDefault();
            if (target != null)
            {
                Boss.ExecuteAutoAttack(action, target, 0.1f);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事；資料裡沒有的招式（其他階段）不做事。
                IncomingHit(action, new[] { target });
            }
        }

        internal AreaCheck HitArea(string name, ActionArea area, Vector2 position, float heading, Action<CheckResult> visual,
            int[] expected, MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
            => new AreaCheck(name, area, position)
            {
                Heading = heading,
                RequiredPlayers = expected.Length,
                FailureSeverity = severity,
                Rule = players => AreaCheck.CheckPartyAssignment(players, expected),
                Visual = visual,
                Failed = result => Report(result.DescribeFailure(name, expected)
                    .WithAttribution(expected.Except(result.Participants.Select(p => p.Slot))
                        .Concat(result.Participants.Select(p => p.Slot).Except(expected))), result)
            };

    }
}
