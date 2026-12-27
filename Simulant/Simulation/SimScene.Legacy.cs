using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Numerics;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation
{
    /// <summary>
    /// 繁中服分支：保留原作者改成同步開場、改用 EntityDef 之前的場景介面，
    /// 給絕 光暗未來、絕 亞歷山大、極 永恆黑暗殲滅戰使用；這三個副本在時間軸節點裡準備實體，靠就緒回呼接續。
    /// </summary>
    public partial class SimScene
    {
        /// <summary>自有副本的輔助施法者；其他副本用 NextDummy 輪換。</summary>
        internal SimActor[] Helpers { get; private set; } = Array.Empty<SimActor>();

        /// <summary>非同步準備小隊，全部就緒後在排程執行緒繼續。參數說明見同步版本。</summary>
        internal void GeneratePartyMembers(int myPartyIdx, byte level, Action onReady, IReadOnlyList<AutoRole> partyRoles = null, bool standIn = false,
            string standInPrefix = null, Job? practitionerJob = null, IReadOnlyList<uint> partyMaxHp = null)
            => GenerateParty(myPartyIdx, level, onReady ?? throw new ArgumentNullException(nameof(onReady)), partyRoles, standIn,
                standInPrefix, practitionerJob, partyMaxHp);

        internal void LogDirector(uint command, uint arg0 = 0)
            => EntityManager.CombatLog?.Director(_host.ZoneService.ContentDirectorId, command, arg0, 0, 0, 0);

        /// <summary>为模拟中已有的 NPC 喊话事件生成 10A 行，使用 BNpcName 和 NpcYell 的编号。</summary>
        internal void LogNpcYell(uint actor, ushort npcName, ushort npcYell)
            => EntityManager.CombatLog?.NpcYell(new NpcYellPacket { Speaker = actor, NameId = npcName, NpcYellRowId = npcYell });

        /// <summary>为模拟中已有的 BattleTalk2 演出生成 10B 行，保留原包文本编号、时长和参数。</summary>
        internal void LogBattleTalk(uint actor, ushort npcName, ushort text, uint milliseconds,
            uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0)
            => EntityManager.CombatLog?.BattleTalk(actor, _host.ZoneService.ContentDirectorId, npcName, text, milliseconds, a1, a2, a3, a4);

        /// <summary>
        /// 繁中服分支新增（2026-12-19）：用 UIModule.ShowBattleTalk 顯示副本對話框，並寫一行 267（BattleTalk2）記錄。
        /// 名字取 BNpcName 的 Singular，文字取 InstanceContentTextData 的列，都保留遊戲原本的 SeString 位元組（含換行碼）。
        /// 給副本控制器沒有對話表的副本用（例如絕 亞歷山大殲滅戰）；只有文字，沒有語音。顯示失敗只記警告，不中斷模擬。
        /// </summary>
        internal void ShowBattleTalk(uint textRow, uint nameId, SimActor speaker = null, float seconds = 4,
            byte style = 0, uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0)
        {
            try
            {
                var data = GameDataService.Instance;
                var text = data.GetSheet<Lumina.Excel.Sheets.InstanceContentTextData>().GetRow(textRow).Text.Data.ToArray();
                var name = data.GetSheet<Lumina.Excel.Sheets.BNpcName>().GetRow(nameId).Singular.Data.ToArray();
                Framework.Instance.UIModule.Ptr.As<UIModuleInterface>()
                    .ShowBattleTalk(RemoteInput.FromBytes(WithTerminator(name)), RemoteInput.FromBytes(WithTerminator(text)), seconds, style);
            }
            catch (Exception ex)
            {
                _host.LogWarning($"對話框顯示失敗（文字 {textRow}、名字 {nameId}）：{ex.Message}");
            }

            var actor = speaker != null && speaker.IsActive ? speaker.Id : SimCombatLog.NoTarget;
            LogBattleTalk(actor, (ushort)nameId, (ushort)textRow, (uint)Math.Round(seconds * 1000), a1, a2, a3, a4);
        }

        private static byte[] WithTerminator(byte[] bytes)
        {
            var result = new byte[bytes.Length + 1];
            Buffer.BlockCopy(bytes, 0, result, 0, bytes.Length);
            return result;
        }

        /// <summary>按副本提供的基础数据布置敌人，就绪后可直接在角色上设置开场行为。</summary>
        internal void SpawnEnemy(uint baseId, uint nameId, byte level, Vector3 position, float heading,
            Action<SimActor> onReady, uint? maxHp = null, bool targetable = true)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                Level = level,
                Pos = position,
                Heading = heading,
                Targetable = targetable
            };
            if (maxHp.HasValue)
                spec.MaxHp = maxHp.Value;
            EntityManager.SpawnNetworkBNpc(spec, onReady);
        }

        /// <summary>生成承载技能演出的不可选中假人，就绪后交给调用者。</summary>
        internal void Dummy(Vector3 pos, float heading, Action<SimActor> onReady, uint nameId = 0)
        {
            // 不可见模型仍承载技能特效；就绪时只关闭选中能力，不关闭游戏绘制。
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 9020,
                BNpcNameId = nameId,
                Level = 100,
                Pos = pos,
                Heading = heading,
                Targetable = false,
                EnemyListVisibility = false,
            }, onReady);
        }

        /// <summary>将就绪的技能假人填入对应槽位，每个假人到位后通知一次。</summary>
        internal void SpawnHelpers(int count, Vector3 position, Action onHelperReady, uint nameId = 0)
        {
            var helpers = new SimActor[count];
            Helpers = helpers;
            for (var i = 0; i < helpers.Length; i++)
            {
                var index = i;
                Dummy(position, 0, actor =>
                {
                    helpers[index] = actor;
                    // 繁中服分支（2026-12-15，讀條後的停頓）：輔助施法者看不到，讀條條結束照原作者的做法立刻收掉（連同預兆）。
                    actor.HoldsCastPose = false;
                    onHelperReady();
                }, nameId);
            }
        }

        /// <summary>辅助施法者的瞬时演出需要同步位置和朝向，使用原生瞬移以免等待移动插值。</summary>
        internal SimActor PlaceHelper(int index, Vector2 position, float heading = 0)
        {
            var actor = Helpers[index];
            actor.ActorSetPos(new Vector3(position, 0), heading);
            return actor;
        }

        /// <summary>每个实体完成准备后调用一次返回的回调，最后一个就绪时执行后续步骤。</summary>
        internal static Action WhenAllActorsReady(int remaining, Action onAllReady)
            => () =>
            {
                if (--remaining == 0)
                    onAllReady();
            };
    }
}
