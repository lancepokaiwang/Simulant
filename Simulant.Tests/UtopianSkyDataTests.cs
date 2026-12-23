using Simulant.Content.U7a.Data;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>樂園絕技資料的對照測試與站位規則。數值搬進資料表之前已由使用者實測。</summary>
    public class UtopianSkyDataTests
    {
        [Fact]
        public void Values_match_the_tested_data()
        {
            Assert.Equal(4f, UtopianSkyData.CastDuration);
            // 使用者的 ACT 記錄檔（2026-12-23）：出現 7.10、隱去 12.29。
            Assert.Equal(7.10, UtopianSkyData.ImagesAppearAt, 10);
            Assert.Equal(12.29, UtopianSkyData.ImagesLeaveAt, 10);
            Assert.True(UtopianSkyData.ArmsRaisedAt < UtopianSkyData.ImagesLeaveAt);
            Assert.True(UtopianSkyData.ImagesLeaveAt + UtopianSkyData.ImageLeaveSeconds < UtopianSkyData.LinesAt);
            Assert.Equal(9.2, UtopianSkyData.ArmsRaisedAt, 10);
            Assert.Equal(9.4, UtopianSkyData.BurnMarkAt, 10);
            Assert.Equal(18.3, UtopianSkyData.LinesAt, 10);
            Assert.Equal(19.1, UtopianSkyData.StackSpreadAt, 10);
            Assert.Equal(50f, UtopianSkyData.LineLength);
            Assert.Equal(16f, UtopianSkyData.LineWidth);
            Assert.Equal(20f, UtopianSkyData.ImageRadius);
            Assert.Equal(19f, UtopianSkyData.EdgeRadius);
            Assert.Equal(16f, UtopianSkyData.StackDistance);
            Assert.Equal(38 * System.Math.PI / 180, UtopianSkyData.StInitialOffset, 12);
            Assert.Equal(new[] { 0, 1, 6, 2, 5, 3, 7, 4 }, UtopianSkyData.ClockSpots);
            Assert.Equal(new[]
            {
                new Vector2(19, 0), new Vector2(13.5f, 0), new Vector2(19, 5.5f), new Vector2(19, -5.5f)
            }, UtopianSkyData.SpreadOffsets);
            Assert.Equal(new[] { 0, 2, 4, 6 }, UtopianSkyData.Groups[0]);
            Assert.Equal(new[] { 1, 3, 5, 7 }, UtopianSkyData.Groups[1]);
            Assert.Equal(9f, UtopianSkyData.ImageVisibleRange);
            Assert.Equal(0.25, UtopianSkyData.VisibilityInterval);
        }

        [Fact]
        public void Everyone_gets_a_different_clock_spot()
            => Assert.Equal(Enumerable.Range(0, 8), UtopianSkyData.ClockSpots.OrderBy(spot => spot));

        [Fact]
        public void The_two_groups_cover_the_whole_party_once()
            => Assert.Equal(Enumerable.Range(0, 8), UtopianSkyData.Groups.SelectMany(group => group).OrderBy(slot => slot));

        [Fact]
        public void Each_group_has_one_tank_one_healer_and_two_damage_dealers()
        {
            foreach (var group in UtopianSkyData.Groups)
            {
                Assert.Equal(1, group.Count(slot => slot < 2));
                Assert.Equal(1, group.Count(slot => slot == 2 || slot == 3));
                Assert.Equal(2, group.Count(slot => slot >= 4));
            }
        }

        [Fact]
        public void Group_members_stand_on_opposite_ends_of_the_same_lines()
        {
            // 同一條線兩端的方位相差 4；兩組各佔每條線的一端。
            var first = UtopianSkyData.Groups[0].Select(slot => UtopianSkyData.ClockSpots[slot] % 4).OrderBy(lane => lane);
            var second = UtopianSkyData.Groups[1].Select(slot => UtopianSkyData.ClockSpots[slot] % 4).OrderBy(lane => lane);
            Assert.Equal(Enumerable.Range(0, 4), first);
            Assert.Equal(Enumerable.Range(0, 4), second);
        }

        [Fact]
        public void Events_happen_in_order()
        {
            var times = new[]
            {
                UtopianSkyData.CastDuration, UtopianSkyData.ImagesAppearAt, UtopianSkyData.ArmsRaisedAt,
                UtopianSkyData.BurnMarkAt, UtopianSkyData.LinesAt, UtopianSkyData.StackSpreadAt
            };
            Assert.Equal(times.OrderBy(time => time), times);
        }

        [Fact]
        public void The_boss_resolves_and_vanishes_at_the_fflogs_time()
        {
            Assert.Equal(3.97, UtopianSkyData.ResolveAt, 10);
            Assert.InRange(UtopianSkyData.ResolveAt, UtopianSkyData.CastDuration - 0.3, UtopianSkyData.ImagesAppearAt);
        }
    }
}
