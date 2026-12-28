using Simulant.Core;
using Simulant.Core.Entity;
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
            // 〔攻略〕MMW 的字母離中心 13，對齊狂浪騰空的滑板；數字在字母圍成的方形角落。
            .Circle("A1D4C3B2", true, 13, 13 * Math.Sqrt(2));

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

        internal const uint RedNameId = 14370;
        /// <summary>火紅。血量取自〔FF Logs〕。</summary>
        internal void SpawnRed(Action<SimActor> ready)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 19287,
                BNpcNameId = RedNameId,
                MaxHp = 59491502,
                Level = 100,
                Pos = new Vector3(Center, 0),
                Heading = πf,
                Targetable = true,
                EnemyListVisibility = true
            }, ready);

        internal static bool Contains(Vector2 position, float margin = 0)
            => Math.Abs(position.X - Center.X) <= 20 - margin && Math.Abs(position.Y - Center.Y) <= 20 - margin;
    }
}
