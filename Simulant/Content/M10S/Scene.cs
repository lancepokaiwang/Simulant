using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.M10S
{
    /// <summary>
    /// 繁中服分支（試作，2026-12-27）：阿卡狄亞登天鬥祭場零式第二層（火紅與深藍）的場景。
    /// 編號來自〔BossMod〕與國際服客戶端資料。
    /// </summary>
    [SimTerritory(Territory)]
    public sealed class Scene : SimScene
    {
        internal const int Territory = 1323;
        internal static readonly Vector2 Center = new Vector2(100, 100);

        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .Circle("A1D4C3B2", true, 12, 12 * Math.Sqrt(2));

        private static readonly EntityDef RedHot = new EntityDef(19287, 14370, 100);
        private static readonly EntityDef DeepBlue = new EntityDef(19288, 14369, 100);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal SimActor Red { get; private set; }
        internal SimActor Blue { get; private set; }

        internal void PrepareBosses()
        {
            Red = SpawnEnemy(RedHot, new Vector2(93, 100), πf);
            Blue = SpawnEnemy(DeepBlue, new Vector2(107, 100), πf);
        }

        internal static bool Contains(Vector2 position, float margin = 0)
            => Math.Abs(position.X - Center.X) <= 20 - margin && Math.Abs(position.Y - Center.Y) <= 20 - margin;
    }
}
