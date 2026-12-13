using Simulant.Simulation.Timeline;
using System.Threading;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>排程器暫停（模擬重播用，繁中服分支新增）：暫停時時鐘不前進、沒有節點執行。</summary>
    public class SimSchedulerPauseTests
    {
        [Fact]
        public void Pause_freezes_the_clock()
        {
            using (var scheduler = new SimScheduler())
            {
                scheduler.Start();
                Thread.Sleep(30);
                scheduler.Pause();
                Assert.True(scheduler.IsPaused);
                var before = scheduler.ElapsedSeconds;
                Thread.Sleep(150);
                Assert.True(scheduler.ElapsedSeconds - before < 0.02);
            }
        }

        [Fact]
        public void No_node_runs_while_paused()
        {
            using (var scheduler = new SimScheduler())
            using (var ran = new ManualResetEventSlim())
            {
                scheduler.Start();
                scheduler.Pause();
                scheduler.ScheduleAfter(0.05, ran.Set, "測試節點");
                Assert.False(ran.Wait(200));
                scheduler.Resume();
                Assert.False(scheduler.IsPaused);
                Assert.True(ran.Wait(1000));
            }
        }

        [Fact]
        public void Node_time_continues_from_the_paused_clock()
        {
            using (var scheduler = new SimScheduler())
            using (var ran = new ManualResetEventSlim())
            {
                double ranAt = 0;
                scheduler.Schedule(0.2, () =>
                {
                    ranAt = scheduler.ElapsedSeconds;
                    ran.Set();
                }, "測試節點");
                scheduler.Start();
                Thread.Sleep(50);
                scheduler.Pause();
                var pausedAt = scheduler.ElapsedSeconds;
                Thread.Sleep(300);
                Assert.False(ran.IsSet);
                scheduler.Resume();
                Assert.True(ran.Wait(1000));
                // 節點仍在時鐘 0.2 秒時執行；暫停的 300 毫秒不算在時鐘裡。
                Assert.InRange(ranAt, 0.2, 0.3);
                Assert.True(pausedAt < 0.2);
            }
        }

        [Fact]
        public void Resume_after_cancel_does_nothing()
        {
            using (var scheduler = new SimScheduler())
            {
                scheduler.Start();
                scheduler.Pause();
                scheduler.Cancel();
                scheduler.Resume();
                var before = scheduler.ElapsedSeconds;
                Thread.Sleep(80);
                Assert.Equal(before, scheduler.ElapsedSeconds);
                Assert.False(scheduler.IsRunning);
            }
        }
    }
}
