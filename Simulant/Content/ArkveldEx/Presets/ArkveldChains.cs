using Simulant.Content.ArkveldEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.ArkveldEx.Presets
{
    /// <summary>繁中服分支：把連續的幾段照實戰時間串起來。</summary>
    internal abstract class ArkveldChain : ArkveldPreset
    {
        protected abstract ArkveldSection Last { get; }
        protected abstract ArkveldSection StartSection { get; }
        protected virtual int CountdownSeconds => 0;
        internal sealed override ArkveldSection FirstSection => StartSection;

        protected const string ChainNote = "各段沿用單獨練習時存下的選項；「只影響單項練習」的選項由前面的段落決定。";

        private static readonly string[] SectionNames =
        {
            "開怪", "兩色突進", "三連突進", "第一輪塔與波狀龍閃", "鎖刃躍動（八連跳）", "第二輪塔與龍閃炮",
            "鎖哭龍閃・改", "第二次三連突進", "第三輪塔與場邊波狀龍閃", "第二次兩色突進", "最後的三連突進到狂暴"
        };

        protected static ComboBoxOption<ArkveldSection> StartOption(string property, ArkveldSection first, ArkveldSection last)
        {
            var names = new Map<ArkveldSection>();
            for (var section = first; section <= last; section++)
                names[section] = SectionNames[(int)section];
            return new ComboBoxOption<ArkveldSection>(property, "從哪裡開始", first, names);
        }

        protected static IntegerOption CountdownOption(string property)
            => new IntegerOption(property, "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。倒數期間隊友不會動手。只有從開怪開始時有效。");

        protected override double OpeningLeadIn => Math.Max(base.OpeningLeadIn, CountdownSeconds);
        private bool Includes(ArkveldSection section) => section >= StartSection && section <= Last;
        internal override bool SupportsReplayStartAtSegment => true;

        private readonly List<ArkveldSectionPreset> _parts = new List<ArkveldSectionPreset>();

        protected override void PrepareExercise()
        {
            _parts.Clear();
            ResetRolls();
            foreach (var part in new ArkveldSectionPreset[]
            {
                new ArkveldOpening(), new ArkveldSiege(), new ArkveldRush(), new ArkveldCenterWave(), new ArkveldChase(), new ArkveldWeal(),
                new ArkveldCross(), new ArkveldLateRush(), new ArkveldSideWave(), new ArkveldLateSiege(), new ArkveldFinal()
            })
            {
                if (!Includes(part.Section))
                    continue;
                part.EmbedWithSavedOptions(this);
                _parts.Add(part);
            }
        }

        private double OffsetOf(ArkveldSectionPreset part) => ArkveldSchedule.StartOf(part.Section) - ArkveldSchedule.StartOf(StartSection);

        protected override void SchedulePrelude()
        {
            if (!IsReplaySeek)
                ScheduleAtOrNow(-3, () => PrepareStage(StartSection), "準備首領與場地");
            else
                ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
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
            ScheduleAtOrNow(cut - 3, () => PrepareStage(first.Section), "重播接續：補上場地與護龍威壓");
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var part in _parts)
                part.EmbedInto(timeline, this, OffsetOf(part));
            timeline.At(ArkveldSchedule.EndOf(Last) - ArkveldSchedule.StartOf(StartSection), Complete, Name + "結束");
            return timeline;
        }
    }

    /// <summary>繁中服分支：前半場連續執行，時間照實戰。</summary>
    [PhaseSelectionOrder(12)]
    internal sealed class ArkveldFrontHalf : ArkveldChain
    {
        public override string Name => "12 前半完整（開怪到護龍亂擊）";
        public override string Description => "依實戰時間連續執行 1 到 4 段，約 3 分 50 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), StartOption(nameof(StartFrom), ArkveldSection.Opening, ArkveldSection.CenterWave),
            DamageOption(), IncomingOption(), CountdownOption(nameof(Countdown))
        };

        [SimOption] public ArkveldSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        protected override ArkveldSection Last => ArkveldSection.CenterWave;
        protected override ArkveldSection StartSection => StartFrom;
        protected override int CountdownSeconds => StartFrom == ArkveldSection.Opening ? Countdown : 0;
    }

    /// <summary>繁中服分支：後半場連續執行，時間照實戰。</summary>
    [PhaseSelectionOrder(13)]
    internal sealed class ArkveldBackHalf : ArkveldChain
    {
        public override string Name => "13 後半完整（八連跳到狂暴）";
        public override string Description => "依實戰時間連續執行 5 到 11 段，約 7 分 50 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), StartOption(nameof(StartFrom), ArkveldSection.Chase, ArkveldSection.Final), DamageOption(), IncomingOption()
        };

        [SimOption] public ArkveldSection StartFrom { get; set; } = ArkveldSection.Chase;
        protected override ArkveldSection Last => ArkveldSection.Final;
        protected override ArkveldSection StartSection => StartFrom < ArkveldSection.Chase ? ArkveldSection.Chase : StartFrom;
    }

    /// <summary>繁中服分支：從開怪到狂暴的整場。</summary>
    [PhaseSelectionOrder(14)]
    internal sealed class ArkveldFullRun : ArkveldChain
    {
        public override string Name => "14 整場完整（開怪到狂暴）";
        public override string Description => "依實戰時間連續執行全部段落，約 11 分 40 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), StartOption(nameof(StartFrom), ArkveldSection.Opening, ArkveldSection.Final),
            DamageOption(), IncomingOption(), CountdownOption(nameof(Countdown))
        };

        [SimOption] public ArkveldSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        protected override ArkveldSection Last => ArkveldSection.Final;
        protected override ArkveldSection StartSection => StartFrom;
        protected override int CountdownSeconds => StartFrom == ArkveldSection.Opening ? Countdown : 0;
    }
}
