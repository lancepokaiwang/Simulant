using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰後半的第三組：青藍環波＋黑暗巨腕＋青藍之魂＋二重／四重波（繁中服分支新增）。尚未在遊戲內實測。
    // 把三個預設依記錄檔的實戰時間串起來，時間表在 Data/NecronSchedule.cs。
    [PhaseSelectionOrder(12)]
    internal sealed class RingCombo : NecronSequence
    {
        public override string Name => "12 青藍環波＋黑暗巨腕＋青藍之魂";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間取自實戰的 ACT 記錄檔。\n\n" +
            "連續躲五個月環的同時：\n" +
            "・一隻巨手在第 2 與第 3 個月環之間橫掃三排裡的一排。巨手掃的如果是第 2 個月環那一排，月環一結算就要離開；" +
            "如果是中排（第 3 個月環在場地中心），要在中排外面等巨手掃完再進去。\n" +
            "・躲第 3 個月環時首領讀青藍之魂，儲存鋼鐵、月環、兩翼、辣尾其中之一；第 5 個月環結算後立刻讀二重波或四重波，要趕去對應的位置分攤。\n\n" +
            "記錄檔的兩場巨手都剛好在第 2 個月環那一排、儲存的都是月環、分攤都是二重波；其他組合是照同樣的規則訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<GraspPattern>(nameof(Pattern), "巨手的位置", GraspPattern.OneAny, new Map<GraspPattern>
            {
                [GraspPattern.OneAny] = "隨機",
                [GraspPattern.North] = "北排",
                [GraspPattern.Middle] = "中排",
                [GraspPattern.South] = "南排"
            }),
            new ComboBoxOption<SoulReapingStored>(nameof(Stored), "儲存的技能", SoulReapingStored.AnyOfFour, new Map<SoulReapingStored>
            {
                [SoulReapingStored.AnyOfFour] = "隨機",
                [SoulReapingStored.Wings] = "兩翼（站中間）",
                [SoulReapingStored.Tail] = "辣尾（站兩側）",
                [SoulReapingStored.Circle] = "鋼鐵（遠離首領）",
                [SoulReapingStored.Donut] = "月環（靠近首領）"
            }),
            new ComboBoxOption<SoulReapingWave>(nameof(Wave), "分攤", SoulReapingWave.Any, new Map<SoulReapingWave>
            {
                [SoulReapingWave.Any] = "隨機",
                [SoulReapingWave.Two] = "二重波（四人一組）",
                [SoulReapingWave.Four] = "四重波（兩人一組）"
            })
        };

        [SimOption] public GraspPattern Pattern { get; set; } = GraspPattern.OneAny;
        [SimOption] public SoulReapingStored Stored { get; set; } = SoulReapingStored.AnyOfFour;
        [SimOption] public SoulReapingWave Wave { get; set; }

        protected override double StartsAt => NecronSchedule.RingWave1;
        protected override double[] AutoAttacks => NecronSchedule.AutoAttacks;
        protected override double EndsAt => NecronSchedule.Blight3 + SoulReapingData.WavesAt - SoulReapingData.WaveCastAt + 2;

        protected override SimPosition InitialPartyPosition(int slot) => Spot(RingData.Middle, 2.5f);

        protected override void BuildSequence() => AddRingCombo(this, Pattern, Stored, Wave);

        /// <summary>把一次黑暗巨腕換算成青藍環波時間軸上的橫掃。offset 為黑暗巨腕讀條相對青藍環波讀條的秒數。</summary>
        internal static RingSweep Sweep(Grasp grasp, double offset)
            => new RingSweep { Rows = grasp.DangerRows, From = offset + GraspData.DragAt, To = offset + GraspData.SecondAt };

        /// <summary>加入這一組的各段。整場流程也用這個方法。</summary>
        internal static void AddRingCombo(NecronSequence owner, GraspPattern pattern, SoulReapingStored stored, SoulReapingWave wave)
        {
            // 月環期間的走位由青藍環波負責，巨手那一段不指揮隊友。
            var grasp = owner.Add(NecronSchedule.Grasp2, new Grasp { Pattern = pattern, SkipMoves = true });
            var rings = new RingWave();
            rings.Sweeps.Add(Sweep(grasp, NecronSchedule.Grasp2 - NecronSchedule.RingWave1));
            owner.Add(NecronSchedule.RingWave1, rings);
            // 第五個月環結算後才讀波，讀波之前不集合。
            owner.Add(NecronSchedule.SoulReaping3, new SoulReaping
            {
                Stored = stored,
                Wave = wave,
                WaveCastAt = NecronSchedule.Blight3 - NecronSchedule.SoulReaping3,
                LateGather = true
            });
        }
    }
}
