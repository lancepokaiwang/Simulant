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
    /// <summary>繁中服分支：群體殺戮、終曲把場地變成圓形、第一次粉碎脈衝。</summary>
    [PhaseSelectionOrder(4)]
    internal sealed class M9SMassSlaughter : M9SSectionPreset
    {
        internal override M9SSection Section => M9SSection.MassSlaughter;
        public override string Name => "4 群體殺戮、終曲、粉碎脈衝";
        public override string Description => "群體殺戮是全體傷害，首領增加 4 層滿足。終曲後場地變成圓形，四個角落會消失。" +
            "接著粉碎脈衝落在每個人腳下，要離開。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)) };

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(M9SSchedule.MassSlaughter), () =>
            {
                PlaceBoss(Center, Math.PI);
                Boss.Cast(new ActionDef(45886));
                MoveAll(slot => Spot(NeutralSpots[slot], 1), (T(M9SSchedule.MassSlaughter) + 1, T(M9SSchedule.MassSlaughter) + 4), T(M9SSchedule.MassSlaughterHit));
            }, "群體殺戮讀條");
            timeline.At(T(M9SSchedule.MassSlaughterHit), () => Raidwide(45933), "群體殺戮");
            for (var i = 0; i < M9SSchedule.MassSlaughterSatiety; i++)
                timeline.At(T(M9SSchedule.MassSlaughterHit) + 0.1 + i * 0.3, () => AddSatiety(1), "首領增加滿足");

            timeline.At(T(M9SSchedule.Finale), () =>
            {
                Boss.Cast(new ActionDef(45888));
                MoveAll(_ => Spot(new Vector2(100, 104), 0.8f), (T(M9SSchedule.Finale) + 1.5, T(M9SSchedule.Finale) + 4.5), T(M9SSchedule.Pulse1) + 0.3);
            }, "終曲讀條");
            timeline.At(T(M9SSchedule.FinaleHit), () =>
            {
                Raidwide(45935);
                SetShape(M9SArenaShape.Circle);
            }, "終曲，場地變圓形");
            AddPulse(timeline, T(M9SSchedule.Pulse1), new Vector2(100, 104));
        }
    }
}
