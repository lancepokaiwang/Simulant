using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimActor
    {
        internal SimCombatLog CombatLog { get; set; }
        internal Func<uint, Core.Entity.Character> FindLogActor { get; set; }

        public void ExecuteActionEffect<TActionEnum>(TActionEnum actionId, SimActor target, float? heading = null,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
            where TActionEnum : struct, Enum
            => ExecuteActionEffect(Convert.ToUInt32(actionId), target, heading, hitTargets, packetTargetCapacity);

        /// <summary>播放原生技能。hitTargets 是机制判定的结算目标，packetTargetCapacity 是实战结算包的目标容量。</summary>
        public void ExecuteActionEffect(uint actionId, SimActor target, float? heading = null,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
            => ExecuteActionEffect(actionId, target, heading, hitTargets, packetTargetCapacity, 0);

        internal void ExecuteActionEffect<TActionEnum>(TActionEnum actionId, SimActor target, float? heading,
            IEnumerable<SimActor> hitTargets, int? packetTargetCapacity, float animationLock)
            where TActionEnum : struct, Enum
            => ExecuteActionEffect(Convert.ToUInt32(actionId), target, heading, hitTargets, packetTargetCapacity,
                animationLock);

        internal void ExecuteActionEffect(uint actionId, SimActor target, float? heading,
            IEnumerable<SimActor> hitTargets, int? packetTargetCapacity, float animationLock)
        {
            // 繁中服分支（讀條後的停頓）：出招的同一刻才收掉保持中的詠唱姿勢（見 CastPoseHold）。
            ReleaseHeldCastPose();
            RecoverAfterAction();
            Entity.ExecuteActionEffect(actionId, target?.Entity, heading, animationLock);
            CombatLog?.Ability(Entity, actionId, target?.Entity, null, heading, animationLock, AliveOnly(hitTargets), packetTargetCapacity);
        }

        /// <summary>機制的命中名單不包含已陣亡的角色（繁中服分支新增）；只影響產生的戰鬥紀錄。</summary>
        private static IEnumerable<SimActor> AliveOnly(IEnumerable<SimActor> hitTargets)
            => hitTargets?.Where(actor => actor == null || !actor.IsActive || actor.Entity.HP != 0).ToArray();

        public void ExecuteActionEffectAt<TActionEnum>(TActionEnum actionId, Vector3 position, float heading,
            float animationLock = 0, IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
            where TActionEnum : struct, Enum
            => ExecuteActionEffectAt(Convert.ToUInt32(actionId), position, heading, animationLock, hitTargets,
                packetTargetCapacity);

        /// <summary>播放指定落点的技能。如果机制已判定命中名单，传入 hitTargets 以生成逐目标日志。</summary>
        public void ExecuteActionEffectAt(uint actionId, Vector3 position, float heading, float animationLock = 0,
            IEnumerable<SimActor> hitTargets = null, int? packetTargetCapacity = null)
        {
            ReleaseHeldCastPose(); // 繁中服分支（讀條後的停頓）
            RecoverAfterAction();
            Entity.ExecuteActionEffectAt(actionId, position, heading, animationLock);
            CombatLog?.Ability(Entity, actionId, null, position, heading, animationLock, AliveOnly(hitTargets), packetTargetCapacity);
        }

        public void ActorMove(Vector3 position, float heading, byte speed = 20, ActorMoveFlags flags = ActorMoveFlags.None)
        {
            // 繁中服分支（模擬重播）：重播驅動的角色只照紀錄移動（驅動直接呼叫 Entity.ActorMove）。
            if (ReplayDriven)
                return;
            ReleaseHeldCastPose(); // 繁中服分支（讀條後的停頓）
            // 速度 0 也用於原地轉向，不能讓轉向本身反覆延長硬直。
            if (speed == 0 && BossBehaviorController != null && !BossRecovery.AtCenter(Pos))
                RecoverAtCenter(new Vector2(position.X, position.Y));
            Entity.ActorMove(position, heading, speed, flags);
            CombatLog?.Move(Id, position, heading, speed, flags);
        }

        public void ActorSetPos(Vector3 position, float heading)
        {
            if (ReplayDriven)
                return;
            ReleaseHeldCastPose(); // 繁中服分支（讀條後的停頓）
            RecoverAtCenter(new Vector2(position.X, position.Y));
            Entity.ActorSetPos(position, heading);
            CombatLog?.SetPosition(Id, position, heading);
        }

        public void SetTargetable(bool targetable)
            => ActorControl(ActorControlCategory.Targetable, targetable ? 1u : 0u);

        /// <summary>向目标显示连线，默认使用第一个连线槽和常用线宽。</summary>
        public void TetherTo(SimActor target, uint tetherId, uint slot = 0, uint width = 15)
            => ActorControl(ActorControlCategory.Tether, slot, tetherId, target.Id, width);

        /// <summary>取消指定槽位的连线。编号为零时取消该槽上的任意连线。</summary>
        public void CancelTether(uint slot = 0, uint tetherId = 0)
            => ActorControl(ActorControlCategory.TetherCancel, slot, tetherId);

        /// <summary>显示新月岛同款的获取宝物弹窗，物品名称和图标由客户端查表。</summary>
        public void ShowTreasureItem(uint itemId, uint quantity)
            => ActorControl(ActorControlCategory.ShowTreasureItem, 2, itemId, quantity);

        /// <summary>显示物品获得的系统日志和飘字，并播放获取音效。</summary>
        public void ShowItemGain(uint itemId, uint quantity)
        {
            const uint itemGainSound = 18;
            ActorControl(ActorControlCategory.ShowItemGain, itemId, quantity);
            if (itemId != 0 && quantity != 0)
                UIGlobals.PlaySoundEffect(itemGainSound);
        }

        /// <summary>调用普通 ActorControl，按类别生成解析插件或 OverlayPlugin 对应的日志。</summary>
        public IntPtr ActorControl(ActorControlCategory category, uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0)
        {
            // 繁中服分支（模擬重播）：移動類的 ActorControl（時間軸位移、收尾到伺服器位置、帶動畫的傳送）不送給重播驅動的角色。
            if (ReplayDriven && (category == ActorControlCategory.PlayRemoteTimelineMove ||
                category == ActorControlCategory.FinishTimelineMoveAtServerPosition || category == ActorControlCategory.WarpWithAnimation))
                return IntPtr.Zero;
            // 繁中服分支（讀條後的停頓）：播放動作、顯示與否、帶動畫的傳送等和動作有關的類別，送出前先收掉保持中的詠唱姿勢。
            if (CastPoseHold.ReleasesOn(category))
                ReleaseHeldCastPose();
            var result = Entity.ActorControl(category, a1, a2, a3, a4);
            if (CombatLog?.Enabled != true)
                return result;

            switch (category)
            {
                case ActorControlCategory.CancelCast when a3 != 0 && a4 == 1:
                    CombatLog.Cancel(Entity, a3);
                    break;
                case ActorControlCategory.TargetIcon when a1 != 0:
                    CombatLog.Icon(Id, Entity, a1, a2, a3, a4);
                    break;
                case ActorControlCategory.Targetable:
                    CombatLog.Targetable(Id, Entity, a1);
                    break;
                case ActorControlCategory.Tether:
                    CombatLog.Tether(Id, Entity, a3, FindLogActor?.Invoke(a3), a1, a2, a4);
                    break;
            }

            CombatLog.ActorControl(Id, category, a1, a2, a3, a4);
            return result;
        }

        /// <summary>调用 ActorControlSelf 的共享原生处理函数，按包类型生成日志。</summary>
        public IntPtr ActorControlSelf(ActorControlCategory category, uint a1 = 0, uint a2 = 0, uint a3 = 0,
            uint a4 = 0, uint a5 = 0, uint a6 = 0, uint a7 = 0, uint a8 = 0)
        {
            EnsureActive();
            var result = PacketDispatcher.HandleActorControl(Id, category, a1, a2, a3, a4, a5, a6, a7, a8, SimCombatLog.NoTarget, 0);
            CombatLog?.ActorControlSelf(Id, category, a1, a2, a3, a4, a5, a6);
            return result;
        }
    }
}
