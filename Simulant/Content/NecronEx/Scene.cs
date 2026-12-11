using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;

namespace Simulant.Content.NecronEx
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰（區域 1296）的場景（繁中服分支新增）。
    /// 目前只有首領與觸手的生成；階段的天氣、音樂與場地效果尚未定義，預設先使用地圖的預設值。
    /// </summary>
    [SimTerritory(TerritoryId)]
    public sealed class Scene : SimScene
    {
        internal const int TerritoryId = 1296;

        /// <summary>
        /// 場地標點。位置取自使用者提供的 ACT 記錄檔：實戰那一隊在 2026-12-10 兩次進本時放的標點，兩次完全相同。
        /// A、D 在北緣兩側，B、C 在其南方內側，1、2 在西側，3、4 在東側（以場地中心為原點的偏移量）。
        /// </summary>
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .At("A", -4.5, -13.5).At("B", -2.34, -7.69).At("C", 2.34, -7.69).At("D", 4.5, -13.5)
            .At("1", -12.31, -4.37).At("2", -7.32, -1.79).At("3", 7.32, -1.79).At("4", 12.31, -4.37);

        // 以下取自 ACT 記錄檔的實體資料（首領本體：最大血量 92,718,920）。
        internal const uint NecronBaseId = 18699;
        internal const uint NecronNameId = 14093;
        internal const uint NecronMaxHp = 92_718_920;
        /// <summary>觸手「招死之手」。</summary>
        internal const uint HandBaseId = 18700;
        /// <summary>黑暗巨腕（場邊的巨手）：施放拖入的實體與連線用的實體。〔記錄檔〕</summary>
        internal const uint GraspHandBaseId = 18704;
        internal const uint GraspTetherBaseId = 18909;
        internal const uint GraspNameId = 14235;
        /// <summary>青之魂塊（青藍環波放月環的球）。〔記錄檔〕</summary>
        internal const uint SoulOrbBaseId = 18864;
        internal const uint SoulOrbNameId = 14095;
        /// <summary>首領輪盤上的四個格子（存放技能的位置，實戰中顯示羅馬數字 I 到 IV）。名稱與首領相同。〔記錄檔〕</summary>
        internal const uint WheelSlotBaseId = 18757;
        /// <summary>大十字旋轉雷射的青之魂塊：兩對各用不同的實體。〔記錄檔〕</summary>
        internal const uint LaserOrbBaseIdA = 18708;
        internal const uint LaserOrbBaseIdB = 18761;
        /// <summary>這個副本的副本控制器編號。〔記錄檔〕</summary>
        internal const uint DirectorId = 0x80034E89;
        /// <summary>小怪階段的招死之手（小觸手）與邀死之手（大觸手）。〔記錄檔〕血量都是 463218。</summary>
        internal const uint SmallAddBaseId = 18705;
        internal const uint BigAddBaseId = 18706;
        internal const uint BigAddNameId = 14096;
        internal const uint AddMaxHp = 463218;
        internal const uint HandNameId = 14094;
        /// <summary>場地中心。記錄檔中各實體以 (100, 100) 為中心分布。</summary>
        internal static readonly Vector2 Center = new Vector2(100, 100);
        /// <summary>首領的位置：場地北緣外側，面向南（面向 0）。</summary>
        internal static readonly Vector3 NecronPosition = new Vector3(100, 78, 0);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal void PrepareNecron(Action<SimActor> ready)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = NecronBaseId,
                BNpcNameId = NecronNameId,
                MaxHealthPoints = NecronMaxHp,
                Level = 100,
                Pos = NecronPosition,
                Heading = 0,
            }, ready);
    }
}
