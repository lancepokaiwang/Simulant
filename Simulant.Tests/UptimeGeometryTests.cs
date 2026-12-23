using System;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    public class UptimeGeometryTests
    {
        private static readonly Vector2 Boss = new Vector2(100, 100);
        private static readonly Vector2 Center = new Vector2(100, 100);

        private static void Near(Vector2 expected, Vector2 actual)
            => Assert.True(Vector2.Distance(expected, actual) < 0.01f, $"預期 {expected}，實際 {actual}");

        [Fact]
        public void North_is_seven_metres_up() => Near(new Vector2(100, 93), UptimeGeometry.North(Boss, 5));

        [Fact]
        public void North_does_not_make_boss_chase()
            => Assert.True(UptimeGeometry.StandOffset < UptimeGeometry.FollowOffset);

        // 首領面北（π）時背後是南；左右對稱且都在正確身位
        [Theory]
        [InlineData((int)AttackSide.Rear)]
        [InlineData((int)AttackSide.Flank)]
        public void Melee_spots_match_side_and_mirror(int sideValue)
        {
            var side = (AttackSide)sideValue;
            foreach (var heading in new[] { 0.0, Math.PI / 2, Math.PI, -2.0 })
            {
                var l = UptimeGeometry.Melee(Boss, heading, 5, true, side);
                var r = UptimeGeometry.Melee(Boss, heading, 5, false, side);
                Assert.True(UptimeGeometry.InSide(l, Boss, heading, side));
                Assert.True(UptimeGeometry.InSide(r, Boss, heading, side));
                Assert.True(UptimeGeometry.IsLeft(l, Boss, heading));
                Assert.False(UptimeGeometry.IsLeft(r, Boss, heading));
                Assert.Equal(7, Vector2.Distance(l, Boss), 2);
            }
        }

        [Fact]
        public void Left_is_the_boss_own_left_hand()
        {
            // 首領面南時左手邊是東
            var l = UptimeGeometry.Melee(Boss, 0, 5, true, AttackSide.None);
            Assert.True(l.X > Boss.X);
            Assert.True(l.Y < Boss.Y);
        }

        [Fact]
        public void Front_is_not_flank_or_rear() // 面北，站正北
        {
            var north = new Vector2(100, 93);
            Assert.True(UptimeGeometry.InFront(north, Boss, Math.PI));
            Assert.False(UptimeGeometry.InSide(north, Boss, Math.PI, AttackSide.Flank));
            Assert.False(UptimeGeometry.InSide(north, Boss, Math.PI, AttackSide.Rear));
            Assert.False(UptimeGeometry.InSide(north, Boss, Math.PI, AttackSide.None));
        }

        [Theory] // 首領在北 10 米：坦克在場中以南 7.5；在南 10 米：以北 7.5
        [InlineData(90, 107.5)]
        [InlineData(110, 92.5)]
        public void Drag_spot_is_across_centre(float bossY, float tankY)
        {
            Assert.True(UptimeGeometry.TryDragSpot(new Vector2(100, bossY), Center, 5, out var tank));
            Near(new Vector2(100, tankY), tank);
        }

        [Fact]
        public void No_drag_at_centre()
        {
            Assert.False(UptimeGeometry.TryDragSpot(new Vector2(100, 100.9f), Center, 5, out _));
            Assert.False(UptimeGeometry.TryDragSpot(Center, Center, 5, out _));
        }

        [Fact]
        public void Route_from_left_to_right_goes_behind()
        {
            var from = UptimeGeometry.Melee(Boss, Math.PI, 5, true, AttackSide.Flank);
            var to = UptimeGeometry.Melee(Boss, Math.PI, 5, false, AttackSide.Flank);
            var route = UptimeGeometry.RouteAround(from, to, Boss, Math.PI, 5);
            Assert.All(route, p => Assert.False(UptimeGeometry.InFront(p, Boss, Math.PI)));
            Near(to, route.Last());
        }

        // 直線會切過正面時（兩點都在前側方），改從背後繞；每一段都不進正面
        [Theory]
        [InlineData(60, -60)]
        [InlineData(-50, 100)]
        [InlineData(120, -50)]
        [InlineData(90, -90)]
        public void Route_never_crosses_front(double fromDegrees, double toDegrees)
        {
            const double heading = 1.0;
            var from = Boss + Simulant.Utils.Maths.Polar(7, heading + fromDegrees * Math.PI / 180);
            var to = Boss + Simulant.Utils.Maths.Polar(7, heading + toDegrees * Math.PI / 180);
            var route = UptimeGeometry.RouteAround(from, to, Boss, heading, 5);
            Assert.True(route.Count > 1);
            Near(to, route.Last());
            var start = from;
            foreach (var end in route)
            {
                for (var i = 0; i <= 20; i++)
                    Assert.False(UptimeGeometry.InFront(Vector2.Lerp(start, end, i / 20f), Boss, heading));
                start = end;
            }
        }

        [Fact]
        public void Coincident_points_are_finite()
        {
            var p = UptimeGeometry.RouteAround(Boss, Boss, Boss, 0, 5).Last();
            Assert.False(float.IsNaN(p.X) || float.IsNaN(p.Y));
        }

        [Fact]
        public void Debounce_needs_one_continuous_second()
        {
            var d = new SideDebounce();
            Assert.False(d.ShouldMove(false, 10));
            Assert.False(d.ShouldMove(false, 10.9));
            Assert.False(d.ShouldMove(true, 10.95));
            Assert.False(d.ShouldMove(false, 11));
            Assert.False(d.ShouldMove(false, 11.9));
            Assert.True(d.ShouldMove(false, 12.05));
        }
    }
}
