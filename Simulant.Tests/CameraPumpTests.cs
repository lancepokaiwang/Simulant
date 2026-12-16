using Simulant.Simulation.Runtime;
using System;
using System.Threading;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 鏡頭演出的節拍（繁中服分支，2026-12-15）：使用者回報 P4→P5 鏡頭演出「幀率很低」——排程器的輪詢實際約 47 毫秒一次。
    /// 改成跟著遊戲畫面每一幀寫一次鏡頭；讀不到幀數或遊戲沒有在畫時，改用固定的短間隔。
    /// </summary>
    public class CameraPumpTests
    {
        [Fact]
        public void Pacer_ticks_once_for_each_new_frame()
        {
            var pacer = new FramePacer();
            Assert.True(pacer.ShouldTick(10u, 0.000));
            Assert.False(pacer.ShouldTick(10u, 0.002));
            Assert.False(pacer.ShouldTick(10u, 0.006));
            Assert.True(pacer.ShouldTick(11u, 0.007));
            Assert.False(pacer.ShouldTick(11u, 0.010));
            Assert.True(pacer.ShouldTick(12u, 0.014));
        }

        [Fact]
        public void Pacer_waits_for_slow_frames_instead_of_ticking_in_between()
        {
            // 30 fps：兩幀之間（33 毫秒）不額外寫入，避免同一幀寫兩次造成跳動。
            var pacer = new FramePacer();
            Assert.True(pacer.ShouldTick(1u, 0.000));
            for (var t = 0.001; t < 0.033; t += 0.001)
                Assert.False(pacer.ShouldTick(1u, t));
            Assert.True(pacer.ShouldTick(2u, 0.033));
        }

        [Fact]
        public void Pacer_falls_back_to_a_short_timer_when_frames_stop_advancing()
        {
            var pacer = new FramePacer();
            Assert.True(pacer.ShouldTick(5u, 0.0));
            Assert.False(pacer.ShouldTick(5u, FramePacer.StallSeconds - 0.001));
            Assert.True(pacer.ShouldTick(5u, FramePacer.StallSeconds + 0.001));
            Assert.False(pacer.ShouldTick(5u, FramePacer.StallSeconds + 0.002));
            Assert.True(pacer.ShouldTick(5u, FramePacer.StallSeconds + 0.001 + FramePacer.FallbackSeconds));
        }

        [Fact]
        public void Pacer_uses_the_timer_when_the_frame_counter_cannot_be_read()
        {
            var pacer = new FramePacer();
            Assert.True(pacer.ShouldTick(null, 0.0));
            Assert.False(pacer.ShouldTick(null, FramePacer.FallbackSeconds / 2));
            Assert.True(pacer.ShouldTick(null, FramePacer.FallbackSeconds));
            Assert.True(pacer.ShouldTick(null, 2 * FramePacer.FallbackSeconds));
        }

        private sealed class CountingFrames : IFrameCounter
        {
            private uint _frame;

            public bool TryRead(out uint frame)
            {
                frame = ++_frame;
                return true;
            }
        }

        [Fact]
        public void Pump_runs_the_tick_on_its_own_thread_until_the_tick_says_stop()
        {
            var ticks = 0;
            var thread = -1;
            var done = new ManualResetEventSlim();
            var pump = new CameraPump(new CountingFrames(), () =>
            {
                thread = Thread.CurrentThread.ManagedThreadId;
                if (++ticks < 5)
                    return true;
                done.Set();
                return false;
            });
            pump.Start();
            Assert.True(done.Wait(5000));
            Assert.True(pump.Join(5000));
            Assert.Equal(5, ticks);
            Assert.NotEqual(Thread.CurrentThread.ManagedThreadId, thread);
            Assert.False(pump.Running);
        }

        [Fact]
        public void Stop_ends_the_pump_and_no_tick_runs_afterwards()
        {
            var ticks = 0;
            var pump = new CameraPump(new CountingFrames(), () =>
            {
                Interlocked.Increment(ref ticks);
                return true;
            });
            pump.Start();
            SpinWait.SpinUntil(() => Volatile.Read(ref ticks) > 2, 5000);
            pump.Stop();
            var after = Volatile.Read(ref ticks);
            Thread.Sleep(50);
            Assert.Equal(after, Volatile.Read(ref ticks));
            Assert.False(pump.Running);
            pump.Stop();
        }

        [Fact]
        public void A_failing_tick_stops_the_pump_and_reports_the_error_instead_of_crashing()
        {
            string reported = null;
            var pump = new CameraPump(new CountingFrames(), () => throw new InvalidOperationException("壞掉了"),
                error => reported = error.Message);
            pump.Start();
            Assert.True(pump.Join(5000));
            Assert.Equal("壞掉了", reported);
            Assert.False(pump.Running);
        }
    }
}
