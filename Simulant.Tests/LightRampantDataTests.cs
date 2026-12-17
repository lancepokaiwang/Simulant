using Simulant.Content.U7a.Data;
using Simulant.Utils;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>P2-3 光之失控「日野」放光圈路線的規則（繁中服分支新增）。</summary>
    public class LightRampantDataTests
    {
        private const float Tolerance = LightRampantData.JpDropTolerance;

        // 日野與南北向六角星把整條路線轉 60 度（P23光之失控.Rotate：RotateDir(1, 6)）。
        private static Vector2 Rotated(Vector2 offset, bool mirrored)
            => offset.RotateDir(1, 6) * (mirrored ? -1 : 1);

        /// <summary>從 3 號點起跑那人的落點；mirrored 是從 1 號點起跑那人（點對稱）。</summary>
        private static Vector2 Drop(int wave, bool mirrored = false) => Rotated(LightRampantData.JpTrail[wave], mirrored);

        // 方位：北 0、順時針（東 90）。座標 x 往東、y 往南。
        private static double CompassDegrees(Vector2 offset)
            => (Math.Atan2(offset.X, -offset.Y) * 180 / Math.PI + 360) % 360;

        private static Vector2 FromCompass(float radius, double degrees)
            => new Vector2((float)(radius * Math.Sin(degrees * Math.PI / 180)), (float)(-radius * Math.Cos(degrees * Math.PI / 180)));

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = Math.Max(0, Math.Min(1, Vector2.Dot(point - a, ab) / ab.LengthSquared()));
            return Vector2.Distance(point, a + ab * t);
        }

        [Fact]
        public void Values_match_the_chosen_data()
        {
            Assert.Equal(3.5f, LightRampantData.JpFirstDropRadius);
            Assert.Equal(0.25f, LightRampantData.JpDropTolerance);
            Assert.Equal(new[] { (3.5f, 225f), (9.2f, 225f), (8.6f, 268.5f), (8.2f, 315f), (10.5f, 355f) }, LightRampantData.JpDrops);
            Assert.Equal((15f, 15f), LightRampantData.JpStackWaypoint);
            Assert.Equal(18f, LightRampantData.JpSoakerViaRadius);
            Assert.Equal(5, LightRampantData.JpTrail.Length);
        }

        [Fact]
        public void The_trail_lands_where_the_table_says()
        {
            for (var wave = 0; wave < 5; wave++)
            {
                var (radius, bearing) = LightRampantData.JpDrops[wave];
                Assert.Equal(radius, Drop(wave).Length(), 3);
                Assert.InRange(CompassDegrees(Drop(wave)), bearing - 0.01, bearing + 0.01);
            }
            var (waypointRadius, waypointBearing) = LightRampantData.JpStackWaypoint;
            var waypoint = Rotated(LightRampantData.JpStackWaypointOffset, false);
            Assert.Equal(waypointRadius, waypoint.Length(), 3);
            Assert.InRange(CompassDegrees(waypoint), waypointBearing - 0.01, waypointBearing + 0.01);
        }

        // ── 使用者的規則（2026-12-13）──

        [Fact]
        public void First_drops_are_in_front_of_waymarks_1_and_3()
        {
            // 沒鏡射的那一側在 3 號點（西南）前，鏡射的在 1 號點（東北）前；標點離場中 10 米。
            Assert.InRange(CompassDegrees(Drop(0)), 224, 226);
            Assert.InRange(CompassDegrees(Drop(0, true)), 44, 46);
            Assert.True(LightRampantData.JpFirstDropRadius < 10);
            // 〔FF Logs〕實戰的第一輪落點離場中 3.35／3.37 米。
            Assert.InRange(LightRampantData.JpFirstDropRadius, 3.35f, 3.6f);
        }

        [Fact]
        public void Second_drop_goes_straight_out_to_the_edge_of_the_first_circle()
        {
            Assert.Equal(CompassDegrees(Drop(0)), CompassDegrees(Drop(1)), 2);
            // 貼著第一個圈（半徑 6）的邊：〔FF Logs〕5.7 米、〔使用者〕5.6 米。
            Assert.InRange(Vector2.Distance(Drop(0), Drop(1)), 5.5f, 6f);
        }

        [Fact]
        public void Later_drops_go_clockwise_without_touching_any_earlier_circle()
        {
            for (var wave = 2; wave < 5; wave++)
            {
                var turn = (CompassDegrees(Drop(wave)) - CompassDegrees(Drop(wave - 1)) + 360) % 360;
                Assert.InRange(turn, 20, 60);
                // 自己和對面那人之前的圈都不碰到，兩邊各留 NPC 的落點誤差。
                for (var earlier = 0; earlier < wave; earlier++)
                    foreach (var mirrored in new[] { false, true })
                    {
                        var distance = Vector2.Distance(Drop(wave), Drop(earlier, mirrored));
                        Assert.True(distance >= LightRampantData.HammerRadius + 2 * Tolerance,
                            $"第 {wave + 1} 個離{(mirrored ? "對面" : "自己")}第 {earlier + 1} 個只有 {distance:0.00} 米");
                    }
            }
        }

        [Fact]
        public void Last_drop_is_further_out_and_leaves_the_center_tower_clear()
        {
            Assert.True(Drop(4).Length() > Drop(3).Length());
            // 第 5 個圈到 29.7 秒才消失，中央塔（半徑 4，30.9 秒結算）不能被蓋住。
            Assert.True(Drop(4).Length() - LightRampantData.HammerRadius - Tolerance > 4);
        }

        // ── 模擬上的限制 ──

        [Fact]
        public void The_two_baiters_never_hit_each_other()
        {
            for (var wave = 0; wave < 5; wave++)
            {
                var closest = Vector2.Distance(Drop(wave), Drop(wave, true)) - 2 * Tolerance;
                Assert.True(closest > LightRampantData.HammerRadius, $"第 {wave + 1} 輪最近只有 {closest:0.00} 米");
            }
        }

        [Fact]
        public void Every_step_is_short_enough_for_an_npc()
        {
            // 原作者路線每一步 6.64～6.71 米，NPC 在兩輪之間（1.553 秒）跑得到；重播裡 NPC 1.5 秒跑了 6.9 米。
            for (var wave = 1; wave < LightRampantData.JpTrail.Length; wave++)
            {
                var step = Vector2.Distance(LightRampantData.JpTrail[wave - 1], LightRampantData.JpTrail[wave]);
                Assert.True(step <= 6.8f, $"第 {wave} 到第 {wave + 1} 個落點相距 {step:0.00} 米");
            }
        }

        [Fact]
        public void Drops_before_the_towers_resolve_miss_the_tower_soakers()
        {
            // 前三輪（12.873、14.426、15.979 秒）踩塔的人還站在外圈塔：離場中 15.5～16 米、塔的方位（每 60 度）±12 度 ±1.5 度。
            for (var wave = 0; wave < 3; wave++)
                foreach (var mirrored in new[] { false, true })
                    for (var tower = 0; tower < 6; tower++)
                        foreach (var turn in new[] { -13.5, -12, -10.5, 10.5, 12, 13.5 })
                            foreach (var radius in new[] { 15.5f, 16f })
                            {
                                var soaker = FromCompass(radius, tower * 60 + turn);
                                var distance = Vector2.Distance(Drop(wave, mirrored), soaker) - Tolerance;
                                Assert.True(distance > LightRampantData.HammerRadius,
                                    $"第 {wave + 1} 輪離塔 {tower * 60}°{turn:+0.0;-0.0} 只有 {distance:0.00} 米");
                            }
        }

        [Fact]
        public void The_way_to_the_stack_goes_around_the_other_second_puddle()
        {
            // 沒鏡射的人去東北的分攤點（P23光之失控.StackOffset：(18, ±3.8) 轉 60 度，在 18° 或 42°）。
            // 鏡射那人的第二個冰圈在 18.369～25.082 秒有判定，路線要離它 6 米以上，並留兩邊的落點誤差。
            var puddle = Drop(1, true);
            var waypoint = Rotated(LightRampantData.JpStackWaypointOffset, false);
            foreach (var y in new[] { -3.8f, 3.8f })
            {
                var stack = Rotated(new Vector2(18, y), false);
                var closest = Math.Min(DistanceToSegment(puddle, Drop(4), waypoint), DistanceToSegment(puddle, waypoint, stack));
                Assert.True(closest - 2 * Tolerance > LightRampantData.HammerRadius, $"分攤點 {CompassDegrees(stack):0}°：最近 {closest:0.00} 米");
            }
            // 直接走過去的話，分攤點在 42° 時會穿過冰圈。
            var direct = DistanceToSegment(puddle, Drop(4), Rotated(new Vector2(18, 3.8f), false));
            Assert.True(direct < LightRampantData.HammerRadius);
        }

        [Fact]
        public void North_west_and_south_east_soakers_pass_the_fifth_drop_on_the_edge()
        {
            // 西北、東南塔的人去分攤時經過北、南塔的方向（P23光之失控.StackViaTower），第五輪光錘（19.085 秒）時正好經過。
            // 北邊靠近沒鏡射那人的第五個落點（355°），南邊靠近鏡射那人的（175°）。
            foreach (var (bearing, mirrored) in new[] { (0.0, false), (180.0, true) })
            {
                var fifth = Drop(4, mirrored);
                // 原作者經過塔中心（16 米）：會被擦到（模擬重播量到 5.5 米）。
                Assert.True(Vector2.Distance(FromCompass(16, bearing), fifth) < LightRampantData.HammerRadius);
                var edge = FromCompass(LightRampantData.JpSoakerViaRadius, bearing);
                var distance = Vector2.Distance(edge, fifth) - Tolerance;
                Assert.True(distance > LightRampantData.HammerRadius + 1, $"{bearing}°：只有 {distance:0.00} 米");
            }
            // 場地邊界在離場中 19.95 米（P23光之失控.ArenaLimit）。
            Assert.InRange(LightRampantData.JpSoakerViaRadius, 16, 19);
        }

        [Fact]
        public void Center_tower_runners_on_one_side_must_go_around_the_fifth_puddle()
        {
            // 第二顆光球後站在場邊（P23光之失控.OrbSafeArea，離場中約 19.6 米）：東北那組在 26° 或 34°，西南那組在 214° 或 206°。
            // 第五個冰圈到 29.717 秒才消失；NPC 27.38 秒出發，經過時它還在。冰圈判斷用半徑 6 加 0.15 米（P23光之失控）。
            const float clearance = LightRampantData.HammerRadius + 0.15f;
            foreach (var (northEast, southWest) in new[] { (26.0, 214.0), (34.0, 206.0) })
            {
                var blocked = DistanceToSegment(Drop(4), FromCompass(19.6f, northEast), Vector2.Zero) < clearance
                    || DistanceToSegment(Drop(4, true), FromCompass(19.6f, southWest), Vector2.Zero) < clearance;
                Assert.True(blocked, $"{northEast}°／{southWest}° 兩組都能直走");
            }
        }

        [Fact]
        public void A_detour_point_must_reach_the_destination_in_a_straight_line()
        {
            var circles = new[] { (Center: Vector2.Zero, Radius: 6.15f) };
            var destination = new Vector2(0, 10);
            // 繞到圈的旁邊，從那裡能直走到終點。
            Assert.True(LightRampantData.IsDetour(new Vector2(7.15f, 5), destination, circles));
            // 可以直走時，P23光之失控.PuddleWaypoint 直接給終點。
            Assert.False(LightRampantData.IsDetour(destination, destination, circles));
            // 暫時過不去時，PuddleWaypoint 給的是直線上、圈外的等待點，從那裡還是過不去。
            Assert.False(LightRampantData.IsDetour(new Vector2(0, -6.2f), destination, circles));
            // 剛好擦到圈邊也算碰到（和 PuddleWaypoint 相同）。
            Assert.False(LightRampantData.IsDetour(new Vector2(6.15f, -5), new Vector2(6.15f, 5), circles));
        }

        // 2026-12-17 使用者回報那一場（相對場中）：練習者（ST）的第五個圈在離場中 8.5 米處，蓋住中央塔南側；D1 的塔內落點被蓋住，
        // 在圈外等到 29.7 秒冰圈消失才走，30.906 秒結算時離場中還有 5.6 米。
        private static readonly (Vector2 Center, float Radius)[] ReportedCircles =
        {
            (new Vector2(1.67f, 8.33f), 6.15f), (new Vector2(7.49f, 3.84f), 6.15f),
            (new Vector2(-0.95f, -10.66f), 6.15f), (new Vector2(-5.84f, -5.90f), 6.15f)
        };

        [Fact]
        public void A_center_tower_spot_under_a_puddle_moves_to_the_nearest_clear_spot_in_the_tower()
        {
            var covered = new Vector2(0.4f, 2.6f);
            Assert.True(Vector2.Distance(covered, ReportedCircles[0].Center) < 6.15f);
            var moved = LightRampantData.ClearTowerSpot(covered, ReportedCircles);
            Assert.True(moved.Length() <= LightRampantData.TowerSpotLimit + 0.001f, $"離場中 {moved.Length():0.00} 米");
            foreach (var circle in ReportedCircles)
                Assert.True(Vector2.Distance(moved, circle.Center) > circle.Radius, $"{moved} 還在圈裡");
            // 取最近的，不會跑到塔的另一頭。
            Assert.True(Vector2.Distance(moved, covered) < 2, $"移了 {Vector2.Distance(moved, covered):0.00} 米");
        }

        [Fact]
        public void A_clear_center_tower_spot_stays_where_it_was()
        {
            var clear = new Vector2(-0.4f, -2.1f);
            Assert.Equal(clear, LightRampantData.ClearTowerSpot(clear, ReportedCircles));
            Assert.Equal(clear, LightRampantData.ClearTowerSpot(clear, new (Vector2, float)[0]));
        }

        [Fact]
        public void A_fully_covered_center_tower_keeps_the_original_spot()
        {
            // 整座塔都被蓋住時沒有地方可以換，維持原本的做法（在圈外等冰圈消失）。
            var spot = new Vector2(0.4f, 1.6f);
            Assert.Equal(spot, LightRampantData.ClearTowerSpot(spot, new[] { (Vector2.Zero, 6.15f) }));
        }
    }
}
