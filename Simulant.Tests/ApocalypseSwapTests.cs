using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class ApocalypseSwapTests
    {
        [Fact]
        public void Counterclockwise_mt_stays_east_and_d2_inherits_st_northeast()
        {
            // 19:08，TH 組東北，ST 和 D2 交換，MT 在內左。
            var owners = new int[8];
            ApocalypseData.AssignSingleGroup(new[] { 0, 1, 0, 0, 1, 0, 1, 1 }, owners);
            Assert.Equal(1, owners[5]);
            Assert.Equal(6, ApocalypseData.FireDirection(7, -1, ApocalypseData.Seat(owners[0], false, false), true));
            Assert.Equal(7, ApocalypseData.FireDirection(7, -1, ApocalypseData.Seat(owners[5], false, false), true));
        }

        [Fact]
        public void Fire_keeps_left_clockwise_of_right_for_all_markers()
        {
            foreach (int dir in Enumerable.Range(0, 8))
            foreach (int turn in new[] { -1, 1 })
            {
                int left = ApocalypseData.FireDirection(dir, turn, 0, true);
                int right = ApocalypseData.FireDirection(dir, turn, 1, true);
                Assert.Equal((left + 1) % 8, right);
                Assert.Contains(dir, new[] { left, right });
                foreach (int seat in Enumerable.Range(0, 4))
                {
                    int oldDir = seat == 1 ? (dir + turn + 8) % 8 : dir;
                    Assert.Equal(oldDir, ApocalypseData.FireDirection(dir, turn, seat, false));
                    if (seat >= 2) Assert.Equal(dir, ApocalypseData.FireDirection(dir, turn, seat, true));
                }
            }
        }

        [Fact]
        public void Mt_inherits_d1_and_d2_keeps_inner_right_through_fire()
        {
            var groups = ApocalypseData.Groups(new[] { 1, 1, 2, 0, 3, 2, 3, 0 }, ApocalypseData.TcSwapPriority);
            var owners = new int[8];
            ApocalypseData.AssignSingleGroup(groups, owners);
            var spread = owners.Select(i => ApocalypseData.Seat(i, false, false)).ToArray();

            // D2（玩家）未換組。MT 接手 D1 的內左，D2 保持內右。
            Assert.Equal(new[] { 4, 1, 2, 3, 0, 5, 6, 7 }, owners);
            Assert.Equal(new[] { 0, 1, 2, 3, 0, 1, 2, 3 }, spread);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void Every_four_four_split_reserves_all_non_swapping_players(bool inner, bool outer)
        {
            var slots = Enumerable.Range(0, 8).ToArray();
            var count = 0;
            foreach (var mask in Enumerable.Range(0, 256))
            {
                var groups = slots.Select(i => (mask >> i) & 1).ToArray();
                if (groups.Sum() != 4) continue;
                count++;
                var owners = new int[8];
                ApocalypseData.AssignSingleGroup(groups, owners);
                var spread = owners.Select(i => ApocalypseData.Seat(i, inner, outer)).ToArray();

                Assert.Equal(slots, owners.OrderBy(x => x));
                Assert.Equal(slots, slots.Select(i => groups[i] * 4 + spread[i]).OrderBy(x => x));
                foreach (var self in slots)
                {
                    Assert.Equal(groups[self], owners[self] / 4);
                    Assert.Equal(self, owners[owners[self]]);
                    if (groups[self] == self / 4)
                        Assert.Equal(self, owners[self]);
                }
                foreach (int i in slots)
                {
                    int inherited = owners[i] % 4;
                    bool flip = inherited < 2 ? inner : outer;
                    Assert.Equal(flip ? inherited ^ 1 : inherited, spread[i]);
                }
            }
            Assert.Equal(70, count);
        }
    }
}
