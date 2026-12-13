using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.QueenEternalEx
{
    /// <summary>
    /// 極 永恆女王殲滅戰（區域 1243）的場景（繁中服分支新增）。
    /// 實體編號、血量、位置取自使用者提供的 ACT 記錄檔（2026-12-12，兩次通關、六次團滅）。
    /// </summary>
    [SimTerritory(TerritoryId)]
    public sealed class Scene : SimScene
    {
        internal const int TerritoryId = 1243;

        /// <summary>
        /// 場地標點。位置取自記錄檔：實戰那一隊兩次進本放的標點，兩次完全相同。
        /// A、B、C、D 在東半邊由北往南排成斜線，1、2、3、4 在西半邊對稱（以場地中心為原點的偏移量）。
        /// </summary>
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .At("A", 8.26, -13.76).At("B", 4.25, -5.69).At("C", 8.27, -2.21).At("D", 11.75, 1.78)
            .At("1", -8.24, -13.71).At("2", -4.27, -5.76).At("3", -8.26, -2.22).At("4", -11.79, 1.82);

        // ── 實體〔記錄檔〕──
        /// <summary>一階段的首領本體：最大血量 65,341,983，位置 (100, 80)，面向南。</summary>
        internal const uint BossBaseId = 18039;
        internal const uint BossNameId = 13029;
        internal const uint BossMaxHp = 65_341_983;
        /// <summary>一階段首領的兩隻手：在 (98, 80) 與 (102, 80)，每隻各打一名坦克（普攻約每 3.04 秒一次）。</summary>
        internal const uint HandBaseId = 18041;
        /// <summary>風之虛景的大旋風：風爆分攤的位置出現，半徑 5 的持續範圍。</summary>
        internal const uint TwisterBaseId = 18044;
        internal const uint TwisterNameId = 13612;
        /// <summary>這個副本的副本控制器編號。〔記錄檔：兩次進本都相同〕</summary>
        internal const uint DirectorId = 0x80034E83;

        /// <summary>
        /// 場地紅色警報特效的槽位〔記錄檔〕：絕對君權與永恆君權讀條開始時播放 0x0008（之後狀態 0x0004，警報開啟），
        /// 結束時播放 0x0002（之後狀態 0x0001，警報關閉）。
        /// </summary>
        internal const int AlarmMapEffectSlot = 0x03;
        internal const ushort AlarmOffTimeline = 0x0001;

        /// <summary>
        /// 「自動讀取」時改用的槽位動畫。通用預設把每個槽位設成 4，這個槽位的 4 是紅色警報開啟的樣子（使用者 2026-12-12 回報），
        /// 實戰開打時沒有警報，所以改成關閉的狀態。記錄檔沒有進場時的初始狀態，其他槽位維持通用預設。
        /// </summary>
        internal static readonly IReadOnlyDictionary<int, ushort> DefaultMapEffectOverrides = new Dictionary<int, ushort>
        {
            [AlarmMapEffectSlot] = AlarmOffTimeline,
        };

        /// <summary>場地中心。</summary>
        internal static readonly Vector2 Center = new Vector2(100, 100);
        /// <summary>首領的位置：場地北緣，面向南（面向 0）。</summary>
        internal static readonly Vector3 BossPosition = new Vector3(100, 80, 0);
        /// <summary>兩隻手的位置（高度 3）。〔記錄檔〕</summary>
        internal static readonly Vector3[] HandPositions = { new Vector3(102, 80, 3), new Vector3(98, 80, 3) };

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal void PrepareBoss(Action<SimActor> ready)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = BossBaseId,
                BNpcNameId = BossNameId,
                MaxHealthPoints = BossMaxHp,
                Level = 100,
                Pos = BossPosition,
                Heading = 0,
            }, ready);
    }
}
