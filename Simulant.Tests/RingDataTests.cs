using Simulant.Content.NecronEx.Data;
using System;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class RingDataTests
    {
        [Fact]
        public void Rings_are_five_seconds_apart_and_resolve_seven_seconds_after_the_cast()
        {
            for (var i = 1; i < RingData.RingCastAt.Length; i++)
                Assert.InRange(RingData.RingCastAt[i] - RingData.RingCastAt[i - 1], 4.9, 5.1);
            // 記錄檔：第一個月環讀條 400.59、結算 407.56（青藍環波讀條 393.49）。
            Assert.Equal(407.56 - 393.49, RingData.RingAt(0), 2);
            Assert.Equal(427.53 - 393.49, RingData.RingAt(4), 1);
            Assert.True(RingData.OrbsAppearAt < RingData.RingCastAt[0]);
        }

        [Fact]
        public void Logged_orders_are_produced_by_the_rule()
        {
            // 打完的那一場：東北 → 東南 → 中 → 西北 → 西南。
            Assert.Equal(new[] { RingData.NorthEast, RingData.SouthEast, RingData.Middle, RingData.NorthWest, RingData.SouthWest },
                RingData.Order(eastFirst: true, firstSideNorthFirst: true, secondSideNorthFirst: true));
            // 最後一場：西南 → 西北 → 中 → 東北 → 東南。
            Assert.Equal(new[] { RingData.SouthWest, RingData.NorthWest, RingData.Middle, RingData.NorthEast, RingData.SouthEast },
                RingData.Order(eastFirst: false, firstSideNorthFirst: false, secondSideNorthFirst: true));
        }

        [Fact]
        public void Every_order_uses_each_orb_once_with_the_middle_third()
        {
            foreach (var east in new[] { true, false })
                foreach (var first in new[] { true, false })
                    foreach (var second in new[] { true, false })
                    {
                        var order = RingData.Order(east, first, second);
                        Assert.Equal(5, order.Distinct().Count());
                        Assert.All(order, orb => Assert.Contains(orb, RingData.Positions));
                        Assert.Equal(RingData.Middle, order[2]);
                        // 連續兩個月環之間走得到：最遠是角落到角落 20，有 5 秒。
                        for (var i = 1; i < order.Length; i++)
                            Assert.True(Vector2.Distance(order[i - 1], order[i]) <= 20.1f);
                    }
        }

        [Fact]
        public void Standing_next_to_an_orb_is_safe_from_its_ring_only()
        {
            foreach (var orb in RingData.Positions)
            {
                Assert.True(ArenaData.Contains(orb, 3));
                Assert.False(RingData.InRing(orb, orb + new Vector2(RingData.StandRadius, 0)));
                // 站在別的魂塊旁邊會被打到，所以每個月環都要移動。
                foreach (var other in RingData.Positions.Where(position => position != orb))
                    Assert.True(RingData.InRing(orb, other));
            }
        }

        [Fact]
        public void Orb_rows_match_the_grasp_rows()
        {
            Assert.Equal(0, RingData.RowOf(RingData.NorthEast));
            Assert.Equal(1, RingData.RowOf(RingData.Middle));
            Assert.Equal(2, RingData.RowOf(RingData.SouthWest));
            foreach (var orb in RingData.Positions)
                Assert.True(GraspData.InRow(RingData.RowOf(orb), orb));
        }

        [Fact]
        public void Waiting_spot_is_outside_the_middle_row_and_close_enough_to_reach_the_middle_orb()
        {
            foreach (var corner in RingData.Positions.Where(position => position != RingData.Middle))
            {
                var wait = RingData.WaitOutsideMiddleRow(corner, RingData.Middle);
                Assert.False(GraspData.InRow(1, wait));
                Assert.True(Math.Abs(wait.Y - 100) > GraspData.Width / 2 + 1);
                Assert.True(ArenaData.Contains(wait, 1));
                // 和角落在同一側。
                Assert.Equal(corner.Y < 100, wait.Y < 100);
                Assert.Equal(corner.X < 100, wait.X < 100);
                // 巨手掃完到中間的月環結算約有 2.2 秒；要走進安全區（半徑 6）的距離必須在 2 秒內走得到（每秒約 6）。
                Assert.True(Vector2.Distance(wait, RingData.Middle) - RingData.InnerRadius + 1.5f < 12);
            }
        }

        [Fact]
        public void Four_ring_order_goes_around_once_and_reproduces_the_log()
        {
            // 記錄檔：東北 → 西北 → 西南 → 東南。
            Assert.Equal(new[] { new Vector2(106, 95), new Vector2(94, 95), new Vector2(94, 105), new Vector2(106, 105) }, RingData.FourOrder(0, true));
            for (var start = 0; start < 4; start++)
                foreach (var forward in new[] { true, false })
                {
                    var order = RingData.FourOrder(start, forward);
                    Assert.Equal(4, order.Distinct().Count());
                    // 相鄰兩個魂塊相鄰（距離 10 或 12），不會跳到對角。
                    for (var i = 1; i < 4; i++)
                        Assert.True(Vector2.Distance(order[i - 1], order[i]) <= 12.1f);
                }
        }

        [Fact]
        public void Standing_beside_a_boundary_orb_reproduces_the_logged_dodges()
        {
            // 記錄檔：第 2 個月環（西北，Y 95）結算時巨手正在掃北排與南排，要站在中排；
            // 第 4 個月環（東南，Y 105）結算時巨手剛掃完中排，要站在南排。
            var second = RingData.StandBeside(new Vector2(94, 95), new[] { 0, 2 });
            Assert.Equal(1, RingData.RowOf(second));
            Assert.False(RingData.InRing(new Vector2(94, 95), second));
            var fourth = RingData.StandBeside(new Vector2(106, 105), new[] { 1 });
            Assert.Equal(2, RingData.RowOf(fourth));
            Assert.False(RingData.InRing(new Vector2(106, 105), fourth));
            // 沒有巨手時站靠場地中心的中排。
            foreach (var orb in RingData.FourPositions)
            {
                var spot = RingData.StandBeside(orb, new int[0]);
                Assert.Equal(1, RingData.RowOf(spot));
                Assert.True(Math.Abs(spot.Y - 100) < 5 - 0.8f - 0.5f);
                Assert.False(RingData.InRing(orb, spot + new Vector2(0.8f, 0)));
            }
            // 不在分界線上的魂塊（五個月環的版本）直接站在旁邊。
            Assert.Equal(RingData.NorthEast, RingData.StandBeside(RingData.NorthEast, new[] { 0 }));
        }

        [Fact]
        public void Either_sweep_order_leaves_a_safe_side_at_every_boundary_orb()
        {
            // 第二次青藍環波的巨手只有「北排＋南排」與「中排」兩種，各一次，順序不定。
            // 不論哪一種先來，每個魂塊旁邊都有一邊不在被掃的排裡。
            foreach (var swept in new[] { new[] { 0, 2 }, new[] { 1 } })
                foreach (var orb in RingData.FourPositions)
                {
                    var spot = RingData.StandBeside(orb, swept);
                    Assert.DoesNotContain(RingData.RowOf(spot), swept);
                    Assert.False(RingData.InRing(orb, spot + new Vector2(0.8f, 0)));
                    Assert.True(GraspData.InRow(RingData.RowOf(spot), spot));
                    // 離被掃的那一排的邊界至少 1.5。
                    Assert.True(Math.Abs(spot.Y - orb.Y) >= 1.5f);
                }
        }

        [Fact]
        public void Second_ring_wave_sweeps_match_the_log()
        {
            // 記錄檔（青藍環波讀條 539.22）：月環 553.31、558.27、563.27、568.28；兩隻巨手 557.82 到 558.49，一隻巨手 567.43 到 568.10。
            var firstFrom = NecronSchedule.Grasp3 - NecronSchedule.RingWave2 + GraspData.DragAt;
            var firstTo = NecronSchedule.Grasp3 - NecronSchedule.RingWave2 + GraspData.SecondAt;
            var secondFrom = NecronSchedule.Grasp4 - NecronSchedule.RingWave2 + GraspData.DragAt;
            var secondTo = NecronSchedule.Grasp4 - NecronSchedule.RingWave2 + GraspData.SecondAt;
            Assert.InRange(firstFrom, 557.82 - 539.22 - 0.06, 557.82 - 539.22 + 0.06);
            Assert.InRange(secondTo, 568.10 - 539.22 - 0.06, 568.10 - 539.22 + 0.06);
            // 第一次橫掃落在第 2 個月環前後 5 秒到後 1 秒的範圍內，第二次落在第 4 個的範圍內，所以站位會避開。
            Assert.True(firstTo > RingData.RingAt(1) - 5 && firstFrom < RingData.RingAt(1) + 1);
            Assert.True(secondTo > RingData.RingAt(3) - 5 && secondFrom < RingData.RingAt(3) + 1);
            // 第二次橫掃不影響第 2 個月環。
            Assert.False(secondTo > RingData.RingAt(1) - 5 && secondFrom < RingData.RingAt(1) + 1);
        }

        [Fact]
        public void Later_sweep_does_not_change_the_safe_side_of_the_second_ring()
        {
            // 繁中服分支。只把當前月環附近的危險排傳給站位計算，避免混入下一次巨手。
            var first = NecronSchedule.Grasp3 - NecronSchedule.RingWave2;
            var second = NecronSchedule.Grasp4 - NecronSchedule.RingWave2;
            var sweeps = new[]
            {
                new RingSweep { Rows = new[] { 0, 2 }, From = first + GraspData.DragAt, To = first + GraspData.SecondAt },
                new RingSweep { Rows = new[] { 1 }, From = second + GraspData.DragAt, To = second + GraspData.SecondAt }
            };
            foreach (int index in new[] { 1, 3 })
            {
                double at = RingData.RingAt(index);
                var sweep = Assert.Single(sweeps, s => s.To > at - 5 && s.From < at + 1);
                foreach (var orb in RingData.FourPositions)
                {
                    var safe = RingData.StandBeside(orb, sweep.Rows);
                    Assert.Equal(index == 1, RingData.RowOf(safe) == 1);
                    Assert.False(RingData.InRing(orb, safe));
                }
            }
        }

        [Fact]
        public void Sweep_falls_between_the_second_and_third_rings()
        {
            // 攻略：巨手的判定在第 2 與第 3 個月環之間。
            var sweepStart = NecronSchedule.Grasp2 - NecronSchedule.RingWave1 + GraspData.DragAt;
            var sweepEnd = NecronSchedule.Grasp2 - NecronSchedule.RingWave1 + GraspData.SecondAt;
            Assert.True(RingData.RingAt(1) < sweepStart);
            Assert.True(sweepEnd < RingData.RingAt(2));
            // 青藍之魂在第 3 個月環前開始讀條；二重／四重波在第 5 個月環結算後才讀條。
            Assert.True(NecronSchedule.SoulReaping3 - NecronSchedule.RingWave1 < RingData.RingAt(2));
            Assert.True(NecronSchedule.Blight3 - NecronSchedule.RingWave1 > RingData.RingAt(4));
        }
    }
}
