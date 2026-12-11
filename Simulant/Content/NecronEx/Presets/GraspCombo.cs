using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰後半的第一組：黑暗巨腕 → 引導之翼 → 暗黑死腕（繁中服分支新增）。尚未在遊戲內實測。
    // 把三個預設依記錄檔的實戰時間串起來，時間表在 Data/NecronSchedule.cs，站位在 Data/GraspData.cs。
    [PhaseSelectionOrder(9)]
    internal sealed class GraspCombo : NecronSequence
    {
        public override string Name => "9 黑暗巨腕＋引導之翼＋暗黑死腕";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間與站位取自實戰的 ACT 記錄檔。\n\n" +
            "兩隻巨手橫掃三排裡的兩排，全隊躲到剩下的那一排；同時全員被點名引導之翼，直接在安全的那一排分散放觸手（東西各一群，每群兩列兩行）。" +
            "觸手長出來後走到場地中間，讓直線沿著這一排橫向打，鎖定後離開這一排；接著在中間躲暗黑死腕的兩翼，再去安全的那一側躲半場刀。\n\n" +
            "記錄檔的兩場巨手都是「中排＋南排」（北排安全）；其他組合的走法是照同樣的原則訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<GraspPattern>(nameof(Pattern), "巨手的位置", GraspPattern.MiddleSouth, new Map<GraspPattern>
            {
                [GraspPattern.MiddleSouth] = "中排＋南排（北排安全，記錄檔的兩場都是這個）",
                [GraspPattern.NorthSouth] = "北排＋南排（中排安全）",
                [GraspPattern.NorthMiddle] = "北排＋中排（南排安全）",
                [GraspPattern.TwoAny] = "隨機"
            })
        };

        [SimOption] public GraspPattern Pattern { get; set; } = GraspPattern.MiddleSouth;

        protected override double StartsAt => NecronSchedule.Grasp1;
        protected override double[] AutoAttacks => NecronSchedule.AutoAttacks;
        protected override double EndsAt => NecronSchedule.ColdGrip2 + ColdGripData.CleaveAt + 2;

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 92 + slot * 2.2f), 2);

        protected override void BuildSequence() => AddGraspCombo(this, Pattern);

        /// <summary>加入這一組的各段。整場流程也用這個方法。</summary>
        internal static void AddGraspCombo(NecronSequence owner, GraspPattern pattern)
        {
            var grasp = owner.Add(NecronSchedule.Grasp1, new Grasp { Pattern = pattern });
            var safeRow = grasp.SafeRow;
            owner.Add(NecronSchedule.EndsEmbrace2, new EndsEmbrace
            {
                DropLayout = slot => GraspData.RowPosition(slot, safeRow),
                BaitLayout = GraspData.BaitPosition,
                SkipDodge = true
            });
            // 觸手的直線鎖定後，暗黑死腕的走位同時負責離開這一排。
            owner.Add(NecronSchedule.ColdGrip2, new ColdGrip
            {
                WaitLayout = (slot, eastSafe) => new Vector2(ColdGripData.WaitX(eastSafe), GraspData.LeaveRowY(slot, safeRow)),
                SafeLayout = (slot, eastSafe) => new Vector2(ColdGripData.SafeX(eastSafe), GraspData.LeaveRowY(slot, safeRow))
            });
        }
    }
}
