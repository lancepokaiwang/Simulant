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
    /// 繁中服分支：阿卡狄亞零式登天鬥技場 重量級1（致命美人）的場景。
    /// 編號與場地效果來自〔BossMod〕與國際服客戶端資料；繁中服還沒有這個區域的資料。
    /// </summary>
    [SimTerritory(Territory)]
    public sealed class Scene : SimScene
    {
        internal const int Territory = 1321;
        internal const uint BossNameId = 14300;

        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            // 離場中 7 公尺，剛好是近戰能打到的最遠處〔攻略：MMW〕。
            .Circle("A1D4C3B2", true, 7);

        /// <summary>不用時把實體放在場外遠處。</summary>
        internal static readonly Vector2 Parked = new Vector2(100, -200);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal void SpawnBoss(Action<SimActor> ready, Vector2? pull)
            => Spawn(19167, BossNameId, pull ?? M9SArena.Center, pull == null ? Math.PI : 0, 110594239, true, ready);

        internal void SpawnCoffinmaker(Action<SimActor> ready)
            => Spawn(19168, 14301, Parked, 0, 10260467, false, ready);

        // 紅色光柱與紫霧是模型附帶的特效（vm0003），動畫狀態 1 才會亮，狀態 0 會清掉〔遊戲資料〕〔2026-12-30 遊戲內試驗〕。
        internal void SpawnBat(Action<SimActor> ready)
            => Spawn(19503, 0, Parked, 0, 10000, false, ready, animationState: 1);

        // 連枷與鐵釘在畫面上是場地物件，實體本身沒有模型，只用來選中和讀條。血量取自〔FF Logs〕。
        internal void SpawnFlail(Action<SimActor> ready)
            => Spawn(19169, 14302, Parked, 0, FlailHp, false, ready);

        internal void SpawnDoornail(Action<SimActor> ready)
            => Spawn(19170, 14303, Parked, 0, DoornailHp, false, ready);

        /// <summary>沿南北向車道來回的小電鋸。</summary>
        internal void SpawnSmallSaw(Action<SimActor> ready)
            => Spawn(19189, 0, Parked, 0, 10000, false, ready);

        /// <summary>籠子，order 依序是坦克、補師、近戰、遠程。</summary>
        internal void SpawnCell(int order, Action<SimActor> ready)
            => Spawn(order == 0 ? 19171u : order == 1 ? 19187u : 19188u, 14304, Parked, 0,
                order == 0 ? 210896u : order == 1 ? 131810u : 280567u, false, ready);

        internal const uint FlailHp = 431207, DoornailHp = 964096;

        private void Spawn(uint baseId, uint nameId, Vector2 position, double heading, uint hp, bool targetable, Action<SimActor> ready, byte animationState = 0)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                MaxHp = hp,
                Level = 100,
                Pos = new Vector3(position, 0),
                Heading = (float)heading,
                AnimationState = animationState,
                Targetable = targetable,
                EnemyListVisibility = targetable
            }, ready);
    }
}
