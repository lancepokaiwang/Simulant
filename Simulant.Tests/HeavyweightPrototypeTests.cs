using System;
using System.Linq;
using System.Numerics;
using Xunit;
using M9 = Simulant.Content.M9S.M9SPrototypeData;
using M10 = Simulant.Content.M10S.M10SPrototypeData;
using M12 = Simulant.Content.M12S.M12SPrototypeData;

namespace Simulant.Tests
{
    /// <summary>繁中服分支：登天鬥祭場零式試作的站位與範圍（離線能算的部分）。</summary>
    public class HeavyweightPrototypeTests
    {
        private static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Half_moon_hits_both_sides_and_everyone_stands_opposite(bool leftFirst)
        {
            foreach (var first in new[] { true, false })
            {
                var heading = M9.HalfMoonHeading(leftFirst, first);
                var facing = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
                foreach (var slot in Slots)
                {
                    var position = M9.HalfMoonSafe(slot, leftFirst, first);
                    // 走位容許 0.6 公尺的誤差。
                    Assert.True(Vector2.Dot(position - M9.Center, facing) < -0.6f);
                    Assert.True(M9.Contains(position, narrow: true, margin: 0.6f));
                }
            }
            Assert.NotEqual(M9.HalfMoonHeading(leftFirst, true), M9.HalfMoonHeading(leftFirst, false));
        }

        [Fact]
        public void Half_moon_ids_follow_the_first_side()
        {
            Assert.Equal(45943u, M9.HalfMoonId(true, true));
            Assert.Equal(45944u, M9.HalfMoonId(true, false));
            Assert.Equal(45947u, M9.HalfMoonId(false, true));
            Assert.Equal(45948u, M9.HalfMoonId(false, false));
        }

        [Fact]
        public void Narrow_arena_only_removes_the_east_and_west_sides()
        {
            Assert.True(M9.Contains(new Vector2(115, 100), narrow: false));
            Assert.False(M9.Contains(new Vector2(115, 100), narrow: true));
            Assert.True(M9.Contains(new Vector2(100, 118), narrow: true));
            Assert.All(Slots, slot => Assert.True(M9.Contains(M9.Narrow(slot), narrow: true, margin: 1.5f)));
        }

        [Fact]
        public void Each_tank_buster_hits_only_its_target()
        {
            foreach (var tank in new[] { 0, 1 })
                foreach (var slot in Slots.Where(slot => slot != tank))
                    // 6 公尺圓形，兩人的走位誤差各 1.2 公尺。
                    Assert.True(Vector2.Distance(M9.Buster(tank), M9.Buster(slot)) > 6 + 2.4f);
        }

        [Fact]
        public void Only_the_tanks_share_hot_impact()
        {
            var target = M10.Stack(0);
            Assert.True(Vector2.Distance(target, M10.Stack(1)) + 2 < 6);
            foreach (var slot in Slots.Skip(2))
                Assert.True(Vector2.Distance(target, M10.Stack(slot)) - 2 > 6);
        }

        [Fact]
        public void Both_bosses_get_a_full_light_party()
            => Assert.Equal(new[] { 0, 2, 4, 6 }, Slots.Where(M10.IsRedGroup));

        [Fact]
        public void Shadow_splashes_do_not_overlap_or_reach_the_safe_spot()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var position = M12.Record(slot);
                var next = M12.Record((slot + 1) % 8);
                Assert.True(Vector2.Distance(position, next) > 2 * M12.SplashRadius);
                // 安全位置中心在場中南 4 公尺、誤差 2 公尺。
                Assert.True(Vector2.Distance(position, M12.Safe) - 2 - 0.3f > M12.SplashRadius);
            }
        }
    }
}
