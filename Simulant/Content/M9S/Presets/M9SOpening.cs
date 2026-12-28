using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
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

namespace Simulant.Content.M9S.Presets
{
    /// <summary>繁中服分支：開怪、殺手之聲、第一次硬核。</summary>
    [PhaseSelectionOrder(1)]
    internal sealed class M9SOpening : M9SSectionPreset
    {
        internal override M9SSection Section => M9SSection.Opening;
        public override string Name => "1 殺手之聲、硬核";
        public override string Description => "開怪到第一次硬核。殺手之聲是全體傷害；硬核點仇恨前兩名，兩位坦克要互相分開，也要離開人群。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            new CheckBoxOption(nameof(Large), "大範圍硬核", false, "首領的滿足到 8 層以上時，硬核的半徑從 6 公尺變成 15 公尺。只影響單項練習。")
        };

        [SimOption] public bool Large { get; set; }
        internal override int StartSatiety => Large ? M9SSchedule.LargeSatiety : 0;

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(M9SSchedule.KillerVoice), () => BossCast(new ActionDef(45956)), "殺手之聲讀條");
            AddHardcore(timeline, T(M9SSchedule.Hardcore1), T(M9SSchedule.Hardcore1Hit));
            timeline.At(T(M9SSchedule.Hardcore1Hit) + 0.4, () => MoveAll(slot => Spot(NeutralSpots[slot], 1),
                (T(M9SSchedule.Hardcore1Hit) + 1.5, T(M9SSchedule.Hardcore1Hit) + 3.5), T(M9SSchedule.Hardcore1Hit) + 4), "硬核後回到首領旁");
        }
    }
}
