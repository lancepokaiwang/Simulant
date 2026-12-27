using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.M9S
{
    /// <summary>
    /// 繁中服分支（試作，2026-12-27）：阿卡狄亞登天鬥祭場零式第一層（致命美人）的場景。
    /// 編號與場地效果來自〔BossMod〕與國際服客戶端資料；繁中服還沒有這個區域的資料。
    /// </summary>
    [SimTerritory(Territory)]
    public sealed class Scene : SimScene
    {
        internal const int Territory = 1321;
        internal static readonly Vector2 Center = M9SPrototypeData.Center;

        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .Circle("A1D4C3B2", true, 12, 12 * Math.Sqrt(2));

        private static readonly EntityDef VampFatale = new EntityDef(19167, 14300, 100);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal SimActor Boss { get; private set; }

        internal void PrepareBoss() => Boss = SpawnEnemy(VampFatale, Center, πf);

        /// <summary>兩側即將消失的預警。</summary>
        internal void ShowNarrowWarning() => PlayMapEffect(0x0F, 2, 1);

        internal void NarrowArena()
        {
            PlayMapEffect(0x0F, 8, 4);
            PlayMapEffect(0x00, 2, 1);
        }

        internal void RestoreArena() => PlayMapEffect(0x00, 8, 4);
    }
}
