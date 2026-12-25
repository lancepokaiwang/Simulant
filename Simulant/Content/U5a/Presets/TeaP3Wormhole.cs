using Simulant.Content.U5a.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Presets
{
    /// <summary>
    /// P3 次元斷絕單獨練習，可以指定自己的號碼、殘暴正義號的左右與懺悔水池的位置。繁中服分支新增，2026-12-25（使用者要求）。
    /// 時間軸與判定都沿用 <see cref="TeaP3"/>，固定從次元斷絕開始，計數結算後結束。
    /// </summary>
    [PhaseSelectionOrder(3.5)]
    internal sealed class TeaP3Wormhole : TeaP3
    {
        public TeaP3Wormhole()
        {
            StartSection = SectionWormhole;
        }

        public override string Name => "P3 次元斷絕（單獨練習）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "只練 P3 的次元斷絕：從次元斷絕陣列讀條前開始，到計數結算結束。\n\n" +
            "可以指定你的號碼、殘暴正義號在西北或東北、兩個懺悔水池的位置，選「隨機」時每輪重抽；其他人的號碼一律隨機。示範模式時替身用你指定的號碼。\n\n" +
            "打法：單數固定在西、雙數固定在東，踩池順序 5、6 → 7、8 → 1、2。殘暴正義號在西北時 4 號引導超級跳躍、1 號引導末世宣言；在東北時改由 3 號與 2 號。\n\n" +
            "殘暴正義號在東北時，隊友的走位與蒸氣戰輪的位置是推論（記錄檔只有西北側）。機制與判定和「P3 完整」相同。尚未在遊戲內實測。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            NumberOption(nameof(MyNumber)),
            new ComboBoxOption<int>(nameof(BruteJusticeSide), "殘暴正義號的位置", 0, new Map<int>
            {
                [0] = "隨機", [1] = "西北", [2] = "東北",
            }, "巡航驅逐者在另一邊。以北為上。"),
            new ComboBoxOption<int>(nameof(PoolLayout), "懺悔水池的位置", 0, new Map<int>
            {
                [0] = "隨機", [1] = "西偏南＋東偏北", [2] = "西偏北＋東偏南",
            }, "兩個黑色水池，單數踩西邊、雙數踩東邊。以北為上。"),
            new CheckBoxOption(nameof(FastOpening), "開場讀條加速", false,
                "勾選時略過首領普攻，一開場就讀次元斷絕陣列，而且只讀 2 秒（原本 3.7 秒）。讀完之後的時間和實戰相同。"),
            IncomingOption(),
            IncomingLineupOption(),
        };

        [SimOption] public int MyNumber { get; set; }
        [SimOption] public int BruteJusticeSide { get; set; }
        [SimOption] public int PoolLayout { get; set; }
        /// <summary>開場讀條加速（使用者要求，2026-12-25）。</summary>
        [SimOption] public bool FastOpening { get; set; }

        /// <summary>
        /// 加速時的起點與讀條〔自訂〕：從 +138.20 開始（段落時間減 3 秒），+138.30 讀 2 秒，讀完接原本的消失（+140.57）與三隻首領登場（+142.28）。
        /// 普攻與原本 +133.43 的讀條在起點之前，會被略過；+140.48 起的時間軸不變。
        /// 使用者（2026-12-25）：不要普攻、等待要短，但讀條要看得到（完全略過讀條的版本太快）。
        /// </summary>
        private const double FastSectionAt = 141.20, FastCastAt = 138.30;
        private const float FastCastSeconds = 2.0f;

        protected override IReadOnlyList<(string Name, double At)> Sections => FastOpening
            ? base.Sections.Select((section, index) => index == SectionWormhole ? (section.Name, FastSectionAt) : section).ToArray()
            : base.Sections;

        /// <summary>加速時起點前只留 0.5 秒，不用等首領就定位。</summary>
        protected override double OpeningLeadIn => FastOpening ? 0.5 : base.OpeningLeadIn;

        /// <summary>加速時沒有時間從神罰射線的站位走過來，直接在中心開始。</summary>
        protected override SimPosition InitialPartyPosition(int slot, int section)
            => FastOpening ? Spot(Center + CenterSpot(slot), 0.2f) : base.InitialPartyPosition(slot, section);

        private static Vector2 CenterSpot(int slot) => TeaP3Data.StackSpot(slot) * 2;

        protected override SimTimeline BuildExercise()
        {
            var timeline = base.BuildExercise();
            if (FastOpening)
            {
                // 排在 TeaP3 的設定節點之後：至尊亞歷山大留在場中，不追坦克。
                timeline.At(0, () =>
                {
                    if (Ap != null && Ap.IsActive)
                        Ap.FollowTopEnmity = Simulant.Simulation.Runtime.EnmityFollowMode.Disabled;
                    GoAll(CenterSpot, TeaP3Data.WormholeMoveAt);
                }, SetupPrefix + "開場加速，至尊亞歷山大留在場中");
                timeline.At(FastCastAt, () => CastBeforeDeparture(ActionId.次元斷絕陣列, FastCastSeconds), "次元斷絕陣列讀條（加速）");
            }
            return timeline;
        }

        private protected override int FixedNumber => MyNumber;
        private protected override bool? FixedBruteJusticeEast => BruteJusticeSide == 0 ? (bool?)null : BruteJusticeSide == 2;
        private protected override bool? FixedWestPoolSouth => PoolLayout == 0 ? (bool?)null : PoolLayout == 1;
        /// <summary>計數（+182.83）之後留 1.7 秒：全滅在陣亡後 1.5 秒判定，要趕在結束之前。</summary>
        private protected override double? FinishAt => 184.53;
    }
}
