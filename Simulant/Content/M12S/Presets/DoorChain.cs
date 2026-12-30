using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.M12S.Presets
{
    /// <summary>繁中服分支：把連續的幾段照實戰時間串起來。</summary>
    internal abstract class DoorChain : DoorPreset
    {
        protected abstract DoorSection Last { get; }
        protected virtual int CountdownSeconds => 0;
        protected const string ChainNote = "各段沿用單獨練習時存下的選項。";
        private static readonly string[] SectionNames =
        {
            "開場與致命災變", "細胞附身・早期", "細胞附身・中期", "細胞附身・晚期", "細胞附身・末期", "致命災變（二）", "喋血三輪與狂暴"
        };

        protected static ComboBoxOption<DoorSection> StartOption(string property, DoorSection first, DoorSection last)
        {
            var names = new Map<DoorSection>();
            for (var section = first; section <= last; section++)
                names[section] = SectionNames[(int)section];
            return new ComboBoxOption<DoorSection>(property, "從哪裡開始", first, names);
        }

        protected override double OpeningLeadIn => Math.Max(base.OpeningLeadIn, CountdownSeconds);
        internal override bool SupportsReplayStartAtSegment => true;
        private readonly List<DoorPreset> _parts = new List<DoorPreset>();

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            _parts.Clear();
            foreach (var part in new DoorPreset[]
            {
                new DoorOpening(), new DoorEarly(), new DoorMiddle(), new DoorLate(), new DoorFinal(), new DoorRavenous(), new DoorSlaughter()
            })
            {
                if (part.Section < Section || part.Section > Last)
                    continue;
                part.EmbedWithSavedOptions(this);
                _parts.Add(part);
            }
        }

        private double OffsetOf(DoorPreset part) => T(DoorSchedule.StartOf(part.Section));

        protected override void SchedulePrelude()
        {
            base.SchedulePrelude();
            if (CountdownSeconds <= 0 || IsReplaySeek)
                return;
            ScheduleAtOrNow(-2.9, () => Scene.SetCombatTarget(null), "倒數期間不開打");
            ScheduleOpeningCountdown(CountdownSeconds, onPull: () => Scene.SetCombatTarget(Boss));
        }

        private protected override void PrepareReplaySeek(Simulant.SimReplay.ReplaySegment start)
        {
            var cut = ReplaySeekCut(Segment);
            ScheduleAtOrNow(cut - 3, () =>
            {
                StartSection();
                // 從末期接續時，場地還是晚期留下的形狀。
                var at = CombatStart + cut;
                if (at >= DoorSchedule.PlatformsRestored && at < DoorSchedule.FinalBurst)
                    ChangeArena(Rolled.CardinalSafe ? DoorArena.Cross : DoorArena.Saltire);
            }, "重播接續：補上首領與場地的狀態");
        }

        protected sealed override void Build(SimTimeline timeline) { }

        protected sealed override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var part in _parts)
                part.EmbedInto(timeline, this, OffsetOf(part));
            timeline.At(T(DoorSchedule.EndOf(Last)), Complete, Name + "結束");
            return timeline;
        }
    }

    /// <summary>繁中服分支：前半場連續執行。</summary>
    [PhaseSelectionOrder(8)]
    internal sealed class DoorFrontHalf : DoorChain
    {
        public override string Name => "門神 8 前半完整（開場到蛇圈）";
        public override string Description => "門神前半，依實戰時間連續執行 1 到 3 段，約 3 分 15 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), DoorSection.Opening, DoorSection.Middle),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。只有從開怪開始時有效。")
        };
        [SimOption] public DoorSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        internal override DoorSection Section => StartFrom > DoorSection.Middle ? DoorSection.Middle : StartFrom;
        protected override DoorSection Last => DoorSection.Middle;
        protected override int CountdownSeconds => StartFrom == DoorSection.Opening ? Countdown : 0;
    }

    /// <summary>繁中服分支：後半場連續執行。</summary>
    [PhaseSelectionOrder(9)]
    internal sealed class DoorBackHalf : DoorChain
    {
        public override string Name => "門神 9 後半完整（四塊平台到狂暴）";
        public override string Description => "門神後半，依實戰時間連續執行 4 到 7 段，約 4 分 8 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), DoorSection.Late, DoorSection.Slaughter),
            TransitionOption(nameof(Transition), true)
        };
        [SimOption] public DoorSection StartFrom { get; set; } = DoorSection.Late;
        [SimOption(IsOptional = true)] public bool Transition { get; set; } = true;
        protected override bool PlaysTransition => Transition;
        internal override DoorSection Section => StartFrom < DoorSection.Late ? DoorSection.Late : StartFrom;
        protected override DoorSection Last => DoorSection.Slaughter;
    }

    /// <summary>繁中服分支：整場連續執行。</summary>
    [PhaseSelectionOrder(10)]
    internal sealed class DoorFullRun : DoorChain
    {
        public override string Name => "門神 10 整場完整（開怪到狂暴）";
        public override string Description => "整場門神，依實戰時間連續執行全部段落，約 7 分 17 秒；擊倒後接著播轉場到本體的過場（可以關掉）。不含本體的戰鬥。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), DoorSection.Opening, DoorSection.Slaughter),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。只有從開怪開始時有效。"),
            TransitionOption(nameof(Transition), true)
        };
        [SimOption(IsOptional = true)] public bool Transition { get; set; } = true;
        protected override bool PlaysTransition => Transition;
        [SimOption] public DoorSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        internal override DoorSection Section => StartFrom;
        protected override DoorSection Last => DoorSection.Slaughter;
        protected override int CountdownSeconds => StartFrom == DoorSection.Opening ? Countdown : 0;
    }
}
