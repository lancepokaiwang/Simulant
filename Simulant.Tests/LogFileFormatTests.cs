using Simulant.Core;
using Simulant.Core.Logging;
using System;
using Xunit;

namespace Simulant.Tests
{
    public class LogFileFormatTests
    {
        private static readonly DateTime Moment = new DateTime(2026, 12, 10, 14, 37, 52, 173);

        [Fact]
        public void FormatLine_puts_timestamp_tag_and_message_on_one_line()
            => Assert.Equal("2026-12-10 14:37:52.173 [SIM  ] 模擬已開始。",
                LogFileFormat.FormatLine(Moment, LogFileFormat.LevelTag(LogType.Sim), "模擬已開始。"));

        [Theory]
        [InlineData(LogType.Error, "ERROR")]
        [InlineData(LogType.Warning, "WARN ")]
        [InlineData(LogType.Runtime, "RUN  ")]
        [InlineData(LogType.Sim, "SIM  ")]
        [InlineData(LogType.Verbose, "VERB ")]
        public void LevelTag_is_always_five_characters(LogType type, string expected)
        {
            Assert.Equal(expected, LogFileFormat.LevelTag(type));
            Assert.Equal(5, LogFileFormat.LevelTag(type).Length);
        }

        [Fact]
        public void Multiline_messages_indent_the_following_lines()
        {
            var text = LogFileFormat.IndentContinuation("第一行\r\n第二行\n第三行");
            Assert.Equal("第一行" + Environment.NewLine + "    第二行" + Environment.NewLine + "    第三行", text);
        }

        [Fact]
        public void Single_line_messages_are_unchanged()
            => Assert.Equal("只有一行", LogFileFormat.IndentContinuation("只有一行"));

        [Fact]
        public void Redact_replaces_every_occurrence_of_the_profile_folder_ignoring_case()
            => Assert.Equal(@"開啟 %USERPROFILE%\Documents 與 %USERPROFILE%\Desktop",
                LogFileFormat.Redact(@"開啟 C:\Users\Someone\Documents 與 c:\users\someone\Desktop", @"C:\Users\Someone"));

        [Fact]
        public void Redact_accepts_a_profile_folder_with_trailing_separator()
            => Assert.Equal(@"%USERPROFILE%\a.txt", LogFileFormat.Redact(@"C:\Users\Someone\a.txt", @"C:\Users\Someone\"));

        [Fact]
        public void Redact_leaves_other_paths_alone()
            => Assert.Equal(@"D:\Games\ffxiv_dx11.exe", LogFileFormat.Redact(@"D:\Games\ffxiv_dx11.exe", @"C:\Users\Someone"));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(@"C:\")]
        public void Redact_ignores_missing_or_too_short_profile_folders(string profile)
            => Assert.Equal(@"C:\Windows\x", LogFileFormat.Redact(@"C:\Windows\x", profile));

        [Fact]
        public void FileName_uses_the_start_time_and_numbers_later_parts()
        {
            Assert.Equal("Simulant-20261210-143752.log", LogFileFormat.FileName(Moment, 1));
            Assert.Equal("Simulant-20261210-143752.2.log", LogFileFormat.FileName(Moment, 2));
        }

        [Theory]
        [InlineData("Simulant-20261210-143752.log", true)]
        [InlineData("simulant-20261210-143752.2.LOG", true)]
        [InlineData("Other-20261210.log", false)]
        [InlineData("Simulant-20261210.txt", false)]
        [InlineData("", false)]
        public void IsLogFileName_only_accepts_our_own_naming(string name, bool expected)
            => Assert.Equal(expected, LogFileFormat.IsLogFileName(name));

        [Fact]
        public void SelectExpired_keeps_the_newest_files_and_never_touches_foreign_files()
        {
            var names = new[]
            {
                "Simulant-20261201-080000.log",
                "Simulant-20261203-080000.log",
                "notes.log",
                "Simulant-20261202-080000.log",
                "Simulant-20261203-080000.2.log"
            };

            var expired = LogFileFormat.SelectExpired(names, 2);

            Assert.Equal(new[] { "Simulant-20261202-080000.log", "Simulant-20261201-080000.log" }, expired);
        }

        [Fact]
        public void SelectExpired_returns_nothing_when_within_the_limit()
            => Assert.Empty(LogFileFormat.SelectExpired(new[] { "Simulant-20261201-080000.log" }, 20));
    }
}
