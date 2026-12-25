using Simulant.Content.U5a.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;

namespace Simulant.Content.U5a.Presets
{
    /// <summary>
    /// P1.5 限制器減檔單獨練習，可以指定自己的號碼與鷹式破壞砲的起始點。繁中服分支新增，2026-12-25（使用者要求）。
    /// 時間軸與判定都沿用 <see cref="TeaP1"/>，固定從限制器減檔開始。
    /// </summary>
    [PhaseSelectionOrder(1.5)]
    internal sealed class TeaP1LimitCut : TeaP1
    {
        private const int LimitCutSection = 2;

        public TeaP1LimitCut()
        {
            StartSection = LimitCutSection;
        }

        public override string Name => "P1.5 限制器減檔（單獨練習）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "只練 P1 轉場的限制器減檔：1～8 號點名、鷹式破壞砲（地火）、阿爾法之劍、超級摧毀者衝擊，到正義飛踢結束。\n\n" +
            "可以指定你的號碼與鷹式破壞砲的起始點，選「隨機」時每輪重抽；其他人的號碼一律隨機。示範模式時替身用你指定的號碼。\n\n" +
            "機制、判定與隊友走位和「P1 完整」相同。尚未在遊戲內實測。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            NumberOption(nameof(MyNumber)),
            new ComboBoxOption<int>(nameof(CannonStart), "地火起始點（鷹式破壞砲）", 0, new Map<int>
            {
                [0] = "隨機", [1] = "北／南", [2] = "東北／西南", [3] = "東／西", [4] = "東南／西北",
            }, "第一發同時落在相對的兩點，之後順時針轉。隊伍從西北、北、東北、東之中的那一端起跑。"),
            IncomingOption(),
            IncomingLineupOption(),
        };

        [SimOption] public int MyNumber { get; set; }
        [SimOption] public int CannonStart { get; set; }

        private protected override int FixedNumber => MyNumber;
        private protected override int? FixedCannonAxis => CannonStart > 0 ? CannonStart - 1 : (int?)null;
    }
}
