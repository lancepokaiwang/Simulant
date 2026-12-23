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

namespace Simulant.Content.U7a.Presets
{
    internal enum ExplosionLine
    {
        Any, Fire, Lightning
    }

    internal enum ExplosionSide
    {
        Any, West, East
    }

    // 繁中服移植時新增。原作者沒有這段機制的預設，沒有實戰回放可對照。
    // 有資料依據的部分（BossMod FRUStates.P1PowderMarkTrailExplosions、P1Explosion.cs、P1PowderMarkTrail.cs、FRUEnums.cs）：
    //   連鎖爆印銘刻讀條 4.7 秒，約 5 秒命中。再約 5 秒出現三座塔（半徑 4，讀條 10.2 秒），同在東側或西側，由北到南；
    //   人數組合為 2-2-2、1-2-3、1-1-4；塔出現時首領讀條燃燒擊 6.5 秒（寬 10），2 秒後雷擴寬為 20 或火向兩側擊退 15；
    //   再 2 秒後塔結算，0.5 秒後爆印引爆（仇恨第一位與最近的一人，半徑 10）。
    // 依使用者說明：塔離中線的距離約等於被擊退後的位置；H1、H2、D1 固定踩北、中、南塔，D2、D3、D4 由北到南補剩下的人數；
    //   火的擊退無法防；坦克在沒有塔的那一側，MT 北、ST 南。
    // 塔的位置依使用者提供的攻略影片截圖量得（弧形排列）。推論的部分：直線沿南北中線、塔用哪一個技能編號顯示。
    [PhaseSelectionOrder(1.5)]
    internal sealed class P15踩塔 : U7aPreset
    {
        public override string Name => "P1-5 連鎖爆印銘刻＋踩塔";
        public override string Author => "Claude（依 BossMod 資料與使用者說明）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "塔的位置與火、雷技能已依繁中服紀錄核對。\n\n" +
            "連鎖爆印銘刻之後，東側或西側出現北、中、南三座塔，總共需要 6 人（2-2-2、1-2-3 或 1-1-4）。" +
            "H1、H2、D1 固定踩北、中、南塔，D2、D3、D4 由北到南補剩下的人數。坦克到沒有塔的那一側，MT 北、ST 南，處理爆印。\n\n" +
            "同時首領沿南北中線放直線：雷會擴寬，直接進塔即可；火會向兩側擊退（無法防擊退），" +
            "先在直線外等第一段判定，再靠到中線旁讓擊退把自己推進塔。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<ExplosionLine>(nameof(Line), "直線屬性", ExplosionLine.Any, new Map<ExplosionLine>
            {
                [ExplosionLine.Any] = "隨機",
                [ExplosionLine.Fire] = "火（擊退）",
                [ExplosionLine.Lightning] = "雷（擴寬）"
            }),
            new ComboBoxOption<ExplosionSide>(nameof(Side), "塔的位置", ExplosionSide.Any, new Map<ExplosionSide>
            {
                [ExplosionSide.Any] = "隨機",
                [ExplosionSide.West] = "西側",
                [ExplosionSide.East] = "東側"
            }),
            P10旋风破.PowderMarkOption(nameof(SecondPowderMark), "第二次連鎖爆印銘刻（踩塔前）")
        };

        private const int WideHelper = 8;
        private const int TowerHelperStart = 9;
        // 數值集中在 Data/ExplosionData.cs（含各項來源）；這裡保留原本的名稱。
        private const float TankbusterCast = ExplosionData.TankbusterCast;
        private const double TowersAppearAt = ExplosionData.TowersAppearAt;
        private const float TowerCast = ExplosionData.TowerCast;
        private const float LineCast = ExplosionData.LineCast;
        private const double LineAt = ExplosionData.LineAt;
        private const double KnockbackAt = ExplosionData.KnockbackAt;
        private const double WideAt = ExplosionData.WideAt;
        private const double TowersAt = ExplosionData.TowersAt;
        private const double BurnMarksAt = ExplosionData.BurnMarksAt;
        internal const double Duration = BurnMarksAt;
        private const float TowerDistance = ExplosionData.TowerDistance;
        private const float TowerSpacing = ExplosionData.TowerSpacing;
        private const float TowerRadius = ExplosionData.TowerRadius;
        private const float WaitDistance = ExplosionData.WaitDistance;
        private const float KnockbackWait = ExplosionData.KnockbackWait;
        private const float KnockbackDistance = ExplosionData.KnockbackDistance;
        private static readonly int[][] Patterns = ExplosionData.Patterns;
        private static readonly Vector2 LineOrigin = ExplosionData.LineOrigin;
        private static readonly float North = (float)Math.PI;

        private bool _fire;
        private int _side;
        private int[] _counts;
        // 每名隊員的塔編號（0 北、1 中、2 南）；坦克為 -1。
        private readonly int[] _tower = new int[8];

        [SimOption] public ExplosionLine Line { get; set; }
        [SimOption] public ExplosionSide Side { get; set; }
        [SimOption(IsOptional = true)] public PowderMarkHandling SecondPowderMark { get; set; }

        /// <summary>
        /// 舊版（tc.6）的「連鎖爆印銘刻讀條中換 T」勾選，只供舊重播檔還原（繁中服分支，模擬重播）。
        /// 沒有 SimOption 標記，不會出現在介面，也不會被新的紀錄記下。
        /// </summary>
        [ReplayLegacyOption]
        internal bool TankSwap { set => SecondPowderMark = PowderMarkData.FromLegacyTankSwap(value); }
        protected override double OpeningLeadIn => 4;

        public P15踩塔() : base(12, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareFatebreaker(ready);

        protected override void PrepareExercise()
        {
            _fire = Line == ExplosionLine.Any ? Random.Next(2) == 0 : Line == ExplosionLine.Fire;
            _side = Side == ExplosionSide.Any ? (Random.Next(2) == 0 ? -1 : 1) : Side == ExplosionSide.West ? -1 : 1;
            // 三種人數組合機率均等，再隨機決定哪座塔是幾人。
            var kind = Random.Next(3);
            var candidates = kind == 0 ? Patterns.Take(1) : kind == 1 ? Patterns.Skip(1).Take(6) : Patterns.Skip(7);
            var list = candidates.ToArray();
            _counts = list[Random.Next(list.Length)];

            _tower[0] = _tower[1] = -1;
            // H1、H2、D1 固定北、中、南。
            _tower[2] = 0;
            _tower[3] = 1;
            _tower[4] = 2;
            var remaining = _counts.Select(count => count - 1).ToArray();
            var next = 0;
            foreach (var slot in new[] { 5, 6, 7 })
            {
                while (remaining[next] == 0)
                    next++;
                _tower[slot] = next;
                remaining[next]--;
            }
        }

        // 依使用者提供的攻略影片截圖量得（以塔半徑 4 為比例尺）：三座塔排成弧形，中塔在正東/正西約 17.5，
        // 北塔與南塔較靠內（離中線約 14），南北各偏約 11。
        private static readonly Vector2[] TowerOffsets = ExplosionData.TowerOffsets;

        private Vector2 TowerPosition(int tower) => Center + new Vector2(_side * TowerOffsets[tower].X, TowerOffsets[tower].Y);

        private Vector2 FinalPosition(int slot) => slot < 2 ? Lane(slot, TowerDistance) : TowerPosition(_tower[slot]);

        // distance 為離南北中線的距離；坦克在沒有塔的一側，MT 北、ST 南。
        private Vector2 Lane(int slot, float distance)
            => slot < 2
                ? Center + new Vector2(-_side * distance, slot == 0 ? -TowerSpacing : TowerSpacing)
                : Center + new Vector2(_side * distance, TowerOffsets[_tower[slot]].Y);

        // 塔出現前不知道塔在哪一側，全隊先在首領南側集合，塔出現後才各自就位。
        private static SimPosition NeutralPosition => Spot(Center + new Vector2(0, 5), 2.5f);
        private const double ReactionDelay = ExplosionData.ReactionDelay;
        private EnmityFollowMode _followMode;
        private Func<SimActor, bool> _pullFilter;

        protected override SimPosition InitialPartyPosition(int slot) => NeutralPosition;

        protected override void BeforeMainTimeline()
        {
            // 串接執行時仇恨與普攻由完整流程統一安排。
            if (Embedded)
                return;
            ScheduleAtOrNow(-4, () => FaceTopEnmity(Boss), "絕命戰士仇恨");
            foreach (var time in new[] { -3.5, -0.5 })
                ScheduleAtOrNow(time, () => AttackTopEnmity(ActionId.AA_P1), "絕命戰士普攻");
        }

        private SimActor TopEnmity() => Boss.GetPartyEnmityOrder().FirstOrDefault() ?? Scene.Party[0];
        private SimActor _tankbusterTarget;

        private ActionId TowerAction(int count, bool filled = true)
            => (ActionId)ExplosionData.TowerActionId(_fire, count, filled);

        // 既有傷害樣本按塔人數取值，與顯示的火／雷動作分開。
        private static ActionId TowerDamageAction(int count)
            => count == 1 ? ActionId.踩塔_爆炸1 : count == 2 ? ActionId.踩塔_爆炸2 : count == 3 ? ActionId.踩塔_爆炸3 : ActionId.踩塔_爆炸4;

        protected override SimTimeline BuildExercise()
        {
            var lineAction = _fire ? ActionId.踩塔_燃烧击火 : ActionId.踩塔_燃烧击雷;
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    // 繁中服分支：讀條開始時鎖定目標，結算打同一人（見 U7aPreset.LockedCastTarget）。
                    _tankbusterTarget = TopEnmity();
                    Boss.Cast(ActionId.连锁爆印刻, target: _tankbusterTarget, castTime: CyclonicBreakData.TankbusterCastDuration, executeOnFinish: false);
                    ShowHeadMarker(_tankbusterTarget, HeadMarkerData.TankBuster); // 繁中服分支：〔FF Logs〕讀條開始時死刑標記
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事：照被打的坦克排那一組死刑減傷，命中時間＝讀條開始＋讀條長度。
                    IncomingBuster(2, _tankbusterTarget, TankbusterCast);
                    MoveAll(slot => NeutralPosition, 3, TowersAppearAt + ReactionDelay, urgent: true);
                }, "連鎖爆印銘刻讀條，全隊在首領南側集合")
                .At(TankbusterCast, () =>
                {
                    var tank = LockedCastTarget(_tankbusterTarget, TopEnmity);
                    // 仇恨列表已排除陣亡者；全員陣亡時沒有目標。
                    if (!tank.IsActive || tank.Entity.Hp == 0)
                        return;
                    Boss.ExecuteActionEffect(ActionId.连锁爆印刻, tank, null, null, 1, 0.6f);
                    tank.SetStatus(StatusId.连锁爆印, (float)(BurnMarksAt - TankbusterCast), 0, Boss);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                    IncomingHit(ActionId.连锁爆印刻, new[] { tank });
                    // 繁中服分支（2026-12-23）：〔記錄檔〕命中後附加物理易傷，14 秒內再被機制打到就會陣亡。
                    var tankSlot = Scene.Party.IndexOf(tank);
                    Scheduler.ScheduleAfter(CyclonicBreakData.TankbusterVulnerabilityDelay,
                        () => RefreshStatus(tankSlot, StatusId.物理受伤加重, CyclonicBreakData.TankbusterVulnerabilitySeconds, Boss), "死刑的物理易傷");
                }, "連鎖爆印銘刻結算")
                // 繁中服分支（使用者要求 2026-12-14）：讀條中另一位坦克挑釁；首領照目前的跟隨方式轉向（塔出現時才鎖定朝北）。
                .At(PowderMarkSwapDelay, () =>
                {
                    if (SecondPowderMark != PowderMarkHandling.TankSwap)
                        return;
                    SwapTanksDuringCast(Boss, _tankbusterTarget);
                    // 繁中服分支（2026-12-14）：單獨練一段沒有空檔，只轉向新的一仇、不移動。
                    if (!Embedded)
                        TurnToTank(Boss);
                }, "連鎖爆印銘刻讀條中換 T")
                .At(TowersAppearAt, () =>
                {
                    _host.LogSim($"踩塔：塔在{(_side < 0 ? "西" : "東")}側，北、中、南分別需要 {_counts[0]}、{_counts[1]}、{_counts[2]} 人；直線為{(_fire ? "火（擊退）" : "雷（擴寬）")}。");
                    for (var i = 0; i < 3; i++)
                        CastFrom(Scene.PlaceHelper(TowerHelperStart + i, TowerPosition(i), 0), TowerAction(_counts[i]), TowerCast - 0.3f);
                    // 直線固定沿南北中線（A–C）。首領平常會面向仇恨第一位，這裡讓它回到場中並鎖定面向北，特效才不會跟著轉向。
                    _followMode = Boss.FollowTopEnmity;
                    _pullFilter = Boss.EnmityPullFilter;
                    Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                    Boss.ActorMove(new Vector3(Center, 0), North, 0);
                    CastFrom(Boss, lineAction, LineCast - 0.3f, North);
                    CastFrom(Scene.PlaceHelper(WideHelper, Center, North), _fire ? ActionId.踩塔_火燃爆 : ActionId.踩塔_雷燃爆,
                        ExplosionData.WideCast(_fire), North);
                    // 雷：直接進塔（塔在擴寬範圍外）。火：先在直線外等第一段。
                }, "三座塔出現，首領讀條直線")
                .At(TowersAppearAt + ReactionDelay, () =>
                {
                    if (_fire)
                        MoveAll(slot => Spot(Lane(slot, WaitDistance), 0.8f), LineAt - 1, LineAt + 0.1, urgent: true);
                    else
                        MoveAll(slot => Spot(FinalPosition(slot), 1.2f), TowersAppearAt + 4.5, BurnMarksAt + 0.3, urgent: true);
                }, "看到塔之後各自就位")
                .At(LineAt, () =>
                {
                    var line = Avoid(_fire ? "火直線" : "雷直線", lineAction, Center + LineOrigin, null, ActionArea.Rectangle(80, 10), North,
                        MechanicFailureSeverity.Fatal);
                    line.Visual = result => Boss.ExecuteActionEffect(lineAction, Boss, North, result.HitActors, 8, 0.6f);
                    Scene.Run(line);
                }, "直線第一段結算");

            if (_fire)
            {
                timeline
                    .At(LineAt + 0.1, () => MoveAll(slot => Spot(Lane(slot, KnockbackWait), 0.3f),
                        KnockbackAt - 0.4, KnockbackAt + 0.05, urgent: true), "靠到中線旁準備擊退")
                    // 火的擊退無法用防擊退技能抵銷（使用者說明）。
                    .At(KnockbackAt, () => SidewaysKnockback.Resolve(this, WideHelper, ActionId.踩塔_火燃爆, North, KnockbackDistance,
                        ignoreImmunity: true), "向兩側擊退")
                    .At(KnockbackAt + 0.9, () => MoveAll(slot => Spot(FinalPosition(slot), 1.2f),
                        TowersAt - 0.5, BurnMarksAt + 0.3, urgent: true), "進塔");
            }
            else
            {
                timeline.At(WideAt, () =>
                {
                    var wide = Avoid("雷直線擴寬", ActionId.踩塔_雷燃爆, Center + LineOrigin, null,
                        ActionArea.Rectangle(80, 20), North, MechanicFailureSeverity.Fatal);
                    wide.Visual = result => Scene.PointEffect(WideHelper, ActionId.踩塔_雷燃爆, Center, North, result.HitActors);
                    Scene.Run(wide);
                }, "雷直線擴寬結算");
            }

            return timeline
                .At(TowersAt, ResolveTowers, "三座塔結算")
                .At(BurnMarksAt, () =>
                {
                    BurnMark.Detonate(this);
                    // 繁中服分支：只在仍是本段自己鎖住（Disabled）時才還原；之後若有人設了新模式（例如 P1 完整的可拉動空檔），以新的為準。
                    // 還原時連拉動篩選一起還原（設成 Disabled 會清掉篩選），否則模擬隊員拿著一仇也能拉動首領。
                    if (Boss.FollowTopEnmity == EnmityFollowMode.Disabled)
                    {
                        if (_pullFilter != null)
                            Boss.FollowTopEnmityPulledOnlyBy(_pullFilter);
                        else
                            Boss.FollowTopEnmity = _followMode;
                    }
                }, "爆印引爆")
                .At(BurnMarksAt + 1.5, Complete, "踩塔結束");
        }

        private void ResolveTowers()
        {
            var towers = new List<SimCheck>();
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                var count = _counts[index];
                var point = TowerPosition(index);
                var name = $"{"北中南"[index]}塔（{count} 人）";
                var expected = Enumerable.Range(0, 8).Where(slot => _tower[slot] == index).ToArray();
                var snapshot = PartySnapshot.Capture(Scene.Party);
                var tower = new AreaCheck(name, ActionArea.Circle(TowerRadius), point)
                {
                    LockedSnapshot = snapshot,
                    MinPlayers = count,
                    FailureSeverity = MechanicFailureSeverity.Fatal,
                    Visual = result =>
                    {
                        var helper = Scene.PlaceHelper(TowerHelperStart + index, point, 0);
                        var filled = result.Participants.Count >= count;
                        helper.ExecuteActionEffect(TowerAction(count, filled), helper, 0,
                            filled ? result.HitActors : snapshot.Members.Select(member => member.Actor), 8, 0.6f);
                        if (filled)
                            IncomingHit(TowerDamageAction(count), result.HitActors);
                        else if (DeathOnFailure)
                            IncomingHit(TowerAction(count, false), snapshot.Members.Select(member => member.Actor));
                    }
                };
                tower.Failed = result => ReportTowerFailure(result.DescribeFailure(name, expected), result, Boss);
                towers.Add(tower);
            }
            Scene.Run(towers);
        }
    }
}
