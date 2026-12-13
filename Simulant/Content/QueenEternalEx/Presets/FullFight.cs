using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.QueenEternalEx.Presets
{
    // 極 永恆女王殲滅戰的整場流程（繁中服分支新增）：把五段依記錄檔的實戰時間串起來。做法照極 永恆黑暗的 NecronSequence。
    [PhaseSelectionOrder(9)]
    internal sealed class FullFight : QueenPreset
    {
        public override string Name => "9 整場（開場到打倒首領）";
        public override string Author => "Claude（依 ACT 記錄檔串接）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 12);
        public override string Description => "繁中服分支新增，尚未實測。依實戰的 ACT 記錄檔（第二次通關）的時間連續演出：\n" +
            "乙太稅與風之虛景（預設 1）→ 訴諸武力與分治法（2）→ 土之虛景（3）→ 終端發射與絕對君權（4）→ 二階段（5）。\n\n" +
            "記錄檔的兩次通關都在絕對君權之後直接轉二階段，沒有冰之虛景，所以整場也沒有冰之虛景。首領的血量不計算，" +
            "照記錄檔的時間在開怪後約 466 秒打倒首領。各段的細節與單獨練習時相同。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<LegitimateForceOrder>(nameof(ForceOrder), "合法武力", LegitimateForceOrder.Random, new Map<LegitimateForceOrder>
            {
                [LegitimateForceOrder.Random] = "隨機",
                [LegitimateForceOrder.EastFirst] = "先打東半場",
                [LegitimateForceOrder.WestFirst] = "先打西半場",
            }),
            CountdownOption(nameof(Countdown))
        };

        [SimOption] public LegitimateForceOrder ForceOrder { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }

        private readonly List<(double At, QueenPreset Part)> _parts = new List<(double, QueenPreset)>();
        private const double EndsAt = 466.5;
        protected override double OpeningLeadIn => Math.Max(4, Countdown);

        // 各段最多用到十七個輔助施法者（二階段）。
        public FullFight() : base(17)
        {
        }

        private void Add(QueenPreset part)
        {
            part.Embed(this);
            _parts.Add((part.StartAt, part));
        }

        protected override void PrepareExercise()
        {
            _parts.Clear();
            Add(new WindOpening { ForceOrder = ForceOrder });
            Add(new DivideAndConquer());
            Add(new EarthShift { ForceOrder = ForceOrder });
            Add(new CoronationAuthority());
            Add(new PhaseTwo());
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(0, 1), 3);

        protected override void PrepareAdditionalActors(Action ready)
        {
            // 依序讓各段取得自己要用的實體，全部就緒後才開始。
            void Next(int index)
            {
                if (index == _parts.Count)
                    ready();
                else
                    _parts[index].Part.EmbedActors(this, () => Next(index + 1));
            }
            Next(0);
        }

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-1, SetOpeningEnmity, "開場仇恨");
            ScheduleCountdown(Countdown);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var (at, part) in _parts)
                part.EmbedInto(timeline, this, at);
            timeline.At(EndsAt, Complete, Name + "結束");
            return timeline;
        }

        protected override void OnStop()
        {
            foreach (var (_, part) in _parts)
                part.EmbedStop();
            base.OnStop();
        }
    }
}
