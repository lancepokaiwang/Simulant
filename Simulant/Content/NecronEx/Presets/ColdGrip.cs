using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    internal enum ColdGripSide
    {
        Any, EastSafe, WestSafe
    }

    // 極 永恆黑暗殲滅戰的「暗黑死腕」（繁中服分支新增）。
    // 時間與範圍取自使用者提供的 ACT 記錄檔與遊戲資料，數值與來源在 Data/ColdGripData.cs。
    [PhaseSelectionOrder(3)]
    internal sealed class ColdGrip : NecronPreset
    {
        public override string Name => "3 暗黑死腕";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增。時間與範圍取自實戰的 ACT 記錄檔與遊戲資料。\n\n" +
            "首領讀條後先放兩翼：場地東、西兩條各寬 12 的直條，中間安全。約 1.6 秒後放半場刀，打掉場地三分之二，只剩東側或西側的三分之一安全。" +
            "攻略的說法是觀察首領哪一側的手有暗紫色特效，半場刀就打那一側；先站中間躲兩翼，再去另一側。\n\n" +
            "兩翼到半場刀之間時間很短，躲兩翼時要先站在中間靠安全側的位置。被打到會附加受傷加重。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<ColdGripSide>(nameof(Side), "半場刀的方向", ColdGripSide.Any, new Map<ColdGripSide>
            {
                [ColdGripSide.Any] = "隨機",
                [ColdGripSide.EastSafe] = "打西側三分之二（東側安全）",
                [ColdGripSide.WestSafe] = "打東側三分之二（西側安全）"
            })
        };

        [SimOption] public ColdGripSide Side { get; set; }

        private const int WestWingHelper = 0;
        private const int EastWingHelper = 1;
        private const int CleaveHelper = 2;
        private const double WingsAt = ColdGripData.WingsAt;
        private const double CleaveAt = ColdGripData.CleaveAt;
        private bool _eastSafe;

        protected override double OpeningLeadIn => 3;

        public ColdGrip() : base(3)
        {
        }

        /// <summary>串接時指定躲兩翼與躲半場刀的位置（小隊位置、是否東側安全）；沒有指定時用預設的站位。</summary>
        internal Func<int, bool, Vector2> WaitLayout;
        internal Func<int, bool, Vector2> SafeLayout;
        internal bool EastSafe => _eastSafe;

        protected override void PrepareExercise()
            => _eastSafe = Side == ColdGripSide.Any ? Random.Next(2) == 0 : Side == ColdGripSide.EastSafe;

        // 開場先在場地中間一帶，還不知道哪一側安全。
        protected override SimPosition InitialPartyPosition(int slot)
            => Spot(new Vector2(100, ColdGripData.FirstRowY + slot * ColdGripData.RowSpacing), 2);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        private static ActionArea Strip(float width) => ActionArea.Rectangle(ColdGripData.Length, width);

        protected override SimTimeline BuildExercise()
        {
            var action = _eastSafe ? ActionId.暗黑死腕_東側安全 : ActionId.暗黑死腕_西側安全;
            return new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim("暗黑死腕：半場刀打" + (_eastSafe ? "西側三分之二，東側安全。" : "東側三分之二，西側安全。"));
                    CastBoss(action, ColdGripData.CastShown);
                    CastFromHelper(WestWingHelper, ActionId.暗黑死腕_兩翼, ColdGripData.WestWing, 0, ColdGripData.WingsCastShown);
                    CastFromHelper(EastWingHelper, ActionId.暗黑死腕_兩翼, ColdGripData.EastWing, 0, ColdGripData.WingsCastShown);
                }, "暗黑死腕讀條")
                // 隊友看清楚是哪一側之後，站到中間直條裡靠安全側的位置。
                .At(1.5, () => MoveAll(slot => Spot(WaitLayout?.Invoke(slot, _eastSafe) ?? ColdGripData.WaitPosition(slot, _eastSafe), ColdGripData.SpotRadius),
                    WingsAt - 1, WingsAt + 0.1, urgent: true), "在中間靠安全側的位置躲兩翼")
                .At(ColdGripData.CastEffectAt, () => Boss.ExecuteActionEffect(action, Boss, null, null, 1, 0.6f), "暗黑死腕讀條結算")
                .At(WingsAt, () => Run(new SimMechanic[]
                {
                    Avoid("暗黑死腕西翼", ActionId.暗黑死腕_兩翼, ColdGripData.WestWing, WestWingHelper, Strip(ColdGripData.WingWidth),
                        severity: MechanicFailureSeverity.Warning),
                    Avoid("暗黑死腕東翼", ActionId.暗黑死腕_兩翼, ColdGripData.EastWing, EastWingHelper, Strip(ColdGripData.WingWidth),
                        severity: MechanicFailureSeverity.Warning)
                }), "兩翼結算")
                .At(WingsAt + 0.15, () => MoveAll(slot => Spot(SafeLayout?.Invoke(slot, _eastSafe) ?? ColdGripData.SafePosition(slot, _eastSafe), ColdGripData.SpotRadius),
                    CleaveAt - 0.4, CleaveAt + 0.3, urgent: true), "移動到安全的三分之一")
                .At(ColdGripData.CleaveCastAt, () => CastFromHelper(CleaveHelper, ActionId.暗氣流, ColdGripData.CleaveOrigin(_eastSafe), 0,
                    ColdGripData.CleaveCastShown), "半場刀讀條")
                .At(CleaveAt, () => Run(Avoid("暗氣流（半場刀）", ActionId.暗氣流, ColdGripData.CleaveOrigin(_eastSafe), CleaveHelper,
                    Strip(ColdGripData.CleaveWidth), severity: MechanicFailureSeverity.Warning)), "半場刀結算")
                .At(CleaveAt + 1.8, Complete, "暗黑死腕結束");
        }
    }
}
