using Simulant.Simulation.Stats;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>等級 100 的屬性公式（〔XIVGear〕xivmath.ts）。期望值另外用 Python 照同一組公式算出。</summary>
    public class CombatStatMathTests
    {
        [Theory]
        [InlineData(105, 462)]
        [InlineData(115, 506)]
        [InlineData(100, 440)]
        public void Base_main_stat_uses_the_job_modifier(int modifier, int expected)
            => Assert.Equal(expected, CombatStatMath.BaseMainStat(modifier));

        [Theory]
        [InlineData(5170, false, 26.47)]
        [InlineData(5118, true, 21.2)]
        [InlineData(440, false, 1.0)]
        public void Main_stat_multiplier_uses_237_or_190_for_tanks(int main, bool tank, double expected)
            => Assert.Equal(expected, CombatStatMath.MainStatMultiplier(main, tank), 6);

        [Theory]
        [InlineData(146, 115, 1.96)]
        [InlineData(146, 105, 1.92)]
        [InlineData(141, 115, 1.91)]
        public void Weapon_damage_multiplier(int weaponDamage, int jobModifier, double expected)
            => Assert.Equal(expected, CombatStatMath.WeaponDamageMultiplier(weaponDamage, jobModifier), 6);

        [Theory]
        [InlineData(2434, 1.1)]
        [InlineData(1875, 1.072)]
        [InlineData(440, 1.0)]
        public void Determination_multiplier(int det, double expected)
            => Assert.Equal(expected, CombatStatMath.DeterminationMultiplier(det), 6);

        [Theory]
        [InlineData(845, 1.017)]
        [InlineData(961, 1.021)]
        [InlineData(420, 1.0)]
        public void Tenacity_multiplier(int ten, double expected)
            => Assert.Equal(expected, CombatStatMath.TenacityMultiplier(ten), 6);

        [Theory]
        [InlineData(2773, 0.219, 1.569)]
        [InlineData(3238, 0.252, 1.602)]
        [InlineData(420, 0.05, 1.4)]
        public void Critical_hit_rate_and_multiplier(int crit, double rate, double multiplier)
        {
            Assert.Equal(rate, CombatStatMath.CritChance(crit), 6);
            Assert.Equal(multiplier, CombatStatMath.CritMultiplier(crit), 6);
        }

        [Theory]
        [InlineData(1825, 0.277)]
        [InlineData(420, 0.0)]
        [InlineData(2501, 0.411)]
        public void Direct_hit_rate(int dh, double expected)
            => Assert.Equal(expected, CombatStatMath.DirectHitChance(dh), 6);

        [Fact]
        public void Expected_crit_and_direct_hit_multiplier_matches_the_record_player()
        {
            // 紀錄的武僧：暴擊 2773（21.9%、1.569 倍）、直擊 1825（27.7%）。
            Assert.Equal((1 + 0.219 * 0.569) * (1 + 0.277 * 0.25), CombatStatMath.ExpectedCritDirectHit(2773, 1825), 9);
        }

        [Theory]
        [InlineData(4985, 5234)]
        [InlineData(4987, 5236)]
        public void Party_bonus_is_five_percent_floored(int value, int expected)
            => Assert.Equal(expected, CombatStatMath.WithPartyBonus(value));

        [Theory]
        [InlineData(2000, 10, 142, 142)]
        [InlineData(1000, 10, 142, 100)]
        [InlineData(1239, 10, 142, 123)]
        public void Food_bonus_is_a_capped_percentage(int start, int percent, int max, int expected)
            => Assert.Equal(expected, CombatStatMath.FoodBonus(start, percent, max));

        [Theory]
        [InlineData(4485, 100, 140, 628)] // 735 雙手武器的主屬性
        [InlineData(4764, 90, 140, 600)]  // 735 法系雙手武器的耐力（MeldParam 90）
        [InlineData(2807, 100, 140, 393)] // 735 雙手武器的暴擊
        [InlineData(146, 100, 1000, 146)] // 735 武器的物理基本性能
        [InlineData(4485, 100, 67, 300)]  // 735 飾品的主屬性
        [InlineData(4485, 100, 85, 381)]  // 735 頭部的主屬性
        public void Stat_cap_matches_the_ilvl_735_items(int ilvlModifier, int meldParam, int slotPercent, int expected)
            => Assert.Equal(expected, CombatStatMath.StatCap(ilvlModifier, meldParam, slotPercent));

        [Fact]
        public void Stat_cap_rounds_half_up_like_javascript()
        {
            // fl(fl(1000 × 100 / 100) × 125 / 100) = 1250 → 125.0；fl(1000 × 1.25) 剛好整除，換一組讓結果是 .5：
            // ilvl 修正 1005、MeldParam 100、部位 50%：fl(1005 × 50 / 100) = 502 → 50.2 → 50；
            // ilvl 修正 1010、部位 50%：505 → 50.5 → 51（JavaScript 的 Math.round 往上）。
            Assert.Equal(50, CombatStatMath.StatCap(1005, 100, 50));
            Assert.Equal(51, CombatStatMath.StatCap(1010, 100, 50));
        }
    }
}
