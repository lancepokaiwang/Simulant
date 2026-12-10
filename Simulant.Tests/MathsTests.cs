using System;
using System.Numerics;
using Xunit;
using static Simulant.Utils.Maths;

namespace Simulant.Tests
{
    /// <summary>
    /// 原作者的座標工具。這裡固定住合併上游時依賴的幾個換算關係：
    /// 方位編號 0 為北、遞增為逆時針；朝向弧度 0 為南、π/2 為東、π 為北。
    /// </summary>
    public class MathsTests
    {
        private static void AssertNear(Vector2 expected, Vector2 actual)
        {
            Assert.Equal((double)expected.X, (double)actual.X, 4);
            Assert.Equal((double)expected.Y, (double)actual.Y, 4);
        }

        [Fact]
        public void Polar_uses_south_as_zero_and_east_as_quarter_turn()
        {
            AssertNear(new Vector2(0, 1), Polar(1, 0));
            AssertNear(new Vector2(1, 0), Polar(1, π / 2));
            AssertNear(new Vector2(0, -1), Polar(1, π));
        }

        [Theory]
        [InlineData(0, 0f, -1f)]            // 北
        [InlineData(2, -1f, 0f)]            // 西
        [InlineData(4, 0f, 1f)]             // 南
        [InlineData(6, 1f, 0f)]             // 東
        public void PolarDir8_counts_counterclockwise_from_north(int direction, float x, float y)
            => AssertNear(new Vector2(x, y), PolarDir8(1, direction));

        [Fact]
        public void PolarDir8_one_is_north_west()
        {
            var point = PolarDir8(1, 1);
            Assert.True(point.X < 0 && point.Y < 0);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        [InlineData(7)]
        [InlineData(9)]
        [InlineData(-1)]
        public void Dir8ToRad_matches_the_old_formula_north_plus_45_degrees_per_step(int direction)
        {
            // 合併上游前的寫法是 Math.PI + 45° × 方位；兩者只差整數圈。
            var expected = Polar(1, Math.PI + direction * Math.PI / 4);
            AssertNear(expected, Polar(1, direction.Dir8ToRad()));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(7)]
        public void RadToDir8_inverts_Dir8ToRad(int direction)
            => Assert.Equal(direction, direction.Dir8ToRad().RadToDir8());

        [Fact]
        public void HeadingTo_points_from_source_to_target()
        {
            var center = new Vector2(100, 100);
            Assert.Equal(π, Math.Abs(center.HeadingTo(new Vector2(100, 80))), 6);   // 目標在北
            Assert.Equal(π / 2, center.HeadingTo(new Vector2(120, 100)), 6);        // 目標在東
            Assert.Equal(0, center.HeadingTo(new Vector2(100, 120)), 6);            // 目標在南
        }

        [Fact]
        public void Deg_converts_degrees_to_radians()
        {
            Assert.Equal(π / 3, 60.Deg(), 10);
            Assert.Equal(π, 180.0.Deg(), 10);
        }

        [Fact]
        public void ToWorldHeading_matches_the_old_stack_trail_formula()
        {
            // 鑽石星塵放圈走位：舊寫法是 π + (分身方位 × 45° + 相對角度)；新寫法以分身面向為相對北換算。
            for (var reflection = 0; reflection < 8; reflection++)
            {
                foreach (var angle in new[] { 160, 90, 45, -60, -180 })
                {
                    var old = Math.PI + (reflection * 45 + angle) * Math.PI / 180;
                    var reflectionHeading = (reflection + 4).Dir8ToRad();
                    var current = ((double)angle).Deg().ToWorldHeading(reflectionHeading);
                    AssertNear(Polar(1, old), Polar(1, current));
                }
            }
        }

        [Fact]
        public void MoveTowards_stops_one_radius_short_of_the_target()
        {
            var moved = new Vector2(0, 0).MoveTowards(new Vector2(10, 0), 3, out var landing);
            Assert.True(moved);
            AssertNear(new Vector2(7, 0), landing);

            var stayed = new Vector2(0, 0).MoveTowards(new Vector2(2, 0), 3, out landing);
            Assert.False(stayed);
            AssertNear(new Vector2(0, 0), landing);
        }

        [Fact]
        public void Mod_wraps_negative_values_into_the_period()
        {
            Assert.Equal(7, Mod(-1, 8));
            Assert.Equal(0, Mod(16, 8));
            Assert.Equal(3, Mod(3, 8));
        }
    }
}
