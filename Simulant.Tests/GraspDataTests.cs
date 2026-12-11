using Simulant.Content.NecronEx.Data;
using System;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class GraspDataTests
    {
        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(GraspData.AppearAt < 0);
            Assert.True(GraspData.CastEffectAt < GraspData.DragCastAt);
            Assert.Equal(GraspData.DragAt, GraspData.DragCastAt + GraspData.DragCastShown + 0.29, 2);
            Assert.Equal(GraspData.SecondAt, GraspData.DragCastAt + GraspData.SecondCastShown + 0.26, 2);
        }

        [Fact]
        public void Three_rows_cover_the_arena_exactly()
        {
            Assert.Equal(ArenaData.MinY, GraspData.RowY[0] - GraspData.Width / 2);
            Assert.Equal(ArenaData.MaxY, GraspData.RowY[2] + GraspData.Width / 2);
            Assert.Equal(GraspData.Length, ArenaData.MaxX - ArenaData.MinX);
            Assert.Equal(ArenaData.MinX, GraspData.WestX);
            Assert.Equal(ArenaData.MaxX, GraspData.EastX);
        }

        [Fact]
        public void Hands_face_into_the_arena()
        {
            // 面向的 X 分量為 sin(heading)：東緣的巨手朝西，西緣的朝東。
            Assert.True(Math.Sin(GraspData.HandHeading(true)) < -0.99);
            Assert.True(Math.Sin(GraspData.HandHeading(false)) > 0.99);
        }

        [Theory]
        [InlineData(new[] { 1, 2 }, 0)]
        [InlineData(new[] { 0, 2 }, 1)]
        [InlineData(new[] { 0, 1 }, 2)]
        [InlineData(new[] { 0 }, 1)]
        [InlineData(new[] { 1 }, 0)]
        [InlineData(new[] { 2 }, 1)]
        public void Safe_row_has_no_hand(int[] danger, int expected)
        {
            Assert.Equal(expected, GraspData.SafeRow(danger));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void Row_positions_stay_in_the_row_apart_from_each_other_and_split_by_group(int row)
        {
            var positions = Enumerable.Range(0, 8).Select(slot => GraspData.RowPosition(slot, row)).ToArray();
            for (var a = 0; a < 8; a++)
            {
                // 含取點半徑仍在這一排、也在場地內。
                Assert.True(Math.Abs(positions[a].Y - GraspData.RowY[row]) + GraspData.SpotRadius < GraspData.Width / 2 - 1);
                Assert.True(ArenaData.Contains(positions[a], 1));
                Assert.Equal(a % 2 == 0, positions[a].X < 100);
                // 引導之翼的小圈半徑 3：兩人距離要大於 3 加上雙方的取點半徑。
                for (var b = a + 1; b < 8; b++)
                    Assert.True(Vector2.Distance(positions[a], positions[b]) > EndsEmbraceData.DropRadius + 2 * EndsEmbraceData.DropSpotRadius + 0.5f,
                        $"位置 {a} 與 {b} 太近");
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void Each_member_baiting_in_the_middle_is_nearest_to_a_hand_on_their_own_line(int row)
        {
            var hands = Enumerable.Range(0, 8).Select(slot => GraspData.RowPosition(slot, row)).ToArray();
            var baits = Enumerable.Range(0, 8).Select(slot => GraspData.BaitPosition(slot, hands[slot])).ToArray();
            for (var hand = 0; hand < 8; hand++)
            {
                // 兩翼只有中間安全，引導時要站在中間直條裡。
                Assert.InRange(baits[hand].X, 95, 105);
                var nearest = Enumerable.Range(0, 8).OrderBy(slot => Vector2.Distance(baits[slot], hands[hand])).First();
                // 最近的人和這隻觸手在同一列，直線才會沿著這一排橫向打。
                Assert.True(Math.Abs(baits[nearest].Y - hands[hand].Y) < 0.6f, $"觸手 {hand} 最近的人不在同一列");
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void Leaving_the_row_clears_every_horizontal_line(int row)
        {
            var hands = Enumerable.Range(0, 8).Select(slot => GraspData.RowPosition(slot, row)).ToArray();
            for (var slot = 0; slot < 8; slot++)
            {
                var y = GraspData.LeaveRowY(slot, row);
                Assert.InRange(y, ArenaData.MinY + 1, ArenaData.MaxY - 1);
                foreach (var hand in hands)
                    Assert.True(Math.Abs(y - hand.Y) > EndsEmbraceData.LineWidth / 2 + 1.5f, $"位置 {slot} 離開後仍在觸手直線的範圍內");
            }
        }

        [Fact]
        public void Combo_timing_matches_the_log()
        {
            // 拖入第二段在引導之翼放觸手之前結算；觸手直線在暗黑死腕的兩翼之前結算。
            Assert.True(NecronSchedule.Grasp1 + GraspData.SecondAt < NecronSchedule.EndsEmbrace2 + EndsEmbraceData.DropAt);
            Assert.True(NecronSchedule.EndsEmbrace2 + EndsEmbraceData.LinesAt < NecronSchedule.ColdGrip2 + ColdGripData.WingsAt);
            // 暗黑死腕的走位（讀條後 1.5 秒）在觸手鎖定方向之後才開始。
            Assert.True(NecronSchedule.ColdGrip2 + 1.5 > NecronSchedule.EndsEmbrace2 + EndsEmbraceData.LinesCastAt);
        }
    }
}
