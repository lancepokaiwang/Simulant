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
            "接著粉碎脈衝在隨機地面放 6 個延遲爆炸的圓，躲開就好。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption() };

        protected override void Build(SimTimeline timeline)
        {
            AddMassSlaughter(timeline, T(M9SSchedule.MassSlaughter), T(M9SSchedule.MassSlaughterHit));
            AddFinale(timeline, T(M9SSchedule.Finale), T(M9SSchedule.FinaleHit), T(M9SSchedule.Pulse1), PulseData.Few);
        }
    }

    /// <summary>繁中服分支：後半場的第二次群體殺戮與終曲。內容相同，首領的滿足到 8 層，之後的攻擊都是大範圍。</summary>
    [PhaseSelectionOrder(9)]
    internal sealed class M9SSecondSlaughter : M9SSectionPreset
    {
        internal override M9SSection Section => M9SSection.SecondSlaughter;
        public override string Name => "9 第二次群體殺戮、終曲、粉碎脈衝";
        public override string Description => "首領再增加 4 層滿足，到 8 層之後硬核與半月斬都變成大範圍，殘暴之雨變成五次。終曲後場地變成圓形，接粉碎脈衝，這次有 8 個圓。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption() };

        protected override void Build(SimTimeline timeline)
        {
            AddMassSlaughter(timeline, T(M9SSchedule.MassSlaughter2), T(M9SSchedule.MassSlaughter2Hit));
            AddFinale(timeline, T(M9SSchedule.Finale2), T(M9SSchedule.Finale2Hit), T(M9SSchedule.Pulse3), PulseData.Many);
        }
    }
}
