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

        // 以下取自 ACT 記錄檔的實體資料（首領本體：最大血量 92,718,920）。
        internal const uint NecronBaseId = 18699;
        internal const uint NecronNameId = 14093;
        internal const uint NecronMaxHp = 92_718_920;
        /// <summary>觸手「招死之手」。</summary>
        internal const uint HandBaseId = 18700;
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
