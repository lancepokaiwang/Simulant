using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>重播開始的排隊（繁中服分支新增，重播跳轉）：恢復場地期間又按播放或跳轉時，只有最後一次生效。</summary>
    public class ReplayStartQueueTests
    {
        [Fact]
        public void TryBegin_WhenIdle_OwnsTheStart()
        {
            var queue = new ReplayStartQueue<string>();
            Assert.True(queue.TryBegin("a"));
            Assert.True(queue.IsBusy);
        }

        [Fact]
        public void TryBegin_WhileStarting_QueuesInsteadOfStarting()
        {
            var queue = new ReplayStartQueue<string>();
            queue.TryBegin("a");
            Assert.False(queue.TryBegin("b"));
        }

        [Fact]
        public void TakePending_ReturnsOnlyTheLatestOnce()
        {
            var queue = new ReplayStartQueue<string>();
            queue.TryBegin("a");
            queue.TryBegin("b");
            queue.TryBegin("c");
            Assert.True(queue.TakePending(out var latest));
            Assert.Equal("c", latest);
            Assert.False(queue.TakePending(out _));
        }

        [Fact]
        public void End_AllowsTheNextStartAndDropsNothingPending()
        {
            var queue = new ReplayStartQueue<string>();
            queue.TryBegin("a");
            queue.End();
            Assert.False(queue.IsBusy);
            Assert.False(queue.TakePending(out _));
            Assert.True(queue.TryBegin("b"));
        }
    }
}
