using System;
using System.Linq;
using System.Numerics;
using Xunit;
using M10 = Simulant.Content.M10S.M10SPrototypeData;
using M12 = Simulant.Content.M12S.M12SPrototypeData;

namespace Simulant.Tests
{
    /// <summary>繁中服分支：登天鬥祭場零式試作的站位與範圍（離線能算的部分）。</summary>
    public class HeavyweightPrototypeTests
    {
        private static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();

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
