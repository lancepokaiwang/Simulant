using System;
using System.IO;
using System.Linq;
using Simulant.SimReplay;
using Simulant.UI;
using Xunit;

namespace Simulant.Tests
{
    public class SeekLoopBoundaryTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Seek_LegacyStatusStaysInSnapshot_PlayerRefreshPlaysOnce(bool demo)
        {
            const string legacy = "ST\t10\t+\t1191\tp0\tp0\t20\t0";
            var refresh = SimReplayLines.Status(10, true, 42, "p0", "p0", 5, 0, null, true);
            var earlier = SimReplayLines.Status(8, true, 42, "p0", "p0", 5, 0, null, true);
            var text = string.Join("\n", "SIMREC\t1", earlier, legacy, refresh, "END\t20\tcompleted\t");
            using (var reader = new StringReader(text))
            {
                var record = SimReplayReader.Read(reader);
                Assert.Equal(3, record.Statuses.Count);
                var events = ReplayEvents.Practitioner(record, 0, demo);
                var queued = Assert.Single(events, e => e.T >= 10);
                Assert.Equal(ReplayEventKind.StatusAdd, queued.Kind);
                Assert.Same(record.Statuses[2], queued.Status);
                var restored = Assert.Single(ReplayState.ForSeek(record, 10).Statuses);
                Assert.Same(record.Statuses[1], restored.Event);
                Assert.Equal(20d, restored.Remaining);
                Assert.Equal(2, ReplayState.At(record, 10).Statuses.Count);
                Assert.Same(record.Statuses[0], Assert.Single(ReplayState.ForSeek(record, 9).Statuses).Event);
            }
        }

        [Fact]
        public void CancelBetweenRounds_LateStartCannotRearmOldSeries()
        {
            var loop = new PracticeLoop();
            var at = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            loop.Begin(3);
            loop.SessionStarted();
            Assert.False(loop.TryAdvance(at, false, true));
            Assert.True(loop.TryAdvance(at.AddSeconds(3), false, true));
            loop.Cancel();
            loop.SessionStarted();
            Assert.False(loop.TryAdvance(at.AddSeconds(4), false, true));
            Assert.False(loop.TryAdvance(at.AddSeconds(10), false, true));
            Assert.Equal(0, loop.Round);
            Assert.Equal(0, loop.Total);
        }
    }
}
