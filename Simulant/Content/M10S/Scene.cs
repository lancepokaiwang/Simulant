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
    /// 繁中服分支（試作，2026-12-27）：阿卡狄亞零式登天鬥技場 重量級2（火紅與深藍）的場景。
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

        internal SimActor Swell { get; private set; }
        internal const uint RedNameId = 14370, BlueNameId = 14369;
        /// <summary>火紅。血量取自〔FF Logs〕。</summary>
        internal void SpawnRed(Action<SimActor> ready, Vector2? pull)
            => Spawn(19287, RedNameId, 59491502, true, actor => { Red = actor; ready(actor); }, pull);

        /// <summary>深藍。血量取自〔FF Logs〕，和火紅相同。上場之前不能選中。</summary>
        internal void SpawnBlue(Action<SimActor> ready) => Spawn(19288, BlueNameId, 59491502, false, actor => { Blue = actor; ready(actor); });

        /// <summary>大浪：深藍用連線標出浪從哪一側來〔BossMod〕〔cactbot〕。</summary>
        internal void SpawnSwell(Action<SimActor> ready) => Spawn(19290, BlueNameId, 44, false, actor => { Swell = actor; ready(actor); }, animationState: 1);

        internal SimActor Grave { get; private set; }
        /// <summary>水牢。血量只用來顯示被火線打掉多少，不是實際數值。</summary>
        internal void SpawnGrave(Action<SimActor> ready) => Spawn(19292, 14373, 1000, false, actor => { Grave = actor; ready(actor); });

        /// <summary>極限乙太：水打到火圈後浮出的漩渦球，由它放蒸氣爆發〔BossMod〕〔FF Logs〕。旋水兩次疊在一起時最多 18 顆，輪流使用。</summary>
        internal readonly SimActor[] Aethers = new SimActor[20];
        private int _nextAether;
        internal SimActor NextAether() => Aethers[_nextAether++ % Aethers.Length];
        internal void SpawnAether(int index, Action<SimActor> ready) => Spawn(19289, 0, 44, false, actor => { Aethers[index] = actor; ready(actor); });

        private void Spawn(uint baseId, uint nameId, uint hp, bool active, Action<SimActor> ready, Vector2? pull = null, byte animationState = 0)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                MaxHp = hp,
                Level = 100,
                // 和第一層一樣，待命實體在場外載入，避免模型就緒時閃現在場中央。
                Pos = new Vector3(pull ?? (active ? Center : new Vector2(100, -200)), 0),
                Heading = pull == null ? πf : 0,
                AnimationState = animationState,
                Targetable = active,
                EnemyListVisibility = active
            }, ready);

        internal static bool Contains(Vector2 position, float margin = 0)
            => Math.Abs(position.X - Center.X) <= 20 - margin && Math.Abs(position.Y - Center.Y) <= 20 - margin;
    }
}
