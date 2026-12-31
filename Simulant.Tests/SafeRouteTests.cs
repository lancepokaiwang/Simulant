using Simulant.Simulation.Runtime;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>繞開地上危險區的路線：純計算，不依賴遊戲。</summary>
    public class SafeRouteTests
    {
        private static SafeRoute Circle(float radius, int weight = SafeRoute.Danger)
            => new SafeRoute(position => position.Length() <= radius ? weight : SafeRoute.Safe);

        [Fact]
        public void Clear_line_needs_no_waypoint()
            => Assert.Empty(Circle(3).Plan(new Vector2(-10, 5), new Vector2(10, 5)));

        /// <summary>扇形火的尖端很窄，兩個安全的格子之間也可能切過去；數字取自離線檢查失誤的那一場。</summary>
        [Fact]
        public void Route_does_not_cut_the_tip_of_a_cone()
        {
            bool Fire(Vector2 p) => p.X < 100 && System.Math.Abs(p.Y - 100) <= (100 - p.X) * 0.41421356f;
            var route = new SafeRoute(p => Fire(p) || Fire(p + new Vector2(0.5f, 0)) || Fire(p - new Vector2(0.5f, 0)) ||
                Fire(p + new Vector2(0, 0.5f)) || Fire(p - new Vector2(0, 0.5f)) ? SafeRoute.Danger : SafeRoute.Safe);
            Vector2 from = new Vector2(101.3961f, 94.77374f), to = new Vector2(96.30706f, 106.8063f);
            var points = new[] { from }.Concat(route.Plan(from, to)).Concat(new[] { to }).ToArray();
            for (var i = 1; i < points.Length; i++)
                Assert.True(route.Exposure(points[i - 1], points[i]) <= 0.01, $"第 {i} 段穿過火：{string.Join(" ", points)}");
        }

        [Fact]
        public void Route_goes_around_the_fire()
        {
            var route = Circle(3);
            Vector2 from = new Vector2(-10, 0), to = new Vector2(10, 0);
            var points = new[] { from }.Concat(route.Plan(from, to)).Concat(new[] { to }).ToArray();
            Assert.True(points.Length > 2);
            for (var i = 1; i < points.Length; i++)
                Assert.True(route.Exposure(points[i - 1], points[i]) <= 0.01, $"第 {i} 段穿過火");
            Assert.True(points.Skip(1).Zip(points, Vector2.Distance).Sum() < 24, "繞太遠");
        }

        [Fact]
        public void Starting_inside_leaves_by_the_short_side()
        {
            var points = Circle(4).Plan(new Vector2(3, 0), new Vector2(-10, 0));
            Assert.NotEmpty(points);
            Assert.All(points, point => Assert.True(point.Length() > 3.5f));
        }

        [Fact]
        public void Refuge_is_the_nearest_safe_spot_or_nothing()
        {
            var spot = Circle(4).Refuge(new Vector2(3, 0));
            Assert.True(spot.HasValue && Vector2.Distance(spot.Value, new Vector2(3, 0)) <= 1.6f);
            Assert.Null(Circle(30).Refuge(Vector2.Zero));
        }
    }
}
