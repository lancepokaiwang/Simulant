using System;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Runtime;
using Simulant.Utils;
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

        // 站在首領正中央（擊退、重疊站位）出發，路線與判斷都要是有限數值，並走到指定的點
        [Fact]
        public void Starting_on_top_of_the_boss_still_reaches_the_spot()
        {
            foreach (var heading in new[] { 0.0, Math.PI / 2, Math.PI, -2.0 })
                foreach (var side in new[] { AttackSide.None, AttackSide.Flank, AttackSide.Rear })
                    foreach (var left in new[] { true, false })
                    {
                        var spot = UptimeGeometry.Melee(Boss, heading, 5, left, side);
                        var route = UptimeGeometry.RouteAround(Boss, spot, Boss, heading, 5);
                        Assert.All(route, point => Assert.False(float.IsNaN(point.X) || float.IsNaN(point.Y)));
                        Near(spot, route.Last());
                        // 重合時沒有方向，三種身位一定剛好符合「側面」「背面」「正面」其中一種。
                        var matches = new[]
                        {
                            UptimeGeometry.InFront(Boss, Boss, heading),
                            UptimeGeometry.InSide(Boss, Boss, heading, AttackSide.Flank),
                            UptimeGeometry.InSide(Boss, Boss, heading, AttackSide.Rear)
                        };
                        Assert.Equal(1, matches.Count(match => match));
                    }
        }

        // 半徑 0 的首領也要有站位（離中心 StandOffset）
        [Fact]
        public void Zero_hitbox_melee_spot_is_not_on_the_boss()
            => Assert.Equal(UptimeGeometry.StandOffset, Vector2.Distance(Boss, UptimeGeometry.Melee(Boss, 1, 0, true, AttackSide.Rear)), 3);

        // 身位界線在 45 度與 135 度
        [Theory]
        [InlineData(44.9, true, false, false)]
        [InlineData(45.1, false, true, false)]
        [InlineData(134.9, false, true, false)]
        [InlineData(135.1, false, false, true)]
        public void Side_boundaries(double degrees, bool front, bool flank, bool rear)
        {
            foreach (var heading in new[] { 0.0, Math.PI / 2, Math.PI, -2.0 })
                foreach (var sign in new[] { 1, -1 })
                {
                    var point = Boss + Maths.Polar(7, heading + sign * degrees * Math.PI / 180);
                    Assert.Equal(front, UptimeGeometry.InFront(point, Boss, heading));
                    Assert.Equal(!front, UptimeGeometry.InSide(point, Boss, heading, AttackSide.None));
                    Assert.Equal(flank, UptimeGeometry.InSide(point, Boss, heading, AttackSide.Flank));
                    Assert.Equal(rear, UptimeGeometry.InSide(point, Boss, heading, AttackSide.Rear));
                }
        }

        // 斜向：首領、場中、坦克在一直線上，坦克在場中另一側碰撞圈＋追擊距離
        [Theory]
        [InlineData(94, 92)]
        [InlineData(107, 93)]
        [InlineData(108, 106)]
        public void Diagonal_drag_goes_through_the_centre(float x, float y)
        {
            var boss = new Vector2(x, y);
            Assert.True(UptimeGeometry.TryDragSpot(boss, Center, 6.125f, out var tank));
            Near(Center + Vector2.Normalize(Center - boss) * 8.625f, tank);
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

        // ── Task 4：角色決策 ──

        private static Vector2 From(double degrees, float distance = 7) => Boss + Maths.Polar(distance, degrees * Math.PI / 180);

        [Theory]
        [InlineData(8, true)]
        [InlineData(8.1, false)]
        public void Reach_is_three_metres_from_the_hitbox(double distance, bool expected)
            => Assert.Equal(expected, UptimeGeometry.InReach(From(0, (float)distance), Boss, 5));

        [Fact]
        public void Tank_stays_within_half_a_metre_of_north()
        {
            Assert.Equal(TankStep.Stay, UptimeGeometry.NextTankStep(new Vector2(100.4f, 93), Boss, 5, false, false));
            Assert.Equal(TankStep.GoNorth, UptimeGeometry.NextTankStep(new Vector2(100.6f, 93), Boss, 5, false, false));
        }

        [Theory]
        [InlineData(7, true, false, (int)TankStep.GoNorth)]
        [InlineData(7, true, true, (int)TankStep.Stay)]       // 首領還在追，等牠停
        [InlineData(15, true, false, (int)TankStep.Approach)] // 會被追著跑：先走最近的路回去，首領被帶走最少
        [InlineData(15, false, false, (int)TankStep.GoNorth)]
        [InlineData(15, false, true, (int)TankStep.GoNorth)]
        public void Tank_does_not_drag_the_boss(float distance, bool chases, bool moving, int expected)
            => Assert.Equal((TankStep)expected, UptimeGeometry.NextTankStep(From(0, distance), Boss, 5, chases, moving));

        [Fact]
        public void Tank_orbits_inside_the_follow_distance_and_outside_the_centre()
        {
            var north = UptimeGeometry.North(Boss, 5);
            var from = From(10);
            var route = UptimeGeometry.OrbitRoute(from, north, Boss, 5);
            Near(north, route.Last());
            var previous = from;
            foreach (var point in route)
            {
                for (var i = 0; i <= 10; i++)
                    Assert.InRange(Vector2.Distance(Vector2.Lerp(previous, point, i / 10f), Boss), 4.9f, 5 + UptimeGeometry.FollowOffset);
                previous = point;
            }
        }

        [Fact]
        public void Short_orbit_is_direct() => Assert.Single(UptimeGeometry.OrbitRoute(From(120), From(180), Boss, 5));

        [Fact]
        public void Orbit_survives_a_tank_on_top_of_the_boss()
            => Assert.All(UptimeGeometry.OrbitRoute(Boss, UptimeGeometry.North(Boss, 5), Boss, 5),
                point => Assert.False(float.IsNaN(point.X) || float.IsNaN(point.Y)));

        [Fact]
        public void Two_melee_split_left_and_right()
        {
            Assert.True(UptimeGeometry.StandsLeft(From(-120), Boss, 0, 0, 2, null));
            Assert.False(UptimeGeometry.StandsLeft(From(120), Boss, 0, 1, 2, null));
        }

        [Theory]
        [InlineData(120, true)]
        [InlineData(-120, false)]
        public void Lone_melee_and_off_tank_take_the_near_side(double degrees, bool left)
        {
            Assert.Equal(left, UptimeGeometry.StandsLeft(From(degrees), Boss, 0, 0, 1, null));
            Assert.Equal(left, UptimeGeometry.StandsLeft(From(degrees), Boss, 0, -1, 2, null));
        }

        [Fact]
        public void Melee_takes_the_side_opposite_the_practitioner()
        {
            Assert.False(UptimeGeometry.StandsLeft(From(120), Boss, 0, 0, 1, From(100)));
            Assert.True(UptimeGeometry.StandsLeft(From(-120), Boss, 0, 0, 1, From(-100)));
        }

        [Theory]
        [InlineData(0, 13, true)]
        [InlineData(0, 13.1, false)]
        [InlineData(60, 10, false)]
        public void Ranged_only_leave_the_front_near_the_boss(double degrees, double distance, bool expected)
            => Assert.Equal(expected, UptimeGeometry.CrowdsFront(From(degrees, (float)distance), Boss, 0, 5));

        [Fact]
        public void Ranged_step_to_the_nearer_side_at_the_same_distance()
        {
            Assert.True(UptimeGeometry.TryLeaveFront(From(20, 10), Boss, 0, new Vector2[0], _ => true, out var spot));
            Near(From(60, 10), spot);
            Assert.True(UptimeGeometry.TryLeaveFront(From(-20, 10), Boss, 0, new Vector2[0], _ => true, out spot));
            Near(From(-60, 10), spot);
        }

        [Fact]
        public void Ranged_keep_two_metres_from_others_and_respect_the_arena()
        {
            var other = From(60, 10);
            Assert.True(UptimeGeometry.TryLeaveFront(From(20, 10), Boss, 0, new[] { other }, _ => true, out var spot));
            Assert.True(Vector2.Distance(other, spot) >= 2);
            Assert.False(UptimeGeometry.InFront(spot, Boss, 0));
            // 近側在場外時改走另一側；兩側都不行就不動
            Assert.True(UptimeGeometry.TryLeaveFront(From(20, 10), Boss, 0, new Vector2[0], point => point.X < 100, out spot));
            Assert.True(spot.X < 100);
            Assert.False(UptimeGeometry.TryLeaveFront(From(20, 10), Boss, 0, new Vector2[0], _ => false, out _));
        }

        [Fact]
        public void Default_arena_only_stops_leaving_it()
        {
            Assert.True(UptimeGeometry.InDefaultArena(new Vector2(100, 82), Boss));
            Assert.False(UptimeGeometry.InDefaultArena(new Vector2(100, 78), Boss));
            // 場地不在 (100, 100) 時不限制
            Assert.True(UptimeGeometry.InDefaultArena(new Vector2(-300, 20), new Vector2(-300, 25)));
        }

        // 換招造成的換位立刻走；首領轉動造成的仍要滿 1 秒
        [Fact]
        public void Changing_the_needed_side_skips_the_debounce_once()
        {
            var d = new SideDebounce();
            Assert.False(d.ShouldMove(true, AttackSide.Flank, 10));
            Assert.True(d.ShouldMove(false, AttackSide.Rear, 10.1));
            Assert.False(d.ShouldMove(false, AttackSide.Rear, 10.2));
            Assert.True(d.ShouldMove(false, AttackSide.Rear, 11.3));
            d.Reset();
            Assert.False(d.ShouldMove(false, AttackSide.Rear, 11.4));
            Assert.False(d.ShouldMove(true, AttackSide.None, 11.5));
        }
    }
}
