using System;
using System.IO;
using System.Linq;
using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    public class SampleWindowTests
    {
        private static ActorSample[] Frame(float x = 100, uint hp = 50, bool visible = true)
            => new[] { new ActorSample(x, 100, 0, 0, hp, 50, visible) };

        [Fact]
        public void Idle_frames_preserve_the_last_stationary_point_in_the_replay()
        {
            var window = new SampleWindow();
            var output = new StringWriter();
            output.WriteLine(SimReplayLines.Header());
            for (int i = 0; i <= 102; i++)
            {
                var time = i / 100.0;
                var frame = Frame(i > 101 ? 110 : 100);
                if (!window.Update(time, frame, out var held)) continue;
                if (held.HasValue) output.WriteLine(SimReplayLines.Party(held.Value, window.Previous));
                output.WriteLine(SimReplayLines.Party(time, frame));
            }
            var read = SimReplayReader.Read(new StringReader(output.ToString()));
            Assert.Equal(new[] { 0.0, 1, 1.01, 1.02 }, read.Party.Select(p => p.T).ToArray());
            var track = new ReplayTrack(read.Party, Array.Empty<EnemyFrame>());
            Assert.True(track.TryParty(0, 1.01, out var before));
            Assert.Equal(100f, before.Position.X);
            Assert.True(track.TryParty(0, 1.015, out var during));
            Assert.Equal(105f, during.Position.X, 3);
        }

        [Fact]
        public void Health_visibility_and_party_changes_are_kept_even_without_motion()
        {
            var window = new SampleWindow();
            Assert.True(window.Update(0, Frame(), out _));
            Assert.False(window.Update(0.01, Frame(), out _));
            Assert.True(window.Update(0.02, Frame(hp: 0), out var held));
            Assert.Equal(0.01, held.Value);
            Assert.True(window.Update(0.03, Frame(hp: 0, visible: false), out _));
            Assert.True(window.Update(0.04, Array.Empty<ActorSample>(), out _));
        }

        [Fact]
        public void Diagnostic_retention_cannot_evict_replays()
        {
            var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                for (var i = 0; i < 7; i++)
                    File.WriteAllText(Path.Combine(dir.FullName, i + SimReplayFiles.DebugExtension), "");
                var replay = Path.Combine(dir.FullName, "0.simrec");
                File.WriteAllText(replay, "");
                Assert.Equal(3, SimReplayFiles.PruneDiagnostics(dir.FullName));
                Assert.True(File.Exists(replay));
                Assert.Equal(1, SimReplayFiles.Prune(dir.FullName, 0));
                Assert.Equal(4, dir.GetFiles("*.simdebug").Length);
            }
            finally
            {
                foreach (var file in dir.GetFiles()) file.Delete();
                dir.Delete();
            }
        }
    }
}
