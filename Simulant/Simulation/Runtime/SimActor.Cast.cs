using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation.Timeline;
using System;
using System.Numerics;
using System.Threading;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Simulation.Runtime
{
    /// <summary>一次施法独有的读条和结算。取消读条时一并撤销尚未执行的效果和回调。</summary>
    public sealed class SimCast
    {
        internal double EndsAt;
        // 繁中服分支（重播播放速度）：不含追加讀條的秒數（模擬時間），切換速度時用來換算讀條條的進度。
        internal float Duration;
        internal SimScheduledAction DisplayCompletion;
        internal SimScheduledAction EffectCompletion;
        internal Vector3? OmenPosition;
        internal float? OmenHeading;
        // 繁中服分支（讀條後的停頓）：追加讀條秒數與自動結算的排程時間（沒有自動結算時為 null），決定要不要保持詠唱姿勢、保底多久。
        internal float ExtraCastSeconds;
        internal double? EffectAt;
        // 繁中服分支：結算演出已經播放，動作還在進行（追加讀條期間）。
        internal bool EffectPlayed;
        /// <summary>繁中服分支：舊介面（見 SimActor.LegacyCast.cs）的結算演出；null 時走技能定義的判定與結算。</summary>
        internal Action LegacyEffect;
        private Action<ActionResult> _onHit;

        internal SimCast(ActionDef action, SimActor target)
        {
            Action = action;
            Target = target;
        }

        public ActionDef Action { get; }
        public SimActor Target { get; }
        /// <summary>只有实际结算后才有结果。未起读、已取消和仍在读条时均为空。</summary>
        public ActionResult Result { get; private set; }

        /// <summary>在技能实际结算后处理命中名单，包括打空的情况。</summary>
        public SimCast OnHit(Action<ActionResult> onHit)
        {
            SimTimeline.ValidateAction(onHit, nameof(onHit));
            _onHit += onHit;
            return this;
        }

        internal void Complete(ActionResult result)
        {
            Result = result;
            _onHit?.Invoke(result);
        }
    }

    public sealed partial class SimActor
    {
        private readonly object _castGate = new object();
        private volatile SimCast _cast;

        // 自动读条从起读锁到实际结算，覆盖读条显示结束后的等待。外部读条仍按原生状态判断。
        internal bool CastLocksEnmity => _cast?.Action.LockDuringCast ?? Entity.CastingActionId != 0;

        // 繁中服分支（2026-12-15，讀條後的停頓）：讀條條已結束、詠唱姿勢還沒收掉的讀條，和它的保底收尾。
        // 不算進行中的讀條（_cast、HasPendingAction、RemainingCastTime 的意思不變），見 CastPoseHold。
        private SimCast _heldCast;
        private SimScheduledAction _heldCastFallback;

        /// <summary>繁中服分支（讀條後的停頓）：是否要保持詠唱姿勢。看不到的輔助施法者設成 false（SimScene.SpawnHelpers）。</summary>
        internal bool HoldsCastPose { get; set; } = true;

        private bool CanStartAction => Manager.CastsEnabled && IsActive;

        /// <summary>
        /// 读条结束后自动结算。省略 target 或传 null 时以自身为主目标，单体技能默认命中自身。
        /// 指定 omenPosition 只改变落点，仍保留主目标。无主目标时用 <see cref="CastUntargeted"/>。
        /// 通过返回值读取结果或登记命中回调。
        /// </summary>
        public SimCast Cast(ActionDef action, SimActor target = null, float? heading = null,
            Vector3? omenPosition = null, float? omenDelay = null)
            => StartCast(action, target ?? this, omenPosition, heading, true, omenDelay);

        /// <summary>无主目标读条，到期自动结算。单体技能无人命中，范围技能仍按落点筛选受击者。</summary>
        public SimCast CastUntargeted(ActionDef action, Vector3? omenPosition = null, float? heading = null,
            float? omenDelay = null)
            => StartCast(action, null, omenPosition, heading, true, omenDelay);

        /// <summary>只显示读条，省略 target 或传 null 时以自身为主目标。由独立时间轴节点另行结算。</summary>
        public void BeginCast(ActionDef action, SimActor target = null, float? heading = null,
            Vector3? omenPosition = null, float? omenDelay = null)
            => StartCast(action, target ?? this, omenPosition, heading, false, omenDelay);

        /// <summary>只显示无主目标读条及预兆，由机制另行结算。</summary>
        public void BeginCastUntargeted(ActionDef action, Vector3? omenPosition = null, float? heading = null,
            float? omenDelay = null)
            => StartCast(action, null, omenPosition, heading, false, omenDelay);

        private SimCast StartCast(ActionDef definition, SimActor target, Vector3? omenPosition, float? omenHeading,
            bool automatic, float? omenDelay, float? effectDelay = null, Action legacyEffect = null)
        {
            var state = new SimCast(definition, target)
            {
                OmenPosition = omenPosition,
                OmenHeading = omenHeading,
                LegacyEffect = legacyEffect
            };
            var actionId = definition.Id;
            var castTime = definition.CastTimeOverride;

            BehaviorController?.ManualAction(this);

            if (castTime.HasValue)
                SimTimeline.ValidateSeconds(castTime.Value, nameof(castTime));

            lock (_castGate)
            {
                if (!CanStartAction || !GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(actionId, out var action))
                    return state;

                var duration = castTime ?? CastDuration(action.Cast100ms);
                var extraCastTime = action.ExtraCastTime100ms / 10f;
                var delayAfterCast = effectDelay ?? (duration > 0 ? 0.3f : 0);
                SimTimeline.ValidateSeconds(delayAfterCast, nameof(effectDelay));
                CancelCast();

                // 取消日志的回调可以停止会话或开始另一条读条。
                if (!CanStartAction || _cast != null)
                    return state;

                if (BossBehaviorController != null && definition.LockDuringCast)
                    _movement.StopEnmityPursuit(this);

                var targetPos = omenPosition ?? Entity.Pos3D;
                var castHeading = omenHeading ?? Entity.Heading;
                // 繁中服分支（重播播放速度）：客戶端照真實時間走讀條，要換算成目前速度下的秒數（一般模擬的速度固定是 1）。
                var rate = Manager.Scheduler.ReplayRate;
                Entity.ActorCast((ushort)actionId, ActionType.Action, (float)((omenDelay ?? definition.OmenDelay) / rate), actionId,
                    ReplayCastTime.PacketSeconds(duration, extraCastTime, rate),
                    target?.Id ?? 0xE0000000u, castHeading, definition.Interruptible, targetPos);

                var scheduler = Manager.Scheduler;
                state.EndsAt = scheduler.ElapsedSeconds + duration;
                state.Duration = duration;
                state.ExtraCastSeconds = extraCastTime;
                _cast = state;

                void ScheduleEffect()
                {
                    state.EffectAt = scheduler.ElapsedSeconds + duration + delayAfterCast;
                    state.EffectCompletion = scheduler.ScheduleAfter(duration + delayAfterCast,
                        () => PlayCastEffect(state), "技能 " + actionId + " 結算演出");
                }

                try
                {
                    // 同时到期时，普通读条先结束，追加读条先播放结算。
                    if (automatic && extraCastTime > 0)
                        ScheduleEffect();
                    state.DisplayCompletion = scheduler.ScheduleAfter(duration + extraCastTime,
                        () => FinishCastDisplay(state), "技能 " + actionId + " 讀條顯示結束");
                    if (automatic && extraCastTime == 0)
                        ScheduleEffect();

                    if (duration > 0)
                    {
                        CombatLog?.Cast(Entity, action, target?.Entity, duration, omenPosition, omenHeading);
                        // 繁中服分支（模擬重播）：記下首領的讀條，重播清單用它當小機制的名稱。
                        if (HoldsCastPose && BossBehaviorController != null)
                            Simulant.SimReplay.ReplayCapture.Current?.BossCast(action);
                    }
                }
                catch
                {
                    if (_cast == state)
                        CancelCast(finalizeDisplay: true);

                    throw;
                }
                return state;
            }
        }

        /// <summary>
        /// 繁中服分支（模擬重播）：暫停後恢復時，用剩餘時間重送進行中的讀條。暫停期間客戶端的讀條繼續走，
        /// 重送後讀條條會和排程同時結束（讀條會從頭顯示剩下的長度）。
        /// </summary>
        internal void RefreshCast()
        {
            lock (_castGate)
            {
                var state = _cast;
                if (state == null || !IsActive)
                    return;
                var remaining = state.EndsAt - Manager.Scheduler.ElapsedSeconds;
                if (remaining <= 0.05)
                    return;
                Entity.ActorCast((ushort)state.Action.Id, ActionType.Action, 0, state.Action.Id,
                    ReplayCastTime.PacketSeconds((float)remaining, state.ExtraCastSeconds, Manager.Scheduler.ReplayRate),
                    state.Target?.Id ?? 0xE0000000u, state.OmenHeading ?? Entity.Heading, state.Action.Interruptible,
                    state.OmenPosition ?? Entity.Pos3D);
            }
        }

        /// <summary>
        /// 繁中服分支（重播播放速度）：播放中切換速度時，直接改進行中讀條的總長與已讀秒數。
        /// 不重送讀條包，讀條條的進度比例才不會歸零，詠唱動作與預兆也不會重來。
        /// </summary>
        internal void RescaleCast()
        {
            lock (_castGate)
            {
                var state = _cast;
                if (state == null || !IsActive)
                    return;
                var scheduler = Manager.Scheduler;
                var (current, total) = ReplayCastTime.Progress(state.Duration, state.ExtraCastSeconds,
                    state.EndsAt - scheduler.ElapsedSeconds, scheduler.ReplayRate);
                if (current < total)
                    Entity.SetCastProgress(state.Action.Id, current, total);
            }
        }

        internal bool HasPendingAction
        {
            get
            {
                lock (_castGate)
                    return _cast != null;
            }
        }

        internal double RemainingCastTime
        {
            get
            {
                lock (_castGate)
                    return _cast == null ? 0 : Math.Max(0, _cast.EndsAt - Manager.Scheduler.ElapsedSeconds);
            }
        }

        /// <summary>自动战斗取消自己发起的带目标读条。</summary>
        internal void StopTargetedCast()
        {
            lock (_castGate)
                if (_cast?.Target != null && Manager.Scheduler.ElapsedSeconds < _cast.EndsAt)
                    CancelCast();
        }

        /// <summary>取消本角色当前的模拟读条及待播放的结算。</summary>
        public void StopCasting()
        {
            lock (_castGate)
                CancelCast();
        }

        internal bool StopActiveCast(bool interruptibleOnly = false)
        {
            lock (_castGate)
            {
                if (_cast == null || (interruptibleOnly && !_cast.Action.Interruptible) ||
                    Manager.Scheduler.ElapsedSeconds >= _cast.EndsAt)
                    return false;

                CancelCast();
                return true;
            }
        }

        /// <summary>技能表包含结算前的 0.3 秒间隔；显式传入的网络咏唱时长不再扣除。</summary>
        internal static float CastDuration(ushort cast100ms) => Math.Max(0, cast100ms / 10f - 0.3f);

        private void FinishCastDisplay(SimCast state)
        {
            lock (_castGate)
            {
                if (_cast != state)
                    return;

                RecoverAfterAction();
                state.DisplayCompletion = null;
                if (state.EffectCompletion == null)
                    _cast = null;

                try
                {
                    // 繁中服分支（2026-12-15，讀條後的停頓）：開啟時先不收詠唱姿勢，等下一個動作的同一刻才收（見 CastPoseHold）。
                    if (CastPoseHold.ShouldHold(Manager.HoldCastPoseUntilEffect, state.ExtraCastSeconds, HoldsCastPose) && Entity.IsAlive)
                        HoldCastPose(state);
                    else if (!state.EffectPlayed || !Manager.KeepEffectAfterExtraCast)
                        FinalizeCastDisplay(state);
                }
                catch
                {
                    if (_cast == state)
                    {
                        _cast = null;
                        state.EffectCompletion.Cancel();
                    }
                    throw;
                }
            }
        }

        private void PlayCastEffect(SimCast state)
        {
            lock (_castGate)
            {
                if (_cast != state)
                    return;

                state.EffectCompletion = null;
                if (state.DisplayCompletion == null)
                    _cast = null;

                // 繁中服分支（讀條後的停頓）：出招的同一刻才收掉保持中的詠唱姿勢。
                ReleaseHeldCastPose();
                if (!CanStartAction)
                    return;

                var currentActionId = Entity.CastingActionId;
                if (currentActionId != 0 && currentActionId != state.Action.Id)
                    return;

                if (state.LegacyEffect != null)
                {
                    state.LegacyEffect();
                    return;
                }

                var target = state.Target;
                if (target != null && target != this && (!target.IsActive || !target.Entity.IsTargetable || target.Entity.Hp == 0))
                    return;

                state.EffectPlayed = true;
                state.Complete(ResolveAction(state.Action, target, state.OmenPosition, state.OmenHeading));
            }
        }

        private void CancelCast(bool finalizeDisplay = false)
        {
            // 繁中服分支（讀條後的停頓）：新的讀條、瞬發、取消讀條、解除關聯前都先收掉保持中的詠唱姿勢。
            ReleaseHeldCastPose();
            var state = _cast;
            if (state == null)
                return;

            _cast = null;
            var interrupted = CanStartAction && Manager.Scheduler.ElapsedSeconds < state.EndsAt;
            state.EffectCompletion?.Cancel();
            state.DisplayCompletion?.Cancel();
            if (finalizeDisplay || state.DisplayCompletion != null)
                FinalizeCastDisplay(state);
            if (interrupted)
                CombatLog?.Cancel(Entity, state.Action.Id);
        }

        private void FinalizeCastDisplay(SimCast state)
        {
            if (Entity.IsAlive)
                Entity.FinalizeCast(state.Action.Id);
        }

        /// <summary>繁中服分支（讀條後的停頓）：記下讀條條已結束的讀條，保底時間到還沒有下一個動作就收掉。</summary>
        private void HoldCastPose(SimCast state)
        {
            ReleaseHeldCastPose();
            var scheduler = Manager.Scheduler;
            var untilEffect = state.EffectAt.HasValue
                ? Math.Max(0, state.EffectAt.Value - scheduler.ElapsedSeconds)
                : (double?)null;
            _heldCast = state;
            _heldCastFallback = scheduler.ScheduleAfter(CastPoseHold.FallbackSeconds(untilEffect),
                () => ReleaseHeldCastPose(state), "技能 " + state.Action.Id + " 詠唱姿勢保底收尾");
        }

        /// <summary>
        /// 繁中服分支（讀條後的停頓）：收掉保持中的詠唱姿勢（呼叫原本的 FinalizeCastDisplay，只是時間挪到下一個動作的那一刻）。
        /// 出招、移動、播放動作、讀條、取消讀條前呼叫；沒有保持中的詠唱時不做事。
        /// </summary>
        internal void ReleaseHeldCastPose()
        {
            // 沒有保持中的詠唱時不取鎖（多數呼叫都是這種情形；也避免移動控制器持有它的鎖時再取這把鎖，審查意見）。
            if (Volatile.Read(ref _heldCast) == null)
                return;
            lock (_castGate)
            {
                var held = _heldCast;
                if (held == null)
                    return;
                _heldCast = null;
                _heldCastFallback?.Cancel();
                _heldCastFallback = null;
                FinalizeCastDisplay(held);
            }
        }

        /// <summary>繁中服分支（讀條後的停頓）：是否還保持著這一招的詠唱姿勢（讀條沒有被取消、也還沒有下一個動作）。</summary>
        internal bool IsHoldingCastPose(uint actionId)
        {
            lock (_castGate)
                return CastPoseHold.ShouldPlaySelfEffect(_heldCast?.Action.Id, actionId);
        }

        private void ReleaseHeldCastPose(SimCast expected)
        {
            lock (_castGate)
                if (_heldCast == expected)
                    ReleaseHeldCastPose();
        }
    }
}
