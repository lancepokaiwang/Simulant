using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>重播到目標點自動暫停（繁中服分支新增，重播跳轉）。</summary>
    public class ReplayAutoPauseTests
    {
        [Fact]
        public void AutoPause_FiresOnce()
        {
            var pause = new ReplayAutoPause(60);
            Assert.False(pause.ShouldFire(true, 59.9));
            Assert.True(pause.ShouldFire(true, 60.05));
            Assert.False(pause.ShouldFire(true, 60.15));
        }

        [Fact]
        public void AutoPause_NotBeforeAligned()
        {
            var pause = new ReplayAutoPause(10);
            Assert.False(pause.ShouldFire(false, 50));
            Assert.True(pause.ShouldFire(true, 50));
        }

        [Fact]
        public void AutoPause_NullNeverFires()
        {
            Assert.False(new ReplayAutoPause(null).ShouldFire(true, 1000));
        }
    }
}
