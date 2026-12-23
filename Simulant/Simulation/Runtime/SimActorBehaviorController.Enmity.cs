using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    public enum EnmityFollowMode
    {
        Disabled,
        FacingOnly,
        MoveAndFace
    }

    internal sealed partial class SimActorBehaviorController
    {
        private sealed class BossState
        {
            internal EnmityFollowMode Mode;
            internal SimActor[] EnmityOrder = Array.Empty<SimActor>();
            internal SimActor Target;
            internal double SuspendedUntil;
            // 繁中服分支：「誰拿著一仇才拉得動」的篩選（null 表示不篩，行為同原版）。
            // 讀寫都在 _gate 內（SetEnmityFollowMode、SetEnmityPullFilter、更新迴圈）。
            internal Func<SimActor, bool> MayPull;
        }

        private const byte BossRunSpeed = 90;
        private const float BossStopOffset = 2.5f;
        private readonly Dictionary<SimActor, BossState> _bossStates = new Dictionary<SimActor, BossState>();

        private BossState GetBossState(SimActor boss)
        {
            if (!_bossStates.TryGetValue(boss, out var state))
            {
                state = new BossState();
                _bossStates.Add(boss, state);
            }

            return state;
        }

        internal EnmityFollowMode GetEnmityFollowMode(SimActor boss)
        {
            lock (_gate)
                return _bossStates.TryGetValue(boss, out var state) ? state.Mode : EnmityFollowMode.Disabled;
        }

        internal void SetEnmityFollowMode(SimActor boss, EnmityFollowMode mode)
        {
            if (!Enum.IsDefined(typeof(EnmityFollowMode), mode))
                throw new ArgumentOutOfRangeException(nameof(mode));

            lock (_gate)
            {
                if (_disposed)
                    return;

                var state = GetBossState(boss);
                // 繁中服分支：每次設定跟隨模式都先清掉拉動篩選（要先於「模式相同就返回」），
                // 這樣直接設 FollowTopEnmity 的地方（P1 開怪拉怪、P22 鏡中奇遇）都沒有篩選，行為同原版。
                state.MayPull = null;
                if (state.Mode == mode)
                    return;

                if (mode != EnmityFollowMode.MoveAndFace)
                    _movement.StopEnmityPursuit(boss);

                state.Mode = mode;
                if (mode != EnmityFollowMode.Disabled)
                    QueueTick(immediate: true);
            }
        }

        /// <summary>
        /// 繁中服分支：設定拉動篩選。只在模式是 MoveAndFace 時有意義：一仇不通過篩選時，首領只轉向、不追（每次更新都判斷，
        /// 中途挑釁立即生效）。再次設定跟隨模式時會被清掉。
        /// 模式不是 MoveAndFace 時仍保存篩選但不排更新；篩選與目前相同時不重複排更新。唯一的呼叫端是
        /// <see cref="SimActor.FollowTopEnmityPulledOnlyBy"/>（只有絕 光暗未來殲滅戰使用），它先設成 MoveAndFace，所以其他副本不經過這裡。
        /// </summary>
        internal void SetEnmityPullFilter(SimActor boss, Func<SimActor, bool> mayPull)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                var state = GetBossState(boss);
                var changed = state.MayPull != mayPull;
                state.MayPull = mayPull;
                // 篩選只在 MoveAndFace 才會用到（見 UpdateBossFollow）：其他模式只保存篩選、不排更新；
                // 篩選沒變也不重複排更新。
                if (changed && state.Mode == EnmityFollowMode.MoveAndFace)
                    QueueTick(immediate: true);
            }
        }

        /// <summary>繁中服分支：讀取目前的拉動篩選（沒有狀態或沒設定時為 null），讓暫時關閉跟隨的呼叫端能還原。</summary>
        internal Func<SimActor, bool> GetEnmityPullFilter(SimActor boss)
        {
            lock (_gate)
                return _bossStates.TryGetValue(boss, out var state) ? state.MayPull : null;
        }

        internal void StopEnmityFollow()
        {
            lock (_gate)
            {
                foreach (var boss in _bossStates.Keys)
                    _movement.StopEnmityPursuit(boss);
                _bossStates.Clear();
            }
        }

        internal void SetBossEnmity(SimActor boss, SimActor[] enmityOrder)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                var state = GetBossState(boss);
                state.EnmityOrder = enmityOrder;
                // 繁中服分支（模擬重播）：記下仇恨順序的變化。
                Simulant.SimReplay.ReplayCapture.Current?.Enmity(boss, enmityOrder);

                // 挑衅、退避的日志发出前，触发器就应能读到新一仇。
                UpdateBossTarget(boss, state);
                QueueTick(immediate: state.Mode != EnmityFollowMode.Disabled);
            }
        }

        internal void RemoveBoss(SimActor boss)
        {
            lock (_gate)
                _bossStates.Remove(boss);
        }

        internal void SuspendBoss(SimActor boss, double seconds)
        {
            lock (_gate)
                if (_bossStates.TryGetValue(boss, out var state))
                    state.SuspendedUntil = Math.Max(state.SuspendedUntil, _scheduler.ElapsedSeconds + seconds);
        }

        private static void UpdateBossTarget(SimActor boss, BossState state)
        {
            var target = state.EnmityOrder.FirstOrDefault(actor => actor.IsActive && actor.Entity.Hp > 0);
            if (state.Target != target)
            {
                boss.Entity.SetNetworkTarget(target?.Entity);
                state.Target = target;
            }
        }

        private void UpdateBossFollow(SimActor boss, BossState state, double now)
        {
            if (!boss.IsActive)
                return;

            // 一仇死亡或复活也会改变当前目标。跟随模式和读条只限制追击与转向。
            UpdateBossTarget(boss, state);
            if (state.Mode == EnmityFollowMode.Disabled)
                return;

            var target = state.Target;
            if (target == null || boss.MovementLocked || boss.RecoveringFromAction(now) || now < state.SuspendedUntil || boss.Entity.Hp == 0 ||
                boss.Entity.CastingActionId != 0 || !boss.Entity.IsTargetable || !_movement.CanPursueEnmity(boss))
            {
                _movement.StopEnmityPursuit(boss);
                return;
            }

            var position = boss.Pos;
            var direction = target.Pos - position;
            var distance = direction.Length();
            var stopDistance = boss.Entity.HitboxRadius + BossStopOffset;
            // 繁中服分支：有拉動篩選且一仇不通過時，走下面「只轉向」的同一條路。
            var mayPull = state.MayPull == null || state.MayPull(target);
            if (state.Mode == EnmityFollowMode.MoveAndFace && mayPull && distance > stopDistance + SimMovementController.NetworkArrivalTolerance)
            {
                var destination = position + direction * ((distance - stopDistance) / distance);
                // 网络位置回修可能向后，首领面向仍由一仇的实际位置决定。
                _movement.PursueEnmity(boss, destination, BossRunSpeed, (float)direction.Heading());
                return;
            }

            _movement.StopEnmityPursuit(boss);
            FaceDirection(boss, direction, BossRunSpeed);
        }
    }
}
