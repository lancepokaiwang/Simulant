using Simulant.Simulation.Stats;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>練習者的屬性（同步、隊伍加成、食物）與每一下的倍率（暴擊、直擊照機率隨機）。</summary>
    public class DamageScalerTests
    {
        private const int Str = 1, Vit = 3, Pd = 12, Ten = 19, Dh = 22, Crit = 27, Det = 44;

        /// <summary>固定傳回同一個值的亂數（NextDouble 經過 Sample）。</summary>
        private sealed class FixedRandom : Random
        {
            private readonly double[] _values;
            private int _index;
            internal FixedRandom(params double[] values) { _values = values; }
            protected override double Sample() => _values[_index++ % _values.Length];
        }

        private static Dictionary<int, int> Gear(int main, int crit, int dh, int det, int ten = 0, int wd = 146)
            => new Dictionary<int, int> { [Str] = main, [Crit] = crit, [Dh] = dh, [Det] = det, [Ten] = ten, [Pd] = wd, [Vit] = 4763 };

        [Fact]
        public void Build_adds_base_values_party_bonus_and_food_on_pre_bonus_values()
        {
            var food = FoodTable.All.Single(f => f.ItemId == 46003); // 高級瑪黛茶餅乾：信念 10%（142）、暴擊 10%（85）
            var stats = CombatProfile.Build(115, false, Str, Pd, Gear(4481, 2000, 1500, 1000), food);

            Assert.Equal(CombatStatMath.WithPartyBonus(506 + 4481), stats.Main);
            Assert.Equal(440 + 1000 + 142, stats.Determination);  // 1440 × 10% = 144 → 上限 142
            Assert.Equal(420 + 2000 + 85, stats.Crit);            // 2420 × 10% = 242 → 上限 85
            Assert.Equal(420 + 1500, stats.DirectHit);
            Assert.Equal(420, stats.Tenacity);
            Assert.Equal(146, stats.WeaponDamage);
        }

        [Fact]
        public void Food_percentage_applies_when_below_the_cap()
        {
            var food = FoodTable.All.Single(f => f.ItemId == 46000); // 乳酪麵包球：直擊 10%（142）、信念 10%（85）
            var stats = CombatProfile.Build(115, false, Str, Pd, Gear(4481, 0, 600, 0), food);
            Assert.Equal(420 + 600 + 102, stats.DirectHit); // 1020 × 10% = 102
            Assert.Equal(440 + 44, stats.Determination);    // 440 × 10% = 44
        }

        [Fact]
        public void No_food_adds_nothing()
        {
            var stats = CombatProfile.Build(115, false, Str, Pd, Gear(4481, 2000, 1500, 1000), null);
            Assert.Equal(1440, stats.Determination);
            Assert.Equal(2420, stats.Crit);
        }

        [Fact]
        public void Food_table_has_the_ten_ilvl_740_hq_combat_foods()
        {
            Assert.Equal(10, FoodTable.All.Count);
            Assert.All(FoodTable.All, f => Assert.Equal(2, f.Bonuses.Count(b => b.Param != Vit)));
            Assert.All(FoodTable.All, f => Assert.Contains(f.Bonuses, b => b.Param == Vit && b.Percent == 10 && b.Max == 246));
            Assert.Equal(10, FoodTable.All.Select(f => f.ItemId).Distinct().Count());
        }

        [Fact]
        public void Best_food_maximizes_the_expected_multiplier()
        {
            var gear = Gear(4481, 1800, 900, 1500);
            var best = FoodTable.Best(food => CombatProfile.Build(115, false, Str, Pd, gear, food));
            var scores = FoodTable.All.Select(f => CombatProfile.Build(115, false, Str, Pd, gear, f).ExpectedMultiplier).ToArray();
            Assert.Equal(scores.Max(), CombatProfile.Build(115, false, Str, Pd, gear, best).ExpectedMultiplier, 12);
        }

        [Fact]
        public void Same_profile_scales_to_one_on_average()
        {
            var reference = CombatProfile.Build(115, false, Str, Pd, Gear(4423, 2509, 1690, 1744), null);
            var scaler = new DamageScaler(reference, reference);
            Assert.Equal(1, scaler.BaseRatio, 12);
            Assert.Equal(1, scaler.ExpectedMultiplier, 12);
        }

        [Fact]
        public void Lower_main_stat_and_weapon_lower_the_ratio()
        {
            var reference = CombatProfile.Build(115, false, Str, Pd, Gear(4423, 2509, 1690, 1744), null);
            var weaker = CombatProfile.Build(115, false, Str, Pd, Gear(3900, 2509, 1690, 1744, wd: 141), null);
            var scaler = new DamageScaler(weaker, reference);
            var expected = CombatStatMath.MainStatMultiplier(weaker.Main, false) / CombatStatMath.MainStatMultiplier(reference.Main, false)
                * CombatStatMath.WeaponDamageMultiplier(141, 115) / CombatStatMath.WeaponDamageMultiplier(146, 115);
            Assert.Equal(expected, scaler.BaseRatio, 12);
            Assert.True(scaler.BaseRatio < 0.95);
        }

        [Fact]
        public void Tenacity_only_counts_for_tanks()
        {
            var plain = CombatProfile.Build(105, true, Str, Pd, Gear(4423, 2700, 400, 2100, ten: 0), null);
            var withTen = CombatProfile.Build(105, true, Str, Pd, Gear(4423, 2700, 400, 2100, ten: 500), null);
            Assert.Equal(CombatStatMath.TenacityMultiplier(920), withTen.NonCritMultiplier / plain.NonCritMultiplier, 12);

            var dps = CombatProfile.Build(115, false, Str, Pd, Gear(4423, 2700, 400, 2100, ten: 500), null);
            var dpsNoTen = CombatProfile.Build(115, false, Str, Pd, Gear(4423, 2700, 400, 2100, ten: 0), null);
            Assert.Equal(dpsNoTen.NonCritMultiplier, dps.NonCritMultiplier, 12);
        }

        [Fact]
        public void A_low_roll_crits_and_direct_hits_and_a_high_roll_does_not()
        {
            var you = CombatProfile.Build(115, false, Str, Pd, Gear(4481, 2600, 1800, 1700), null);
            var reference = CombatProfile.Build(115, false, Str, Pd, Gear(4423, 2509, 1690, 1744), null);
            var scaler = new DamageScaler(you, reference);

            var low = scaler.Roll(new FixedRandom(0.0, 0.0, 0.5), false, false);
            Assert.True(low.Crit);
            Assert.True(low.DirectHit);
            var expectedLow = scaler.BaseRatio * CombatStatMath.CritMultiplier(you.Crit) / CombatStatMath.ExpectedCrit(reference.Crit)
                * CombatStatMath.DirectHitMultiplier / CombatStatMath.ExpectedDirectHit(reference.DirectHit) * 1.0;
            Assert.Equal(expectedLow, low.Multiplier, 12);

            var high = scaler.Roll(new FixedRandom(0.999, 0.999, 0.0), false, false);
            Assert.False(high.Crit);
            Assert.False(high.DirectHit);
            var expectedHigh = scaler.BaseRatio / CombatStatMath.ExpectedCrit(reference.Crit)
                / CombatStatMath.ExpectedDirectHit(reference.DirectHit) * 0.95;
            Assert.Equal(expectedHigh, high.Multiplier, 12);
        }

        [Fact]
        public void Guaranteed_crit_and_direct_hit_scale_by_the_crit_multiplier_only()
        {
            var you = CombatProfile.Build(115, false, Str, Pd, Gear(4481, 2600, 1800, 1700), null);
            var reference = CombatProfile.Build(115, false, Str, Pd, Gear(4423, 2509, 1690, 1744), null);
            var scaler = new DamageScaler(you, reference);

            var roll = scaler.Roll(new FixedRandom(0.999, 0.999, 0.5), true, true);
            Assert.True(roll.Crit);
            Assert.True(roll.DirectHit);
            Assert.Equal(scaler.BaseRatio * CombatStatMath.CritMultiplier(you.Crit) / CombatStatMath.CritMultiplier(reference.Crit), roll.Multiplier, 12);
        }

        [Fact]
        public void Average_of_many_rolls_matches_the_expected_multiplier()
        {
            var you = CombatProfile.Build(115, false, Str, Pd, Gear(4300, 2300, 1300, 1900), null);
            var reference = CombatProfile.Build(115, false, Str, Pd, Gear(4423, 2509, 1690, 1744), null);
            var scaler = new DamageScaler(you, reference);
            var random = new Random(12345);
            const int n = 400000;
            var sum = 0.0;
            for (var i = 0; i < n; i++)
                sum += scaler.Roll(random, false, false).Multiplier;
            Assert.Equal(scaler.ExpectedMultiplier, sum / n, 2);
        }

        [Fact]
        public void Variance_stays_within_five_percent()
        {
            var reference = CombatProfile.Build(115, false, Str, Pd, Gear(4423, 2509, 1690, 1744), null);
            var scaler = new DamageScaler(reference, reference);
            var baseOnly = 1 / CombatStatMath.ExpectedCrit(reference.Crit) / CombatStatMath.ExpectedDirectHit(reference.DirectHit);
            Assert.Equal(baseOnly * 0.95, scaler.Roll(new FixedRandom(0.999, 0.999, 0.0), false, false).Multiplier, 12);
            Assert.Equal(baseOnly * 1.05, scaler.Roll(new FixedRandom(0.999, 0.999, 1.0), false, false).Multiplier, 12);
        }
    }
}
