using Simulant.SimReplay;
using System.IO;
using System.Text;
using Xunit;

namespace Simulant.Tests
{
    public class ReplaySummaryTests
    {
        private static string WriteFile(bool withEnd, bool withTrack = true, int padding = 0, string seed = "1366135771")
        {
            var path = Path.GetTempFileName();
            var builder = new StringBuilder();
            builder.AppendLine(SimReplayLines.Header());
            builder.AppendLine(SimReplayLines.Segment("Root", 0, 5));
            builder.AppendLine(SimReplayLines.HeaderEntry("plugin", "1.2.3"));
            builder.AppendLine(SimReplayLines.HeaderEntry("presetName", "P1～P5 全程"));
            builder.AppendLine(SimReplayLines.HeaderEntry("preset", "Simulant.Content.U7a.Presets.FullRun"));
            builder.AppendLine(SimReplayLines.HeaderEntry("territory", "1238"));
            if (seed != null)
                builder.AppendLine(SimReplayLines.HeaderEntry("seed", seed));
            builder.AppendLine(SimReplayLines.HeaderEntry("self", "0"));
            builder.AppendLine(SimReplayLines.HeaderEntry("demo", "0"));
            builder.AppendLine(SimReplayLines.HeaderEntry("started", "2026-12-13 20:15:00"));
            if (withTrack)
            {
                builder.AppendLine(SimReplayLines.HeaderEntry("partySize", "8"));
                for (var i = 0; i <= padding; i++)
                    builder.AppendLine(SimReplayLines.Party(i * 0.1, new[] { new ActorSample(100, 100, 0, 0, 1, 1, true) }));
            }
            if (withEnd)
                builder.AppendLine(SimReplayLines.End(312.4, "failed", "分攤：人數不足\n第二行"));
            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
            return path;
        }

        [Fact]
        public void Reads_header_and_result_without_reading_the_middle()
        {
            var path = WriteFile(withEnd: true, padding: 3000);
            try
            {
                var summary = ReplaySummary.Read(path);
                Assert.Equal("P1～P5 全程", summary.Header["presetName"]);
                Assert.True(summary.HasTrack);
                Assert.Equal("failed", summary.End.Result);
                var row = summary.Describe();
                Assert.Equal("MT", row.Role);
                Assert.Equal("一般", row.Mode);
                Assert.Equal("1366135771", row.Seed);
                Assert.Equal("失敗（第 312 秒）：分攤：人數不足", row.Result);
                Assert.Equal("05:12", row.Length);
                Assert.Equal("1.2.3", row.Plugin);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void Missing_end_is_incomplete_and_uses_the_last_sample_for_length()
        {
            var path = WriteFile(withEnd: false, padding: 650);
            try
            {
                var summary = ReplaySummary.Read(path);
                Assert.Null(summary.End);
                var row = summary.Describe();
                Assert.Equal("不完整", row.Result);
                Assert.Equal("01:05", row.Length);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void Preflight_reports_errors_and_warnings()
        {
            var path = WriteFile(withEnd: false, withTrack: false);
            try
            {
                var summary = ReplaySummary.Read(path);
                var check = ReplayPreflight.Check(summary, currentTerritory: 1, currentPlugin: "9.9.9", presetExists: false, presetIsSolo: true);
                Assert.False(check.CanStart);
                Assert.Equal(4, check.Errors.Count);
                Assert.Equal(2, check.Warnings.Count);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void Preflight_passes_a_matching_complete_recording()
        {
            var path = WriteFile(withEnd: true);
            try
            {
                var check = ReplayPreflight.Check(ReplaySummary.Read(path), 1238, "1.2.3", presetExists: true, presetIsSolo: false);
                Assert.True(check.CanStart);
                Assert.Empty(check.Warnings);
            }
            finally
            {
                File.Delete(path);
            }
        }

        // 繁中服分支新增（2026-12-14，使用者要求）：重播清單右鍵「複製種子碼」，貼到主畫面的種子欄重現同一場的隨機結果。
        [Fact]
        public void Seed_for_copy_is_the_recorded_seed()
        {
            var path = WriteFile(withEnd: true);
            try
            {
                Assert.Equal("1366135771", ReplaySummary.Read(path).SeedForCopy());
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("-5")]          // 種子欄只接受 0 到 2147483647
        [InlineData("2147483648")]
        [InlineData("abc")]
        public void Seed_for_copy_is_null_when_the_seed_box_would_reject_it(string seed)
        {
            var path = WriteFile(withEnd: true, seed: seed);
            try
            {
                Assert.Null(ReplaySummary.Read(path).SeedForCopy());
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void Roles_follow_party_size()
        {
            Assert.Equal("D4", ReplayRoles.Slot(7, 8));
            Assert.Equal("H", ReplayRoles.Slot(1, 4));
            Assert.Equal("#9", ReplayRoles.Slot(9, 8));
        }
    }
}
