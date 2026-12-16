using Simulant.UI;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>浮動視窗進度條的座標換算（繁中服分支新增，重播跳轉）。</summary>
    public class ReplayTimelineGeometryTests
    {
        [Fact]
        public void TimeAt_And_XAt_RoundTrip()
        {
            Assert.Equal(100, ReplayTimelineGeometry.XAt(50, 20, 160, 100));
            Assert.Equal(50, ReplayTimelineGeometry.TimeAt(100, 20, 160, 100), 6);
            Assert.Equal(20, ReplayTimelineGeometry.XAt(0, 20, 160, 100));
            Assert.Equal(180, ReplayTimelineGeometry.XAt(100, 20, 160, 100));
        }

        [Fact]
        public void TimeAt_ClampsOutside()
        {
            Assert.Equal(0, ReplayTimelineGeometry.TimeAt(5, 20, 160, 100), 6);
            Assert.Equal(100, ReplayTimelineGeometry.TimeAt(400, 20, 160, 100), 6);
            Assert.Equal(180, ReplayTimelineGeometry.XAt(250, 20, 160, 100));
            Assert.Equal(20, ReplayTimelineGeometry.XAt(-3, 20, 160, 100));
        }

        [Fact]
        public void ZeroWidthOrEnd_DoesNotDivideByZero()
        {
            Assert.Equal(0, ReplayTimelineGeometry.TimeAt(30, 20, 0, 100), 6);
            Assert.Equal(20, ReplayTimelineGeometry.XAt(30, 20, 160, 0));
        }
    }
}
