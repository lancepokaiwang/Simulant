using System;
using System.IO;
using Simulant.Simulation;
using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    public class QuickProgressTests
    {
        [Theory]
        [InlineData("P1", -3, "P1 00:00")]
        [InlineData("P1.5 麻將", 61.9, "P1.5 01:01")]
        [InlineData("P4", 3600, "P4 60:00")]
        [InlineData("練習", 59, "00:59")]
        public void Clock(string phase, double elapsed, string expected)
            => Assert.Equal(expected, QuickProgress.Label(phase, elapsed));

        [Theory]
        [InlineData(7, 1, 1)]
        [InlineData(9.99, 0, 0)]
        [InlineData(10, 0, 1)]
        [InlineData(20, 1, 2)]
        public void Section(double now, int start, int expected)
            => Assert.Equal(expected, QuickProgress.CurrentSection(
                new[] { ("A", 0d), ("B", 10d), ("C", 20d) }, now, start));

        [Fact]
        public void LastDeathSkipsOtherZonesDemoOtherPlayersAndBrokenFiles()
        {
            string dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
            try
            {
                string Add(int id, int zone, int slot, bool demo = false)
                {
                    string path = Path.Combine(dir, id + SimReplayFiles.Extension);
                    File.WriteAllLines(path, new[] { SimReplayLines.Header(),
                        SimReplayLines.HeaderEntry("territory", zone.ToString()),
                        SimReplayLines.HeaderEntry("demo", demo ? "1" : "0"),
                        SimReplayLines.HeaderEntry("self", "2"), SimReplayLines.Death(35, slot) });
                    return path;
                }
                Add(1, 123, 2);
                var latest = Add(2, 123, 2);
                Add(3, 125, 2);
                Add(4, 123, 1);
                Add(5, 123, 2, true);
                File.WriteAllText(Add(6, 123, 2), "");
                Assert.Equal(latest, ReplayReview.LatestDeath(dir, 123, () => false)?.Path);
                Assert.Null(ReplayReview.LatestDeath(dir, 120, () => false));
                Assert.Null(ReplayReview.LatestDeath(dir, 123, () => true));
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
