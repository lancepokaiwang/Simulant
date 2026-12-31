using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;

namespace Simulant.Content.M12S
{
    /// <summary>繁中服分支：第四層本體（林德布魯姆，圓形場地）的場景。編號來自〔BossMod〕、〔FF Logs〕與國際服客戶端資料。</summary>
    public sealed class LordScene : Scene
    {
        internal const uint BossNameId = 14379, BossHp = 131936161;

        // 位置照〔攻略〕MMW 的 4A1 式：1 東北、2 東南、3 西南、4 西北，和繁中服標準八方相同。
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .At("A", 0, -11).At("B", 11, 0).At("C", 0, 11).At("D", -11, 0)
            .At("1", 8.2, -8.2).At("2", 8.2, 8.2).At("3", -8.2, 8.2).At("4", -8.2, -8.2);

        internal LordScene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        /// <summary>首領的分身，最多同時 16 個（狂暴）。</summary>
        internal readonly SimActor[] Clones = new SimActor[16];
        /// <summary>玩家外形的模仿細胞（偽人），每位隊員一個。</summary>
        internal readonly SimActor[] Doubles = new SimActor[8];
        /// <summary>兩個黑洞，先西後東。</summary>
        internal readonly SimActor[] Holes = new SimActor[2];
        /// <summary>魔力球，依序是藍、紫、綠、橘各兩顆。</summary>
        internal readonly SimActor[] Spheres = new SimActor[8];
        internal readonly SimActor[] Tear = new SimActor[1];
        /// <summary>分身出現前從天上落下的小蛇，輪流使用；每隻約 4 秒，四運每秒落下兩隻，共八隻。</summary>
        internal readonly SimActor[] Snakes = new SimActor[8];
        /// <summary>分身一分為二時的模型，最多同時 8 個（狂暴前）。</summary>
        internal readonly SimActor[] Splits = new SimActor[8];
        /// <summary>偽人變成玩家的樣子之前的人形光影。</summary>
        internal readonly SimActor[] Shades = new SimActor[8];
        internal const int AdditionalActors = 16 + 8 + 2 + 8 + 1 + 8 + 8 + 8;
        // 還沒上場的都生在場外，載入模型時才不會在場中閃現。
        private static readonly Vector2 Parked = new Vector2(100, -200);

        internal void SpawnBoss(Action<SimActor> ready, Vector2? pull)
            => Spawn(19202, BossNameId, BossHp, true, pull ?? Center, pull == null ? (float)Math.PI : 0, ready);

        /// <summary>裂縫每次打開都換新的，直接生在要出現的位置。</summary>
        internal void RenewTear(Vector2 position, Action<SimActor> ready)
        {
            Tear[0]?.Despawn();
            Spawn(19211, 14384, 10000, false, position, 0, actor =>
            {
                Tear[0] = actor;
                ready(actor);
            });
        }

        internal void SpawnAdditional(Action ready)
        {
            void Hide(SimActor[] list, int index, SimActor actor)
            {
                actor.Conceal();
                list[index] = actor;
                ready();
            }

            void Add(SimActor[] list, uint baseId, uint nameId, int first, int count)
            {
                for (var i = first; i < first + count; i++)
                {
                    var index = i;
                    Spawn(baseId, nameId, 10000, false, Parked, 0, actor => Hide(list, index, actor));
                }
            }

            Add(Clones, 19204, 14380, 0, 16);
            Add(Holes, 19205, 14382, 0, 2);
            var kinds = new uint[] { 19206, 19208, 19207, 19209 };
            for (var kind = 0; kind < 4; kind++)
                Add(Spheres, kinds[kind], 14382, kind * 2, 2);
            Add(Tear, 19211, 14384, 0, 1);
            Add(Snakes, 19203, 0, 0, Snakes.Length);
            Add(Splits, 19241, 0, 0, Splits.Length);
            Add(Shades, 19210, 14383, 0, Shades.Length);
            for (var i = 0; i < 8; i++)
            {
                var index = i;
                EntityManager.SpawnNetworkBNpc(DoubleOf(Party[index]), actor => Hide(Doubles, index, actor));
            }
        }

        /// <summary>偽人的生成資料：編號來自〔BossMod〕，外觀複製指定的隊員。</summary>
        private static NetworkNpcSpawnSpec DoubleOf(SimActor member)
        {
            var look = PlayerAppearanceSnapshot.Capture(member.Entity);
            return new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 19210,
                BNpcNameId = 14383,
                Level = 100,
                MaxHp = 10000,
                ModelCharaId = 0,
                // 和第一層一樣，待命實體在場外載入，避免模型就緒時閃現在場中央。
                Pos = new Vector3(Parked, 0),
                Targetable = false,
                EnemyListVisibility = false,
                Customize = look.Customize,
                Equipment = look.Equipment,
                MainhandWeaponModel = look.MainhandWeaponModel,
                OffhandWeaponModel = look.OffhandWeaponModel
            };
        }
    }
}
