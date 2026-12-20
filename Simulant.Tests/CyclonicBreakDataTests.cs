using Simulant.Content.U7a.Data;
using System;
using System.Linq;
using Xunit;
using static Simulant.Utils.Maths;

namespace Simulant.Tests
{
    /// <summary>暴風破資料的對照測試與站位規則。數值搬進資料表之前已由使用者實測。</summary>
    public class CyclonicBreakDataTests
    {
        [Fact]
        public void Values_match_the_tested_data()
        {
            Assert.Equal(2.05, CyclonicBreakData.ConeInterval);
            Assert.Equal(60f, CyclonicBreakData.ConeRange);
            Assert.Equal(22.5f, CyclonicBreakData.ConeAngle);
            Assert.Equal(Math.PI / 8, CyclonicBreakData.HalfStep);
            Assert.Equal(8f, CyclonicBreakData.SpotRadius);
            Assert.Equal(7f, CyclonicBreakData.PairRadius);
            Assert.Equal(9.5f, CyclonicBreakData.SpreadRadius);
            Assert.Equal(new[] { 6, 5, 4, 7, 2, 1, 0, 3 }, CyclonicBreakData.Partners);
            Assert.Equal(new[]
            {
                Math.PI, 0, Math.PI * 1.5, Math.PI * 0.5, -Math.PI * 0.25, Math.PI * 0.25, Math.PI * 1.25, Math.PI * 0.75
            }, CyclonicBreakData.SpotHeadings);

            Assert.Equal(6.2f, CyclonicBreakData.BossCastDuration);
            Assert.Equal(7.08, CyclonicBreakData.BossFirstConeAt);
            Assert.Equal(7.08 + 2.05 * 2 + 0.89, CyclonicBreakData.BossTankbusterCastAt, 10);
            Assert.Equal(4.7f, CyclonicBreakData.TankbusterCastDuration);
            Assert.Equal(17.07, CyclonicBreakData.TankbusterHitAt, 8);
            Assert.Equal(16f, CyclonicBreakData.PowderMarkDuration);

            Assert.Equal(6.7f, CyclonicBreakData.ImageCastDuration);
            Assert.Equal(7.585, CyclonicBreakData.ImageFirstConeAt);
            Assert.Equal(8.03, CyclonicBreakData.TurnOfHeavensCastAt);
        }

        [Fact]
        public void The_cone_angle_equals_the_half_step_between_shots()
            => Assert.Equal(CyclonicBreakData.HalfStep, ((double)CyclonicBreakData.ConeAngle).Deg(), 10);

        [Fact]
        public void Partners_pair_each_support_with_one_damage_dealer_and_back()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var partner = CyclonicBreakData.Partners[slot];
                Assert.Equal(slot, CyclonicBreakData.Partners[partner]);
                Assert.NotEqual(slot < 4, partner < 4);
            }
        }

        [Fact]
        public void Everyone_baits_from_a_different_direction_45_degrees_apart()
        {
            var directions = CyclonicBreakData.SpotHeadings.Select(heading => heading.RadToDir8()).OrderBy(direction => direction).ToArray();
            Assert.Equal(Enumerable.Range(0, 8), directions);
        }

        [Fact]
        public void Partners_stand_in_adjacent_directions()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var mine = CyclonicBreakData.SpotHeadings[slot];
                var theirs = CyclonicBreakData.SpotHeadings[CyclonicBreakData.Partners[slot]];
                Assert.Equal(Math.PI / 4, AngleBetween(mine, theirs), 10);
            }
        }

        [Fact]
        public void The_image_version_starts_turn_of_the_heavens_after_its_first_cone()
            => Assert.True(CyclonicBreakData.TurnOfHeavensCastAt > CyclonicBreakData.ImageFirstConeAt);
    }
}
