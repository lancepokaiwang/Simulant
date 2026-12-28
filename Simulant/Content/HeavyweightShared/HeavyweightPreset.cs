using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.HeavyweightShared
{
    /// <summary>被機制打到的後果。</summary>
    internal enum HitPenalty
    {
        /// <summary>直接陣亡。</summary>
        Death,
        /// <summary>附加傷害降低；身上已經有傷害降低時陣亡。</summary>
        DamageDown,
        /// <summary>附加傷害降低，已經有時只重新計時。用在紀錄證實連續被打到也沒有陣亡的機制（規則 5 的例外）。</summary>
        RepeatableDamageDown,
        /// <summary>附加切傷（持續傷害）；身上已經有切傷時陣亡。</summary>
        Bleed
    }

    /// <summary>
    /// 繁中服分支：阿卡狄亞登天鬥祭場零式各層共用的底層。負責開場流程、段落串接、重播跳轉、走位、失誤處罰與場地邊緣。
    /// 各層只要提供首領、場地形狀與機制。做法比照 NecronPreset 與 U7aPreset，差別是沒有依賴特定副本的內容。
    /// </summary>
    internal abstract partial class HeavyweightPreset<TScene> : SimPresetBase<TScene> where TScene : SimScene
    {
        // 零點由 BeginTimeline 與 EmbedInto 設定，走位一律以它計時。小隊由 PrepareParty 非同步生成。
        private protected override bool ClockFollowsSubTimeline => false;

        public sealed override int Level => 100;
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        public override string Author => "Lance Wang";

        /// <summary>技能「傷害降低」，30 秒〔FF Logs〕。</summary>
        protected const ushort DamageDownStatus = 2911;
        protected const float DamageDownSeconds = 30;
        /// <summary>技能「切傷」，15 秒〔FF Logs〕。</summary>
        private const ushort BleedStatus = 2942;
        private const float BleedSeconds = 15;
        // 同時存在的讀條最多約 30 個（乙太流失的扇形、分散與十字）。
        private const int HelperTotal = 40;
        private const double ArenaCheckInterval = 0.1;
        // 傷害地板多久判定一次；實際的間隔與傷害沒有資料〔自訂〕。
        private const double DamageFloorInterval = 3;
        private readonly double[] _nextFloorHit = new double[8];

        private HeavyweightPreset<TScene> _root;
        /// <summary>串接流程的最上層；單獨執行時是自己。跨段落的狀態都記在這裡。</summary>
        protected HeavyweightPreset<TScene> Root => _root ?? this;
        internal bool Embedded => _root != null;
        internal SimActor Boss { get; private set; }

        private int _nextHelper;
        private bool _wipeScheduled;
        private bool _finished;
        /// <summary>本輪已經結束，只剩清場前的幾秒，之後的機制不再判定。</summary>
        protected bool Finished => Root._finished;
        private bool _arenaChanged;

        protected virtual double OpeningLeadIn => 4;
        protected virtual SimPosition InitialPartyPosition(int slot) => Spot(ArenaCenter, 4);

        // ── 各層要提供的內容 ──
        protected abstract Vector2 ArenaCenter { get; }
        protected abstract uint BossNameId { get; }
        protected abstract void SpawnBoss(Action<SimActor> ready);
        /// <summary>位置是否在目前的場地裡，margin 是離邊緣保留的距離。</summary>
        protected abstract bool InArena(Vector2 position, float margin);
        /// <summary>不在安全範圍裡的位置會不會掉下去。傳回 false 代表站在傷害地板上。</summary>
        protected virtual bool Falls(Vector2 position) => true;
        /// <summary>每輪開始時決定隨機結果，串接時在這裡加入各段。</summary>
        protected virtual void PrepareExercise() { }
        /// <summary>生成首領以外的實體，全部就緒後呼叫 ready。只有最上層會執行。</summary>
        protected virtual void PrepareAdditionalActors(Action ready) => ready();
        /// <summary>零點之前的動作：仇恨、場地初始狀態、倒數。只有最上層會執行。</summary>
        protected virtual void SchedulePrelude() { }
        protected abstract SimTimeline BuildExercise();

        // ── 串接 ──
        /// <summary>讓這一段沿用使用者單獨練習時存下的選項，再接到父流程。</summary>
        internal void EmbedWithSavedOptions(HeavyweightPreset<TScene> parent)
        {
            AdoptRuntime(parent);
            LoadSavedOptions();
            // 選項會帶入該段自己的職能與示範設定，再接一次改回父流程的值。
            AdoptRuntime(parent);
            _root = parent.Root;
            PrepareExercise();
        }

        /// <summary>在排進時間軸之前就需要首領的場合（補上段落的起始狀態）。</summary>
        internal void AdoptBoss(HeavyweightPreset<TScene> parent) => Boss = parent.Boss;

        /// <summary>把這一段排進父時間軸，offset 是這一段的零點相對父零點的秒數。</summary>
        internal void EmbedInto(SimTimeline timeline, HeavyweightPreset<TScene> parent, double offset)
        {
            Boss = parent.Boss;
            Origin = parent.Origin + offset;
            timeline.At(offset, SegmentGate.Wrap(BuildExercise(), Segment));
        }

        // ── 開場 ──
        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            PrepareExercise();
            timeline.At(0, () => PrepareParty(PrepareScene), "準備模擬小隊和場景");
        }

        private void PrepareScene()
        {
            Scene.EntityManager.IdleAreaFilter = position => InArena(position, 1.2f);
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (!IsSimulated(slot))
                    continue;
                Scene.Party[slot].Pos = InitialPartyPosition(slot).Sample(OpeningRandom ?? Random);
                Scene.Party[slot].Heading = (float)Math.PI;
            }

            var actorReady = SimScene.WhenAllActorsReady(HelperTotal + 1,
                () => PrepareAdditionalActors(() => Scheduler.ScheduleAfter(2, BeginExercise, "場景就緒後開始機制")));
            SpawnBoss(actor =>
            {
                Boss = actor;
                actorReady();
            });
            Scene.SpawnHelpers(HelperTotal, new Vector3(ArenaCenter, 0), actorReady, BossNameId);
        }

        private void BeginExercise()
        {
            var seekCut = ReplaySeekCut(Segment);
            BeginTimeline((IsReplaySeek ? 4 : OpeningLeadIn) - seekCut);
            Scene.SetCombatTarget(Boss);
            CheckArena();
            SchedulePrelude();
            // 起點是流程的第一段時 seekCut 為 0，一樣要補上該段開始時的場地。
            if (IsReplaySeek && Simulant.SimReplay.ReplayPlayback.Current.StartSegment != null)
                PrepareReplaySeek(Simulant.SimReplay.ReplayPlayback.Current.StartSegment);
            StartCombat(seekCut);
            var timeline = BuildExercise();
            EnterCombatUnlessCountingDown();
            PlayFromOrigin(FilterForReplaySeek(timeline, seekCut));
        }

        protected new void Complete()
        {
            if (Embedded)
                return;
            if (!_finished)
                ReportDamage();
            _finished = true;
            base.Complete();
        }

        // ── 場地 ──
        /// <summary>場地效果改變過後，停止時要重新載入區域才會恢復原狀。</summary>
        internal override bool ReloadZoneAfterStop => Root._arenaChanged;
        protected void MarkArenaChanged() => Root._arenaChanged = true;

        private void CheckArena()
        {
            if (_finished)
                return;
            foreach (var slot in AliveSlots.Where(slot => !Airborne(slot) && !InArena(Scene.Party[slot].JudgementPosition, 0)).ToArray())
            {
                if (Falls(Scene.Party[slot].JudgementPosition))
                    Punish(MechanicError.Boundary("場地邊緣", slot), new[] { slot }, HitPenalty.Death);
                else if (Scheduler.ElapsedSeconds >= _nextFloorHit[slot])
                {
                    _nextFloorHit[slot] = Scheduler.ElapsedSeconds + DamageFloorInterval;
                    Punish(MechanicError.Rule("傷害地板", new[] { slot }, "站在有傷害的地板上").WithAttribution(new[] { slot }),
                        new[] { slot }, HitPenalty.DamageDown);
                }
            }
            Scheduler.ScheduleAfter(ArenaCheckInterval, CheckArena, "場地邊緣檢查");
        }

        // ── 走位 ──
        protected static SimPosition Spot(Vector2 position, float radius = 0.4f) => SimPosition.Ellipse(position, radius);
        protected internal override bool CanDirect(int slot) => IsAlive(slot);

        protected internal bool IsAlive(int slot)
            => slot >= 0 && slot < Scene.Party.Count && Scene.Party[slot].IsActive && Scene.Party[slot].Entity.Hp != 0;
        protected IEnumerable<int> AliveSlots => Enumerable.Range(0, Scene.Party.Count).Where(IsAlive);
        protected SimActor[] AliveParty => AliveSlots.Select(slot => Scene.Party[slot]).ToArray();

        // ── 首領 ──
        protected void SetOpeningEnmity()
        {
            // 不連帶設定攻擊目標，否則開場倒數期間隊友會提早開打。
            Boss.SetPartyEnmity(false, 100, 85, 20, 20, 25, 25, 25, 25);
            Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        /// <summary>還活著的隊員，照仇恨高低排列。有兩隻首領時用 <paramref name="boss"/> 指定是哪一隻。</summary>
        protected int[] EnmityOrder(SimActor boss = null)
            => (boss ?? Boss).GetPartyEnmityOrder().Select(actor => Scene.Party.IndexOf(actor)).Where(IsAlive).ToArray();

        /// <summary>普攻。<paramref name="count"/> 是同時打到仇恨最高的幾個人。</summary>
        protected void AutoAttack(uint action, SimActor boss = null, int count = 1)
        {
            if (Finished)
                return;
            boss = boss ?? Boss;
            var order = EnmityOrder(boss);
            if (order.Length == 0)
                return;
            var targets = order.Take(count).Select(slot => Scene.Party[slot]).ToArray();
            boss.ExecuteActionEffect(action, targets[0], null, count == 1 ? null : targets, count, 0.1f);
            // 普攻走的是另一條出招路徑，不會觸發 ActionResolved。
            Root.OnActionResolved(boss, action, targets);
        }

        /// <summary>把首領固定在指定位置與面向，不再跟著仇恨轉向。</summary>
        protected void PlaceBoss(Vector2 position, double heading, SimActor boss = null)
        {
            boss = boss ?? Boss;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            Teleport(boss, position, heading);
        }

        // ── 技能演出與判定 ──
        /// <summary>直接移到指定位置。先停掉進行中的移動，否則舊的移動會一直等它走到原本的目標，30 秒後逾時而中斷模擬。</summary>
        protected static void Teleport(SimActor actor, Vector2 position, double heading = 0)
        {
            actor.StopMoving();
            actor.ActorSetPos(new Vector3(position, 0), (float)heading);
        }

        /// <summary>
        /// 花 1 秒淡出，完全看不見之後才收走，不會瞬間消失。淡出後的實體不會再顯示，不能重複使用。
        /// </summary>
        protected void FadeAway(SimActor actor, Action remove)
        {
            if (!actor.IsActive)
                return;
            actor.FadeOut();
            Scheduler.ScheduleAfter(SimActor.FadeSeconds + 0.1, () =>
            {
                if (actor.IsActive)
                    remove();
            }, "淡出後收走");
        }

        /// <summary>輪流取用看不見的輔助施法者。整個流程共用同一批，串接的各段接著上一段的順序。</summary>
        protected SimActor Helper(Vector2 position, double heading = 0)
        {
            var helpers = Scene.Helpers;
            var actor = helpers[Root._nextHelper++ % helpers.Length];
            actor.ActorSetPos(new Vector3(position, 0), (float)heading);
            return actor;
        }

        /// <summary>對全隊的傷害演出，沒有判定。</summary>
        protected void Raidwide(uint action)
            => Helper(ArenaCenter).Execute(new ActionDef(action), hits: AliveParty);

        protected static ActionDef Define(uint action, ActionArea area) => new ActionDef(action) { Area = area };

        /// <summary>
        /// 有讀條與地面預兆、要躲開的範圍。從 <paramref name="castSeconds"/> 秒前開始讀條，在 <paramref name="at"/> 判定。
        /// 位置在起讀時決定。
        /// </summary>
        protected void AddDodge(SimTimeline timeline, string name, ActionDef action, double at, double castSeconds,
            Func<Vector2> position, Func<double> heading = null, HitPenalty penalty = HitPenalty.DamageDown, Action<CheckResult> onHit = null)
        {
            SimActor caster = null;
            var center = Vector2.Zero;
            var facing = 0f;
            timeline.At(at - castSeconds, () =>
            {
                center = position();
                facing = (float)(heading?.Invoke() ?? 0);
                caster = Helper(center, facing);
                caster.BeginCast(action, heading: facing);
            }, name + "讀條");
            timeline.At(at, () =>
            {
                if (caster != null)
                    Scene.Run(Dodge(name, action, center, facing, caster, penalty, onHit));
            }, name + "判定");
        }

        /// <summary>要躲開的範圍，範圍內有人就是失誤。</summary>
        protected AreaCheck Dodge(string name, ActionDef action, Vector2 center, float heading, SimActor caster,
            HitPenalty penalty = HitPenalty.DamageDown, Action<CheckResult> onHit = null)
            => new AreaCheck(name, action, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => caster.Execute(action, heading: heading, result: result),
                Failed = result =>
                {
                    var hit = Slots(result);
                    Punish(MechanicError.Fixed(name, Array.Empty<int>(), hit).WithAttribution(hit), hit, penalty, result);
                    onHit?.Invoke(result);
                }
            };

        /// <summary>以某位隊員為中心、只能打到自己的範圍。被波及的人照 penalty 處罰，中心的人不罰。</summary>
        protected AreaCheck Spread(string name, ActionDef action, int target, SimActor caster, HitPenalty penalty)
            => new AreaCheck(name, action, target)
            {
                MaxPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => caster.Execute(action, Scene.Party[target], result: result),
                Failed = result =>
                {
                    var others = Slots(result).Where(slot => slot != target).ToArray();
                    Punish(MechanicError.Targeted(name, new[] { target }, Slots(result), target)
                        .WithAttribution(others.Contains(Self) ? new[] { Self } : Array.Empty<int>(), "可能是自身站得太近"), others, penalty, result);
                }
            };

        /// <summary>
        /// 以某位隊員為中心的分攤。人數不足時範圍內的人陣亡；人數夠但有人沒進來時只提示。
        /// </summary>
        protected AreaCheck Stack(string name, ActionDef action, int target, int minimum, SimActor caster, bool reportAbsent)
            => new AreaCheck(name, action, target)
            {
                MinPlayers = minimum,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => caster.Execute(action, Scene.Party[target], result: result),
                Succeeded = result =>
                {
                    var absent = result.Skipped ? Array.Empty<int>() : AliveSlots.Except(Slots(result)).ToArray();
                    if (reportAbsent && absent.Length > 0)
                        Report(MechanicError.Rule(name, absent, "沒有進分攤").WithAttribution(absent));
                },
                Failed = result =>
                {
                    var absent = AliveSlots.Except(Slots(result)).ToArray();
                    Punish(MechanicError.Fixed(name, Array.Empty<int>(), Slots(result), $"分攤人數不足，至少要 {minimum} 人").WithAttribution(absent),
                        Slots(result), HitPenalty.Death, result);
                }
            };

        protected static int[] Slots(CheckResult result) => result.Participants.Select(member => member.Slot).ToArray();

        // ── 失誤 ──
        internal static bool DeathOnFailure => Simulant.SimReplay.ReplayPlayback.Current?.DeathOnFailure
            ?? PluginHost.Instance?.Configuration.DeathOnFailure ?? true;

        /// <summary>記錄並提示一次失誤。失誤次數與標記記在流程的最上層。</summary>
        internal new void Report(MechanicError error, CheckResult result = null)
        {
            var root = Root;
            if (root._finished)
                return;
            var message = FormattableString.Invariant($"[{Name}] {root.Now:0.000} 秒：") + root.RecordMistake(error);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            if (result != null)
                result.FailureReported = true;
        }

        private readonly double[] _bleedAt = Enumerable.Repeat(double.NegativeInfinity, 8).ToArray();

        // ── 走位 ──
        /// <summary>
        /// 整理到位時間窗：底層規定「最早到達 ≤ 最晚到達 ≤ 結束保持」，不符合就中止整個模擬。
        /// 段落裡的時間由多個機制時間相減得出，這裡統一把順序排好，不因為時間窗太緊而中斷練習。
        /// </summary>
        private static ArrivalWindow Tidy(ArrivalWindow arrive)
            => arrive.Earliest is double first && first > arrive.Latest ? (arrive.Latest, arrive.Latest) : arrive;

        protected new void Move(int slot, SimPosition position, ArrivalWindow arrive, double hold, bool urgent = false, bool gapClose = false, double northHeading = Math.PI)
            => base.Move(slot, position, Tidy(arrive), Math.Max(hold, arrive.Latest), urgent, gapClose, northHeading);

        protected new void MoveAll(SimPosition destination, ArrivalWindow arrive, double hold, bool urgent = false, bool gapClose = false, double northHeading = Math.PI)
            => MoveAll(_ => destination, arrive, hold, urgent, gapClose, northHeading);

        protected new void MoveAll(IReadOnlyList<SimPosition> destinations, ArrivalWindow arrive, double hold, bool urgent = false, bool gapClose = false, double northHeading = Math.PI)
            => MoveAll(slot => destinations[slot], arrive, hold, urgent, gapClose, northHeading);

        protected new void MoveAll(Func<int, SimPosition> destination, ArrivalWindow arrive, double hold, bool urgent = false, bool gapClose = false, double northHeading = Math.PI)
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                Move(slot, destination(slot), arrive, hold, urgent, gapClose, northHeading);
        }

        /// <summary>提示失誤並處罰被打到的人。</summary>
        protected void Punish(MechanicError error, IReadOnlyCollection<int> victims, HitPenalty penalty, CheckResult result = null)
        {
            if (Finished)
                return;
            Report(error, result);
            if (penalty == HitPenalty.Death)
            {
                Kill(victims, error.Description);
                return;
            }

            var downed = victims.Where(IsAlive).ToArray();
            var status = penalty == HitPenalty.Bleed ? BleedStatus : DamageDownStatus;
            var already = penalty == HitPenalty.RepeatableDamageDown ? Array.Empty<int>()
                : downed.Where(slot => Scene.Party[slot].HasStatus(new StatusDef(status))
                    // 同一刻被兩把電鋸打到只算一次，不是「切傷還在又碰到」。
                    && !(penalty == HitPenalty.Bleed && Now - _bleedAt[slot] < 0.05)).ToArray();
            foreach (var slot in downed.Except(already))
                Scene.Party[slot].SetStatus(status, penalty == HitPenalty.Bleed ? BleedSeconds : DamageDownSeconds, 0, Boss);
            if (penalty == HitPenalty.Bleed)
                foreach (var slot in downed.Except(already))
                    _bleedAt[slot] = Now;
            // 規則 2：身上還有同一種狀態時又被打到，死亡。
            Kill(already, error.Description);
        }

        internal override void ReplayRestoreDeath(int slot)
        {
            if (DeathOnFailure)
                Kill(new[] { slot }, "重播還原");
            else
                base.ReplayRestoreDeath(slot);
        }

        /// <summary>讓指定的隊員陣亡。「失誤致死」關閉時改為中斷模擬。全員陣亡時結束本輪。</summary>
        protected void Kill(IEnumerable<int> slots, string mechanic)
        {
            var targets = slots.Where(IsAlive).Distinct().ToArray();
            if (targets.Length == 0 || Finished)
                return;
            if (!DeathOnFailure)
                throw new SimMechanicFailedException(mechanic, "有人受到致命傷害。", alreadyReported: true);

            foreach (var slot in targets)
            {
                Scene.Party[slot].TakeDamage(Scene.Party[slot].Entity.Hp);
                var isMe = slot == Self && !IsSpectating;
                _host.LogSim($"{Roles[slot]} 陣亡（{mechanic}）。");
                if (isMe)
                    GameChat.SendEcho("【你已陣亡】模擬會繼續進行，可按「停止模擬」結束或重新開始。", playSound: true);
            }

            if (Root._wipeScheduled || AliveSlots.Any())
                return;
            Root._wipeScheduled = true;
            Root.ReportDamage();
            Scheduler.ScheduleAfter(1.5, () => throw new SimMechanicFailedException("全滅", "全員陣亡。"), "全員陣亡，結束模擬");
        }
    }
}
