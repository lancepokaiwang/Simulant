using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.M11S
{
    /// <summary>
    /// 繁中服分支：阿卡狄亞零式登天鬥技場 重量級3（霸王）的場景。編號來自〔BossMod〕、〔FF Logs〕與國際服客戶端資料。
    /// </summary>
    [SimTerritory(Territory)]
    public sealed class Scene : SimScene
    {
        internal const int Territory = 1325;
        internal const uint BossNameId = 14305;
        internal static readonly Vector2 Center = new Vector2(100, 100);

        // 數字點就是王者隕石的四座塔。攻略 MMW 的數字從西北開始順時針，這裡改用繁中服標準的順序（1 東北、2 東南、3 西南、4 西北）。
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .Circle("ABCD", true, 10)
            .At("1", 16, -11).At("2", 16, 11).At("3", -16, 11).At("4", -16, -11);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal SimActor Boss { get; private set; }
        /// <summary>地上的武器：斧、鐮刀、劍各兩把，極武會用到六把。</summary>
        internal readonly SimActor[] Weapons = new SimActor[WeaponCount];
        /// <summary>流星雨留下的石頭。</summary>
        internal readonly SimActor[] Stones = new SimActor[StoneCount];
        internal readonly SimActor[] Vortices = new SimActor[VortexCount];
        /// <summary>魔法陣，連線的來源。</summary>
        internal readonly SimActor[] Magnets = new SimActor[MagnetCount];
        internal const int StoneCount = 6, VortexCount = 4, MagnetCount = 4, WeaponCount = 6;
        internal const int AdditionalActors = StoneCount + VortexCount + MagnetCount + WeaponCount;

        internal void SpawnBoss(Action<SimActor> ready, Vector2? pull)
            => Spawn(19180, BossNameId, 154287371, true, actor => { Boss = actor; ready(actor); }, pull);

        internal void SpawnAdditional(Action ready)
        {
            void Add(SimActor[] list, uint baseId, int first, int count)
            {
                for (var i = first; i < first + count; i++)
                {
                    var index = i;
                    Spawn(baseId, 0, 10000, false, actor =>
                    {
                        actor.Conceal();
                        list[index] = actor;
                        ready();
                    });
                }
            }
            for (var kind = 0; kind < 3; kind++)
                Add(Weapons, 19184u + (uint)kind, kind * 2, 2);
            Add(Stones, 19181, 0, StoneCount);
            Add(Vortices, 19183, 0, VortexCount);
            Add(Magnets, 19178, 0, MagnetCount);
        }

        private void Spawn(uint baseId, uint nameId, uint hp, bool active, Action<SimActor> ready, Vector2? pull = null)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                MaxHp = hp,
                Level = 100,
                // 和第一層一樣，待命實體在場外載入，避免模型就緒時閃現在場中央。
                Pos = new Vector3(pull ?? (active ? Center : new Vector2(100, -200)), 0),
                Heading = pull == null ? πf : 0,
                Targetable = active,
                EnemyListVisibility = active
            }, ready);
    }
}
