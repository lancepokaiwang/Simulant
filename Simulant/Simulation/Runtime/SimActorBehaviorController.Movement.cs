using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Geometry;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    internal sealed partial class SimActorBehaviorController
    {
        private sealed class MovePlan
        {
            public Vector2 Destination;
            public readonly List<Vector2> Points = new List<Vector2>();
            public Queue<Vector2> RequiredRoute;
            public int Point;
            public double Arrival, NotBefore, Latest, HoldUntil, StageAt;
            public bool Windowed, Immediate, StageFirst, Arrived, Running, ReturnToMelee, GapClose, GapCloseOnly;
            /// <summary>繁中服分支（2026-12-19）新增：空閒走動（UpdateIdle）建立的計畫；HoldStill 呼叫時會取消（絕 亞歷山大殲滅戰 P4 靜止命令）。</summary>
            public bool Idle;
            /// <summary>繁中服分支（2026-12-23）新增：騎士開翅膀時走到集合點的計畫；機制走位一來就蓋掉。</summary>
            public bool Gather;
            /// <summary>繁中服分支（2026-12-28）新增：途經點由副本指定，不另外繞路。</summary>
            public bool Explicit;
            public byte Speed = RunSpeed;
            public Func<SimPosition> Follow;
            public double SampleFirst, SampleSecond, NorthHeading;
        }

        /// <summary>繁中服分支（2026-12-28）新增：地上的危險區；沒有設定時走位照原本的方式。見 <see cref="SafeRoute"/>。</summary>
        internal SafeRoute Hazards { get; set; }

        /// <summary>剩下的路線會穿過危險區時，改成從現在的位置繞過去。</summary>
        private bool GuardRoute(MovePlan plan, Vector2 position)
        {
            if (Hazards == null || plan.Explicit || plan.Follow != null || plan.Arrived || plan.Point >= plan.Points.Count)
                return false;

            // 站在危險區裡就立刻出發，不等排定的到位時間。
            if (!Hazards.IsSafe(position))
                plan.Immediate = true;
            var from = position;
            var clear = true;
            for (var i = plan.Point; i < plan.Points.Count && clear; i++)
            {
                clear = Hazards.Exposure(from, plan.Points[i]) <= 0;
                from = plan.Points[i];
            }
            if (clear)
                return false;

            var detour = Hazards.Plan(position, plan.Destination);
            plan.StageFirst = false;
            plan.Points.Clear();
            plan.Points.AddRange(detour);
            plan.Points.Add(plan.Destination);
            plan.Point = 0;
            plan.RequiredRoute = detour.Length > 0 ? new Queue<Vector2>(plan.Points) : null;
            return true;
        }

        /// <summary>地上的危險區變了：走到一半的人重新規劃路線。</summary>
        internal void HazardsChanged()
        {
            lock (_gate)
            {
                if (_disposed || Hazards == null)
                    return;
                foreach (var state in _states.Values)
                {
                    var plan = state.Move;
                    if (plan == null || !state.Actor.IsActive || !state.Actor.IsMoving)
                        continue;
                    if (plan.RequiredRoute != null && !plan.Explicit)
                        plan.Point = Math.Min(plan.Points.Count - 1, plan.Points.Count - plan.RequiredRoute.Count);
                    if (!GuardRoute(plan, state.Actor.Pos))
                        continue;
                    _movement.Stop(state.Actor);
                    plan.Immediate = true;
                }
                QueueTick(true);
            }
        }

        /// <summary>沒有走位時站在危險區裡，走到最近的安全位置。</summary>
        private bool LeaveHazard(State state, double now)
        {
            if (Hazards == null || state.Move != null || state.ManualMovement || state.Actor.IsMoving || now < state.SuspendedUntil || Hazards.IsSafe(state.Actor.Pos))
                return false;
            var refuge = Hazards.Refuge(state.Actor.Pos);
            if (!refuge.HasValue)
                return false;
            var plan = new MovePlan { Destination = refuge.Value, Immediate = true, Explicit = true, HoldUntil = now };
            plan.Points.Add(refuge.Value);
            plan.Arrival = now + TravelTime(state.Actor.Pos, plan);
            plan.Latest = plan.Arrival + 1;
            state.Move = plan;
            state.Anchor = refuge.Value;
            CancelOwnCast(state);
            return true;
        }

        internal void FollowForMechanic(SimActor actor, Func<SimPosition> destination, double until, double northHeading)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));

            if (!Finite(until) || until <= _scheduler.ElapsedSeconds)
                throw new ArgumentOutOfRangeException(nameof(until), "跟隨結束時間必須為未來的有限時間。");

            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state) || !actor.IsActive)
                    throw new InvalidOperationException("只有本會話生成的有效網路假玩家可以接收機制跟隨意圖。");

                var plan = new MovePlan
                {
                    Follow = destination,
                    SampleFirst = _movementRandom.NextDouble(),
                    SampleSecond = _movementRandom.NextDouble(),
                    NorthHeading = northHeading,
                    Latest = until,
                    HoldUntil = until,
                    Immediate = true
                };
                plan.Destination = SampleFollowTarget(plan);

                if (CanResumeMovement(state, _scheduler.ElapsedSeconds))
                    _movement.Stop(actor);

                SetSprintEffect(state, false);
                CancelOwnCast(state);
                state.Move = plan;
                state.HeldUntil = UptimeHold.None;
                state.Anchor = plan.Destination;
                state.Initialized = true;
                state.ManualMovement = false;
                QueueTick();
            }
        }

        private static Vector2 SampleFollowTarget(MovePlan plan)
        {
            var target = plan.Follow().Sample(plan.SampleFirst, plan.SampleSecond, plan.NorthHeading);

            if (Math.Abs(target.X) > 1000 || Math.Abs(target.Y) > 1000)
                throw new ArgumentOutOfRangeException(nameof(target), "跟隨目的地必須位於網路座標範圍內。");

            return target;
        }

        private void UpdateFollowing(State state, MovePlan plan, double now)
        {
            if (now >= plan.HoldUntil)
            {
                _movement.Stop(state.Actor);
                SetSprintEffect(state, false);
                state.Move = null;
                state.Anchor = state.Actor.Pos;
                state.NextIdle = now + 3;
                // 繁中服分支（2026-12-23）：跟隨結束後同樣等 UptimeDelay 才換到輸出站位。
                state.UptimeFrom = now + UptimeDelay;
                return;
            }

            plan.Destination = SampleFollowTarget(plan);
            plan.Points.Clear();
            plan.Points.Add(plan.Destination);
            plan.Point = 0;
            state.Anchor = plan.Destination;
            var position = state.Actor.Pos;
            plan.Arrived = Distance(position, plan.Destination) <= SimMovementController.NetworkArrivalTolerance;

            if (plan.Arrived)
            {
                _movement.Stop(state.Actor);
                SetSprintEffect(state, false);
                plan.Speed = RunSpeed;
                return;
            }

            // 目标会随玩家改变，尽力追赶即可；是否赶上由机制按实际位置判断。
            TrySprint(plan, position, now, state.Actor.BehaviorOptions.CatchUp);
            CancelOwnCast(state);
            _movement.FollowNetworkTo(state.Actor, plan.Destination, plan.Speed);
            SetSprintEffect(state, plan.Speed > RunSpeed);
        }

        /// <summary>绝对时间均以会话调度器为基准；保持时间覆盖最后一次相关机制判定。</summary>
        internal void MoveForMechanic(SimActor actor, SimPosition area, ArrivalWindow arriveBy, double holdUntil,
            bool urgent, double northHeading, bool gapClose, bool gapCloseOnly = false, IReadOnlyList<Vector2> waypoints = null,
            bool straight = false)
        {
            if (!Finite(arriveBy.Latest) || !Finite(holdUntil) || holdUntil < arriveBy.Latest ||
                arriveBy.Earliest is double first && (!Finite(first) || first > arriveBy.Latest))
                throw new ArgumentException("到達和保持時間必須有效，且最早到達 ≤ 最晚到達 ≤ 結束保持。");

            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state) || !actor.IsActive)
                    throw new InvalidOperationException("只有本會話生成的有效網路假玩家可以接收機制移動意圖。");

                // 取点与相对北只在接收指令时解析一次，后续滑步、转折和截止判断共用同一个终点。
                var destination = area.Sample(_movementRandom, northHeading);

                if (Math.Abs(destination.X) > 1000 || Math.Abs(destination.Y) > 1000)
                    throw new ArgumentOutOfRangeException(nameof(area), "移動目的地必須位於網路座標範圍內。");

                // 繁中服分支（2026-12-28）：排好的站位剛好在危險區裡（之前的機制留下的火）時，改站最近的安全位置。
                if (Hazards != null && !gapCloseOnly && !Hazards.IsSafe(destination))
                    destination = Hazards.Refuge(destination) ?? destination;

                // 暂停期间可以接收下一段走位，但只能从击退落点、暂停结束后开始规划。
                var now = Math.Max(_scheduler.ElapsedSeconds, state.SuspendedUntil);
                var position = _movement.PositionAfterKnockback(actor);
                var hasWaypoints = waypoints?.Count > 0;

                if (Simulant.Core.Logging.SimTrace.Enabled)
                    Simulant.Core.Logging.SimTrace.Write(FormattableString.Invariant(
                        $"[走位] {actor.TraceLabel} ({position.X:0.00}, {position.Y:0.00}) → ({destination.X:0.00}, {destination.Y:0.00})，") +
                        FormattableString.Invariant($"到位 {arriveBy:0.000}，停留至 {holdUntil:0.000}") +
                        (urgent ? "，緊急" : string.Empty) + (gapClose ? "，突進" : string.Empty) + (hasWaypoints ? "，指定途經點" : string.Empty));
                // 关闭延迟与紧急意图都直接就位，不让自动读条、滑步、贪刀或绕路推迟移动。
                var immediate = urgent || !state.Actor.BehaviorOptions.DelayArrival;
                straight |= immediate;
                var fraction = immediate ? 0 : _movementRandom.NextDouble();
                var plan = new MovePlan
                {
                    Destination = destination,
                    Latest = arriveBy.Latest,
                    HoldUntil = holdUntil,
                    GapClose = gapClose,
                    GapCloseOnly = gapCloseOnly,
                    Immediate = immediate,
                    Explicit = hasWaypoints,
                    Windowed = !immediate && arriveBy.Earliest.HasValue,
                    NotBefore = arriveBy.Earliest ?? arriveBy.Latest - 1
                };

                var earliest = now;
                var returnNow = false;
                // 繁中服分支：走位指令在更新之外收到，重新讀一次這位隊員的目標。
                _targets.Clear();
                var target = ReadTarget(state.Shared);
                if (!immediate && !hasWaypoints && state.Actor.BehaviorOptions.AttackTarget && state.Actions?.Melee == true && target.Targetable)
                {
                    var center = target.Position;
                    var radius = target.Radius + 2;
                    var outside = Distance(center, position) > radius + 1;
                    var leaving = Distance(center, destination) > radius + 1;

                    if (outside || leaving)
                    {
                        // 繁中服分支（2026-12-23）：近戰 DPS 先回自己的身位那一側，時間不夠才用原本的停留點；要求走直線時不繞去那一側。
                        // 繁中服分支（2026-12-28）：停留點在危險區時不先回近戰。
                        var side = straight ? null : UptimeStagingFor(state, position);
                        // 已經站在自己那一側時留在原地，不移去預設的停留點。
                        var settled = side.HasValue && Distance(side.Value, position) <= SimMovementController.NetworkArrivalTolerance;
                        if (side.HasValue && !settled && Hazards?.IsSafe(side.Value) != false)
                            PlanMeleeApproach(plan, position, side.Value, outside, now, fraction);

                        var staging = straight
                            ? MeleePointOnLine(position, destination, center, radius)
                            : center + Polar(radius, center.HeadingTo(outside ? position : destination));
                        if (!settled && !plan.StageFirst && staging.HasValue && Hazards?.IsSafe(staging.Value) != false)
                            PlanMeleeApproach(plan, position, staging.Value, outside, now, fraction);
                    }

                    // 需要离开攻击范围时，把到位时间放在允许区间的最后半秒。
                    if (leaving && (!outside || plan.StageFirst))
                        earliest = plan.Latest - 0.5;

                    // 终点已能攻击，但直线可能停在 R+2 之外。此时直接回到终点，仍遵守最早到达时间。
                    returnNow = outside && !leaving && !plan.StageFirst;
                    if (returnNow)
                        plan.NotBefore = arriveBy.Earliest ?? now;
                }

                // 即使下一次仍站在原点，只要有空闲也可先回近战，随后再回来处理机制。
                if (!gapCloseOnly && (hasWaypoints || plan.StageFirst ||
                    Distance(position, destination) > SimMovementController.NetworkArrivalTolerance))
                {
                    if (hasWaypoints)
                    {
                        foreach (var waypoint in waypoints)
                        {
                            if (!Finite(waypoint.X) || !Finite(waypoint.Y) || Math.Abs(waypoint.X) > 1000 || Math.Abs(waypoint.Y) > 1000)
                                throw new ArgumentOutOfRangeException(nameof(waypoints), "途經點必須位於網路座標範圍內。");
                            plan.Points.Add(waypoint);
                        }
                        plan.Points.Add(destination);
                        plan.RequiredRoute = new Queue<Vector2>(plan.Points);
                    }
                    else if (straight || plan.StageFirst || returnNow)
                        plan.Points.Add(destination);
                    else
                        plan.Points.AddRange(CreateRoute(position, destination, state.Actor.BehaviorOptions.RouteAngleDegrees, _movementRandom));

                    if (!hasWaypoints && now + TravelTime(position, plan) > plan.Latest)
                    {
                        plan.Points.Clear();
                        plan.Points.Add(destination);
                        plan.StageFirst = false;
                    }

                    // 繁中服分支（2026-12-28）：先繞開危險區再算趕不趕得上；衝刺會改走直線，所以再查一次。
                    GuardRoute(plan, position);
                    if (TrySprint(plan, position, now, state.Actor.BehaviorOptions.CatchUp))
                        GuardRoute(plan, position);

                    var reachable = Math.Max(earliest, now + TravelTime(position, plan));
                    plan.Arrival = immediate || returnNow ? reachable : Math.Max(reachable, arriveBy.Sample(fraction, reachable));
                }
                else
                    plan.Arrived = true;

                if (CanResumeMovement(state, _scheduler.ElapsedSeconds))
                    _movement.Stop(actor);

                if (plan.Speed == RunSpeed || plan.Arrived)
                    SetSprintEffect(state, false);

                state.Move = plan;
                state.HeldUntil = UptimeHold.None;
                state.Anchor = destination;
                state.Initialized = true;
                state.ManualMovement = false;

                if (plan.Immediate)
                    CancelOwnCast(state);

                QueueTick(plan.Immediate || returnNow || plan.StageFirst && plan.StageAt <= now);
            }
        }

        // 只在原线段上停留。横穿目标圈时取靠近终点的交点。
        private static Vector2? MeleePointOnLine(Vector2 position, Vector2 destination, Vector2 center, float radius)
        {
            var delta = destination - position;
            if (delta.Length() <= SimMovementController.NetworkArrivalTolerance)
                return null;

            var offset = position - center;
            var roots = Utils.EquationHelper.SolveQuadratic(delta.LengthSquared(), 2 * Vector2.Dot(offset, delta),
                offset.LengthSquared() - radius * radius);
            if (!roots.HasValue)
                return null;

            var (enter, exit) = roots.Value;
            var t = exit < 1 ? exit : enter;
            if (t <= 0 || t >= 1)
                return null;
            return position + delta * (float)t;
        }

        // 圈外立即回近战，圈内提前靠向分散方向。两段路程外留 0.5 秒给坐标同步和走位轮询。
        private static void PlanMeleeApproach(MovePlan plan, Vector2 position, Vector2 staging, bool outside, double now, double fraction)
        {
            var approach = Distance(position, staging);
            var spare = plan.Latest - now - (approach + Distance(staging, plan.Destination)) / (RunSpeed / 10.0) - 0.5;
            if (spare <= 0 || approach <= SimMovementController.NetworkArrivalTolerance)
                return;

            plan.Points.Add(staging);
            plan.StageFirst = true;
            // 两段按可用时间分别起跑，避免单时限走位再为两段重复扣除同步余量。
            plan.Windowed = true;
            plan.StageAt = outside ? now : now + Math.Min(spare / 2, 0.5 + fraction * 1.5);
        }

        /// <summary>机制站位约束结束后，近战主动回到可攻击距离；不依赖空闲走动的半径与冷却。</summary>
        private void UpdateMeleeReturn(State state, double now)
        {
            if (state.Actions?.Melee != true || state.Move != null || state.ManualMovement || state.Actor.IsMoving)
                return;

            var position = state.Actor.Pos;
            var radius = _targetRadius + 2;

            if (Distance(position, _targetPosition) <= radius + 1)
                return;

            var destination = _targetPosition + Polar(radius, _targetPosition.HeadingTo(position));
            // 繁中服分支（2026-12-28）：回近戰的落點在危險區時往兩側找，整圈都不安全就先留在原地。
            if (Hazards != null && !Hazards.IsSafe(destination))
            {
                var heading = _targetPosition.HeadingTo(position);
                var spots = Enumerable.Range(1, 12).SelectMany(step => new[] { step * π / 12, -step * π / 12 })
                    .Select(turn => _targetPosition + Polar(radius, heading + turn)).Where(Hazards.IsSafe).Take(1).ToArray();
                if (spots.Length == 0)
                    return;
                destination = spots[0];
            }
            var plan = new MovePlan
            {
                Destination = destination,
                Immediate = true,
                ReturnToMelee = true,
                HoldUntil = now
            };
            plan.Points.Add(destination);
            plan.Arrival = now + TravelTime(position, plan);
            plan.Latest = plan.Arrival + 1;
            state.Move = plan;
            // 后续闲逛以新的近战位置为中心，不再回到已经结束的远处机制点。
            state.Anchor = destination;
        }

        private void CancelMeleeApproach(State state, double now)
        {
            var plan = state.Move;
            if (plan == null || !plan.ReturnToMelee && !(plan.StageFirst && plan.Point == 0))
                return;

            _movement.Stop(state.Actor);
            SetSprintEffect(state, false);

            if (plan.ReturnToMelee)
            {
                state.Move = null;
                state.Anchor = state.Actor.Pos;
                state.NextIdle = now + 3;
                return;
            }

            // 换目标或无法继续攻击时，只取消贪刀绕路，保留机制目的地和期限。
            plan.Points.Clear();
            plan.Points.Add(plan.Destination);
            plan.Point = 0;
            plan.StageFirst = false;
        }

        private void UpdateMovement(State state, double now)
        {
            var actor = state.Actor;
            var plan = state.Move;

            if (plan == null && LeaveHazard(state, now))
                plan = state.Move;

            if (plan == null)
            {
                if (state.ManualMovement && !actor.IsMoving)
                {
                    state.ManualMovement = false;
                    state.Anchor = actor.Pos;
                    state.NextIdle = now + 4;
                    // 繁中服分支（2026-12-23）：預設直接下的移動、定身或擊退結束後同樣等 UptimeDelay；被中斷的機制站位要等它原本的停留結束。
                    state.UptimeFrom = UptimeHold.RepositionFrom(now, state.HeldUntil, UptimeDelay);
                }

                return;
            }

            if (plan.Follow != null)
            {
                UpdateFollowing(state, plan, now);
                return;
            }

            if (TryGapClose(state, plan, now))
                return;

            if (plan.Arrived)
            {
                if (now >= plan.HoldUntil)
                {
                    state.Move = null;
                    state.NextIdle = now + 3 + _random.NextDouble() * 3;
                    // 繁中服分支（2026-12-23）：只有機制站位結束後要等 UptimeDelay；回近戰、閒晃、翅膀集合走完不用等。
                    if (!IsOptional(plan))
                        state.UptimeFrom = now + UptimeDelay;
                }

                return;
            }

            if (plan.RequiredRoute != null)
            {
                if (actor.IsMoving)
                    return;
                if (plan.RequiredRoute.Count == 0)
                {
                    plan.Arrived = true;
                    SetSprintEffect(state, false);
                    return;
                }

                // 移动控制器沿路推进队列。被定身打断后，从剩余路线继续。
                plan.Point = plan.Points.Count - plan.RequiredRoute.Count;
                if (GuardRoute(plan, actor.Pos) && plan.RequiredRoute == null)
                    return;
                TrySprint(plan, actor.Pos, now, state.Actor.BehaviorOptions.CatchUp);
                if (!MustRun(state, now))
                    return;

                if (actor.RemainingCastTime > SlideSeconds)
                    CancelOwnCast(state);
                _movement.MoveNetworkPath(actor, plan.RequiredRoute, plan.Speed);
                plan.Running = true;
                SetSprintEffect(state, plan.Speed > RunSpeed);
                return;
            }

            var position = actor.Pos;
            if (!actor.IsMoving)
            {
                while (plan.Point < plan.Points.Count && Distance(position, plan.Points[plan.Point]) <=
                    SimMovementController.NetworkArrivalTolerance)
                    plan.Point++;

                if (plan.Point == plan.Points.Count)
                {
                    plan.Arrived = true;
                    SetSprintEffect(state, false);
                    return;
                }
            }
            else if (plan.Windowed || _movement.HasSentDestination(actor, plan.Destination))
            {
                // 按区间安排到位时只在每段起点决定是否冲刺。发出终点包后等客户端同步。
                return;
            }

            // 到位时间只用于规划和冲刺，迟到也继续赶路；机制是否成功按判定时的实际位置决定。
            // 延迟或原生插值较慢时，先删去可选绕路，再按需要开启冲刺。
            var shortcut = plan.Points.Count - plan.Point > 1 && now + TravelTime(position, plan) > plan.Latest - 0.1;
            if (shortcut)
            {
                plan.Points.Clear();
                plan.Points.Add(plan.Destination);
                plan.Point = 0;
                plan.StageFirst = false;
            }

            if (TrySprint(plan, position, now, state.Actor.BehaviorOptions.CatchUp))
                CancelOwnCast(state);
            else if (shortcut)
                _movement.Stop(actor);
            else if (actor.IsMoving)
                return;

            // 繁中服分支（2026-12-28）：每一段出發前確認不會穿過危險區；要繞路時下一次更新改走途經點。
            if (GuardRoute(plan, position) && plan.RequiredRoute != null)
            {
                // 途中換速已不會先停下（上游 2026-12），這裡要自己停，才不會照原本的直線穿過危險區。
                if (actor.IsMoving)
                    _movement.Stop(actor);
                QueueTick(true);
                return;
            }

            var casting = actor.RemainingCastTime;
            var run = MustRun(state, now);
            var slide = !run && state.Actions?.Caster == true &&
                state.OwnCast != 0 && casting > 0 && casting <= SlideSeconds;

            if (!run && !slide)
                return;

            var next = plan.Points[plan.Point];

            // 滑步与提前接近不能绕过延迟到达；最后一段仍由实体等待到合理时刻再完成。
            if (!plan.Immediate && plan.Point == plan.Points.Count - 1 && now + Distance(position, next) / (plan.Speed / 10.0) < plan.NotBefore)
                return;

            if (casting > 0 && !slide && casting > SlideSeconds)
                CancelOwnCast(state);

            // 显式技能不由自动行为取消；急迫移动仍可出发，避免自动读条占住机制窗口。
            if (slide)
            {
                var delta = next - position;
                var length = delta.Length();
                var step = Math.Min(length, (float)(6 * SlideSeconds));

                if (step < 0.1)
                    return;

                next = position + delta / length * step;
            }

            if (run && !(plan.StageFirst && plan.Point == 0))
                plan.Running = true;

            // 途中换速沿最后发出的位置继续，避免从尚未同步的客户端坐标重新起跑。
            _movement.FollowNetworkTo(actor, next, plan.Speed);
            SetSprintEffect(state, plan.Speed > RunSpeed);
        }

        private void SetSprintEffect(State state, bool enabled)
        {
            if (state.Sprinting == enabled)
                return;

            state.Sprinting = enabled;
            state.SprintEffect?.Cancel();

            if (_sprintEffect == null)
                return;

            // 在同一调度线程应用状态，离开行为锁后再进入实体管理，避免锁顺序反转。
            state.SprintEffect = _scheduler.ScheduleAfter(0, () =>
            {
                lock (_gate)
                    if (_disposed || !_states.ContainsKey(state.Actor) || state.Sprinting != enabled)
                        return;

                _sprintEffect(state.Actor, enabled);
            }, enabled ? "顯示模擬隊員衝刺狀態" : "移除模擬隊員衝刺狀態");
        }

        // 每段移动最多开启一次冲刺；下一条移动指令重新从正常跑速开始。
        private static bool TrySprint(MovePlan plan, Vector2 position, double now, bool catchUp)
        {
            if (plan.Speed != RunSpeed)
                return false;

            // 显式区间允许抽到截止时刻，等待起跑的一次行为轮询不应触发冲刺。
            if (now + TravelTime(position, plan) <= plan.Latest + (plan.Windowed ? TickSeconds : 0))
                return false;

            plan.Speed = 78;
            plan.Immediate = plan.Running = true;
            plan.StageFirst = false;
            if (plan.RequiredRoute == null)
            {
                plan.Points.Clear();
                plan.Points.Add(plan.Destination);
                plan.Point = 0;
            }
            // 繁中服分支（2026-12-28）：衝刺也趕不到時再加快；0.4 秒是單段路程的輪詢與插值餘量（見 TravelTime）。
            if (catchUp && now + TravelTime(position, plan) > plan.Latest)
                plan.Speed = SimActorBehaviorOptions.CatchUpSpeed((TravelTime(position, plan) - 0.2) * plan.Speed / 10, plan.Latest - now - 0.4);
            return true;
        }

        private bool MustRun(State state, double now)
        {
            var plan = state.Move;
            return plan != null && !plan.Arrived && (plan.Immediate || plan.Running || plan.StageFirst && plan.Point == 0 && now >= plan.StageAt ||
                now + TravelTime(state.Actor.Pos, plan) >= plan.Arrival);
        }

        private bool CanWait(State state, double now, double duration)
        {
            var plan = state.Move;
            return plan == null || plan.Arrived || !plan.Immediate && !(plan.StageFirst && plan.Point == 0) &&
                now + duration + TravelTime(state.Actor.Pos, plan) < plan.Arrival;
        }

        private static double TravelTime(Vector2 origin, MovePlan plan)
        {
            double distance = 0;

            for (var i = plan.Point; i < plan.Points.Count; i++)
            {
                distance += Distance(origin, plan.Points[i]);
                origin = plan.Points[i];
            }

            var duration = distance / (plan.Speed / 10.0);
            var remaining = plan.Points.Count - plan.Point;
            // 指定区间时按路程倒推出发时间。普通绕路需在每个拐点等坐标同步，必经路线会连续发送。
            if (plan.Windowed)
                return duration + (plan.RequiredRoute == null ? 0.2 * (remaining - 1) : 0);

            // 单个截止时刻沿用原有的轮询和原生插值余量。
            return duration + 0.2 * remaining + 0.2;
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        /// <summary>先随机初始偏角和左右方向，再逐步回到直达路线；拐点数量随路程增加，偏移始终随距离缩放。</summary>
        internal static Vector2[] CreateRoute(Vector2 origin, Vector2 destination, double angleDegrees, Random random)
        {
            var delta = destination - origin;
            var distance = delta.Length();

            if (angleDegrees <= 0 || distance < 0.5f)
                return new[]
                {
                    destination
                };

            var direction = delta / distance;
            var right = direction.RotateDir(-1, 4);
            var angle = (random.NextDouble() * angleDegrees).Deg();
            var side = random.Next(2) == 0 ? -1 : 1;
            var lead = distance * (0.2 + random.NextDouble() * 0.1);
            var leadOffset = Polar(lead, side * angle);
            var points = new List<Vector2>(4)
            {
                origin + direction * leadOffset.Y + right * leadOffset.X,
            };

            if (distance >= 5)
                points.Add(origin + direction * (distance * 0.65f) + right * (leadOffset.X * 0.75f));

            if (distance >= 12)
                points.Add(origin + direction * (distance * 0.85f) + right * (leadOffset.X * 0.25f));

            points.Add(destination);

            // 场地边缘不能因为演出绕路超出网络坐标可表达的范围。
            if (points.Exists(point => Math.Abs(point.X) > 1000 || Math.Abs(point.Y) > 1000))
                return new[]
                {
                    destination
                };

            return points.ToArray();
        }
    }
}
