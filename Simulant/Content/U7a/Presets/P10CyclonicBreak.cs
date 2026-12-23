using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Data;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum CyclonicBreakVariant
    {
        Any, Stack, Spread
    }

    internal enum CyclonicBreakStackRole
    {
        Any, Supports, Dps
    }


    // 繁中服移植時新增。原作者沒有這段機制的預設；時間、技能編號與範圍取自公開資料，沒有實戰回放可對照：
    // BossMod FRUStates.P1CyclonicBreakPowderMarkTrail、P1CyclonicBreak.cs、FRUEnums.cs，以及 cactbot futures_rewritten.txt。
    // 讀條 6.5 秒；讀條結束後約 0.7 秒第一發扇形瞄準每名玩家，之後每 2 秒一發，共四發。
    // 第二發落在第一發的原方向，第三、四發各再順時針轉 22.5°；分攤或分散與第二發同時結算。
    // 第三發後 0.8 秒開始連鎖爆印刻的 5 秒讀條。
    [PhaseSelectionOrder(1.0)]
    internal sealed class P10旋风破 : U7aPreset
    {
        public override string Name => "P1-0 暴風破";
        public override string Author => "Claude（依 BossMod、cactbot 資料）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "繁中服移植時新增，沒有實戰回放可對照，演出細節可能與實戰有出入。\n\n" +
            "開場的暴風破（四發扇形連發），接連鎖爆印銘刻。第一發瞄準每名玩家，先在自己的方位引導；第二發打在同一位置，並同時結算雙人分攤或八人分散；" +
            "第三、四發各順時針再轉半格。走位為「原位引導 → 半格 → 回原位 → 半格」。\n\n" +
            "站位：MT 北、ST 南、H1 西、H2 東、D1 西南、D2 東南、D3 西北、D4 東北。" +
            "分攤時 DPS 順時針、坦克與治療逆時針各走半格會合（MT+D3、H2+D4、ST+D2、H1+D1）；分散時全員順時針走半格並站遠。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<CyclonicBreakVariant>(nameof(Variant), "分攤或分散", CyclonicBreakVariant.Any, new Map<CyclonicBreakVariant>
            {
                [CyclonicBreakVariant.Any] = "隨機",
                [CyclonicBreakVariant.Stack] = "雙人分攤",
                [CyclonicBreakVariant.Spread] = "八人分散"
            }),
            new ComboBoxOption<CyclonicBreakStackRole>(nameof(StackRole), "分攤點名對象", CyclonicBreakStackRole.Any, new Map<CyclonicBreakStackRole>
            {
                [CyclonicBreakStackRole.Any] = "隨機",
                [CyclonicBreakStackRole.Supports] = "坦克與治療",
                [CyclonicBreakStackRole.Dps] = "DPS"
            }),
            PowderMarkOption(nameof(FirstPowderMark), "第一次連鎖爆印銘刻（暴風破後）")
        };

        /// <summary>
        /// 連鎖爆印銘刻的處理方式選項（繁中服分支，使用者要求 2026-12-14），P1-0、P1-5 與 P1 完整共用：
        /// 屬性名稱與標籤相同的選項會共用設定，所以兩個預設的同一次爆印用同一個標籤。
        /// 預設換 T，和舊的勾選預設相同。
        /// </summary>
        internal static ComboBoxOption<PowderMarkHandling> PowderMarkOption(string property, string label)
            => new ComboBoxOption<PowderMarkHandling>(property, label, PowderMarkHandling.TankSwap, new Map<PowderMarkHandling>
            {
                [PowderMarkHandling.TankSwap] = "換 T（另一位坦克挑釁）",
                [PowderMarkHandling.Solo] = "不換（被點名的坦克開減傷自己吃）"
            },
            "換 T：讀條開始約 1.2 秒後由另一位坦克挑釁（你是那位坦克時要自己挑釁），之後由他拿著首領。不換：沒有人挑釁，被點名的坦克開減傷自己吃，之後仍由他拿著。" +
            "死刑與連鎖爆印都打讀條開始時的那位坦克。九場公開通關紀錄（FF Logs）裡，第一次有 8 場換、第二次有 5～6 場換。");

        private const int ConeHelperStart = 8;
        // 以下時間依公開 FFLogs 記錄（RrMJFhDNnHYkVfL1 fight 3）校正：開怪後 7.179 秒開始讀條（顯示 6.2 秒）、14.262 秒第一發、每發間隔 2.05 秒；
        // 19.249 秒開始讀連鎖爆印銘刻（顯示 4.7 秒）、24.246 秒附加連鎖爆印（16 秒）。
        // 數值集中在 Data/CyclonicBreakData.cs（與分身版共用，含各項來源）；這裡保留原本的名稱。
        private const float CastDuration = CyclonicBreakData.BossCastDuration;
        private const double FirstConeAt = CyclonicBreakData.BossFirstConeAt;
        private const double ConeInterval = CyclonicBreakData.ConeInterval;
        private const double TankbusterCastAt = CyclonicBreakData.BossTankbusterCastAt;
        private const float TankbusterCastDuration = CyclonicBreakData.TankbusterCastDuration;
        private const double TankbusterHitAt = CyclonicBreakData.TankbusterHitAt;
        private const float PowderMarkDuration = CyclonicBreakData.PowderMarkDuration;

        // 扇形連發與分攤／分散的邏輯在 Abilities/CyclonicBreak.cs，與分身版共用；本體版的扇形從首領的位置發射。
        private CyclonicBreak _cones;
        private CyclonicBreak Cones => _cones ?? (_cones = new CyclonicBreak(this, ConeHelperStart, () => Boss.Pos));
        private bool _stack;
        private bool _stackOnSupports;

        [SimOption] public CyclonicBreakVariant Variant { get; set; }
        [SimOption] public CyclonicBreakStackRole StackRole { get; set; }
        [SimOption(IsOptional = true)] public PowderMarkHandling FirstPowderMark { get; set; }

        /// <summary>
        /// 舊版（tc.6）的「連鎖爆印銘刻讀條中換 T」勾選，只供舊重播檔還原（繁中服分支，模擬重播）：
        /// 舊紀錄裡存的是 TankSwap，新版改成處理方式選項，沒有這個屬性舊紀錄的「不換」會變成換 T。
        /// 沒有 SimOption 標記，不會出現在介面，也不會被新的紀錄記下。
        /// </summary>
        [ReplayLegacyOption]
        internal bool TankSwap { set => FirstPowderMark = PowderMarkData.FromLegacyTankSwap(value); }
        protected override double OpeningLeadIn => 4;
        /// <summary>串接執行且有開場倒數時，倒數結束前首領不普攻。</summary>
        internal bool SkipOpeningAttacks;

        public P10旋风破() : base(16, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareFatebreaker(ready);

        protected override void PrepareExercise()
        {
            _stack = Variant == CyclonicBreakVariant.Any ? Random.Next(2) == 0 : Variant == CyclonicBreakVariant.Stack;
            _stackOnSupports = StackRole == CyclonicBreakStackRole.Any ? Random.Next(2) == 0 : StackRole == CyclonicBreakStackRole.Supports;
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(SpotPosition(slot), 0.3f);

        private static Vector2 SpotPosition(int slot) => CyclonicBreak.SpotPosition(Center, slot);

        // 繁中服分支（2026-12-12，使用者要求）：讀條開始後的站位以首領實際的位置為中心，不固定在場中。
        // 整場串接時首領被 MT 拉到哪裡就停在哪裡（每輪不同），扇形從首領身上發射，隊員要跟著首領的位置調整。
        // 單獨練習時首領在場中，結果和原本相同。
        private Vector2 BossCenter => Boss != null && Boss.IsActive ? Boss.Pos : Center;

        private Vector2 BossSpotPosition(int slot) => CyclonicBreak.SpotPosition(BossCenter, slot);

        /// <summary>引導第一發的站位，以首領目前的位置為中心（整場串接時 MT 拉完怪用）。</summary>
        internal SimPosition SpotNearBoss(int slot) => Spot(BossSpotPosition(slot), 0.3f);

        private Vector2 HalfStepPosition(int slot) => CyclonicBreak.HalfStepPosition(BossCenter, slot, _stack);

        protected override void BeforeMainTimeline()
        {
            // 完整流程自行安排開怪時的仇恨與普攻。
            if (SkipOpeningAttacks)
                return;
            ScheduleAtOrNow(-4, () => FaceTopEnmity(Boss), "絕命戰士仇恨");
            foreach (var time in new[] { -3.5, -0.5 })
                ScheduleAtOrNow(time, () => AttackTopEnmity(ActionId.AA_P1), "絕命戰士普攻");
        }

        protected override SimTimeline BuildExercise()
        {
            var castAction = _stack ? ActionId.旋风破_分摊读条 : ActionId.旋风破_分散读条;
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    CastFrom(Boss, castAction, CastDuration);
                    MoveAll(slot => Spot(BossSpotPosition(slot), 0.3f), 1, FirstConeAt + 0.05, urgent: true);
                }, "扇形連發讀條，全隊就引導位")
                .At(CastDuration + 0.3, () => Boss.ExecuteActionEffect(castAction, Boss, null, null, 1, 0.6f), "扇形連發讀條結算")
                .At(FirstConeAt, FirstCones, "第一發扇形：瞄準每名玩家")
                .At(FirstConeAt + 0.1, () => MoveAll(slot => Spot(HalfStepPosition(slot), 0.25f),
                    FirstConeAt + 1.4, FirstConeAt + ConeInterval + 0.1, urgent: true), "走半格，準備分攤或分散")
                .At(FirstConeAt + ConeInterval, () =>
                {
                    FollowUpCones("第二發扇形", 0);
                    ResolveStackOrSpread();
                }, "第二發扇形與分攤/分散結算")
                .At(FirstConeAt + ConeInterval + 0.1, () => MoveAll(slot => Spot(BossSpotPosition(slot), 0.3f),
                    FirstConeAt + ConeInterval + 1.4, FirstConeAt + ConeInterval * 2 + 0.1, urgent: true), "回原位")
                .At(FirstConeAt + ConeInterval * 2, () => FollowUpCones("第三發扇形", 1), "第三發扇形")
                .At(FirstConeAt + ConeInterval * 2 + 0.1, () => MoveAll(slot => Spot(HalfStepPosition(slot), 0.25f),
                    FirstConeAt + ConeInterval * 2 + 1.4, FirstConeAt + ConeInterval * 3 + 0.1, urgent: true), "再走半格")
                .At(TankbusterCastAt, StartTankbuster, "連鎖爆印銘刻讀條")
                .At(FirstConeAt + ConeInterval * 3, () => FollowUpCones("第四發扇形", 2), "第四發扇形")
                .At(TankbusterHitAt, ResolveTankbuster, "連鎖爆印銘刻結算")
                .At(TankbusterCastAt + 6.5, Complete, "暴風破結束");
            if (FirstPowderMark == PowderMarkHandling.TankSwap)
                timeline.At(TankbusterCastAt + PowderMarkSwapDelay, SwapTanks, "連鎖爆印銘刻讀條中換 T");
            return timeline;
        }

        private void FirstCones() => Cones.FirstCones();

        private void FollowUpCones(string name, int steps) => Cones.FollowUpCones(name, steps);

        private void ResolveStackOrSpread() => Cones.ResolveStackOrSpread(_stack, _stackOnSupports);

        private SimActor TopEnmity() => Boss.GetPartyEnmityOrder().FirstOrDefault() ?? Scene.Party[0];

        // 繁中服分支：讀條開始時鎖定目標，結算打同一人（見 U7aPreset.LockedCastTarget）。
        private SimActor _tankbusterTarget;

        private void StartTankbuster()
        {
            _tankbusterTarget = TopEnmity();
            Boss.Cast(ActionId.连锁爆印刻, target: _tankbusterTarget, castTime: TankbusterCastDuration, executeOnFinish: false);
            ShowHeadMarker(_tankbusterTarget, HeadMarkerData.TankBuster); // 繁中服分支：〔FF Logs〕讀條開始時死刑標記
            // 讀條回呼可能晚到，減傷仍須對齊原定結算節點。
            IncomingBuster(1, _tankbusterTarget, TankbusterHitAt);
        }

        // 繁中服分支（使用者要求 2026-12-14）：讀條中另一位坦克挑釁。單獨練習時首領之後跟隨新的一仇
        // 只轉向新的一仇（繁中服分支 2026-12-14：單獨練一段沒有紀錄裡的空檔，首領不移動，見 TurnToTank）；
        // 整場串接時首領的跟隨由 P1 完整安排（最後一發扇形後面向一仇，只在空檔內可被拉動）。
        private void SwapTanks()
        {
            SwapTanksDuringCast(Boss, _tankbusterTarget);
            if (!Embedded)
                TurnToTank(Boss);
        }

        private void ResolveTankbuster()
        {
            var tank = LockedCastTarget(_tankbusterTarget, TopEnmity);
            // 仇恨列表已排除陣亡者；全員陣亡時沒有目標。
            if (!tank.IsActive || tank.Entity.Hp == 0)
                return;
            Boss.ExecuteActionEffect(ActionId.连锁爆印刻, tank, null, null, 1, 0.6f);
            // 實戰中這個狀態會在樂園絕技期間引爆（坦克與最近的一人各吃一個圓形範圍），本預設只演到上狀態為止。
            tank.SetStatus(StatusId.连锁爆印, PowderMarkDuration, 0, Boss);
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
            IncomingHit(ActionId.连锁爆印刻, new[] { tank });
            // 繁中服分支（2026-12-23）：〔記錄檔〕命中後附加物理易傷，14 秒內再被機制打到就會陣亡。
            var tankSlot = Scene.Party.IndexOf(tank);
            Scheduler.ScheduleAfter(CyclonicBreakData.TankbusterVulnerabilityDelay,
                () => RefreshStatus(tankSlot, StatusId.物理受伤加重, CyclonicBreakData.TankbusterVulnerabilitySeconds, Boss), "死刑的物理易傷");
        }
    }
}
