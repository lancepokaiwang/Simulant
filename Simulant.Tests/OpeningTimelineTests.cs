using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Timeline;
using Xunit;

namespace Simulant.Tests
{
    // 只驗證全程開場的純計時規則及受管排程，不觸發聊天、音效或遊戲倒數。
    public class OpeningTimelineTests
    {
        public static IEnumerable<object[]> CountdownOptions()
        {
            for (int seconds = 0; seconds <= 30; seconds++)
                yield return new object[] { seconds };
        }

        [Theory]
        [MemberData(nameof(CountdownOptions))]
        public void FullRunStart_TicksFallStrictlyBetweenAnnouncementAndPull(int seconds)
        {
            double pull = FullRunStart.LeadIn(seconds);
            double announcement = pull - seconds;
            Assert.Equal(seconds < 4 ? 4.0 : seconds, pull);

            // 首句已報過的秒數不再重複。
            var expected = Enumerable.Range(1, 30)
                .Select(offset => pull - offset)
                .Where(at => at > announcement)
                .OrderBy(at => at);
            var actual = OpeningCountdown.Ticks(seconds).Select(remaining => pull - remaining);
            Assert.Equal(expected.ToArray(), actual.ToArray());
        }

        [Fact]
        public void FixedSoundsAndOneSecondCountdown()
        {
            Assert.Equal(10, OpeningCountdown.BoundarySound);
            Assert.Equal(12, OpeningCountdown.TickSound);
            Assert.Empty(OpeningCountdown.Ticks(1));
            Assert.Equal(29, OpeningCountdown.Ticks(30).Count());
        }

        [Fact]
        public void Scheduler_CancelWhilePausedDiscardsOpeningAndAllowsFreshRetry()
        {
            int calls = 0;
            var opening = new SimTimeline().At(0, () => Interlocked.Increment(ref calls));
            using (var first = new SimScheduler())
            {
                first.Pause();
                first.Play(opening);
                first.Start();
                Assert.Equal(1, first.PendingCount);
                Assert.Equal(0.0, first.ElapsedSeconds);
                first.Cancel();
                first.Resume();
                Assert.False(first.IsRunning);
                Assert.Equal(0, first.PendingCount);
                Assert.Throws<InvalidOperationException>(() => first.Start());
            }
            Assert.Equal(0, calls);

            using (var done = new ManualResetEventSlim())
            using (var retry = new SimScheduler())
            {
                retry.Play(opening);
                retry.Schedule(0, done.Set);
                retry.Start();
                Assert.True(done.Wait(TimeSpan.FromSeconds(5)));
                Assert.Equal(1, Volatile.Read(ref calls));
            }
        }

        [Fact]
        public void Scheduler_ChildPhaseUsesParentPlannedTimeAndKeepsEqualTimeOrder()
        {
            var names = new List<string>();
            var planned = new List<double>();
            using (var done = new ManualResetEventSlim())
            using (var scheduler = new SimScheduler())
            {
                scheduler.NodeTrace = (name, due, actual) =>
                {
                    names.Add(name);
                    planned.Add(due);
                };
                var child = new SimTimeline()
                    .At(0, () => { }, "child")
                    .After(0.01, done.Set, "end");
                scheduler.Schedule(0, () => scheduler.Play(child), "parent");
                scheduler.Schedule(0, () => { }, "boundary");
                scheduler.Start();
                Assert.True(done.Wait(TimeSpan.FromSeconds(5)));
            }
            Assert.Equal(new[] { "parent", "boundary", "child", "end" }, names.ToArray());
            Assert.Equal(new[] { 0.0, 0.0, 0.0, 0.01 }, planned.ToArray());
        }
    }
}
