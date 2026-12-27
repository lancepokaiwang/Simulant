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
    /// <summary>繁中服分支：前半場連續執行，時間照實戰。</summary>
    [PhaseSelectionOrder(7)]
    internal sealed class M9SFrontHalf : M9SPreset
    {
        public override string Name => "7 前半完整（開場到貪渴）";
        public override string Description => "依實戰時間連續執行 1 到 6 段，約 4 分 37 秒。各段沿用單獨練習時存下的選項；「大範圍」選項只影響單項練習，" +
            "這裡依首領實際的滿足層數決定。後半場（坦克塔與連枷、籠中地獄、狂暴）還沒做。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<M9SSection>(nameof(StartFrom), "從哪裡開始", M9SSection.Opening, new Map<M9SSection>
            {
                [M9SSection.Opening] = "開怪",
                [M9SSection.FirstBats] = "第一次蝙蝠踐踏",
                [M9SSection.Coffin] = "棺材機",
                [M9SSection.MassSlaughter] = "群體殺戮",
                [M9SSection.AetherDrain] = "乙太流失",
                [M9SSection.SecondBats] = "第二次蝙蝠踐踏"
            }),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。倒數期間隊友不會動手。只有從開怪開始時有效。")
        };

        [SimOption] public M9SSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }

        private int CountdownSeconds => StartFrom == M9SSection.Opening ? Countdown : 0;
        protected override double OpeningLeadIn => Math.Max(base.OpeningLeadIn, CountdownSeconds);
        protected override bool NeedsBats => true;
        protected override bool NeedsCoffin => StartFrom <= M9SSection.Coffin;
        internal override bool SupportsReplayStartAtSegment => true;

        private readonly List<M9SSectionPreset> _parts = new List<M9SSectionPreset>();

        protected override void PrepareExercise()
        {
            _parts.Clear();
            foreach (var part in new M9SSectionPreset[]
            {
                new M9SOpening(), new M9SFirstBats(), new M9SCoffin(), new M9SMassSlaughter(), new M9SAetherDrain(), new M9SSecondBats()
            })
            {
                if (part.Section < StartFrom)
                    continue;
                part.EmbedWithSavedOptions(this);
                _parts.Add(part);
            }
        }

        private double OffsetOf(M9SSectionPreset part) => M9SSchedule.StartOf(part.Section) - M9SSchedule.StartOf(StartFrom);

        /// <summary>從中途開始時補上前面段落留下的場地與滿足層數。單項練習的「大範圍」選項不帶進來。</summary>
        private void Restore(M9SSection section)
        {
            SetShape(section >= M9SSection.AetherDrain ? M9SArenaShape.Circle : M9SArenaShape.Square);
            if (section >= M9SSection.AetherDrain)
                AddSatiety(M9SSchedule.MassSlaughterSatiety);
        }

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            if (!IsReplaySeek)
                ScheduleAtOrNow(-3, () => Restore(StartFrom), "準備場地");
            if (CountdownSeconds <= 0 || IsReplaySeek)
                return;
            Scene.SetCombatTarget(null);
            ScheduleOpeningCountdown(CountdownSeconds, onPull: () => Scene.SetCombatTarget(Boss));
        }

        private protected override void PrepareReplaySeek(Simulant.SimReplay.ReplaySegment start)
        {
            var cut = ReplaySeekCut(Segment);
            // 容許值比 ReplaySeekCutTolerance 大，起點那一段本身不能算成已經略過。
            var first = _parts.First(part => OffsetOf(part) >= cut - 0.5);
            ScheduleAtOrNow(cut - 3, () => Restore(first.Section), "重播接續：補上場地與滿足層數");
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var part in _parts)
                part.EmbedInto(timeline, this, OffsetOf(part));
            timeline.At(M9SSchedule.FrontHalfEnd - M9SSchedule.StartOf(StartFrom), Complete, Name + "結束");
            return timeline;
        }
    }
}
