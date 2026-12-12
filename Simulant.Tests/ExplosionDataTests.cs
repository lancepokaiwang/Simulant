using Simulant.Content.U7a.Data;
using System;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>踩塔資料的對照測試與規則。數值搬進資料表之前已由使用者實測。</summary>
    public class ExplosionDataTests
    {
        [Fact]
        public void Values_match_the_tested_data()
        {
            Assert.Equal(5f, ExplosionData.TankbusterCast);
            Assert.Equal(10.02, ExplosionData.TowersAppearAt, 10);
            Assert.Equal(10.5f, ExplosionData.TowerCast);
            Assert.Equal(6.5f, ExplosionData.LineCast);
            Assert.Equal(16.52, ExplosionData.LineAt, 10);
            Assert.Equal(18.22, ExplosionData.WideAt, 10);
            Assert.Equal(18.52, ExplosionData.KnockbackAt, 10);
            Assert.Equal(20.52, ExplosionData.TowersAt, 10);
            Assert.Equal(21.02, ExplosionData.BurnMarksAt, 10);
            Assert.Equal(4f, ExplosionData.TowerRadius);
            Assert.Equal(new[] { new Vector2(13.1f, -9.2f), new Vector2(16, 0), new Vector2(13.1f, 9.2f) }, ExplosionData.TowerOffsets);
            Assert.Equal(new Vector2(0, 20), ExplosionData.LineOrigin);
            Assert.Equal(15f, ExplosionData.KnockbackDistance);
            Assert.Equal(15f, ExplosionData.TowerDistance);
            Assert.Equal(7.5f, ExplosionData.TowerSpacing);
            Assert.Equal(7f, ExplosionData.WaitDistance);
            Assert.Equal(0.8f, ExplosionData.KnockbackWait);
            Assert.Equal(0.8, ExplosionData.ReactionDelay);
            Assert.Equal(10, ExplosionData.Patterns.Length);
            Assert.Equal(new[] { 2, 2, 2 }, ExplosionData.Patterns[0]);
            Assert.Equal(new[] { 1, 2, 3 }, ExplosionData.Patterns[1]);
            Assert.Equal(new[] { 4, 1, 1 }, ExplosionData.Patterns[9]);
        }

        [Fact]
        public void Every_pattern_needs_exactly_the_six_non_tanks()
        {
            foreach (var pattern in ExplosionData.Patterns)
            {
                Assert.Equal(3, pattern.Length);
                Assert.Equal(6, pattern.Sum());
                Assert.All(pattern, count => Assert.InRange(count, 1, 4));
            }
        }

        [Fact]
        public void Patterns_are_all_different()
            => Assert.Equal(ExplosionData.Patterns.Length,
                ExplosionData.Patterns.Select(pattern => string.Join("-", pattern)).Distinct().Count());

        [Fact]
        public void Events_happen_in_order()
        {
            var times = new[]
            {
                ExplosionData.TankbusterCast, ExplosionData.TowersAppearAt, ExplosionData.LineAt, ExplosionData.WideAt,
                ExplosionData.KnockbackAt, ExplosionData.TowersAt, ExplosionData.BurnMarksAt
            };
            Assert.Equal(times.OrderBy(time => time), times);
        }

        [Fact]
        public void The_fire_knockback_lands_players_inside_their_towers()
        {
            // 使用者說明：塔的位置約等於被擊退後的落點。擊退是純東西向，南北位置不變。
            var landing = ExplosionData.KnockbackWait + ExplosionData.KnockbackDistance;
            foreach (var tower in ExplosionData.TowerOffsets)
                Assert.True(Math.Abs(landing - tower.X) < ExplosionData.TowerRadius);
        }

        [Fact]
        public void Tower_centres_are_outside_the_widened_lightning_line()
        {
            // 擴寬後的雷直線半寬 10；進塔站位的隨機誤差半徑為 1.2。
            foreach (var tower in ExplosionData.TowerOffsets)
                Assert.True(tower.X - 1.2f > 10);
        }

        [Fact]
        public void Towers_are_mirrored_north_and_south()
        {
            Assert.Equal(ExplosionData.TowerOffsets[0].X, ExplosionData.TowerOffsets[2].X);
            Assert.Equal(-ExplosionData.TowerOffsets[0].Y, ExplosionData.TowerOffsets[2].Y);
            Assert.Equal(0f, ExplosionData.TowerOffsets[1].Y);
        }
    }
}
