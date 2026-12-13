using Simulant.Core.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Xunit;

namespace Simulant.Tests
{
    public sealed class BugReportTests : IDisposable
    {
        private static readonly DateTime CreatedAt = new DateTime(2026, 12, 13, 21, 30, 12);

        private readonly string _directory = Path.Combine(Path.GetTempPath(), "SimulantBugReport-" + Guid.NewGuid().ToString("N"));

        public BugReportTests() => Directory.CreateDirectory(_directory);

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

        private string Source(string name, string text)
        {
            var path = Path.Combine(_directory, name);
            File.WriteAllText(path, text);
            return path;
        }

        private string ReportsDirectory => Path.Combine(_directory, "Reports");

        private static BugReportContent Content(params BugReportAttachment[] attachments) => new BugReportContent
        {
            CreatedAt = CreatedAt,
            Description = "描述",
            Steps = null,
            Environment = new[] { "外掛版本：X" },
            State = null,
            Attachments = attachments
        };

        private static Dictionary<string, string> ReadZip(string path)
        {
            using (var archive = ZipFile.OpenRead(path))
                return archive.Entries.ToDictionary(entry => entry.FullName, entry =>
                {
                    using (var stream = entry.Open())
                    using (var memory = new MemoryStream())
                    {
                        stream.CopyTo(memory);
                        return Convert.ToBase64String(memory.ToArray());
                    }
                });
        }

        private static string Text(Dictionary<string, string> entries, string name)
            => Encoding.UTF8.GetString(Convert.FromBase64String(entries[name]));

        private static byte[] Bytes(Dictionary<string, string> entries, string name)
            => Convert.FromBase64String(entries[name]);

        [Fact]
        public void FileName_uses_ascii_timestamp()
            => Assert.Equal("Report-20261213-213012.zip", BugReport.FileName(CreatedAt));

        [Fact]
        public void CurrentRunLogs_returns_every_part_of_the_current_run_in_part_order()
        {
            var names = new[]
            {
                "Simulant-20261213-143127.log", "Simulant-20261213-171033.3.log", "Simulant-20261213-171033.log",
                "Simulant-20261213-171033.2.log", "notes.txt"
            };

            var logs = BugReport.CurrentRunLogs(names, "Simulant-20261213-171033.2.log");

            Assert.Equal(new[] { "Simulant-20261213-171033.log", "Simulant-20261213-171033.2.log", "Simulant-20261213-171033.3.log" }, logs);
        }

        [Fact]
        public void PreviousRunLogs_returns_the_newest_earlier_run()
        {
            var names = new[]
            {
                "Simulant-20261212-160537.log", "Simulant-20261213-143127.log", "Simulant-20261213-143127.2.log",
                "Simulant-20261213-171033.log"
            };

            var logs = BugReport.PreviousRunLogs(names, "Simulant-20261213-171033.log");

            Assert.Equal(new[] { "Simulant-20261213-143127.log", "Simulant-20261213-143127.2.log" }, logs);
        }

        [Fact]
        public void PreviousRunLogs_without_current_file_returns_the_newest_run()
        {
            var names = new[]
            {
                "Simulant-20261212-160537.log", "Simulant-20261213-143127.log", "Simulant-20261213-143127.2.log",
                "Simulant-20261213-171033.log"
            };

            Assert.Equal(new[] { "Simulant-20261213-171033.log" }, BugReport.PreviousRunLogs(names, null));
            Assert.Empty(BugReport.CurrentRunLogs(names, null));
        }

        [Fact]
        public void PreviousRunLogs_is_empty_when_there_is_no_earlier_run()
            => Assert.Empty(BugReport.PreviousRunLogs(new[] { "Simulant-20261213-171033.log" }, "Simulant-20261213-171033.log"));

        [Fact]
        public void ComposeText_lists_sections_and_attachments()
        {
            var content = new BugReportContent
            {
                CreatedAt = CreatedAt,
                Description = "第一行\n第二行",
                Steps = null,
                Environment = new[] { "外掛版本：X" },
                State = new[] { "預設：P1～P5 全程" },
                Attachments = new[]
                {
                    new BugReportAttachment { Path = @"C:\x\Simulant-20261213-171033.log", Folder = "logs" },
                    new BugReportAttachment { Path = @"C:\x\20261213-163432_1238_1.simrec", Folder = "replays", Note = "2026-12-13 16:34:32　P1～P5 全程　完成" }
                }
            };

            var text = BugReport.ComposeText(content, new[] { "replays/gone.simrec（找不到檔案）" });

            Assert.Contains("建立時間：2026-12-13 21:30:12", text);
            Assert.Contains("第一行\r\n第二行", text);
            for (var i = text.IndexOf('\n'); i >= 0; i = text.IndexOf('\n', i + 1))
                Assert.True(i > 0 && text[i - 1] == '\r', "每個換行都要是 \\r\\n");
            Assert.Contains("（未填寫）", text);
            Assert.Contains("== 目前狀態 ==\r\n預設：P1～P5 全程", text);
            Assert.Contains("logs/Simulant-20261213-171033.log\r\n", text);
            Assert.Contains("replays/20261213-163432_1238_1.simrec　2026-12-13 16:34:32　P1～P5 全程　完成", text);
            Assert.Contains("無法附上：replays/gone.simrec（找不到檔案）", text);
        }

        [Fact]
        public void ComposeText_masks_the_user_profile_folder()
        {
            // 玩家可能把執行日誌頁上的錯誤訊息（沒有遮蔽）貼進描述；選項值也可能是檔案路徑。
            var content = Content();
            content.UserProfile = @"C:\Users\Someone";
            content.Description = @"錯誤：找不到 C:\Users\Someone\AppData\x.txt";
            content.Steps = @"開啟 c:\users\someone\Desktop";
            content.State = new[] { @"　檔案 = C:\Users\Someone\a.json" };

            var text = BugReport.ComposeText(content, Array.Empty<string>());

            Assert.Contains(@"錯誤：找不到 %USERPROFILE%\AppData\x.txt", text);
            Assert.Contains(@"開啟 %USERPROFILE%\Desktop", text);
            Assert.Contains(@"　檔案 = %USERPROFILE%\a.json", text);
            Assert.DoesNotContain("Someone", text, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ComposeText_omits_state_section_when_not_requested()
        {
            var text = BugReport.ComposeText(Content(), Array.Empty<string>());

            Assert.DoesNotContain("== 目前狀態 ==", text);
            Assert.Contains("== 附上的檔案 ==\r\n（沒有）", text);
        }

        [Fact]
        public void Create_writes_report_and_attachments_into_zip()
        {
            var log = Source("a.log", "log");
            var replay = Source("b.simrec", "rec");

            var path = BugReport.Create(Content(
                new BugReportAttachment { Path = log, Folder = "logs" },
                new BugReportAttachment { Path = replay, Folder = "replays" }), ReportsDirectory);

            Assert.Equal(Path.Combine(ReportsDirectory, "Report-20261213-213012.zip"), path);
            var entries = ReadZip(path);
            Assert.Equal(new[] { "logs/a.log", "replays/b.simrec", "report.txt" }, entries.Keys.OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal("log", Text(entries, "logs/a.log"));
            var report = Bytes(entries, "report.txt");
            Assert.True(report.Length > 3 && report[0] == 0xEF && report[1] == 0xBB && report[2] == 0xBF, "report.txt 要以 UTF-8 BOM 開頭");
            Assert.Contains("Simulant 問題回報", Text(entries, "report.txt"));
        }

        [Fact]
        public void Create_reads_files_that_are_still_being_written()
        {
            var log = Path.Combine(_directory, "a.log");
            string path;
            using (var writer = new FileStream(log, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                var bytes = Encoding.UTF8.GetBytes("live");
                writer.Write(bytes, 0, bytes.Length);
                writer.Flush();

                path = BugReport.Create(Content(new BugReportAttachment { Path = log, Folder = "logs" }), ReportsDirectory);
            }

            Assert.Equal("live", Text(ReadZip(path), "logs/a.log"));
        }

        [Fact]
        public void Create_skips_missing_attachments_and_notes_them()
        {
            var path = BugReport.Create(Content(
                new BugReportAttachment { Path = Path.Combine(_directory, "gone.simrec"), Folder = "replays" }), ReportsDirectory);

            var entries = ReadZip(path);
            Assert.False(entries.ContainsKey("replays/gone.simrec"));
            Assert.Contains("無法附上：replays/gone.simrec", Text(entries, "report.txt"));
        }

        [Fact]
        public void Create_does_not_overwrite_a_report_made_in_the_same_second()
        {
            var first = BugReport.Create(Content(), ReportsDirectory);
            var second = BugReport.Create(Content(), ReportsDirectory);

            Assert.Equal(Path.Combine(ReportsDirectory, "Report-20261213-213012_2.zip"), second);
            Assert.True(File.Exists(first));
            Assert.True(File.Exists(second));
        }

        [Fact]
        public void Prune_keeps_the_newest_reports_only()
        {
            Directory.CreateDirectory(ReportsDirectory);
            foreach (var name in new[] { "Report-20261201-000000.zip", "Report-20261202-000000.zip", "Report-20261203-000000.zip", "other.txt" })
                File.WriteAllText(Path.Combine(ReportsDirectory, name), "x");

            Assert.Equal(1, BugReport.Prune(ReportsDirectory, 2));
            Assert.Equal(new[] { "Report-20261202-000000.zip", "Report-20261203-000000.zip", "other.txt" },
                Directory.GetFiles(ReportsDirectory).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
        }
    }
}
