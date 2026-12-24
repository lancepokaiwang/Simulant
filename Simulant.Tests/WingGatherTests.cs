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

        [Fact] // 優先順序：拿首領一仇 ＞ 機制走位、停手 ＞ 集合
        public void Mechanics_outrank_gathering()
        {
            Assert.Equal(WingGatherStep.Leave, WingGather.NextStep(holdsBoss: true, busy: false, offSpot: true));
            Assert.Equal(WingGatherStep.Leave, WingGather.NextStep(holdsBoss: true, busy: true, offSpot: true));
            Assert.Equal(WingGatherStep.Wait, WingGather.NextStep(holdsBoss: false, busy: true, offSpot: true));
            Assert.Equal(WingGatherStep.Go, WingGather.NextStep(holdsBoss: false, busy: false, offSpot: true));
            Assert.Equal(WingGatherStep.Wait, WingGather.NextStep(holdsBoss: false, busy: false, offSpot: false));
        }

        [Fact]
        public void Small_turns_do_not_move_members_but_large_ones_do()
        {
            for (var index = 0; index < 7; index++)
            {
                var standing = WingGather.Spot(index, 7, Center, 0);
                bool Off(double heading) => WingGather.OffSpot(standing, WingGather.Spot(index, 7, Center, heading), Center, heading);
                Assert.False(Off(0));
                Assert.False(Off(0.15));
                Assert.False(Off(-0.15));
                Assert.True(Off(Math.PI / 2));
                Assert.True(Off(Math.PI));
            }
        }

        [Fact] // 離集合點不到 1.5 米，但已經在範圍外
        public void Uncovered_member_moves_even_when_close_to_the_spot()
        {
            var spot = WingGather.Spot(0, 7, Center, 0);
            var beside = Center + new Vector2(spot.X < Center.X ? -2.5f : 2.5f, -1.2f);
            Assert.True(Vector2.Distance(beside, spot) < WingGather.SpotSlack);
            Assert.True(WingGather.OffSpot(beside, spot, Center, 0));
        }

        [Fact]
        public void Paladin_moving_more_than_the_slack_moves_members()
        {
            var standing = WingGather.Spot(1, 7, Center, 0);
            var near = Center + new Vector2(0, 1);
            var far = Center + new Vector2(0, 2);
            Assert.False(WingGather.OffSpot(standing, WingGather.Spot(1, 7, near, 0), near, 0));
            Assert.True(WingGather.OffSpot(standing, WingGather.Spot(1, 7, far, 0), far, 0));
        }

        [Fact]
        public void Spot_moves_in_towards_the_paladin_at_the_arena_edge()
        {
            // 騎士面南、背後（北邊）2 米就是場邊。
            bool Inside(Vector2 point) => point.Y >= Center.Y - 2;
            for (var index = 0; index < 7; index++)
            {
                Assert.True(WingGather.TrySpot(index, 7, Center, 0, Inside, out var spot));
                Assert.True(Inside(spot));
                Assert.True(WingGather.Covers(spot, Center, 0, 8));
            }

            Assert.True(WingGather.TrySpot(2, 7, Center, 0, _ => true, out var normal));
            Assert.Equal(WingGather.Spot(2, 7, Center, 0), normal);
            Assert.False(WingGather.TrySpot(2, 7, Center, 0, _ => false, out _));
        }

        [Theory]
        [InlineData(true, false, false, true, true)]    // 該出發去機制站位
        [InlineData(true, false, false, false, false)]  // 還不用出發，或已經站在機制站位上
        [InlineData(true, true, false, true, false)]    // 閒晃、回近戰、集合的走位
        [InlineData(true, false, true, true, false)]    // 機制前先回近戰的停留點
        [InlineData(false, false, false, true, false)]  // 提前集合，翅膀還沒開
        public void Only_a_due_mechanic_move_closes_the_wings(bool open, bool optionalMove, bool staging, bool mustRun, bool closes)
            => Assert.Equal(closes, WingGather.ClosesForMechanic(open, optionalMove, staging, mustRun));

        [Fact]
        public void Closing_wings_releases_only_their_own_hold()
        {
            var hold = new WingHold();
            object first = new object(), second = new object();
            Assert.False(hold.Active);

            hold.Open(first);
            Assert.True(hold.Active);
            hold.Close(first);
            Assert.False(hold.Active);

            hold.Open(first);
            hold.Open(second);
            hold.Close(first);  // 較早那一次晚收，不能解除後來開的
            Assert.True(hold.Active);
            hold.Close(second);
            Assert.False(hold.Active);
        }

        [Fact]
        public void Renewing_never_closes_open_wings()
        {
            Assert.Equal(10, WingGather.RenewedOpenAt(10, 12, samePaladin: true));   // 已經開著，或本來就更早開
            Assert.Equal(10, WingGather.RenewedOpenAt(12, 10, samePaladin: true));
            Assert.Equal(12, WingGather.RenewedOpenAt(10, 12, samePaladin: false));
        }
    }
}
