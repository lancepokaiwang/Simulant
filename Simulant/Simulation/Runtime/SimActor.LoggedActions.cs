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

        /// <summary>
        /// 繁中服分支（2026-12-23，使用者決定）：首領普攻，不觸發出招後的停頓（BossRecovery）。
        /// 之前的招式還在停頓時，普攻也不會讓它提早結束。
        /// 〔記錄檔〕絕 光暗未來殲滅戰：首領普攻後 0.55 秒內就有位移的，P1 23 次、P2 11 次、P3 3 次、P4 1 次；
        /// P1 開場的第一下普攻和起步是同一刻。其他副本還沒有足夠的樣本，沿用 ExecuteActionEffect。
        /// </summary>
        internal void ExecuteAutoAttack<TActionEnum>(TActionEnum actionId, SimActor target, float animationLock)
            where TActionEnum : struct, Enum
        {
            var id = Convert.ToUInt32(actionId);
            ReleaseHeldCastPose();
            Entity.ExecuteActionEffect(id, target?.Entity, null, animationLock);
            CombatLog?.Ability(Entity, id, target?.Entity, null, null, animationLock, null, 1);
        }

        /// <summary>機制的命中名單不包含已陣亡的角色（繁中服分支新增）；只影響產生的戰鬥紀錄。</summary>
        private static IReadOnlyList<Core.Entity.Character> AliveOnly(IEnumerable<SimActor> hitTargets)
            => LoggedHits(hitTargets?.Where(actor => actor?.IsActive == true && actor.Entity.Hp != 0));

        /// <summary>繁中服分支：把舊介面的命中名單轉成日誌用的名單；null 表示沒有判定名單，由日誌改用演出目標。</summary>
        private static IReadOnlyList<Core.Entity.Character> LoggedHits(IEnumerable<SimActor> hitTargets)
            => hitTargets?.Where(actor => actor?.IsActive == true).Select(actor => actor.Entity).Distinct().ToArray();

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
            if (_stowed != null)
            {
                _stowed = new Placement(position, heading);
                return;
            }
            // 繁中服分支（重播播放速度）：速度參數乘上播放速度（一般模擬固定是 1）；日誌照原本的值。
            Entity.ActorMove(position, heading, Simulant.SimReplay.ReplayMotion.ScaleSpeed(speed, Manager.Scheduler.ReplayRate), flags);
            CombatLog?.Move(Id, position, heading, speed, flags);
        }

        public void ActorSetPos(Vector3 position, float heading)
        {
            if (ReplayDriven)
                return;
            ReleaseHeldCastPose(); // 繁中服分支（讀條後的停頓）
            RecoverAtCenter(new Vector2(position.X, position.Y));
            if (_stowed != null)
            {
                _stowed = new Placement(position, heading);
                return;
            }
            Entity.ActorSetPos(position, heading);
            CombatLog?.SetPosition(Id, position, heading);
        }

        public void SetTargetable(bool targetable)
            => ActorControl(ActorControlCategory.Targetable, targetable ? 1u : 0u);

        internal void SetModelState(byte state) => ActorControl(ActorControlCategory.SetModelState, state);

        internal void SetModelAttributes(byte flags) => ActorControl(ActorControlCategory.SetModelAttributes, flags);

        /// <summary>在原实体上开始变身。多名角色交换形态时，先依次播放变身，再同步各自的状态。</summary>
        internal void BeginFormChange(EntityDef definition)
        {
            ActorControl(ActorControlCategory.StanceChange, definition.Form.StanceId);
            ActorControl(ActorControlCategory.GainEffect, definition.Form.Status.Id, definition.TransformationId);
        }

        internal void SetFormStatus(EntityDef definition)
            => SetStatus(definition.Form.Status, definition.TransformationId, this);

        /// <summary>播放角色动作时间轴。</summary>
        public void PlayTimeline(uint timeline) => ActorControl(ActorControlCategory.PlayActionTimeline, timeline);

        /// <summary>从指定帧接续已开始的动作，不补发起播时的 ActorControl 日志。</summary>
        internal void PlayTimelineFromFrame(ushort timeline, float startFrame) => Entity.PlayTimelineFromFrame(timeline, startFrame);

        /// <summary>
        /// 以本角色为声源播放指定语音，不显示文字。
        /// ACT 日志: 无。
        /// 客户端不会生成聊天日志。
        /// </summary>
        public void PlayVoice(uint voice) => ActorControl(ActorControlCategory.PlayVoiceLine, voice);

        /// <summary>
        /// 按 NpcYell 的 OutputType 显示头顶气泡、战斗对白框或聊天文字，不播放语音。
        /// ACT 日志: NpcYell 0x10A，generateLog 为 false 时不写入。
        /// OutputType 包含聊天输出时，客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        public void NpcYell(ushort rowId, bool generateLog = true)
        {
            EnsureActive();
            var packet = new NpcYellPacket
            {
                Speaker = Id,
                NameId = BNpcNameId,
                NpcYellRowId = rowId
            };
            PacketDispatcher.HandleNPCYellPacket(packet);
            if (generateLog)
                CombatLog?.NpcYell(packet);
        }

        /// <summary>
        /// 显示本角色的战斗对白框，style 指定背景样式，显示时长以毫秒为单位。
        /// ACT 日志: BattleTalk2 0x10B。
        /// 客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        public void BattleTalk(ushort textId, uint milliseconds, byte style = 0)
        {
            EnsureActive();
            Manager.BattleTalk(BNpcNameId, textId, milliseconds, style, Id);
        }

        /// <summary>从自身连向目标，先取消同槽旧线。width 只影响特效宽度，接线半宽固定为 1 米。</summary>
        public SimTether TetherTo(SimActor target, uint tetherId, uint slot = 0, byte width = 15)
            => new SimTether(this, target, slot, width).Apply(tetherId);

        /// <summary>按两端距离选择连线编号，距离以米计，跨过指定距离时自动换线。</summary>
        public SimTether DynamicTetherTo(SimActor target, uint nearId, uint farId, float distance, uint slot = 0, byte width = 15)
            => new SimTether(this, target, slot, width).ApplyDynamic(nearId, farId, distance);

        /// <summary>查询从自身指定槽位发出的连线。</summary>
        public SimTether GetTether(uint slot = 0)
        {
            // 客户端直接按下标访问 VfxContainer 的两个连线槽。
            if (slot > 1)
                throw new ArgumentOutOfRangeException(nameof(slot), "連線槽位只能是 0 或 1。");
            return Manager.Tethers.FirstOrDefault(line => line.Source == this && line.Slot == slot);
        }

        /// <summary>取消指定槽位的连线。编号为零时取消该槽上的任意连线。</summary>
        public void CancelTether(uint slot = 0, uint tetherId = 0)
        {
            var line = GetTether(slot);
            ActorControl(ActorControlCategory.TetherCancel, slot, tetherId);
            if (line != null && (tetherId == 0 || tetherId == line.Id))
                Manager.RemoveTether(line);
        }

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

        /// <summary>
        /// 执行本角色的控制事件。PlayVoiceLine（0x0046）以本角色为声源播放语音。
        /// ACT 日志: 按事件类别写入，PlayVoiceLine 不生成 ActorControlExtra 0x111。
        /// 客户端是否生成聊天日志取决于事件类别，PlayVoiceLine 不生成聊天日志。
        /// </summary>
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

        /// <summary>
        /// 执行本机角色的控制事件。DirectorUpdate 的 0x80000027 子命令显示副本对白并按表播放语音。
        /// ACT 日志: 按事件类别写入，副本对白对应 Director 0x21，子命令为 0x80000027。
        /// 显示副本对白时，客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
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
