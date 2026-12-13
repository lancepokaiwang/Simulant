using Simulant.SimReplay;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Xunit;

namespace Simulant.Tests
{
    public sealed class SimReplayWriterTests : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "SimulantReplayTests-" + Guid.NewGuid().ToString("N"));

        public SimReplayWriterTests() => Directory.CreateDirectory(_directory);

        public void Dispose()
        {
            try
            {
                Directory.Delete(_directory, recursive: true);
            }
            catch
            { /* 暫存資料夾刪不掉不影響測試結果。 */
            }
        }

        [Fact]
        public void Lines_are_written_in_order_as_utf8_with_bom()
        {
            var path = Path.Combine(_directory, "a.simrec");
            var writer = new SimReplayWriter(() => new StreamWriter(path, false, new UTF8Encoding(true)), _ => { });
            writer.Write("SIMREC\t1");
            writer.Write("H\tpreset\t全程");
            writer.Write("END\t1\tcompleted\t");
            Assert.True(writer.Complete(5000));
            Assert.False(writer.Failed);

            var bytes = File.ReadAllBytes(path);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
            Assert.Equal(new[] { "SIMREC\t1", "H\tpreset\t全程", "END\t1\tcompleted\t" }, File.ReadAllLines(path, Encoding.UTF8));
        }

        [Fact]
        public void Open_failure_reports_once_and_never_throws()
        {
            var reports = 0;
            var writer = new SimReplayWriter(() => throw new IOException("唯讀"), _ => Interlocked.Increment(ref reports));
            for (var i = 0; i < 10; i++)
                writer.Write("line " + i);

            writer.Complete(5000);
            Assert.True(writer.Failed);
            Assert.Equal(1, Volatile.Read(ref reports));
        }

        [Fact]
        public void A_full_queue_does_not_block_the_caller()
        {
            using (var gate = new ManualResetEventSlim(false))
            {
                var reports = 0;
                var writer = new SimReplayWriter(() => new BlockingWriter(gate), _ => Interlocked.Increment(ref reports), capacity: 3);
                var clock = Stopwatch.StartNew();
                for (var i = 0; i < 100; i++)
                    writer.Write("line " + i);
                clock.Stop();

                Assert.True(clock.ElapsedMilliseconds < 500, $"寫入花了 {clock.ElapsedMilliseconds} ms");
                Assert.True(writer.Failed);
                Assert.Equal(1, Volatile.Read(ref reports));

                gate.Set();
                writer.Complete(5000);
            }
        }

        [Fact]
        public void Complete_can_be_called_twice()
        {
            var path = Path.Combine(_directory, "b.simrec");
            var writer = new SimReplayWriter(() => new StreamWriter(path, false, new UTF8Encoding(true)), _ => { });
            writer.Write("SIMREC\t1");
            Assert.True(writer.Complete(5000));
            Assert.True(writer.Complete(5000));
            writer.Write("ignored");
            Assert.Equal(new[] { "SIMREC\t1" }, File.ReadAllLines(path, Encoding.UTF8));
        }

        [Fact]
        public void Finish_writes_the_last_lines_and_drops_later_writes()
        {
            var path = Path.Combine(_directory, "c.simrec");
            var writer = new SimReplayWriter(() => new StreamWriter(path, false, new UTF8Encoding(true)), _ => { });
            writer.Write("SIMREC\t1");
            Assert.True(writer.Finish(new[] { "RD\tk\t0\t1\t0000000000000001", "END\t1\tstopped\t" }, 5000));
            writer.Write("late");
            Assert.True(writer.Finish(new[] { "again" }, 5000));
            Assert.Equal(new[] { "SIMREC\t1", "RD\tk\t0\t1\t0000000000000001", "END\t1\tstopped\t" },
                File.ReadAllLines(path, Encoding.UTF8));
        }

        [Fact]
        public void Finish_closes_the_file_even_after_a_failure()
        {
            var writer = new SimReplayWriter(() => throw new IOException("唯讀"), _ => { });
            writer.Write("SIMREC\t1");
            Assert.True(writer.Finish(new[] { "END\t1\tstopped\t" }, 5000));
            Assert.True(writer.Failed);
        }

        [Fact]
        public void FileName_uses_ascii_only()
        {
            var name = SimReplayFiles.FileName(new DateTime(2026, 12, 13, 11, 13, 36), 1238, 1366135771);
            Assert.Equal("20261213-111336_1238_1366135771.simrec", name);
            Assert.True(name.All(c => c < 128));
        }

        [Fact]
        public void UniquePath_appends_a_counter_when_the_file_exists()
        {
            Assert.Equal(Path.Combine(_directory, "a.simrec"), SimReplayFiles.UniquePath(_directory, "a.simrec"));
            File.WriteAllText(Path.Combine(_directory, "a.simrec"), "");
            File.WriteAllText(Path.Combine(_directory, "a_2.simrec"), "");
            Assert.Equal(Path.Combine(_directory, "a_3.simrec"), SimReplayFiles.UniquePath(_directory, "a.simrec"));
        }

        [Fact]
        public void Prune_keeps_the_newest_by_name_and_ignores_other_files()
        {
            for (var i = 1; i <= 5; i++)
                File.WriteAllText(Path.Combine(_directory, $"2026121{i}-000000_1238_1.simrec"), "");
            File.WriteAllText(Path.Combine(_directory, "notes.txt"), "");

            Assert.Equal(3, SimReplayFiles.Prune(_directory, 2));
            var left = Directory.GetFiles(_directory).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            Assert.Equal(new[] { "20261214-000000_1238_1.simrec", "20261215-000000_1238_1.simrec", "notes.txt" }, left);
        }

        [Fact]
        public void Prune_on_a_missing_directory_does_nothing()
            => Assert.Equal(0, SimReplayFiles.Prune(Path.Combine(_directory, "missing"), 2));

        /// <summary>在 gate 放行前，任何寫入都會卡住，模擬很慢的磁碟。</summary>
        private sealed class BlockingWriter : TextWriter
        {
            private readonly ManualResetEventSlim _gate;

            internal BlockingWriter(ManualResetEventSlim gate) => _gate = gate;

            public override Encoding Encoding => Encoding.UTF8;

            public override void Write(char value) => _gate.Wait();

            public override void Write(string value) => _gate.Wait();

            public override void WriteLine(string value) => _gate.Wait();
        }
    }
}
