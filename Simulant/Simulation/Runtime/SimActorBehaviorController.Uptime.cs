using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    // 繁中服分支（2026-12-23）新增：隊員在沒有機制走位的空檔站到輸出位置（坦克正北、近戰身位、遠程避開正面）。
    // 幾何與判斷在 UptimeGeometry、PositionalActions，這裡只負責套用。機制走位（state.Move）一來就蓋掉。
    internal sealed partial class SimActorBehaviorController
    {
        /// <summary>
        /// 〔自訂〕機制站位結束後，近戰範圍內的人等這麼久才開始換位：有些機制在站位結束後一瞬間才判定，
        /// 以前這時還沒有人會動（閒晃至少 3 秒後）。離開近戰範圍的人照舊立刻回來。
        /// </summary>
        private const double UptimeDelay = 1;

        /// <summary>練習者活著時的位置。是近戰 DPS（Melee）時，模擬近戰站他的另一側；遠程、補師讓位時都避開他。示範模式與重播為 null。</summary>
        internal Func<(bool Melee, Vector2 Pos)?> PracticePlayer { get; set; }

        /// <summary>
        /// 暫停身位與輸出站位，照上游原本的規則回近戰（2026-12-31）。
        /// 互相接觸就會出事的機制（例如絕 歐米茄的紅藍毒），隊員不能為了打身位在人群裡走動。
        /// </summary>
        internal bool UptimePaused { get; set; }

        /// <summary>傳回 true 表示這位隊員這次由輸出站位管理，不再回近戰、不閒晃。</summary>
        private bool UpdateUptime(State state, double now)
        {
            var actor = state.Actor;
            var actions = state.Actions;
            if (actions == null || UptimePaused || !actor.BehaviorOptions.UptimePositioning)
                return false;

            // 法師與補師戰鬥中不閒晃。
            if (HasOwnTarget(state) || HoldsAnotherBoss(actor))
                return actions.Caster;

            // 不打斷進行中的走位與讀條。
            if (state.Move != null || state.ManualMovement || actor.IsMoving ||
                actor.RemainingCastTime > 0 || actor.Entity.CastingActionId != 0 || actor.HasPendingAction)
                return true;

            if (!actions.Melee)
                return LeaveFront(state, now) || actions.Caster;

            var tank = SimEntityManager.IsTankJob(actor.Job);
            return tank && _bossStates.TryGetValue(_target, out var boss) && boss.Target == actor
                ? HoldNorth(state, boss, now)
                : TakeSide(state, tank, now);
        }

        /// <summary>有自己的攻擊目標（例如絕 光暗未來殲滅戰的光水晶）時不是在打首領，站位照原本的規則。</summary>
        private static bool HasOwnTarget(State state) => !state.KeepPosition && state.Target != null && state.Target.IsActive;

        /// <summary>拿著另一個首領的一仇：離開會把那個首領帶走，照原本的規則。</summary>
        private bool HoldsAnotherBoss(SimActor actor) => HoldsBoss(actor, except: _target);

        /// <summary>拿著可以攻擊的首領的一仇。</summary>
        private bool HoldsBoss(SimActor actor, SimActor except = null)
            => _bossStates.Any(entry => entry.Key != except && entry.Value.Target == actor &&
                entry.Key.IsActive && entry.Key.Entity.IsTargetable && entry.Key.Entity.Hp != 0);

        private bool HoldNorth(State state, BossState boss, double now)
        {
            var position = state.Actor.Pos;
            var chases = boss.Mode == EnmityFollowMode.MoveAndFace && (boss.MayPull == null || boss.MayPull(state.Actor));
            var inReach = UptimeGeometry.InReach(position, _targetPosition, _targetRadius);
            var step = UptimeGeometry.NextTankStep(position, _targetPosition, _targetRadius, chases, _target.IsMoving);
            if (step == TankStep.Approach)
                return false;
            if (step == TankStep.Stay || inReach && now < state.UptimeFrom)
                return true;

            var north = UptimeGeometry.North(_targetPosition, _targetRadius);
            return TryStartUptimeMove(state, north, UptimeGeometry.OrbitRoute(position, north, _targetPosition, _targetRadius), now) || inReach;
        }

        /// <summary>近戰 DPS 打身位；不是一仇的坦克沒有身位技，只要不在正面。</summary>
        private bool TakeSide(State state, bool tank, double now)
        {
            var position = state.Actor.Pos;
            var side = NextSide(state);
            if (UptimeGeometry.InReach(position, _targetPosition, _targetRadius))
            {
                if (now < state.UptimeFrom || _target.IsMoving ||
                    !state.SideWatch.ShouldMove(UptimeGeometry.InSide(position, _targetPosition, _target.Heading, side), side, now))
                    return true;
                TryStartUptimeMove(state, MeleeSpot(state, tank, side), now);
                return true;
            }

            // 目的地不能站時照原本的規則直線回近戰。
            return TryStartUptimeMove(state, MeleeSpot(state, tank, side), now);
        }

        private static AttackSide NextSide(State state)
            => PositionalActions.SideOf(state.Actions.Loop[state.ActionIndex % state.Actions.Loop.Length].Id);

        private Vector2 MeleeSpot(State state, bool tank, AttackSide side)
        {
            var order = -1;
            var count = 0;
            foreach (var other in _states.Values)
            {
                var actor = other.Actor;
                if (other.Actions?.Melee != true || !actor.IsActive || actor.Entity.Hp == 0 || !actor.BehaviorOptions.AttackTarget ||
                    HasOwnTarget(other) || other.Shared != state.Shared || SimEntityManager.IsTankJob(actor.Job))
                    continue;
                if (other == state)
                    order = count;
                count++;
            }

            var practitioner = tank ? null : PracticePlayer?.Invoke();
            var left = UptimeGeometry.StandsLeft(state.Actor.Pos, _target.Pos, _target.Heading, order, count,
                practitioner?.Melee == true ? practitioner.Value.Pos : (Vector2?)null);
            return UptimeGeometry.Melee(_target.Pos, _target.Heading, _target.Entity.HitboxRadius, left, side);
        }

        /// <summary>遠程、補師在首領近處的正面時移到側面。傳回 false 表示不用管理。</summary>
        private bool LeaveFront(State state, double now)
        {
            var position = state.Actor.Pos;
            if (now < state.UptimeFrom || _target.IsMoving ||
                !state.SideWatch.ShouldMove(!UptimeGeometry.CrowdsFront(position, _targetPosition, _target.Heading, _targetRadius), now))
                return false;

            // 正在走的人算他的目的地，免得兩人同時選到同一點。
            var others = _states.Values.Where(other => other != state && other.Actor.IsActive)
                .Select(other => other.Move?.Destination ?? other.Actor.Pos).ToList();
            var practitioner = PracticePlayer?.Invoke();
            if (practitioner.HasValue)
                others.Add(practitioner.Value.Pos);

            return UptimeGeometry.TryLeaveFront(position, _targetPosition, _target.Heading, others, point => CanStand(point, position), out var spot) &&
                TryStartUptimeMove(state, spot, now);
        }

        private bool CanStand(Vector2 point, Vector2 self)
            => IdleAreaFilter?.Invoke(point) ?? UptimeGeometry.InDefaultArena(point, self);

        private bool TryStartUptimeMove(State state, Vector2 destination, double now)
            => TryStartUptimeMove(state, destination,
                UptimeGeometry.RouteAround(state.Actor.Pos, destination, _targetPosition, _target.Heading, _targetRadius), now);

        private bool TryStartUptimeMove(State state, Vector2 destination, IReadOnlyList<Vector2> route, double now)
        {
            var position = state.Actor.Pos;
            if (!CanStand(destination, position))
                return false;

            var plan = new MovePlan
            {
                Destination = destination,
                Immediate = true,
                // 沿用回近戰的取消方式：停手時段、目標不可選中時停下。
                ReturnToMelee = true,
                HoldUntil = now
            };
            if (route.All(point => CanStand(point, position)))
                plan.Points.AddRange(route);
            else
                plan.Points.Add(destination);
            plan.Arrival = now + TravelTime(position, plan);
            // 這不是機制，晚到也不衝刺、不改走直線（直線會穿過正面）。
            plan.Latest = double.PositiveInfinity;
            state.Move = plan;
            state.Anchor = destination;
            state.SideWatch.Reset();
            return true;
        }

        /// <summary>在更新之外（收到走位指令時）算停留點：暫時換成這位隊員的目標，算完換回來。</summary>
        private Vector2? UptimeStagingFor(State state, Vector2 position)
        {
            if (UptimePaused)
                return null;

            var previous = (_target, _targetPosition, _targetRadius);
            try
            {
                UseTarget(state.Shared);
                return UptimeStaging(state, position);
            }
            finally
            {
                (_target, _targetPosition, _targetRadius) = previous;
            }
        }

        /// <summary>
        /// 機制前先回近戰的停留點：近戰 DPS 站自己那一側。已經在位時傳回現在的位置（不用動）；
        /// 不適用、不能站或要繞過正面時傳回 null，改用原本的停留點。
        /// </summary>
        private Vector2? UptimeStaging(State state, Vector2 position)
        {
            if (!state.Actor.BehaviorOptions.UptimePositioning || state.Actions?.Melee != true ||
                HasOwnTarget(state) || SimEntityManager.IsTankJob(state.Actor.Job))
                return null;

            var boss = _target.Pos;
            var radius = _target.Entity.HitboxRadius;
            var side = NextSide(state);
            if (UptimeGeometry.InReach(position, boss, radius) && UptimeGeometry.InSide(position, boss, _target.Heading, side))
                return position;

            var spot = MeleeSpot(state, false, side);
            return CanStand(spot, position) && UptimeGeometry.RouteAround(position, spot, boss, _target.Heading, radius).Count == 1
                ? spot : (Vector2?)null;
        }

        /// <summary>騎士開翅膀（武装戍卫）時的一次集合。</summary>
        private sealed class WingGathering
        {
            public object Owner;
            public Func<(Vector2 Pos, double Heading)?> Paladin;
            public SimActor PaladinActor;
            public double OpenAt, Until;
            public Vector2 Pos;
            public double Heading;
            /// <summary>每位隊員的集合點編號，整段集合不變，有人陣亡或晚到時其他人不換位。</summary>
            public Dictionary<SimActor, int> Slots;
            public int Count;
        }

        /// <summary>集合點最多 8 個（練習者自己開、又有替身坐在他的位子時）。</summary>
        private const int MaxGatherSlots = 8;

        /// <summary>進行中的集合，最近開始的在最後。</summary>
        private readonly List<WingGathering> _gathers = new List<WingGathering>();

        /// <summary>
        /// 開始集合：沒有機制站位的隊員走到騎士背後，直到 <paramref name="until"/>、EndGather、<paramref name="paladin"/> 傳回 null，
        /// 或模擬騎士陣亡、開著翅膀時要出發去機制站位。
        /// 同一個 <paramref name="owner"/>（比對參考）還在集合時再呼叫，是延長或更新，不重新開始：隊員的集合點編號不變，已經開著的翅膀維持開著。
        /// 換階段本身不會結束集合（全程 P2→P3 要延續），由 <paramref name="until"/> 或擁有者的 EndGather 結束。
        /// </summary>
        /// <param name="paladin">騎士目前的位置與面向。每次更新都在本控制器的鎖內呼叫，只能讀資料，不能取得其他的鎖。</param>
        /// <param name="paladinActor">模擬騎士；練習者自己開翅膀時為 null。集合期間不換位；翅膀開著時也不轉向、不出手。</param>
        /// <param name="until">最晚結束時刻（會話絕對秒數）。</param>
        /// <param name="openAt">模擬騎士開翅膀的時刻（會話絕對秒數），之前是提前集合，騎士照常出手。省略表示現在就開著。</param>
        internal void BeginGather(object owner, Func<(Vector2 Pos, double Heading)?> paladin, SimActor paladinActor, double until, double? openAt = null)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));
            if (paladin == null)
                throw new ArgumentNullException(nameof(paladin));
            if (!Finite(until) || openAt.HasValue && !Finite(openAt.Value))
                throw new ArgumentException("集合的時間必須是有限數值。");

            lock (_gate)
            {
                var now = _scheduler.ElapsedSeconds;
                if (_disposed || until <= now)
                    return;

                var open = openAt ?? now;
                var gather = _gathers.Find(entry => ReferenceEquals(entry.Owner, owner));
                var renewed = gather != null;
                if (renewed)
                    open = WingGather.RenewedOpenAt(gather.OpenAt, open, gather.PaladinActor == paladinActor);
                else
                {
                    gather = new WingGathering { Owner = owner, Slots = new Dictionary<SimActor, int>() };
                    // 陣亡的人與一仇坦克也先編號，復活、交出一仇後直接歸隊。
                    foreach (var actor in _states.Keys.Where(actor => actor != paladinActor && actor.IsActive).Take(MaxGatherSlots))
                        gather.Slots.Add(actor, gather.Slots.Count);
                    gather.Count = Math.Max(MaxGatherSlots - 1, gather.Slots.Count);
                    _gathers.Add(gather);
                }

                gather.Paladin = paladin;
                gather.PaladinActor = paladinActor;
                gather.OpenAt = open;
                gather.Until = until;
                if (RefreshGather(gather, now))
                    TraceGather(gather, renewed ? "延續" : "開始", now);
                else
                {
                    _gathers.Remove(gather);
                    TraceGather(gather, renewed ? "結束" : "騎士不在，沒有開始", now);
                }

                QueueTick();
            }
        }

        /// <summary>結束集合；隊員在下一次更新回到輸出站位。沒有這個擁有者的集合時不做事。</summary>
        internal void EndGather(object owner)
        {
            lock (_gate)
            {
                var gather = _gathers.Find(entry => ReferenceEquals(entry.Owner, owner));
                if (gather == null)
                    return;

                _gathers.Remove(gather);
                TraceGather(gather, "結束", _scheduler.ElapsedSeconds);
            }
        }

        /// <summary>這個擁有者的集合是否還在進行。控制器自己結束集合時（見 BeginGather）用來得知該收起翅膀。</summary>
        internal bool IsGathering(object owner)
        {
            lock (_gate)
                return _gathers.Exists(entry => ReferenceEquals(entry.Owner, owner));
        }

        /// <summary>戰鬥結束時結束所有集合。</summary>
        internal void EndAllGathers()
        {
            lock (_gate)
                _gathers.Clear();
        }

        private void UpdateGathers(double now)
        {
            for (var index = _gathers.Count - 1; index >= 0; index--)
            {
                var gather = _gathers[index];
                if (RefreshGather(gather, now) && !PaladinMustLeave(gather, now))
                    continue;

                _gathers.RemoveAt(index);
                TraceGather(gather, "結束", now);
            }
        }

        /// <summary>更新騎士的位置與面向；時間到、騎士離場或陣亡時傳回 false。</summary>
        private static bool RefreshGather(WingGathering gather, double now)
        {
            var actor = gather.PaladinActor;
            if (now >= gather.Until || actor != null && (!actor.IsActive || actor.Entity.Hp == 0))
                return false;

            var paladin = gather.Paladin();
            if (paladin == null)
                return false;

            (gather.Pos, gather.Heading) = paladin.Value;
            return true;
        }

        /// <summary>模擬騎士開著翅膀，但該出發去機制站位了。已經站在機制站位上時不算。</summary>
        private bool PaladinMustLeave(WingGathering gather, double now)
        {
            var actor = gather.PaladinActor;
            if (actor == null || actor.ReplayDriven || !_states.TryGetValue(actor, out var state))
                return false;

            // 可取消的走位與機制前先回近戰的停留點都先取消，不為它們收起翅膀。這裡比 UpdateGather 先執行，不能等到那時才取消。
            if (!actor.MovementLocked && CanResumeMovement(state, now))
            {
                CancelMeleeApproach(state, now);
                CancelOptionalMove(state);
            }

            // 定身、擊退期間上面沒有取消，所以仍要看走位的種類。
            var plan = state.Move;
            return plan != null && WingGather.ClosesForMechanic(now >= gather.OpenAt, IsOptional(plan),
                plan.StageFirst && plan.Point == 0, MustRun(state, now));
        }

        private bool WingsOpen(SimActor actor, double now)
            => _states.TryGetValue(actor, out var state) && state.ShownWings.Active ||
                _gathers.Exists(gather => gather.PaladinActor == actor && now >= gather.OpenAt);

        /// <summary>
        /// 模擬騎士開了只演出、不集合的翅膀：到同一個 <paramref name="owner"/> 呼叫 <see cref="CloseShownWings"/> 為止不轉向、不出手，
        /// 也不閒晃、不回輸出站位；機制走位照常。不是本控制器管理的角色不做事。
        /// </summary>
        internal void OpenShownWings(SimActor actor, object owner)
        {
            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state))
                    return;

                state.ShownWings.Open(owner);
                // 重播驅動的角色走位由重播決定，不動。
                if (!actor.ReplayDriven)
                    CancelOptionalMove(state);
            }
        }

        /// <summary>這次翅膀收起，下一次更新就恢復出手與走位。已經換成別次翅膀時不做事。</summary>
        internal void CloseShownWings(SimActor actor, object owner)
        {
            lock (_gate)
                if (_states.TryGetValue(actor, out var state))
                    state.ShownWings.Close(owner);
        }

        /// <summary>這位隊員參與的集合：自己是開翅膀的騎士，或在最近開始的集合裡有編號。沒有時為 null。</summary>
        private WingGathering GatherFor(SimActor actor)
            => _gathers.FindLast(gather => gather.PaladinActor == actor) ?? _gathers.FindLast(gather => gather.Slots.ContainsKey(actor));

        /// <summary>傳回 true 表示這位隊員這次由翅膀集合管理，不打身位、不回近戰、不閒晃。</summary>
        private bool UpdateGather(State state, double now)
        {
            var actor = state.Actor;
            var gather = GatherFor(actor);
            if (gather == null)
            {
                LeaveGather(state, now);
                return false;
            }

            if (gather.PaladinActor == actor)
            {
                state.Gathered = true;
                CancelOptionalMove(state);
                return true;
            }

            var hasSpot = WingGather.TrySpot(gather.Slots[actor], gather.Count, gather.Pos, gather.Heading, point => CanStand(point, actor.Pos), out var spot);
            var gathering = state.Move?.Gather == true;
            // 機制走位、停手、預設直接下的移動與施放優先；機制站位剛結束的 1 秒也不動（見 UptimeDelay）。
            var busy = state.Move != null && !IsOptional(state.Move) ||
                state.ManualMovement || state.Quiet.InEffect(now) || state.ShownWings.Active || now < state.UptimeFrom ||
                state.OwnCast == 0 && actor.HasPendingAction;
            var step = WingGather.NextStep(HoldsBoss(actor), busy,
                hasSpot && WingGather.OffSpot(gathering ? state.Move.Destination : actor.Pos, spot, gather.Pos, gather.Heading));

            if (step == WingGatherStep.Leave)
            {
                LeaveGather(state, now);
                return false;
            }

            state.Gathered = true;
            if (!gathering)
                CancelOptionalMove(state);
            if (step == WingGatherStep.Go)
                StartGatherMove(state, spot, now);
            return true;
        }

        private void StartGatherMove(State state, Vector2 spot, double now)
        {
            CancelOptionalMove(state);
            var plan = new MovePlan { Destination = spot, Immediate = true, Gather = true, HoldUntil = now };
            plan.Points.Add(spot);
            plan.Arrival = now + TravelTime(state.Actor.Pos, plan);
            // 這不是機制，晚到也不衝刺。
            plan.Latest = double.PositiveInfinity;
            state.Move = plan;
            state.Anchor = spot;
        }

        /// <summary>離開集合：停下還沒走完的集合路程，接著照原本的規則回到輸出站位。</summary>
        private void LeaveGather(State state, double now)
        {
            if (!state.Gathered)
                return;

            state.Gathered = false;
            if (state.Move?.Gather == true)
                CancelOptionalMove(state);
            state.SideWatch.Reset();
            state.NextIdle = now + 3 + _random.NextDouble() * 3;
        }

        /// <summary>不是機制要求、可以隨時取消的走位：回近戰、輸出站位、閒晃與集合。</summary>
        private static bool IsOptional(MovePlan plan) => plan.ReturnToMelee || plan.Idle || plan.Gather;

        /// <summary>
        /// 取消回近戰、輸出站位、閒晃與集合的走位；機制走位不動。
        /// 和 HoldStill 的取消不同：HoldStill 保留閒晃的錨點並延後下一次閒晃，這裡以現在的位置為新的錨點，所以沒有合併。
        /// </summary>
        private void CancelOptionalMove(State state)
        {
            var plan = state.Move;
            if (plan == null || !IsOptional(plan))
                return;

            _movement.Stop(state.Actor);
            SetSprintEffect(state, false);
            state.Move = null;
            state.Anchor = state.Actor.Pos;
        }

        private static void TraceGather(WingGathering gather, string change, double now)
        {
            if (Simulant.Core.Logging.SimTrace.Enabled)
                Simulant.Core.Logging.SimTrace.Write(FormattableString.Invariant(
                    $"[翅膀集合] {change} 騎士 {gather.PaladinActor?.TraceLabel ?? "練習者"} ({gather.Pos.X:0.00}, {gather.Pos.Y:0.00})，開 {gather.OpenAt:0.000}，最晚到 {gather.Until:0.000}（{now:0.000}）"));
        }
    }
}
