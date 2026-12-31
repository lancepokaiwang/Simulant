using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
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

namespace Simulant.Content.M10S.Presets
{
    /// <summary>繁中服分支：把連續的幾段照實戰時間串起來。</summary>
    internal abstract class M10SChain : M10SPreset
    {
        protected abstract M10SSection Last { get; }
        protected virtual int CountdownSeconds => 0;
        protected const string ChainNote = "各段沿用單獨練習時存下的選項。";
        private static readonly string[] SectionNames =
        {
            "開怪（火紅單獨）", "深藍單獨", "極限炫技", "狂浪騰空（一）", "火蛇／水蛇奪浪", "水牢", "場地分割", "狂浪騰空（二）", "最後的旋水到狂暴"
        };

        protected static ComboBoxOption<M10SSection> StartOption(string property, M10SSection first, M10SSection last)
        {
            var names = new Map<M10SSection>();
            for (var section = first; section <= last; section++)
                names[section] = SectionNames[(int)section];
            return new ComboBoxOption<M10SSection>(property, "從哪裡開始", first, names);
        }

        protected override double OpeningLeadIn => Math.Max(base.OpeningLeadIn, CountdownSeconds);
        internal override bool SupportsReplayStartAtSegment => true;
        private readonly List<M10SPreset> _parts = new List<M10SPreset>();

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            _parts.Clear();
            foreach (var part in new M10SPreset[]
            {
                new M10SRedHot(), new M10SDeepBlue(), new M10SSpectacular(), new M10SInsaneAir(), new M10SSnaking(), new M10SWateryGrave(),
                new M10SSplitArena(), new M10SXtremeAir(), new M10SEnrage()
            })
            {
                if (part.Section < Section || part.Section > Last)
                    continue;
                part.EmbedWithSavedOptions(this);
                _parts.Add(part);
            }
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(WaveData.Clock(Scene.Center, Math.PI, slot, 7), 0.8f);

        private double OffsetOf(M10SPreset part) => T(M10SSchedule.StartOf(part.Section));

        protected internal override void EnterSection(M10SSection section)
        {
            // 段落直接用最上層的首領；段落自己的起始狀態（誰在場、可否選中）由它補上。
            var part = _parts.First(item => item.Section == section);
            part.AdoptBoss(this);
            part.EnterSection(section);
        }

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
            var first = _parts.First(part => OffsetOf(part) >= cut - 0.5);
            ShowStage(M10SSchedule.StartOf(first.Section));
            ScheduleAtOrNow(cut - 3, () => EnterSection(first.Section), "重播接續：補上兩隻首領的狀態");
        }

        protected sealed override void Build(SimTimeline timeline) { }

        protected sealed override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var part in _parts)
                part.EmbedInto(timeline, this, OffsetOf(part));
            timeline.At(T(M10SSchedule.EndOf(Last)), Complete, Name + "結束");
            return timeline;
        }
    }

    /// <summary>繁中服分支：前半場連續執行，時間照實戰。</summary>
    [PhaseSelectionOrder(10)]
    internal sealed class M10SFrontHalf : M10SChain
    {
        public override string Name => "10 前半完整（開場到火蛇／水蛇奪浪）";
        public override string Description => "依實戰時間連續執行 1 到 5 段，約 5 分 25 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), M10SSection.RedHot, M10SSection.Snaking),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。只有從開怪開始時有效。")
        };
        [SimOption] public M10SSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        internal override M10SSection Section => StartFrom > M10SSection.Snaking ? M10SSection.Snaking : StartFrom;
        protected override M10SSection Last => M10SSection.Snaking;
        protected override int CountdownSeconds => StartFrom == M10SSection.RedHot ? Countdown : 0;
    }

    /// <summary>繁中服分支：後半場連續執行，時間照實戰。</summary>
    [PhaseSelectionOrder(11)]
    internal sealed class M10SBackHalf : M10SChain
    {
        public override string Name => "11 後半完整（水牢到狂暴）";
        public override string Description => "依實戰時間連續執行 6 到 9 段，約 4 分 40 秒。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), M10SSection.WateryGrave, M10SSection.Enrage)
        };
        [SimOption] public M10SSection StartFrom { get; set; } = M10SSection.WateryGrave;
        internal override M10SSection Section => StartFrom < M10SSection.WateryGrave ? M10SSection.WateryGrave : StartFrom;
        protected override M10SSection Last => M10SSection.Enrage;
    }

    /// <summary>繁中服分支：從開怪到狂暴的整場。</summary>
    [PhaseSelectionOrder(12)]
    internal sealed class M10SFullRun : M10SChain
    {
        public override string Name => "12 整場完整（開怪到狂暴）";
        public override string Description => "依實戰時間連續執行全部段落，約 10 分鐘。" + ChainNote + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            StartOption(nameof(StartFrom), M10SSection.RedHot, M10SSection.Enrage),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0, "開場前的倒數秒數，0 為不倒數。只有從開怪開始時有效。")
        };
        [SimOption] public M10SSection StartFrom { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        internal override M10SSection Section => StartFrom;
        protected override M10SSection Last => M10SSection.Enrage;
        protected override int CountdownSeconds => StartFrom == M10SSection.RedHot ? Countdown : 0;
    }
}
