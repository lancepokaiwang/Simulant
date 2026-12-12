using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    internal enum SoulReapingStored
    {
        /// <summary>兩翼或辣尾（前半只出現這兩種）。</summary>
        Any, Wings, Tail, Circle, Donut,
        /// <summary>四種之一（後半單獨的青藍之魂）。</summary>
        AnyOfFour
    }

    internal enum SoulReapingWave
    {
        Any, Two, Four
    }

    // 極 永恆黑暗殲滅戰的「青藍之魂＋青藍二重波／四重波」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/SoulReapingData.cs；儲存技能與扇形的結算在 NecronPreset.Soul.cs。
    [PhaseSelectionOrder(5)]
    internal sealed class SoulReaping : NecronPreset
    {
        public override string Name => "5 青藍之魂＋二重／四重波";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間與站位取自實戰的 ACT 記錄檔。\n\n" +
            "首領先讀青藍之魂儲存一個技能，身前會出現標記，讀完後輪盤的第一格會顯示存放了技能（實戰中是羅馬數字 I）。前半只會存兩翼（中間安全）或辣尾（兩側安全）；後半還可能存鋼鐵（遠離首領）或月環（靠近首領）。" +
            "接著讀二重波或四重波：從首領發出兩個或四個窄扇形，二重波每個扇形要四人分攤，四重波每個要兩人分攤。儲存的技能和扇形幾乎同時結算。\n\n" +
            "分組：二重波是 MT、H1、D1、D3 一組，ST、H2、D2、D4 一組；四重波是 MT＋D1、H1＋D3、ST＋D2、H2＋D4。" +
            "兩翼與月環站靠近首領的位置，辣尾與鋼鐵站遠離首領、偏兩側的位置。\n\n" +
            "同時被兩個扇形掃到會陣亡；分攤人數不足或被儲存的技能打到會附加受傷加重。" +
            "扇形的角度（20 度）與月環安全區的半徑（16）是推論。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<SoulReapingStored>(nameof(Stored), "儲存的技能", SoulReapingStored.Any, new Map<SoulReapingStored>
            {
                [SoulReapingStored.Any] = "隨機（兩翼或辣尾，前半）",
                [SoulReapingStored.AnyOfFour] = "隨機（四種之一，後半）",
                [SoulReapingStored.Wings] = "兩翼（站中間）",
                [SoulReapingStored.Tail] = "辣尾（站兩側）",
                [SoulReapingStored.Circle] = "鋼鐵（遠離首領）",
                [SoulReapingStored.Donut] = "月環（靠近首領）"
            }),
            new ComboBoxOption<SoulReapingWave>(nameof(Wave), "分攤", SoulReapingWave.Any, new Map<SoulReapingWave>
            {
                [SoulReapingWave.Any] = "隨機",
                [SoulReapingWave.Two] = "二重波（四人一組）",
                [SoulReapingWave.Four] = "四重波（兩人一組）"
            })
        };

        [SimOption] public SoulReapingStored Stored { get; set; }
        [SimOption] public SoulReapingWave Wave { get; set; }

        private const int FirstStoredHelper = 0;
        private const int FirstConeHelper = 2;
        private SoulKind _kind;
        private bool _four;
        internal SoulKind Kind => _kind;
        internal bool Wings => _kind == SoulKind.Wings;
        internal bool Four => _four;
        /// <summary>
        /// 二重波／四重波開始讀條的時間。預設緊接在青藍之魂之後；串接時有的青藍之魂要隔一段時間才讀波，
        /// 之後的時間（儲存的技能、扇形）都跟著順延。
        /// </summary>
        internal double WaveCastAt = SoulReapingData.WaveCastAt;
        /// <summary>串接時由別的段落負責走位到讀波之前（例如同時在躲月環）；讀波之後仍由這裡負責。</summary>
        internal bool LateGather;
        private double Shift => WaveCastAt - SoulReapingData.WaveCastAt;
        private double StoredCastAt => SoulReapingData.StoredCastAt + Shift;
        private double WavesAt => SoulReapingData.WavesAt + Shift;

        protected override double OpeningLeadIn => 3;

        // 兩個輔助施法者負責儲存的技能，四個負責扇形。
        public SoulReaping() : base(6)
        {
        }

        protected override void PrepareExercise()
        {
            switch (Stored)
            {
                case SoulReapingStored.Wings: _kind = SoulKind.Wings; break;
                case SoulReapingStored.Tail: _kind = SoulKind.Tail; break;
                case SoulReapingStored.Circle: _kind = SoulKind.Circle; break;
                case SoulReapingStored.Donut: _kind = SoulKind.Donut; break;
                case SoulReapingStored.AnyOfFour: _kind = (SoulKind)Random.Next(4); break;
                default: _kind = Random.Next(2) == 0 ? SoulKind.Wings : SoulKind.Tail; break;
            }
            _four = Wave == SoulReapingWave.Any ? Random.Next(2) == 0 : Wave == SoulReapingWave.Four;
        }

        protected override void PrepareAdditionalActors(Action ready) => AcquireWheel(ready);

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 96 + slot * 1.2f), 2.5f);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        private SimPosition StackSpot(int slot, bool four) => Spot(SoulReapingData.Position(slot, _kind, four), SoulReapingData.SpotRadius);

        protected override SimTimeline BuildExercise()
        {
            var wave = _four ? ActionId.青藍四重波 : ActionId.青藍二重波;
            // 儲存後隔很久才放的時候，中間還有別的機制，不在看到標記時就集合。
            var immediate = Shift < 0.5 && !LateGather;
            return new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim($"青藍之魂：儲存{SoulReapingData.Describe(_kind)}，之後是{(_four ? "四重波（兩人一組）" : "二重波（四人一組）")}。");
                    CastBoss(ActionId.青藍之魂, SoulReapingData.CastShown);
                }, "青藍之魂讀條")
                .At(SoulReapingData.MarkerAt, () => ShowSoulMarker(_kind), "首領身上出現儲存技能的標記")
                // 看到標記後先照四人一組的位置站；讀條出來如果是四重波再分成兩人一組。
                .At(SoulReapingData.MarkerAt + 0.8, () =>
                {
                    if (immediate)
                        MoveAll(slot => StackSpot(slot, false), WaveCastAt - 0.5, WaveCastAt + 0.6, urgent: true);
                }, "依儲存的技能到安全區集合")
                .At(SoulReapingData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.青藍之魂, Boss, null, null, 1, 0.6f), "青藍之魂讀條結算")
                .At(SoulChainData.SingleSlotAt, () => StoreWheelSlot(0), "輪盤的第一格存入技能")
                .At(WaveCastAt, () => CastBoss(wave, SoulReapingData.WaveCastShown), "二重波／四重波讀條")
                .At(WaveCastAt + 0.6, () => MoveAll(slot => StackSpot(slot, _four), StoredCastAt - 1,
                    WavesAt + 0.3, urgent: true), "依讀條分成四人或兩人一組")
                .At(SoulReapingData.WaveEffectAt + Shift, () => Boss.ExecuteActionEffect(wave, Boss, null, null, 1, 0.6f), "二重波／四重波讀條結算")
                .At(StoredCastAt, () =>
                {
                    ClearWheelSlot(0);
                    CastStoredSoul(_kind, FirstStoredHelper);
                }, "儲存的技能讀條")
                .At(SoulReapingData.StoredAt + Shift, () => ResolveStoredSoul(_kind, FirstStoredHelper), "儲存的技能結算")
                .At(WavesAt, () => ResolveBlightWaves(_four, FirstConeHelper), "分攤扇形結算")
                .At(WavesAt + 1.8, Complete, "青藍之魂結束");
        }

        // 中途停止時把輪盤上的格子收掉。
        protected override void OnStop()
        {
            base.OnStop();
            ClearWheel();
        }
    }
}
