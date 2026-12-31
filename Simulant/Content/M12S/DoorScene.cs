using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;

namespace Simulant.Content.M12S
{
    /// <summary>繁中服分支：第四層門神（林德布魯姆，長方形場地）的場景。編號來自〔BossMod〕、〔FF Logs〕與國際服客戶端資料。</summary>
    public sealed class DoorScene : Scene
    {
        internal const uint BossNameId = 14378;

        // 位置照〔攻略〕MMW（四個數字點與 A、C 夾出門神的目標圈），數字改用繁中服標準的順序（1 東北、2 東南、3 西南、4 西北）。
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .At("A", 0, -9).At("B", 3.5, -7.1).At("C", 0, 10.9).At("D", -3.5, -7.1)
            .At("1", 9.7, -6.3).At("2", 9.6, 9.9).At("3", -9.6, 9.9).At("4", -9.6, -6.3);

        internal DoorScene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        /// <summary>紫球兩顆在前，綠球六顆在後。</summary>
        internal readonly SimActor[] Orbs = new SimActor[8];
        internal readonly SimActor[] Heads = new SimActor[2];
        /// <summary>地上的蛇：共用的三條、正點用的四條、斜點用的兩條。</summary>
        internal readonly SimActor[] Snakes = new SimActor[9];
        internal readonly SimActor[] Vessels = new SimActor[8];

        internal const int AdditionalActors = 8 + 2 + 9 + 8;
        // 還沒上場的都生在場外，載入模型時才不會在場中閃現。
        private static readonly Vector2 Parked = new Vector2(100, -200);

        internal void SpawnBoss(Action<SimActor> ready) => Spawn(19195, BossNameId, 104593118, true, new Vector2(100, 85), 0, ready);

        /// <summary>球播過爆開就收起模型，之後再顯示也看不到，所以第一次致命災變用完要換一顆新的。</summary>
        internal void RenewOrb(SimActor old)
        {
            var index = Array.IndexOf(Orbs, old);
            if (index < 0)
                return;
            old.Despawn();
            Spawn(index < 2 ? 19200u : 19201u, 14382, 10000, false, Parked, 0, actor =>
            {
                actor.Conceal();
                Orbs[index] = actor;
            });
        }

        // ── 轉場的演員，門神倒下後才生成 ──
        private void SpawnPerformer(uint baseId, uint nameId, uint hp, Vector2 position, Action<SimActor> ready)
            => Spawn(baseId, nameId, hp, false, Parked, 0, actor =>
            {
                actor.Conceal();
                actor.ActorSetPos(new Vector3(position, 0), 0);
                ready(actor);
            });

        /// <summary>和蛇頭同一個模型：懸空的心臟，以及包住它的肉塊。</summary>
        internal void SpawnHeart(Vector2 position, Action<SimActor> ready) => SpawnPerformer(19196, BossNameId, 10000, position, ready);
        /// <summary>肉塊長成人形，和本體分身分裂時同一個模型。</summary>
        internal void SpawnShape(Vector2 position, Action<SimActor> ready) => SpawnPerformer(19241, 0, 10000, position, ready);
        /// <summary>帶著火焰繞著人形飛、最後纏到本體身上的龍。</summary>
        internal void SpawnDragon(Vector2 position, Action<SimActor> ready) => SpawnPerformer(19203, 0, 10000, position, ready);
        internal void SpawnLord(Vector2 position, Action<SimActor> ready) => SpawnPerformer(19202, LordScene.BossNameId, LordScene.BossHp, position, ready);

        internal void SpawnAdditional(Action ready)
        {
            void Add(SimActor[] list, uint baseId, uint nameId, int first, int count)
            {
                for (var i = first; i < first + count; i++)
                {
                    var index = i;
                    Spawn(baseId, nameId, 10000, false, Parked, 0, actor =>
                    {
                        actor.Conceal();
                        list[index] = actor;
                        ready();
                    });
                }
            }

            Add(Orbs, 19200, 14382, 0, 2);
            Add(Orbs, 19201, 14382, 2, 6);
            Add(Heads, 19196, BossNameId, 0, 2);
            Add(Snakes, 19197, BossNameId, 0, 3);
            Add(Snakes, 19239, BossNameId, 3, 4);
            Add(Snakes, 19240, BossNameId, 7, 2);
            Add(Vessels, 19199, 14381, 0, 8);
        }
    }
}
