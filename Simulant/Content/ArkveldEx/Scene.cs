using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;

namespace Simulant.Content.ArkveldEx
{
    /// <summary>
    /// 繁中服分支：極 護鎖刃龍狩獵戰的場景。編號來自〔BossMod〕與國際服客戶端資料；繁中服還沒有這個區域的資料。
    /// </summary>
    [SimTerritory(Territory)]
    public sealed class Scene : SimScene
    {
        internal const int Territory = 1306;
        internal const uint BossNameId = 14237;

        /// <summary>A 北、B 東、C 南、D 西靠近場邊，1 在正中央，沒有放 2、3、4〔攻略：站位總結的俯視圖〕。</summary>
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0).Circle("ADCB", true, 19).At("1", 0, 0);

        /// <summary>不用時把實體放在場外遠處。</summary>
        internal static readonly Vector2 Parked = new Vector2(100, -200);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal void SpawnBoss(Action<SimActor> ready, Vector2 position, double heading)
            => Spawn(18661, BossNameId, position, heading, 99490188, true, ready);

        internal void SpawnCrystal(bool big, Action<SimActor> ready)
            => Spawn(big ? 18663u : 18662u, 14238, Parked, 0, 10000, false, ready);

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
