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
    /// <summary>繁中服分支：把連續的幾段照實戰時間串起來。</summary>
    internal abstract class M9SChain : M9SPreset
    {
        protected abstract M9SSection Last { get; }
        protected abstract M9SSection StartSection { get; }
        protected virtual int CountdownSeconds => 0;

        protected const string ChainNote = "各段沿用單獨練習時存下的選項；「大範圍」選項只影響單項練習，這裡依首領實際的滿足層數決定。";

        protected static readonly string[] SectionNames =
        {
            "開怪", "第一次蝙蝠踐踏", "棺材機", "群體殺戮", "乙太流失", "第二次蝙蝠踐踏",
            "連枷與鐵釘", "第二次群體殺戮", "籠中地獄", "不死者死鬥", "最後的蝙蝠踐踏到狂暴"
        };

        protected static ComboBoxOption<M9SSection> StartOption(string property, M9SSection first, M9SSection last)
        {
            var names = new Map<M9SSection>();
            for (var section = first; section <= last; section++)
                names[section] = SectionNames[(int)section];
            return new ComboBoxOption<M9SSection>(property, "從哪裡開始", first, names);
        }

        protected sealed override double CombatStart => M9SSchedule.StartOf(StartSection);
        protected override double OpeningLeadIn => Math.Max(base.OpeningLeadIn, CountdownSeconds);
        private bool Includes(M9SSection section) => section >= StartSection && section <= Last;
        protected override bool NeedsBats => true;
        protected override bool NeedsCoffin => Includes(M9SSection.Coffin);
        protected override bool NeedsFlails => Includes(M9SSection.Flails);
        protected override bool NeedsCells => Includes(M9SSection.HellInACell);
        internal override bool SupportsReplayStartAtSegment => true;

        private readonly List<M9SSectionPreset> _parts = new List<M9SSectionPreset>();

        protected override void PrepareExercise()
        {
            _parts.Clear();
            foreach (var part in new M9SSectionPreset[]
            {
                new M9SOpening(), new M9SFirstBats(), new M9SCoffin(), new M9SMassSlaughter(), new M9SAetherDrain(), new M9SSecondBats(),
                new M9SFlails(), new M9SSecondSlaughter(), new M9SHellInACell(), new M9SDeathmatch(), new M9SEnrage()
            })
            {
                if (!Includes(part.Section))
                    continue;
                part.EmbedWithSavedOptions(this);
                _parts.Add(part);
            }
        }

        private double OffsetOf(M9SSectionPreset part) => M9SSchedule.StartOf(part.Section) - M9SSchedule.StartOf(StartSection);

        /// <summary>從中途開始時補上前面段落留下的場地與滿足層數。單項練習的「大範圍」選項不帶進來。</summary>
        private void Restore(M9SSection section)
        {
            SetShape(M9SSchedule.ShapeAt(section));
            AddSatiety(M9SSchedule.SatietyAt(section));
        }

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            if (!IsReplaySeek)
                ScheduleAtOrNow(-3, () => Restore(StartSection), "準備場地");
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
            timeline.At(M9SSchedule.EndOf(Last) - M9SSchedule.StartOf(StartSection), Complete, Name + "結束");
            return timeline;
        }
    }

    /// <summary>繁中服分支：前半場連續執行，時間照實戰。</summary>
    [PhaseSelectionOrder(7)]
    internal sealed class M9SFrontHalf : M9SChain
    {
        public override string Name => "7 前半完整（開場到貪渴）";
        public override string Description => "依實戰時間連續執行 1 到 6 段，約 4 分 37 秒。" + ChainNote + "\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            StartOption(nameof(StartFrom), M9SSection.Opening, M9SSection.SecondBats),
            DamageOption(),
            IncomingOption(),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。倒數期間隊友不會動手。只有從開怪開始時有效。")
        };

        [SimOption] public M9SSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }

        protected override M9SSection Last => M9SSection.SecondBats;
        protected override M9SSection StartSection => StartFrom;
        protected override int CountdownSeconds => StartFrom == M9SSection.Opening ? Countdown : 0;
    }

    /// <summary>繁中服分支：後半場連續執行，時間照實戰。</summary>
    [PhaseSelectionOrder(13)]
    internal sealed class M9SBackHalf : M9SChain
    {
        public override string Name => "13 後半完整（連枷到狂暴）";
        public override string Description => "依實戰時間連續執行 8 到 12 段，約 5 分 30 秒。" + ChainNote + "\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            StartOption(nameof(StartFrom), M9SSection.Flails, M9SSection.Enrage),
            DamageOption(),
            IncomingOption()
        };

        [SimOption] public M9SSection StartFrom { get; set; } = M9SSection.Flails;

        protected override M9SSection Last => M9SSection.Enrage;
        protected override M9SSection StartSection => StartFrom < M9SSection.Flails ? M9SSection.Flails : StartFrom;
    }

    /// <summary>繁中服分支：從開怪到狂暴的整場。</summary>
    [PhaseSelectionOrder(14)]
    internal sealed class M9SFullRun : M9SChain
    {
        public override string Name => "14 整場完整（開怪到狂暴）";
        public override string Description => "依實戰時間連續執行全部段落，約 10 分鐘。" + ChainNote + "\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            StartOption(nameof(StartFrom), M9SSection.Opening, M9SSection.Enrage),
            DamageOption(),
            IncomingOption(),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。倒數期間隊友不會動手。只有從開怪開始時有效。")
        };

        [SimOption] public M9SSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }

        protected override M9SSection Last => M9SSection.Enrage;
        protected override M9SSection StartSection => StartFrom;
        protected override int CountdownSeconds => StartFrom == M9SSection.Opening ? Countdown : 0;
    }
}
