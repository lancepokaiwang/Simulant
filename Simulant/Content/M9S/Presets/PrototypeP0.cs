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
using System.Linq;
using System.Numerics;
using static Simulant.Content.M9S.M9SPrototypeData;
using static Simulant.Utils.Maths;

namespace Simulant.Content.M9S.Presets
{
    /// <summary>
    /// 繁中服分支（試作）：確認國際服上能載入區域、生成首領、讀條、改變場地、示範走位與還原。
    /// 技能順序與間隔是〔自訂〕，不是實戰時間軸；技能編號與範圍來自〔BossMod〕。
    /// </summary>
    internal sealed class PrototypeP0 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => Scene.Territory;
        public override string Name => "試作 A：致命美人（場地變窄、半月斬）";
        public override string Author => "Lance Wang";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description => "技術試作，只有國際服能執行。技能順序是自訂的，不是實戰時間軸。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };

        protected override int HelperCount => 6;

        private static readonly ActionDef KillerVoice = new ActionDef(45956);
        private static readonly ActionDef HardcoreCast = new ActionDef(45914);
        private static readonly ActionDef Hardcore = new ActionDef(45951);
        private static readonly ActionDef SadisticScreech = new ActionDef(45875);

        private const uint HardcoreIcon = 468;
        private const double ScreechAt = 18;
        // 〔BossMod〕尖嘯起讀後約 5.9 秒場地改變。
        private const double NarrowAt = ScreechAt + 5.9;
        private const double HalfMoonAt = 28;
        private const double RestoreAt = 41;

        protected override void OnStart()
        {
            Scene.PrepareBoss();
            PositionParty(StartPosition, Scene.Center);
            StartCombat(() => Scene.Boss.SetPartyEnmity(100, 90, 12, 12, 15, 15, 15, 15), Begin);
        }

        /// <summary>
        /// 繁中服分支：停止時只會還原天氣與音樂，場地效果不會自己回去。場地變動期間停止或失誤，就重新載入區域。
        /// </summary>
        internal override bool ReloadZoneAfterStop => _arenaChanged;
        private bool _arenaChanged;

        private void Begin()
        {
            SetArena(narrow: false);
            Scene.Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            var timeline = Build(leftFirst: Random.Next(2) == 0);
            BeginTimeline();
            PlayFromOrigin(timeline);
        }

        private SimTimeline Build(bool leftFirst)
        {
            var timeline = new SimTimeline();
            timeline.At(1, () => Scene.Boss.Cast(KillerVoice), "殺手之聲讀條");

            timeline.At(8, () => MoveAll(BusterPosition, (9.5, 12), 14.5), "硬核散開");
            timeline.At(9, () =>
            {
                Scene.Boss.Cast(HardcoreCast);
                CastHardcore(0);
                CastHardcore(1);
            }, "硬核讀條");

            timeline.At(ScreechAt, () =>
            {
                Scene.Boss.Cast(SadisticScreech);
                _arenaChanged = true;
                Scene.ShowNarrowWarning();
                MoveAll(NarrowPosition, (ScreechAt + 2, ScreechAt + 4.5), NarrowAt + 0.5);
            }, "淒厲尖嘯讀條");
            timeline.At(NarrowAt, () =>
            {
                Scene.NarrowArena();
                SetArena(narrow: true);
                CheckInsideNarrowArena();
            }, "場地變窄");

            // 首領面向北，左邊是西。首領自己的讀條編號與方向的對應還沒查到，試作只由輔助施法者讀條並顯示預兆。
            timeline.At(HalfMoonAt, () =>
            {
                Scene.Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                Scene.Boss.ActorSetPos(new Vector3(Scene.Center, 0), πf);
                CastHalfMoon(HalfMoonAction(leftFirst, first: true), HalfMoonHeading(leftFirst, first: true), "半月斬第一刀");
                CastHalfMoon(HalfMoonAction(leftFirst, first: false), HalfMoonHeading(leftFirst, first: false), "半月斬第二刀");
                MoveAll(slot => HalfMoonSafeArea(slot, leftFirst, first: true), (HalfMoonAt + 2, HalfMoonAt + 4.2), HalfMoonAt + 4.9);
            }, "半月斬讀條");
            // 第一刀在起讀後 5 秒判定，晚 0.2 秒再換邊。
            timeline.At(HalfMoonAt + 5.2, () =>
                MoveAll(slot => HalfMoonSafeArea(slot, leftFirst, first: false), (HalfMoonAt + 6, HalfMoonAt + 7.2), HalfMoonAt + 8.2),
                "半月斬換邊");

            timeline.At(RestoreAt, () =>
            {
                Scene.RestoreArena();
                _arenaChanged = false;
                SetArena(narrow: false);
                Scene.Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                MoveAll(StartPosition, (RestoreAt + 2, RestoreAt + 4), RestoreAt + 5);
            }, "場地還原");
            timeline.At(RestoreAt + 6, Complete, "試作結束");
            return timeline;
        }

        private void SetArena(bool narrow)
            => Scene.EntityManager.IdleAreaFilter = position => Contains(position, narrow, margin: 1.5f);

        private void CastHardcore(int tank)
        {
            var name = tank == 0 ? "硬核（MT）" : "硬核（ST）";
            Icon(tank, HardcoreIcon);
            Scene.NextDummy(Scene.Center).Cast(Hardcore, Scene.Party[tank])
                .OnHit(_ => Scene.Run(new AreaCheck(name, ActionArea.Circle(6), tank).RequireSlots(tank).ReportTo(this)));
        }

        private void CastHalfMoon(ActionDef action, float heading, string name)
            => Scene.NextDummy(Scene.Center, heading).Cast(action, heading: heading)
                .OnHit(hit => Scene.Run(new AreaCheck(name, hit).RequireSlots().ReportTo(this)));

        private void CheckInsideNarrowArena()
        {
            var fallen = Scene.Snapshot().Members
                .Where(member => !Contains(member.Position, narrow: true))
                .Select(member => member.Slot).ToArray();
            if (fallen.Length > 0)
                Report(MechanicError.Rule("場地變窄", fallen, "站在消失的兩側，會掉下場地").WithAttribution(fallen));
        }

        private static ActionDef HalfMoonAction(bool leftFirst, bool first)
            => new ActionDef(HalfMoonId(leftFirst, first)) { ConeAngle = 180 };

        private static SimPosition HalfMoonSafeArea(int slot, bool leftFirst, bool first)
            => SimPosition.Ellipse(HalfMoonSafe(slot, leftFirst, first), 0.6f);

        private static SimPosition StartPosition(int slot)
            => SimPosition.Ellipse(slot == 0 ? new Vector2(100, 93) : slot == 1 ? new Vector2(97, 94) : new Vector2(100, 107), 1.5f);

        private static SimPosition BusterPosition(int slot) => SimPosition.Ellipse(Buster(slot), 1.2f);

        private static SimPosition NarrowPosition(int slot) => SimPosition.Ellipse(Narrow(slot), 1.5f);
    }
}
