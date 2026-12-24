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

        /// <summary>練習者是近戰 DPS 且活著時的位置，模擬近戰站他的另一側；其他情況（含示範模式、重播）為 null。</summary>
        internal Func<(bool Melee, Vector2 Pos)?> PracticePlayer { get; set; }

        /// <summary>傳回 true 表示這位隊員這次由輸出站位管理，不再回近戰、不閒晃。</summary>
        private bool UpdateUptime(State state, double now)
        {
            var actor = state.Actor;
            var actions = state.Actions;
            if (actions == null || !actor.BehaviorOptions.UptimePositioning)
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
        private static bool HasOwnTarget(State state) => state.Target != null && state.Target.IsActive;

        /// <summary>拿著另一個首領的一仇：離開會把那個首領帶走，照原本的規則。</summary>
        private bool HoldsAnotherBoss(SimActor actor)
            => _bossStates.Any(entry => entry.Key != _target && entry.Value.Target == actor &&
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
                    HasOwnTarget(other) || SimEntityManager.IsTankJob(actor.Job))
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
    }
}
