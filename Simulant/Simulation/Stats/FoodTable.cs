using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Stats
{
    /// <summary>料理的一項加成：BaseParam 編號、百分比、上限（HQ）。</summary>
    internal struct FoodBonus
    {
        internal FoodBonus(int param, int percent, int max)
        {
            Param = param;
            Percent = percent;
            Max = max;
        }

        internal int Param { get; }
        internal int Percent { get; }
        internal int Max { get; }
    }

    /// <summary>一種料理（HQ）。</summary>
    internal sealed class FoodItem
    {
        internal FoodItem(uint itemId, string name, params FoodBonus[] bonuses)
        {
            ItemId = itemId;
            Name = name;
            Bonuses = bonuses;
        }

        internal uint ItemId { get; }
        internal string Name { get; }
        internal IReadOnlyList<FoodBonus> Bonuses { get; }

        /// <summary>這種料理對某個屬性的加成（加成前的值 start）；沒有這項加成時為 0。</summary>
        internal int BonusFor(int param, int start)
        {
            foreach (var bonus in Bonuses)
                if (bonus.Param == param)
                    return CombatStatMath.FoodBonus(start, bonus.Percent, bonus.Max);
            return 0;
        }
    }

    /// <summary>
    /// 模擬用的料理（繁中服分支新增，2026-12-16，使用者要求「模擬的時候幫玩家加上食物效果」）。
    /// 〔遊戲資料〕繁中服 7.3x 客戶端的 Item、ItemAction、ItemFood 表：品級 740 的十種戰鬥料理（目前最高），全部用 HQ 的數值。
    /// 每一種都是耐力 10%（上限 246）加兩項副屬性：主要的 10%（上限 142）、次要的 10%（上限 85）。
    /// </summary>
    internal static class FoodTable
    {
        private const int Vit = 3, Pie = 6, Ten = 19, Dh = 22, Crit = 27, Det = 44, Sks = 45, Sps = 46;

        private static FoodItem Food(uint id, string name, int primary, int secondary)
            => new FoodItem(id, name, new FoodBonus(primary, 10, 142), new FoodBonus(Vit, 10, 246), new FoodBonus(secondary, 10, 85));

        internal static readonly IReadOnlyList<FoodItem> All = new[]
        {
            Food(46000, "乳酪麵包球", Dh, Det),
            Food(46001, "珍珠奶茶", Sks, Dh),
            Food(46002, "甜瑪黛茶", Crit, Sks),
            Food(46003, "高級瑪黛茶餅乾", Det, Crit),
            Food(46004, "羊駝濃湯", Pie, Det),
            Food(46005, "彩椒犎牛柳", Sps, Pie),
            Food(46006, "圖拉爾沙拉", Sps, Dh),
            Food(46007, "烤乳酪莫雷特", Crit, Sps),
            Food(46008, "鬃背獸漢堡", Ten, Det),
            Food(46009, "鬃背獸肉排", Det, Ten),
        };

        internal static FoodItem ById(uint itemId) => All.FirstOrDefault(food => food.ItemId == itemId);

        /// <summary>對傷害期望值最高的料理（同分取表上較前面的）。build 把料理換算成吃了之後的屬性。</summary>
        internal static FoodItem Best(Func<FoodItem, CombatProfile> build)
        {
            FoodItem best = null;
            var bestScore = double.NegativeInfinity;
            foreach (var food in All)
            {
                var score = build(food).ExpectedMultiplier;
                if (score > bestScore + 1e-12)
                {
                    best = food;
                    bestScore = score;
                }
            }
            return best;
        }
    }
}
