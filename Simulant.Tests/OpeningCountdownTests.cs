using Simulant.Simulation.Timeline;
using Xunit;

namespace Simulant.Tests
{
    public class OpeningCountdownTests
    {
        [Theory]
        [MemberData(nameof(OpeningTimelineTests.CountdownOptions), MemberType = typeof(OpeningTimelineTests))]
        public void ShowsEverySecondUntilPullAndThenClears(int seconds)
        {
            Assert.Null(OpeningCountdown.Sample(seconds, seconds + 0.01));
            if (seconds == 0)
            {
                Assert.Null(OpeningCountdown.Sample(0, 0));
                return;
            }

            for (int i = seconds; i > 0; i--)
            {
                Assert.Equal(i, OpeningCountdown.Sample(seconds, i)?.Number);
                Assert.Equal(i, OpeningCountdown.Sample(seconds, i - 0.999)?.Number);
            }
            Assert.Equal(0, OpeningCountdown.Sample(seconds, 0)?.Number);
            Assert.Equal(0, OpeningCountdown.Sample(seconds, -0.99)?.Number);
            Assert.Null(OpeningCountdown.Sample(seconds, -1));
        }

        [Fact]
        public void UsesTheActualPullTimeEvenWhenFirstFrameIsLate()
        {
            using (var clock = new SimScheduler())
            {
                clock.Pause();
                clock.Start();
                var countdown = new OpeningCountdown(clock, 11, 3.25);
                var frame = countdown.Read().Value;
                Assert.Equal(4, frame.Number);
                Assert.Equal(0.75, frame.Age, 5);
                Assert.True(frame.Paused);
                clock.Resume();
                Assert.False(countdown.Read().Value.Paused);
                clock.Cancel();
                Assert.Null(countdown.Read());
            }
        }

        [Fact]
        public void StoppedRunNeverShowsUpOverRetry()
        {
            using (var oldClock = new SimScheduler())
            using (var newClock = new SimScheduler())
            {
                oldClock.Pause();
                oldClock.Start();
                var old = new OpeningCountdown(oldClock, 5, 2);
                Assert.Equal(2, old.Read()?.Number);
                oldClock.Dispose();
                newClock.Pause();
                newClock.Start();
                var retry = new OpeningCountdown(newClock, 11, 11);
                Assert.Null(old.Read());
                Assert.Equal(11, retry.Read()?.Number);
            }
        }
    }
}
