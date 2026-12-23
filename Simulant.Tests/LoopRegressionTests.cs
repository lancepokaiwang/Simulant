using System;
using System.Threading;
using Simulant.Simulation.Timeline;
using Simulant.SimReplay;
using Simulant.UI;
using Xunit;

namespace Simulant.Tests
{
    // 直接驅動連續練習的計時邏輯，不需要 WinForms 或遊戲。
    public class LoopRegressionTests
    {
        private static readonly DateTime Start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void Only_final_round_needs_automatic_disposal()
        {
            var loop = new PracticeLoop();
            loop.Begin(2);
            loop.SessionStarted();
            Assert.True(loop.HasNextRound);
            Assert.False(loop.TryAdvance(Start, false, true));
            Assert.True(loop.TryAdvance(Start.AddSeconds(3), false, true));
            loop.SessionStarted();
            Assert.False(loop.HasNextRound);
            Assert.False(loop.TryAdvance(Start.AddSeconds(10), false, true));
        }

        [Fact]
        public void Single_round_never_restarts()
        {
            var loop = new PracticeLoop();
            loop.Begin(1);
            loop.SessionStarted();
            Assert.False(loop.TryAdvance(Start, false, true));
            Assert.False(loop.TryAdvance(Start.AddMinutes(1), false, true));
        }

        [Fact]
        public void Each_completed_session_queues_one_round_and_the_last_stops()
        {
            var loop = new PracticeLoop();
            loop.Begin(3);
            loop.SessionStarted();
            Assert.False(loop.TryAdvance(Start, false, false));
            Assert.False(loop.TryAdvance(Start.AddSeconds(10), true, true));
            Assert.False(loop.TryAdvance(Start.AddSeconds(20), false, true));
            Assert.False(loop.TryAdvance(Start.AddSeconds(22.999), false, true));
            Assert.True(loop.TryAdvance(Start.AddSeconds(23), false, true));
            Assert.Equal(2, loop.Round);
            // 上一輪仍顯示完成、下一輪尚未啟動，不能再次遞增。
            Assert.False(loop.TryAdvance(Start.AddSeconds(24), false, true));
            Assert.False(loop.TryAdvance(Start.AddSeconds(26), true, true));
            Assert.False(loop.TryAdvance(Start.AddSeconds(30), false, true));
            Assert.Equal(2, loop.Round);
            loop.SessionStarted();
            Assert.False(loop.TryAdvance(Start.AddSeconds(32), false, false));
            Assert.False(loop.TryAdvance(Start.AddSeconds(33), false, true));
            Assert.True(loop.TryAdvance(Start.AddSeconds(36), false, true));
            Assert.Equal(3, loop.Round);
            loop.SessionStarted();
            Assert.False(loop.TryAdvance(Start.AddSeconds(39), false, true));
            Assert.False(loop.TryAdvance(Start.AddSeconds(60), false, true));
        }

        [Fact]
        public void Cancel_discards_a_pending_restart_and_new_series_waits_again()
        {
            var loop = new PracticeLoop();
            loop.Begin(8);
            loop.SessionStarted();
            Assert.False(loop.TryAdvance(Start, false, true));
            loop.Cancel();
            Assert.False(loop.TryAdvance(Start.AddSeconds(4), false, true));
            loop.Begin(2);
            loop.SessionStarted();
            Assert.False(loop.TryAdvance(Start.AddSeconds(5), false, true));
            Assert.True(loop.TryAdvance(Start.AddSeconds(8), false, true));
            Assert.Equal(2, loop.Total);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CancelDuringCallback_DropsSameTickAndLaterWork_EvenIfCallbackThrows(bool throws)
        {
            int calls = 0, errors = 0, interrupts = 0;
            SimScheduledAction current, sameTick, later;
            using (var entered = new ManualResetEventSlim())
            using (var release = new ManualResetEventSlim())
            using (var scheduler = new SimScheduler((ex, name) => errors++, () => interrupts++))
            {
                current = scheduler.Schedule(0, () =>
                {
                    entered.Set();
                    release.Wait();
                    if (throws)
                        throw new InvalidOperationException("late callback");
                });
                sameTick = scheduler.Schedule(0, () => calls++);
                later = scheduler.ScheduleAfter(3, () => calls++);
                scheduler.Start();
                try
                {
                    Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
                    scheduler.Cancel();
                    scheduler.Cancel();
                    // 在 Dispose 前核對，避免清理本身掩蓋取消失效。
                    Assert.True(sameTick.IsCancelled);
                    Assert.True(later.IsCancelled);
                    Assert.Equal(0, scheduler.PendingCount);
                    Assert.Throws<InvalidOperationException>(() => scheduler.Start());
                    var child = new SimTimeline().At(0, () => calls++);
                    Assert.Throws<InvalidOperationException>(() => scheduler.Play(child));
                }
                finally
                {
                    release.Set();
                }
            }
            // Dispose 已等到執行中的回呼退出。停止後的例外不應再發一次中斷。
            Assert.True(current.IsCompleted);
            Assert.False(current.IsCancelled);
            Assert.Equal(0, calls);
            Assert.Equal(0, errors);
            Assert.Equal(0, interrupts);
        }

        [Fact]
        public void FatalCallback_InterruptsOnceAndCancelsAlreadyQueuedChild()
        {
            int interrupts = 0, calls = 0;
            Exception reported = null;
            var failure = new InvalidOperationException("interrupted");
            using (var done = new ManualResetEventSlim())
            using (var scheduler = new SimScheduler((ex, name) => reported = ex,
                () => { interrupts++; done.Set(); }))
            {
                scheduler.Schedule(0, () =>
                {
                    scheduler.Play(new SimTimeline().At(0, () => calls++));
                    throw failure;
                });
                var next = scheduler.Schedule(0, () => calls++);
                scheduler.Start();
                Assert.True(done.Wait(TimeSpan.FromSeconds(5)));
                Assert.True(next.IsCancelled);
                Assert.Equal(0, scheduler.PendingCount);
                Assert.Throws<InvalidOperationException>(() => scheduler.Start());
            }
            Assert.Same(failure, reported);
            Assert.Equal(1, interrupts);
            Assert.Equal(0, calls);
        }

        [Fact]
        public void ReplayEnd_DropsRequestsQueuedAgainDuringSecondReload()
        {
            var queue = new ReplayStartQueue<int>();
            Assert.True(queue.TryBegin(1));
            Assert.False(queue.TryBegin(2));
            Assert.True(queue.TakePending(out var newer));
            Assert.Equal(2, newer);
            Assert.False(queue.TryBegin(3));
            Assert.False(queue.TryBegin(4));
            queue.End();
            Assert.False(queue.IsBusy);
            Assert.True(queue.TryBegin(5));
            Assert.False(queue.TakePending(out _));
            queue.End();
        }

        [Fact]
        public void ReloadChain_StopsCarryingSeedAcrossUnrelatedWorldSwitch()
        {
            var first = ZoneReloadRules.CarryAttempt((7, 905002), 7, 8);
            var second = ZoneReloadRules.CarryAttempt(first, 8, 9);
            Assert.Equal((9, 905002), second);
            Assert.False(ZoneReloadRules.IsPendingCurrent(8, 9));
            // 9 → 10 為其他換區，不是這次重載。後續重載不能復活舊的重試資格。
            var stale = ZoneReloadRules.CarryAttempt(second, 10, 11);
            Assert.Equal(second, stale);
            Assert.False(ZoneReloadRules.IsPendingCurrent(stale.Value.World, 11));
        }

        [Fact]
        public void UnknownReloadOutcome_DoesNotAuthorizeStart()
            => Assert.Equal((false, false), ZoneReloadRules.DecideStart((ZoneReloadResult)999));
    }
}
