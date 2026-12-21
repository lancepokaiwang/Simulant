using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayTimeMapTests
    {
        private static AnchorEntry Anchor(string key, int occ, double origin)
            => new AnchorEntry { T = origin, SegmentKey = key, Occurrence = occ, Origin = origin };

        [Fact]
        public void Offset_starts_at_the_initial_offset()
        {
            var map = new ReplayTimeMap(new[] { Anchor("P1", 0, 2) }, initialOffset: -300);
            Assert.Equal(-300, map.Offset);
            Assert.False(map.Aligned);
            Assert.Equal(310, map.ToRecorded(10), 6);
        }

        [Fact]
        public void First_anchor_aligns_live_and_recorded_origins()
        {
            var map = new ReplayTimeMap(new[] { Anchor("P1", 0, 2) });
            Assert.True(map.OnLiveAnchor("P1", 0, 2.5));
            Assert.True(map.Aligned);
            Assert.Equal(0.5, map.Offset, 6);
            Assert.Equal(9.5, map.ToRecorded(10), 6);
        }

        [Fact]
        public void Second_setting_of_the_same_segment_matches_the_second_recorded_anchor()
        {
            var map = new ReplayTimeMap(new[] { Anchor("N", 0, 2), Anchor("N", 0, 40) });
            Assert.True(map.OnLiveAnchor("N", 0, 2.2));
            Assert.Equal(0.2, map.Offset, 6);
            Assert.True(map.OnLiveAnchor("N", 0, 41));
            Assert.Equal(1, map.Offset, 6);
        }

        [Fact]
        public void Different_occurrences_are_counted_separately()
        {
            var map = new ReplayTimeMap(new[] { Anchor("P5-1", 0, 100), Anchor("P5-1", 1, 200) });
            Assert.True(map.OnLiveAnchor("P5-1", 1, 210));
            Assert.Equal(10, map.Offset, 6);
        }

        [Fact]
        public void Unrecorded_anchor_keeps_the_offset()
        {
            var map = new ReplayTimeMap(new[] { Anchor("P1", 0, 2) });
            map.OnLiveAnchor("P1", 0, 3);
            Assert.False(map.OnLiveAnchor("P2", 0, 50));
            Assert.False(map.OnLiveAnchor("P1", 0, 60));
            Assert.Equal(1, map.Offset, 6);
        }

        // 極 永恆黑暗殲滅戰依輸出扣血：清完小怪後段落重設零點，紀錄裡有兩個錨點；從後半段接續時重播只設一次，要對上重設後的那個。
        [Fact]
        public void LastOnly_maps_first_live_anchor_to_last_recorded_anchor()
        {
            var map = new ReplayTimeMap(new[] { Anchor("Part", 0, 200), Anchor("Part", 0, 225) }, lastAnchorsOnly: true);
            Assert.True(map.OnLiveAnchor("Part", 0, 230));
            Assert.Equal(5, map.Offset, 6);
            Assert.False(map.OnLiveAnchor("Part", 0, 240));
        }
    }
}
