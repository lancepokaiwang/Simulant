using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using static Simulant.Content.M10S.M10SPrototypeData;

namespace Simulant.Content.M10S.Presets
{
    /// <summary>
    /// 繁中服分支（試作）：確認兩隻首領能各自有仇恨、同時讀條、分開被攻擊，以及其中一隻離場再回來。
    /// 技能順序、間隔與離場時機是〔自訂〕；技能編號與範圍來自〔BossMod〕。
    /// </summary>
    internal sealed class PrototypeP0 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => Scene.Territory;
        public override string Name => "試作 B：火紅與深藍（雙首領）";
        public override string Author => "Lance Wang";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description => "技術試作，只有國際服能執行。技能順序是自訂的，不是實戰時間軸。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };

        protected override int HelperCount => 2;

        private static readonly ActionDef DiversDareRed = new ActionDef(46520);
        private static readonly ActionDef DiversDareBlue = new ActionDef(46521);
        private static readonly ActionDef HotImpact = new ActionDef(46518);

        protected override void OnStart()
        {
            Scene.PrepareBosses();
            PositionParty(SplitPosition, Scene.Center);
            StartCombat(() =>
            {
                Scene.Red.SetPartyEnmity(100, 50, 10, 10, 15, 15, 15, 15);
                Scene.EntityManager.SetSecondaryBossEnmity(Scene.Blue);
            }, Begin);
        }

        private void Begin()
        {
            Scene.EntityManager.IdleAreaFilter = position => Scene.Contains(position, margin: 1.5f);
            Scene.Red.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            Scene.Blue.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            TargetBosses(blueAvailable: true);
            var timeline = Build();
            BeginTimeline();
            PlayFromOrigin(timeline);
        }

        private SimTimeline Build()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => MoveAll(SplitPosition, (1, 3), 11), "分組站位");
            timeline.At(4, CastDiversDare, "兩隻同時讀全體攻擊");

            timeline.At(12, () =>
            {
                MoveAll(StackPosition, (13.5, 16), 18);
                Scene.Red.Cast(HotImpact, Scene.Party[0])
                    .OnHit(hit => Scene.Run(new AreaCheck("熾熱衝擊（坦克分攤）", hit).RequireSlots(0, 1).ReportTo(this)));
            }, "熾熱衝擊讀條");

            timeline.At(20, () =>
            {
                TargetBosses(blueAvailable: false);
                Scene.Blue.FollowTopEnmity = EnmityFollowMode.Disabled;
                Scene.Blue.SetTargetable(false);
                Scene.Blue.Entity.DisableDraw();
            }, "深藍離場");
            timeline.At(26, () =>
            {
                Scene.Blue.Entity.EnableDraw();
                Scene.Blue.SetTargetable(true);
                Scene.Blue.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                TargetBosses(blueAvailable: true);
                MoveAll(SplitPosition, (27.5, 29.5), 36);
            }, "深藍回場");
            timeline.At(31, CastDiversDare, "回場後再次同時讀條");
            timeline.At(39, Complete, "試作結束");
            return timeline;
        }

        private void CastDiversDare()
        {
            Scene.Red.Cast(DiversDareRed);
            Scene.Blue.Cast(DiversDareBlue);
        }

        /// <summary>MT 組打火紅、ST 組打深藍；深藍離場時全員打火紅。火紅是共同目標，傳 null 就是打火紅。</summary>
        private void TargetBosses(bool blueAvailable)
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                if (IsSimulated(slot))
                    Scene.EntityManager.SetActorTarget(Scene.Party[slot],
                        blueAvailable && !IsRedGroup(slot) ? Scene.Blue : null);
        }

        private static SimPosition SplitPosition(int slot) => SimPosition.Ellipse(Split(slot), 1);

        private static SimPosition StackPosition(int slot) => SimPosition.Ellipse(Stack(slot), 1);
    }
}
