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
