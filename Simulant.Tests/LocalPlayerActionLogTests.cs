using Simulant.Simulation.Runtime;
using System.Threading.Tasks;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>本機角色的出手紀錄（繁中服分支（2026-12-19），絕 亞歷山大殲滅戰 P4 靜止命令）。</summary>
    public class LocalPlayerActionLogTests
    {
        [Fact]
        public void Instant_actions_and_auto_attacks_count_inside_the_window_including_endpoints()
        {
            var log = new LocalPlayerActionLog();
            log.Record(10, 7, LocalPlayerActionKind.AutoAttack);
            log.Record(20, 3543, LocalPlayerActionKind.Instant);

            Assert.True(log.ActedBetween(9.7, 10.3));
            Assert.True(log.ActedBetween(10, 10));
            Assert.True(log.ActedBetween(19.5, 20));
            Assert.False(log.ActedBetween(10.01, 19.99));
            Assert.False(log.ActedBetween(0, 9.99));
            Assert.False(log.ActedBetween(20.01, 30));
        }

        [Fact]
        public void A_cast_spanning_the_whole_window_counts()
        {
            var log = new LocalPlayerActionLog();
            var request = new object();
            log.BeginCast(request, 10, 25871, 2.5);

            Assert.True(log.ActedBetween(11, 11.5));
            Assert.False(log.ActedBetween(12.6, 13));
            Assert.False(log.ActedBetween(9, 9.9));
        }

        [Fact]
        public void A_cancelled_cast_ends_when_it_was_cancelled()
        {
            var log = new LocalPlayerActionLog();
            var request = new object();
            log.BeginCast(request, 10, 25871, 2.5);
            log.EndCast(request, 11, completed: false);

            Assert.True(log.ActedBetween(10.9, 11.2));
            Assert.False(log.ActedBetween(11.2, 11.5));
        }

        [Fact]
        public void A_completed_cast_lasts_until_the_cast_bar_ends()
        {
            var log = new LocalPlayerActionLog();
            var early = new object();
            // 外掛在進入滑步窗口時就結算：結束記在預計的 12.5 秒，不是 12 秒。
            log.BeginCast(early, 10, 25871, 2.5);
            log.EndCast(early, 12, completed: true);
            Assert.True(log.ActedBetween(12.3, 12.4));
            Assert.False(log.ActedBetween(12.6, 13));

            var late = new object();
            log.BeginCast(late, 20, 25871, 2.5);
            log.EndCast(late, 23, completed: true);
            Assert.True(log.ActedBetween(22.8, 22.9));
        }

        [Fact]
        public void A_cast_without_an_end_notice_is_bounded_by_its_expected_length()
        {
            var log = new LocalPlayerActionLog();
            log.BeginCast(new object(), 10, 25871, 1.5);

            Assert.True(log.ActedBetween(11.4, 11.6));
            Assert.False(log.ActedBetween(11.6, 100));
        }

        [Fact]
        public void Ending_an_unknown_or_already_ended_cast_changes_nothing()
        {
            var log = new LocalPlayerActionLog();
            var request = new object();
            log.BeginCast(request, 10, 25871, 2.5);
            log.EndCast(new object(), 10.5, completed: false);
            Assert.True(log.ActedBetween(11, 11.5));

            log.EndCast(request, 11, completed: false);
            log.EndCast(request, 12, completed: true);
            Assert.False(log.ActedBetween(11.2, 13));
            Assert.Equal(1, log.Count);
        }

        [Fact]
        public void A_cast_end_is_never_before_its_start()
        {
            var log = new LocalPlayerActionLog();
            var request = new object();
            log.BeginCast(request, 10, 25871, 2.5);
            log.EndCast(request, 9, completed: false);

            var record = Assert.Single(log.Between(0, 100));
            Assert.Equal(10, record.Start);
            Assert.Equal(10, record.End);
        }

        [Fact]
        public void Keeps_only_the_latest_records()
        {
            var log = new LocalPlayerActionLog();
            var first = new object();
            log.BeginCast(first, 0, 1, 0.5);
            for (var i = 1; i < LocalPlayerActionLog.Capacity + 10; i++)
                log.Record(i, (uint)i, LocalPlayerActionKind.Instant);

            Assert.Equal(LocalPlayerActionLog.Capacity, log.Count);
            Assert.False(log.ActedBetween(0, 9.5));
            Assert.True(log.ActedBetween(10, 10));
            Assert.True(log.ActedBetween(LocalPlayerActionLog.Capacity + 9, LocalPlayerActionLog.Capacity + 9));

            // 已經被擠掉的讀條再結束也不會動到其他紀錄。
            log.EndCast(first, 100, completed: true);
            Assert.False(log.ActedBetween(90, 110));
        }

        [Fact]
        public void Invalid_ranges_and_times_are_ignored()
        {
            var log = new LocalPlayerActionLog();
            log.Record(double.NaN, 1, LocalPlayerActionKind.Instant);
            log.Record(double.PositiveInfinity, 1, LocalPlayerActionKind.Instant);
            log.BeginCast(new object(), double.NaN, 1, 2);
            Assert.Equal(0, log.Count);

            log.Record(10, 1, LocalPlayerActionKind.Instant);
            Assert.False(log.ActedBetween(11, 9));
            Assert.False(log.ActedBetween(double.NaN, 20));
            Assert.Empty(log.Between(11, 9));
        }

        [Fact]
        public void Between_lists_overlapping_records_in_start_order()
        {
            var log = new LocalPlayerActionLog();
            log.Record(12, 3, LocalPlayerActionKind.Instant);
            log.BeginCast(new object(), 10, 2, 3);
            log.Record(11, 7, LocalPlayerActionKind.AutoAttack);
            log.Record(30, 4, LocalPlayerActionKind.Instant);

            var records = log.Between(10.5, 12);
            Assert.Equal(3, records.Length);
            Assert.Equal(LocalPlayerActionKind.Cast, records[0].Kind);
            Assert.Equal(LocalPlayerActionKind.AutoAttack, records[1].Kind);
            Assert.Equal(3u, records[2].ActionId);
            Assert.Equal("讀條 2 10.000～13.000", records[0].ToString());
            Assert.Equal("普攻 7 11.000", records[1].ToString());
        }

        [Fact]
        public void Clear_forgets_everything()
        {
            var log = new LocalPlayerActionLog();
            var request = new object();
            log.BeginCast(request, 10, 2, 3);
            log.Record(11, 7, LocalPlayerActionKind.AutoAttack);
            log.Clear();

            Assert.Equal(0, log.Count);
            Assert.False(log.ActedBetween(0, 100));
            log.EndCast(request, 12, completed: true);
            Assert.False(log.ActedBetween(0, 100));
        }

        [Fact]
        public void Ending_a_cast_returns_the_closed_record()
        {
            var log = new LocalPlayerActionLog();
            var request = new object();
            log.BeginCast(request, 10, 25871, 2.5);

            Assert.True(log.EndCast(request, 12, completed: true, out var record));
            Assert.Equal((10.0, 12.5, 25871u, LocalPlayerActionKind.Cast), (record.Start, record.End, record.ActionId, record.Kind));
            Assert.False(log.EndCast(request, 13, completed: false, out _));
            Assert.False(log.EndCast(new object(), 13, completed: false, out _));
        }

        [Fact]
        public void A_discarded_cast_leaves_no_trace_and_keeps_the_order()
        {
            var log = new LocalPlayerActionLog();
            var request = new object();
            log.Record(9, 7, LocalPlayerActionKind.AutoAttack);
            log.BeginCast(request, 10, 25871, 2.5);
            log.Record(10.5, 3543, LocalPlayerActionKind.Instant);

            Assert.True(log.DiscardCast(request));
            Assert.Equal(2, log.Count);
            Assert.False(log.ActedBetween(11, 12.5));
            var records = log.Between(0, 100);
            Assert.Equal(new[] { 7u, 3543u }, new[] { records[0].ActionId, records[1].ActionId });

            // 丟掉之後還能照常寫入，而且不會覆蓋到舊的紀錄。
            log.Record(20, 1, LocalPlayerActionKind.Instant);
            Assert.Equal(3, log.Count);
            Assert.True(log.ActedBetween(9, 9));
            Assert.True(log.ActedBetween(20, 20));

            Assert.False(log.DiscardCast(request));
            Assert.False(log.DiscardCast(null));
        }

        [Fact]
        public void Discarding_from_a_full_buffer_keeps_the_rest()
        {
            var log = new LocalPlayerActionLog();
            for (var i = 0; i < LocalPlayerActionLog.Capacity + 5; i++)
                log.Record(i, (uint)i, LocalPlayerActionKind.Instant);
            var request = new object();
            log.BeginCast(request, 1000, 1, 2);

            Assert.True(log.DiscardCast(request));
            Assert.Equal(LocalPlayerActionLog.Capacity - 1, log.Count);
            Assert.False(log.ActedBetween(999, 1003));
            Assert.True(log.ActedBetween(LocalPlayerActionLog.Capacity + 4, LocalPlayerActionLog.Capacity + 4));
            Assert.True(log.ActedBetween(6, 6));
            Assert.False(log.ActedBetween(5, 5));
        }

        [Fact]
        public void Replayed_spans_are_recorded_as_given()
        {
            var log = new LocalPlayerActionLog();
            log.RecordSpan(10, 12.5, 25871, LocalPlayerActionKind.Cast);
            log.RecordSpan(20, 20, 7, LocalPlayerActionKind.AutoAttack);
            log.RecordSpan(30, 29, 3543, LocalPlayerActionKind.Instant);
            log.RecordSpan(double.NaN, 1, 1, LocalPlayerActionKind.Instant);
            log.RecordSpan(40, double.NaN, 2, LocalPlayerActionKind.Instant);

            Assert.Equal(4, log.Count);
            Assert.True(log.ActedBetween(12, 12.4));
            Assert.False(log.ActedBetween(12.6, 19.9));
            Assert.True(log.ActedBetween(20, 20));
            var late = log.Between(29.5, 45);
            Assert.Equal((30.0, 30.0), (late[0].Start, late[0].End));
            Assert.Equal((40.0, 40.0), (late[1].Start, late[1].End));
        }

        [Fact]
        public void Concurrent_writers_and_readers_do_not_corrupt_the_buffer()
        {
            var log = new LocalPlayerActionLog();
            Parallel.For(0, 4000, i =>
            {
                switch (i % 4)
                {
                    case 0:
                        log.Record(i, 7, LocalPlayerActionKind.AutoAttack);
                        break;
                    case 1:
                        var request = new object();
                        log.BeginCast(request, i, 1, 1);
                        log.EndCast(request, i + 0.5, completed: i % 8 == 1);
                        break;
                    case 2:
                        log.ActedBetween(i - 10, i);
                        break;
                    default:
                        log.Between(i - 10, i);
                        break;
                }
            });

            Assert.Equal(LocalPlayerActionLog.Capacity, log.Count);
            Assert.Equal(LocalPlayerActionLog.Capacity, log.Between(double.NegativeInfinity, double.PositiveInfinity).Length);
        }
    }
}
