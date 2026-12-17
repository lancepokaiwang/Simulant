using Simulant.Core.Latency;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>判定延遲＝模擬判定延遲（底值）＋網路來回時間，上限 1 秒（繁中服分支，2026-12-17）。</summary>
    public class LatencyMathTests
    {
        [Theory]
        [InlineData(0.35, true, 180, 0.53)]
        [InlineData(0.35, true, 228, 0.578)]
        [InlineData(0.35, false, 180, 0.35)] // 關閉自動
        [InlineData(0, true, 180, 0)]         // 底值 0 表示完全關閉
        [InlineData(0.9, true, 300, 1)]       // 上限 1 秒
        public void Effective_AddsRoundTrip(double baseSeconds, bool auto, int roundTripMs, double expected)
        {
            Assert.Equal(expected, LatencyMath.Effective(baseSeconds, auto, roundTripMs), 6);
        }

        [Fact]
        public void Effective_WithoutRoundTrip_UsesBase()
        {
            Assert.Equal(0.35, LatencyMath.Effective(0.35, true, null), 6);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        [InlineData(1001)]
        public void Effective_IgnoresInvalidRoundTrip(int roundTripMs)
        {
            Assert.Equal(0.35, LatencyMath.Effective(0.35, true, roundTripMs), 6);
            Assert.Null(LatencyMath.Normalize(roundTripMs));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(228)]
        [InlineData(1000)]
        public void Normalize_KeepsValidRoundTrip(int roundTripMs)
        {
            Assert.Equal(roundTripMs, LatencyMath.Normalize(roundTripMs));
        }
    }
}
