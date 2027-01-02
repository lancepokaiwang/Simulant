using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;

namespace Simulant.Content.M12S
{
    /// <summary>
    /// 繁中服分支：阿卡狄亞零式登天鬥技場 重量級4的場景。門神與本體在同一個區域、場上的東西完全不同，
    /// 所以分成 DoorScene 與 LordScene，這裡只放共用的部分。
    /// </summary>
    [SimTerritory(Territory)]
    public class Scene : SimScene
    {
        internal const int Territory = 1327;
        internal static readonly Vector2 Center = new Vector2(100, 100);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        protected void Spawn(uint baseId, uint nameId, uint hp, bool active, Vector2 position, float heading, Action<SimActor> ready)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                MaxHp = hp,
                Level = 100,
                // 和第一層一樣，待命實體在場外載入，避免模型就緒時閃現在場中央。
                Pos = new Vector3(active ? position : new Vector2(100, -200), 0),
                Heading = heading,
                Targetable = active,
                EnemyListVisibility = active
            }, ready);
    }
}
