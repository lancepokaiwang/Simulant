using Simulant.Content.HeavyweightShared;
using Simulant.Content.M11S.Data;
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

namespace Simulant.Content.M11S.Presets
{
    /// <summary>繁中服分支：把連續的幾段照實戰時間串起來。</summary>
    internal abstract class M11SChain : M11SPreset
    {
        protected abstract M11SSection Last { get; }
        protected virtual int CountdownSeconds => 0;
        protected const string ChainNote = "各段沿用單獨練習時存下的選項。";
        private static readonly string[] SectionNames =
        {
            "開怪（轟擊與兵武一）", "彗星雨與兵武二", "統治與轟擊", "歷戰之極武", "火焰流與星軌鏈（一）", "流星雨", "王者隕石", "火焰流與星軌鏈（二）", "隕石狂奔", "碎心踢與狂暴"
        };

        protected static ComboBoxOption<M11SSection> StartOption(string property, M11SSection first, M11SSection last)
        {
            var names = new Map<M11SSection>();
            for (var section = first; section <= last; section++)
                names[section] = SectionNames[(int)section];
            return new ComboBoxOption<M11SSection>(property, "從哪裡開始", first, names);
        }

        protected override double OpeningLeadIn => Math.Max(base.OpeningLeadIn, CountdownSeconds);
        internal override bool SupportsReplayStartAtSegment => true;
        private readonly List<M11SPreset> _parts = new List<M11SPreset>();

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            _parts.Clear();
            foreach (var part in new M11SPreset[]
            {
                new M11SOpening(), new M11SStardust(), new M11SDomination(), new M11SUltimate(), new M11SFireWall(), new M11SMeteorain(),
                new M11SFlatliner(), new M11SFireWall2(), new M11SStampede(), new M11SHeartbreak()
            })
            {
                if (part.Section < Section || part.Section > Last)
                    continue;
                part.EmbedWithSavedOptions(this);
                _parts.Add(part);
            }
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Scene.Center + WeaponData.Direction(Math.PI - slot * Math.PI / 4) * 7, 0.8f);

        private double OffsetOf(M11SPreset part) => T(M11SSchedule.StartOf(part.Section));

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
            ScheduleAtOrNow(cut - 3, () => StartSection(CombatStart + cut), "重播接續：補上首領的狀態");
        }

        protected sealed override void Build(SimTimeline timeline) { }

        protected sealed override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var part in _parts)
                part.EmbedInto(timeline, this, OffsetOf(part));
            timeline.At(T(M11SSchedule.EndOf(Last)), Complete, Name + "結束");
            return timeline;
        }
    }

    /// <summary>繁中服分支：前半場連續執行。</summary>
    [PhaseSelectionOrder(11)]
    internal sealed class M11SFrontHalf : M11SChain
    {
        public override string Name => "11 前半完整（開場到流星雨）";
        public override string Description => "前半場，依實戰時間連續執行 1 到 6 段，約 5 分 57 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), M11SSection.Opening, M11SSection.Meteorain),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。只有從開怪開始時有效。")
        };
        [SimOption] public M11SSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        internal override M11SSection Section => StartFrom > M11SSection.Meteorain ? M11SSection.Meteorain : StartFrom;
        protected override M11SSection Last => M11SSection.Meteorain;
        protected override int CountdownSeconds => StartFrom == M11SSection.Opening ? Countdown : 0;
    }

    /// <summary>繁中服分支：後半場連續執行。</summary>
    [PhaseSelectionOrder(12)]
    internal sealed class M11SBackHalf : M11SChain
    {
        public override string Name => "12 後半完整（王者隕石到狂暴）";
        public override string Description => "後半場，依實戰時間連續執行 7 到 10 段，約 5 分 11 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), M11SSection.Flatliner, M11SSection.Heartbreak)
        };
        [SimOption] public M11SSection StartFrom { get; set; } = M11SSection.Flatliner;
        internal override M11SSection Section => StartFrom < M11SSection.Flatliner ? M11SSection.Flatliner : StartFrom;
        protected override M11SSection Last => M11SSection.Heartbreak;
    }

    /// <summary>繁中服分支：整場連續執行。</summary>
    [PhaseSelectionOrder(13)]
    internal sealed class M11SFullRun : M11SChain
    {
        public override string Name => "13 整場完整（開怪到狂暴）";
        public override string Description => "整場，依實戰時間連續執行全部段落，約 11 分 8 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), M11SSection.Opening, M11SSection.Heartbreak),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。只有從開怪開始時有效。")
        };
        [SimOption] public M11SSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        internal override M11SSection Section => StartFrom;
        protected override M11SSection Last => M11SSection.Heartbreak;
        protected override int CountdownSeconds => StartFrom == M11SSection.Opening ? Countdown : 0;
    }
}
