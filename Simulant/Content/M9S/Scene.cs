using Simulant.Content.M9S.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;

namespace Simulant.Content.M9S
{
    /// <summary>
    /// 繁中服分支：阿卡狄亞登天鬥祭場零式第一層（致命美人）的場景。
    /// 編號與場地效果來自〔BossMod〕與國際服客戶端資料；繁中服還沒有這個區域的資料。
    /// </summary>
    [SimTerritory(Territory)]
    public sealed class Scene : SimScene
    {
        internal const int Territory = 1321;
        internal const uint BossNameId = 14300;

        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .Circle("A1D4C3B2", true, 12, 12 * Math.Sqrt(2));

        /// <summary>不用時把實體放在場外遠處。</summary>
        internal static readonly Vector2 Parked = new Vector2(100, -200);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal void SpawnBoss(Action<SimActor> ready)
            => Spawn(19167, BossNameId, M9SArena.Center, Math.PI, 110594239, true, ready);

        internal void SpawnCoffinmaker(Action<SimActor> ready)
            => Spawn(19168, 14301, Parked, 0, 10260467, false, ready);

        internal void SpawnBat(Action<SimActor> ready)
            => Spawn(19503, 0, Parked, 0, 10000, false, ready);

        private void Spawn(uint baseId, uint nameId, Vector2 position, double heading, uint hp, bool targetable, Action<SimActor> ready)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                MaxHp = hp,
                Level = 100,
                Pos = new Vector3(position, 0),
                Heading = (float)heading,
                Targetable = targetable,
                EnemyListVisibility = targetable
            }, ready);
    }
}
