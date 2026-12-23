using Simulant.Simulation.Runtime.PlayerActions.Jobs;
using Xunit;

namespace Simulant.Tests
{
    public class DarkKnightRulesTests
    {
        [Theory]
        [InlineData(80, 0x7B4, 0x45F3, 0x45FB, false)]
        [InlineData(89, 1972, 17907, 17915, false)]
        [InlineData(90, 1972, 25881, 17915, false)]
        [InlineData(95, 1972, 25881, 17915, false)]
        [InlineData(96, 3836, 25881, 17915, false)]
        [InlineData(99, 3836, 25881, 17915, false)]
        [InlineData(100, 3836, 25881, 36933, true)]
        public void Synced_level_selects_delirium_and_shadow_actions(int level, int status, int third, int last, bool scorn)
        {
            Assert.Equal(status, (int)DarkKnightRules.DeliriumStatus(level));
            Assert.Equal((uint)third, DarkKnightRules.ShadowThird(level));
            Assert.Equal((uint)last, DarkKnightRules.ShadowLast(level));
            Assert.Equal(scorn, DarkKnightRules.GrantsScorn(level));
        }

        [Theory]
        [InlineData(80, true, false, 0, 200)]
        [InlineData(80, true, true, 0, 500)]
        [InlineData(80, false, false, 50, 0)]
        [InlineData(80, false, true, 50, 0)]
        [InlineData(95, true, false, 0, 200)]
        [InlineData(96, true, false, 50, 0)]
        [InlineData(100, true, true, 50, 0)]
        public void Basic_spenders_only_use_lower_level_delirium(int level, bool active, bool area, int blood, int mp)
        {
            var result = DarkKnightRules.BloodSpender(level, active, area);
            Assert.Equal(blood, (int)result.BloodCost);
            Assert.Equal(mp, (int)result.Mp);
        }

        [Fact]
        public void Three_bloodspillers_are_free_even_if_blood_weapon_ends_first()
        {
            // 80 級實戰中前兩次同時回復 600 和 200，第三次只回復 200。第四次要耗血量。
            int stacks = DarkKnightRules.Stacks;
            foreach (var expected in new[] { 800, 800, 200 })
            {
                var hit = DarkKnightRules.BloodSpender(80, stacks > 0, false);
                Assert.Equal(0, (int)hit.BloodCost);
                Assert.Equal(expected, hit.Mp + (stacks > 1 ? DarkKnightRules.BloodWeaponMp : 0));
                stacks--;
            }
            Assert.Equal(50, (int)DarkKnightRules.BloodSpender(80, stacks > 0, false).BloodCost);
        }
    }
}
