using Simulant.Core;
using Simulant.Core.Logging;
using System;
using Xunit;

namespace Simulant.Tests
{
    public class NewErrorTrackerTests
    {
        private static LogItem Error(string message)
            => new LogItem { Type = LogType.Error, Message = message, Timestamp = new DateTime(2026, 12, 13, 21, 5, 9) };

        private static LogItem Warning(string message)
            => new LogItem { Type = LogType.Warning, Message = message, Timestamp = new DateTime(2026, 12, 13, 21, 5, 9) };

        [Fact]
        public void Not_tracking_reports_nothing()
        {
            var tracker = new NewErrorTracker();
            var result = tracker.Check(new[] { Error("e1") });
            Assert.False(tracker.Tracking);
            Assert.Equal(0, result.Count);
            Assert.Null(result.First);
            Assert.Null(result.Latest);
        }

        [Fact]
        public void Errors_present_at_start_are_not_counted()
        {
            var e1 = Error("e1");
            var e2 = Error("e2");
            var tracker = new NewErrorTracker();
            tracker.Start(new[] { e1, e2 });
            Assert.True(tracker.Tracking);
            Assert.Equal(0, tracker.Check(new[] { e1, e2 }).Count);
        }

        [Fact]
        public void Errors_added_after_start_are_counted_with_first_and_latest()
        {
            var e1 = Error("e1");
            var e2 = Error("e2");
            var e3 = Error("e3");
            var tracker = new NewErrorTracker();
            tracker.Start(new[] { e1 });
            var result = tracker.Check(new[] { e1, e2, e3 });
            Assert.Equal(2, result.Count);
            Assert.Same(e2, result.First);
            Assert.Same(e3, result.Latest);
        }

        [Fact]
        public void Warnings_are_not_counted()
        {
            var e1 = Error("e1");
            var tracker = new NewErrorTracker();
            tracker.Start(new LogItem[0]);
            var result = tracker.Check(new[] { Warning("練習失誤"), e1 });
            Assert.Equal(1, result.Count);
            Assert.Same(e1, result.First);
            Assert.Same(e1, result.Latest);
        }

        [Fact]
        public void Errors_logged_before_the_first_collapse_baseline_count()
        {
            // 載入外掛時日誌頁還沒有任何快照就摺起來；之前記下的錯誤要算成新的。
            var tracker = new NewErrorTracker();
            tracker.Start(new LogItem[0]);
            Assert.Equal(1, tracker.Check(new[] { Error("遊戲資料載入失敗") }).Count);
        }

        [Fact]
        public void Stop_clears_the_baseline()
        {
            var e1 = Error("e1");
            var tracker = new NewErrorTracker();
            tracker.Start(new[] { e1 });
            tracker.Stop();
            Assert.False(tracker.Tracking);
            Assert.Equal(0, tracker.Check(new[] { e1, Error("e2") }).Count);
        }

        [Fact]
        public void Restarting_uses_the_new_baseline()
        {
            var e1 = Error("e1");
            var e2 = Error("e2");
            var tracker = new NewErrorTracker();
            tracker.Start(new LogItem[0]);
            Assert.Equal(1, tracker.Check(new[] { e1 }).Count);

            tracker.Start(new[] { e1 });
            var result = tracker.Check(new[] { e1, e2 });
            Assert.Equal(1, result.Count);
            Assert.Same(e2, result.First);
        }

        [Fact]
        public void Baseline_items_that_were_dropped_do_not_matter()
        {
            // 每類日誌有上限，最舊的會被丟掉。
            var e1 = Error("e1");
            var e2 = Error("e2");
            var e3 = Error("e3");
            var tracker = new NewErrorTracker();
            tracker.Start(new[] { e1, e2 });
            var result = tracker.Check(new[] { e2, e3 });
            Assert.Equal(1, result.Count);
            Assert.Same(e3, result.First);
        }

        [Fact]
        public void Null_inputs_are_empty()
        {
            var tracker = new NewErrorTracker();
            tracker.Start(null);
            Assert.True(tracker.Tracking);
            Assert.Equal(0, tracker.Check(null).Count);
        }

        [Fact]
        public void Hint_text()
        {
            Assert.Equal("⚠ 外掛錯誤 3 則，點這裡查看", NewErrorTracker.HintText(3));
        }

        [Fact]
        public void Describe_uses_time_and_first_line()
        {
            var item = Error("時間軸節點「X」執行失敗：Boom\r\n   at A.B()");
            Assert.Equal("21:05:09 時間軸節點「X」執行失敗：Boom", NewErrorTracker.Describe(item));
        }

        [Fact]
        public void Describe_truncates_long_first_line()
        {
            var item = Error(new string('字', 250));
            Assert.Equal("21:05:09 " + new string('字', 200) + "…", NewErrorTracker.Describe(item));
        }
    }
}
