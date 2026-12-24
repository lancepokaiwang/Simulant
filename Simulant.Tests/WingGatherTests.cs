using System;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    public class WingGatherTests
    {
        private static readonly Vector2 Center = new Vector2(100, 100);

        [Fact]
        public void P2_chain_merges_and_reaches_next_phase()
        {
            var e = WingGather.Episodes(new[] { 81.79, 81.79, 257.88, 261.66, 264.63 }, true, 267.59);
            Assert.Equal(2, e.Count);
            Assert.Equal((81.79, 82.79), (e[0].Open, Math.Round(e[0].Close, 2)));
            Assert.Equal((257.88, 267.59), (e[1].Open, e[1].Close));
        }

        [Fact]
        public void P3_chain()
        {
            var e = WingGather.Episodes(new[] { 6.22, 0, 0.22, 3.20 });
            Assert.Single(e);
            Assert.Equal(0, e[0].Open);
            Assert.Equal(7.22, e[0].Close, 2);
        }

        [Fact]
        public void Empty_is_empty() => Assert.Empty(WingGather.Episodes(new double[0]));

        [Fact]
        public void Empty_that_continues_is_still_empty() => Assert.Empty(WingGather.Episodes(new double[0], true, 2));

        [Fact]
        public void Gap_longer_than_merge_gap_splits()
        {
            var e = WingGather.Episodes(new[] { 0.0, 4.0, 8.01 });
            Assert.Equal(2, e.Count);
            Assert.Equal((0.0, 5.0), (e[0].Open, e[0].Close));
            Assert.Equal(8.01, e[1].Open);
        }

        [Fact]
        public void Continues_does_not_extend_a_stale_last_episode()
        {
            var e = WingGather.Episodes(new[] { 10.0 }, true, 14.01);
            Assert.Equal((10.0, 11.0), (e[0].Open, e[0].Close));
        }

        [Fact]
        public void All_spots_are_covered_and_apart()
        {
            for (var count = 1; count <= 7; count++)
                foreach (var h in new[] { 0.0, 1.3, Math.PI })
                {
                    var s = Enumerable.Range(0, count).Select(i => WingGather.Spot(i, count, Center, h)).ToArray();
                    var behind = new Vector2(-(float)Math.Sin(h), -(float)Math.Cos(h));
                    Assert.All(s, p =>
                    {
                        Assert.True(WingGather.Covers(p, Center, h, 8));
                        var distance = Vector2.Distance(p, Center);
                        Assert.InRange(distance, 2, 5);
                        Assert.True(Vector2.Dot((p - Center) / distance, behind) >= Math.Cos(40 * Math.PI / 180));
                    });
                    for (var i = 0; i < count; i++)
                        for (var j = 0; j < i; j++)
                            Assert.True(Vector2.Distance(s[i], s[j]) >= 1, $"{count} 人時第 {j}、{i} 個點太近");
                }
        }

        [Fact] // 面南，人在南
        public void Front_is_not_covered() => Assert.False(WingGather.Covers(Center + new Vector2(0, 3), Center, 0, 8));

        [Fact] // 面南，背後是北；120 度＝正後方左右各 60 度
        public void Cone_is_120_degrees_behind_and_ends_at_range()
        {
            Vector2 At(double degrees, double length) => Center + new Vector2(
                (float)(length * Math.Sin(degrees * Math.PI / 180)), (float)(length * Math.Cos(degrees * Math.PI / 180)));

            Assert.True(WingGather.Covers(At(180 - 59, 3), Center, 0, 8));
            Assert.False(WingGather.Covers(At(180 - 61, 3), Center, 0, 8));
            Assert.True(WingGather.Covers(At(180, 7.9), Center, 0, 8));
            Assert.False(WingGather.Covers(At(180, 8.1), Center, 0, 8));
        }

        [Fact]
        public void Member_on_the_paladin_is_covered() => Assert.True(WingGather.Covers(Center, Center, 1.3, 8));
    }
}
