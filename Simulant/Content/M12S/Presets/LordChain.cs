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
    /// <summary>
    /// 繁中服分支：把本體各段依實戰時間接起來。隨機結果只抽一次，由最上層提供給每一段。
    /// </summary>
    internal abstract class LordChain : LordPreset
    {
        protected abstract LordSection Last { get; }
        protected virtual int CountdownSeconds => 0;
        protected const string ChainNote = "各段沿用單獨練習時存下的選項（例如二運打法）。";
        private static readonly string[] SectionNames = { "開場與一運", "二運", "三運", "四運前半", "四運後半", "終盤與狂暴" };

        protected static ComboBoxOption<LordSection> StartOption(string property, LordSection first, LordSection last)
        {
            var names = new Map<LordSection>();
            for (var section = first; section <= last; section++)
                names[section] = SectionNames[(int)section];
            return new ComboBoxOption<LordSection>(property, "從哪裡開始", first, names);
        }

        protected override double OpeningLeadIn => Math.Max(base.OpeningLeadIn, CountdownSeconds);
        internal override bool SupportsReplayStartAtSegment => true;
        private readonly List<LordPreset> _parts = new List<LordPreset>();

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            _parts.Clear();
            foreach (var part in new LordPreset[] { new LordReplication(), new LordStaging(), new LordMutation(), new LordMemory(), new LordTowers(), new LordFinale() })
            {
                if (part.Section < Section || part.Section > Last)
                    continue;
                part.EmbedWithSavedOptions(this);
                _parts.Add(part);
            }
        }

        private double OffsetOf(LordPreset part) => T(LordSchedule.StartOf(part.Section));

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
            ScheduleAtOrNow(cut - 3, () => StartSection(CombatStart + cut), "重播接續：補上首領、場地與分身的狀態");
        }

        protected sealed override void Build(SimTimeline timeline) { }

        protected sealed override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var part in _parts)
                part.EmbedInto(timeline, this, OffsetOf(part));
            timeline.At(T(LordSchedule.EndOf(Last)), Complete, Name + "結束");
            return timeline;
        }
    }

    /// <summary>繁中服分支：一運到三運連續執行。</summary>
    [PhaseSelectionOrder(17)]
    internal sealed class LordFrontHalf : LordChain
    {
        public override string Name => "本體 7 前半完整（一運到三運）";
        public override string Description => "本體前半，依實戰時間連續執行 1 到 3 段，約 4 分 18 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            SobatOption(),
            StartOption(nameof(StartFrom), LordSection.Replication, LordSection.Mutation),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。只有從開怪開始時有效。")
        };
        [SimOption] public LordSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        internal override LordSection Section => StartFrom > LordSection.Mutation ? LordSection.Mutation : StartFrom;
        protected override LordSection Last => LordSection.Mutation;
        protected override int CountdownSeconds => StartFrom == LordSection.Replication ? Countdown : 0;
    }

    /// <summary>繁中服分支：四運連續執行。</summary>
    [PhaseSelectionOrder(18)]
    internal sealed class LordDream : LordChain
    {
        public override string Name => "本體 8 四運完整（境中奇夢）";
        public override string Description => "四運前半與後半連續執行，約 3 分 37 秒。前半要記的東西由你自己記，不會提示。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption() };
        internal override LordSection Section => LordSection.Memory;
        protected override LordSection Last => LordSection.Towers;
    }

    /// <summary>繁中服分支：整場連續執行。</summary>
    [PhaseSelectionOrder(19)]
    internal sealed class LordFullRun : LordChain
    {
        public override string Name => "本體 9 整場完整（開怪到狂暴）";
        public override string Description => "整場本體，依實戰時間連續執行全部段落，約 9 分 18 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            SobatOption(),
            StartOption(nameof(StartFrom), LordSection.Replication, LordSection.Finale),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。只有從開怪開始時有效。")
        };
        [SimOption] public LordSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        internal override LordSection Section => StartFrom;
        protected override LordSection Last => LordSection.Finale;
        protected override int CountdownSeconds => StartFrom == LordSection.Replication ? Countdown : 0;
    }
}
