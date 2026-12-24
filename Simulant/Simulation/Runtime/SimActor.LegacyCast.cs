using Simulant.Game.Data;
using System;
using System.Collections.Generic;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 繁中服分支：保留原作者改用 ActionDef 之前的讀條與施放介面，給絕 光暗未來、絕 亞歷山大、極 永恆黑暗殲滅戰使用。
    /// 讀條的生命週期和新介面共用 StartCast；差別只在結算時不做命中判定，由副本自己的判定節點處理。
    /// </summary>
    public sealed partial class SimActor
    {
        /// <summary>模拟实体咏唱的入口（技能枚举泛型）。让非本机的网络战斗角色读条并播放技能演出。</summary>
        /// <param name="omenDelay">预兆显示的延迟秒数，默认立即显示。是否有预兆由技能表决定。</param>
        /// <param name="omenPosition">可选的预兆落点（ACT 坐标），用于同帧移动包尚未更新实体的情况。</param>
        /// <param name="omenHeading">可选的预兆朝向，默认使用开始读条时的实体朝向。</param>
        /// <param name="castTime">可选的实际咏唱秒数，未指定时使用技能表时长减 0.3 秒。</param>
        /// <param name="effectDelay">读条结束至结算演出的秒数；默认 0.3 秒，瞬发默认 0。</param>
        /// <param name="executeOnFinish">是否自动播放结算；由机制判定节点显式执行时设为 false。</param>
        /// <param name="packetTargetCapacity">自动结算时用于生成日志的实战结算包目标容量。</param>
        /// <param name="interruptible">是否显示可打断的读条，并允许插言和伤头取消结算。</param>
        public void Cast<TActionEnum>(TActionEnum actionId, float omenDelay = 0, SimActor target = null,
            Vector3? omenPosition = null, float? omenHeading = null, float? castTime = null, float? effectDelay = null,
            bool executeOnFinish = true, int? packetTargetCapacity = null, bool interruptible = false)
            where TActionEnum : struct, Enum
            => Cast(Convert.ToUInt32(actionId), omenDelay, target, omenPosition, omenHeading, castTime, effectDelay,
                executeOnFinish, packetTargetCapacity, interruptible);

        /// <summary>模拟实体咏唱的入口。让非本机的网络战斗角色读条并播放技能演出。</summary>
        /// <param name="omenDelay">预兆显示的延迟秒数，默认立即显示。是否有预兆由技能表决定。</param>
        /// <param name="omenPosition">可选的预兆落点（ACT 坐标），用于同帧移动包尚未更新实体的情况。</param>
        /// <param name="omenHeading">可选的预兆朝向，默认使用开始读条时的实体朝向。</param>
        /// <param name="castTime">可选的实际咏唱秒数，未指定时使用技能表时长减 0.3 秒。</param>
        /// <param name="effectDelay">读条结束至结算演出的秒数；默认 0.3 秒，瞬发默认 0。</param>
        /// <param name="executeOnFinish">是否自动播放结算；由机制判定节点显式执行时设为 false。</param>
        /// <param name="packetTargetCapacity">自动结算时用于生成日志的实战结算包目标容量。</param>
        /// <param name="interruptible">是否显示可打断的读条，并允许插言和伤头取消结算。</param>
        public void Cast(uint actionId, float omenDelay = 0, SimActor target = null,
            Vector3? omenPosition = null, float? omenHeading = null, float? castTime = null, float? effectDelay = null,
            bool executeOnFinish = true, int? packetTargetCapacity = null, bool interruptible = false)
        {
            var definition = new ActionDef(actionId, packetTargetCapacity, interruptible: interruptible);
            if (castTime.HasValue)
                definition = definition.Duration(castTime.Value);
            StartCast(definition, target, omenPosition, omenHeading, executeOnFinish, omenDelay, effectDelay, () =>
            {
                if (GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(actionId, out var action))
                    ExecuteCore(action, target, omenPosition, omenHeading, packetTargetCapacity: packetTargetCapacity);
            });
        }

        public void Execute<TActionEnum>(TActionEnum actionId, IEnumerable<SimActor> hitTargets = null,
            int? packetTargetCapacity = null)
            where TActionEnum : struct, Enum
            => Execute(Convert.ToUInt32(actionId), hitTargets, packetTargetCapacity);

        public void Execute(uint actionId, IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
        {
            BehaviorController?.ManualAction(this);
            ExecuteAction(actionId, hitTargets: hitTargets, packetTargetCapacity: packetTargetCapacity);
        }

        internal void ExecuteAction<TActionEnum>(TActionEnum actionId, SimActor target = null,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
            where TActionEnum : struct, Enum
            => ExecuteAction(Convert.ToUInt32(actionId), target, hitTargets, packetTargetCapacity);

        internal void ExecuteAction(uint actionId, SimActor target = null, IEnumerable<SimActor> hitTargets = null,
            int? packetTargetCapacity = null)
        {
            lock (_castGate)
            {
                if (!CanStartAction || !GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(actionId, out var action))
                    return;

                CancelCast();
                if (CanStartAction && _cast == null)
                    ExecuteCore(action, target, hitTargets: hitTargets, packetTargetCapacity: packetTargetCapacity);
            }
        }

        private void ExecuteCore(ActionRow action, SimActor target, Vector3? effectOrigin = null, float? effectHeading = null,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
        {
            if (target != null)
            {
                if (target.IsActive && target.Entity.IsTargetable && target.Entity.Hp != 0)
                {
                    RecoverAfterAction();
                    Entity.ExecuteActionEffect(action.RowId, target.Entity);
                    CombatLog?.Ability(Entity, action.RowId, target.Entity, effectOrigin, effectHeading, 0, LoggedHits(hitTargets),
                        packetTargetCapacity);
                }
                return;
            }

            RecoverAfterAction();
            var timeline = unchecked((int)action.AnimationEnd.RowId);
            if (timeline >= 0)
            {
                Entity.ResetBaseTimeline();
                Entity.PlayBlendTimeline((ushort)timeline);
            }
            CombatLog?.Ability(Entity, action.RowId, null, effectOrigin, effectHeading, 0, LoggedHits(hitTargets), packetTargetCapacity);
        }
    }
}
