using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U6b.Presets
{
    [PhaseSelectionOrder(1.9)]
    internal sealed class P1完整 : U6bPreset
    {
        public override PhaseData Phase => Scene.P1;
        public override string Name => "P1 完整階段";
        public override string Author => "Codaaaaaa, 阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "從開怪開始，依次練習迴圈程式和全能之主，在原子射線讀條結束前 3 秒擊敗歐米茄。兩次序號和火炎放射方向獨立隨機。優先順序、等機率分組和人群跑法沿用各自的單練設定。\n\n" + ManualStartHint;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option()
        };

        private const double 全能之主At = Opening + 53.35;
        private const double EnrageAt = 全能之主At + 58.67;
        private const double DefeatAt = EnrageAt + 4.70 - 3.00;

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0.00, Npcs.欧米茄_P1.MaxHp), (9.96, 7723097), (19.88, 6620710), (29.97, 5740513),
            (39.93, 5092597), (49.62, 4596903), (60.00, 4001780), (69.97, 3310462),
            (79.87, 2601202), (89.97, 2026832), (99.96, 1343860), (109.52, 727767),
            (119.93, 319264), (DefeatAt, 1));

        public override bool ManualStart => true;
        protected override int HelperCount => 32;

        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildOpening();
            timeline.At(Opening, CreateSubPreset<P11循环程序>().BuildMechanic());
            timeline.At(0.00, () => HpTrack.Play(Scene.OmegaP1, Origin), "開始回放歐米茄血量");
            timeline.At(Opening + P11循环程序.循环程序EndAt + 1.00,
                () => MoveAll(全能之主Start, 全能之主At - 2.00, 全能之主At), "全能之主前集合");
            timeline.At(全能之主At, CreateSubPreset<P12全能之主>().BuildMechanic());
            timeline.At(全能之主At + 58.54, ResetModel, "歐米茄恢復原形");
            timeline.At(EnrageAt, () => Scene.OmegaP1.Cast(Actions.原子射线), "原子射線狂暴讀條");
            timeline.At(DefeatAt, DefeatOmega, "P1 結束");
            return timeline;

            void ResetModel()
            {
                Scene.OmegaP1.ActorControl(ActorControlCategory.SetAnimationState, 0, 0);
                Scene.OmegaP1.SetModelState(0);
            }

            void DefeatOmega()
            {
                // 欧米茄保留 1 点生命值，打断原子射线后起飞转阶段。
                Scene.OmegaP1.StopCasting();
                Scene.PlayMapEffect(9, 8);
                Scene.OmegaP1.SetTargetable(false);
                Scene.OmegaP1.PlayTimeline(0x1E39);
                Complete();
            }
        }
    }
}
