using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>模擬隊員的停手時段規則（繁中服分支（2026-12-19），絕 亞歷山大殲滅戰 P4 行動／靜止命令）。</summary>
    public class BehaviorQuietWindowTests
    {
        [Fact]
        public void No_window_never_takes_effect_so_behaviour_is_unchanged()
        {
            var none = BehaviorQuietWindow.None;
            Assert.False(none.InEffect(0));
            Assert.False(none.InEffect(1e6));
            Assert.False(none.BlocksAction(0, 0));
            Assert.False(none.BlocksAction(500, 1.7));

            // 結構的預設值就是沒有時段。
            var empty = default(BehaviorQuietWindow);
            Assert.False(empty.InEffect(0));
            Assert.False(empty.BlocksAction(0, 1.7));
            Assert.Equal(0, empty.SegmentCount);
            Assert.False(empty.TryGetBlockingSegment(0, 0, out _, out _));
        }

        [Fact]
        public void Takes_effect_from_the_call_until_the_end_including_the_lead_in()
        {
            var window = BehaviorQuietWindow.None.Merge(5, 10, 12);
            Assert.True(window.InEffect(6));
            Assert.True(window.InEffect(10));
            Assert.True(window.InEffect(11.99));
            Assert.False(window.InEffect(12));
            Assert.False(window.InEffect(20));
        }

        [Fact]
        public void Blocks_actions_whose_cast_and_tail_would_reach_the_window()
        {
            var window = new BehaviorQuietWindow(10, 12);
            var tail = BehaviorQuietWindow.ActionTailSeconds;

            // 讀條 1.7 秒：讀完加出招動作要在 10 秒之前結束。
            Assert.False(window.BlocksAction(10 - 1.7 - tail - 0.01, 1.7));
            Assert.True(window.BlocksAction(10 - 1.7 - tail + 0.01, 1.7));
            // 瞬發只看出招動作。
            Assert.False(window.BlocksAction(10 - tail - 0.01, 0));
            Assert.True(window.BlocksAction(10 - tail + 0.01, 0));
            // 時段內一律不出手，時段結束後照常。
            Assert.True(window.BlocksAction(11, 0));
            Assert.False(window.BlocksAction(12, 0));
            Assert.False(window.BlocksAction(12, 1.7));
        }

        [Fact]
        public void Negative_cast_time_counts_as_instant()
        {
            var window = new BehaviorQuietWindow(10, 12);
            Assert.Equal(window.BlocksAction(9.2, 0), window.BlocksAction(9.2, -1));
        }

        [Fact]
        public void No_allowed_action_ever_overlaps_the_window()
        {
            // 照 UpdateAction 的節奏（每 0.1 秒檢查一次、出手後 2.5 秒才能再出手）走一遍，
            // 確認被允許的每一次出手，動作都在時段開始前結束，或在時段結束後才開始。
            var window = BehaviorQuietWindow.None.Merge(0, 20, 22);
            var tail = BehaviorQuietWindow.ActionTailSeconds;
            foreach (var cast in new[] { 0.0, 1.2, 1.7 })
            {
                var next = 0.0;
                var started = 0;
                for (var step = 0; step <= 400; step++)
                {
                    var now = step * 0.1;
                    if (now < next || window.BlocksAction(now, cast))
                        continue;

                    started++;
                    Assert.True(now + cast + tail <= window.From || now >= window.Until,
                        $"讀條 {cast} 秒的技能在 {now:0.0} 秒開始，會碰到停手時段。");
                    next = now + System.Math.Max(2.5, cast);
                }

                Assert.True(started > 0);
            }
        }

        [Fact]
        public void Overlapping_or_touching_windows_merge_and_only_extend()
        {
            var window = new BehaviorQuietWindow(10, 12);

            var overlapping = window.Merge(11, 11.5, 13);
            Assert.Equal(1, overlapping.SegmentCount);
            Assert.Equal((10.0, 13.0), overlapping.Segment(0));

            var shorter = window.Merge(9, 10.5, 11);
            Assert.Equal(1, shorter.SegmentCount);
            Assert.Equal((10.0, 12.0), shorter.Segment(0));

            // 端點相接也合成一段。
            var touching = window.Merge(9, 12, 14);
            Assert.Equal(1, touching.SegmentCount);
            Assert.Equal((10.0, 14.0), touching.Segment(0));

            var earlier = window.Merge(5, 8, 10.5);
            Assert.Equal(1, earlier.SegmentCount);
            Assert.Equal((8.0, 12.0), earlier.Segment(0));

            var first = BehaviorQuietWindow.None.Merge(3, 7, 9);
            Assert.Equal((7.0, 9.0), first.Segment(0));
            Assert.Equal(7, first.From);
            Assert.Equal(9, first.Until);
        }

        [Fact]
        public void Disjoint_windows_stay_separate_and_actions_resume_in_the_gap()
        {
            // 前一段 [100, 102] 還沒到期時再叫 [110, 112]：兩段分開保存，中間的空檔照常出手。
            var window = new BehaviorQuietWindow(100, 102).Merge(101, 110, 112);
            Assert.Equal(2, window.SegmentCount);
            Assert.Equal((100.0, 102.0), window.Segment(0));
            Assert.Equal((110.0, 112.0), window.Segment(1));
            Assert.Equal(100, window.From);
            Assert.Equal(112, window.Until);

            Assert.True(window.BlocksAction(101, 0));
            Assert.False(window.BlocksAction(102, 0));
            Assert.False(window.BlocksAction(105, 1.7));
            Assert.True(window.BlocksAction(110 - BehaviorQuietWindow.ActionTailSeconds + 0.01, 0));
            Assert.True(window.BlocksAction(111, 0));
            Assert.False(window.BlocksAction(112, 0));

            // 轉向、閒晃、回近戰照規則停到最後一段結束（第二次呼叫起就在準備期內）。
            Assert.True(window.InEffect(105));
            Assert.False(window.InEffect(112));

            // 合併後的順序與呼叫順序無關；第三段把前兩段接起來時合成一段。
            var reversed = new BehaviorQuietWindow(110, 112).Merge(99, 100, 102);
            Assert.Equal((100.0, 102.0), reversed.Segment(0));
            Assert.Equal((110.0, 112.0), reversed.Segment(1));
            var bridged = window.Merge(101, 101.5, 110);
            Assert.Equal(1, bridged.SegmentCount);
            Assert.Equal((100.0, 112.0), bridged.Segment(0));
        }

        [Fact]
        public void Expired_windows_are_dropped_when_merging()
        {
            var window = new BehaviorQuietWindow(10, 12);

            var replaced = window.Merge(12.5, 20, 22);
            Assert.Equal(1, replaced.SegmentCount);
            Assert.Equal((20.0, 22.0), replaced.Segment(0));

            // 剛好在結束那一刻呼叫：舊的已經到期。
            var atEnd = window.Merge(12, 20, 22);
            Assert.Equal(1, atEnd.SegmentCount);
            Assert.Equal((20.0, 22.0), atEnd.Segment(0));

            // 兩段中第一段到期、第二段還在：只留第二段和新的一段。
            var twoLeft = window.Merge(11, 20, 22).Merge(15, 30, 31);
            Assert.Equal(2, twoLeft.SegmentCount);
            Assert.Equal((20.0, 22.0), twoLeft.Segment(0));
            Assert.Equal((30.0, 31.0), twoLeft.Segment(1));
        }

        [Fact]
        public void Reports_the_segment_that_blocks_an_action()
        {
            var window = new BehaviorQuietWindow(100, 102).Merge(90, 110, 112);
            var tail = BehaviorQuietWindow.ActionTailSeconds;

            Assert.True(window.TryGetBlockingSegment(99.5, 0, out var from, out var until));
            Assert.Equal((100.0, 102.0), (from, until));

            // 讀條會碰到第二段（第一段已經過了）。
            Assert.True(window.TryGetBlockingSegment(110 - 1.7 - tail + 0.01, 1.7, out from, out until));
            Assert.Equal((110.0, 112.0), (from, until));

            Assert.False(window.TryGetBlockingSegment(105, 0, out from, out until));
            Assert.True(double.IsNaN(from) && double.IsNaN(until));
        }

        [Fact]
        public void Describes_its_segments_for_the_trace_log()
        {
            Assert.Equal("（無）", BehaviorQuietWindow.None.ToString());
            Assert.Equal("100.000～102.000、110.000～112.500",
                new BehaviorQuietWindow(100, 102).Merge(101, 110, 112.5).ToString());
        }

        [Fact]
        public void Validates_finite_ordered_bounds()
        {
            Assert.True(BehaviorQuietWindow.IsValid(10, 12));
            Assert.True(BehaviorQuietWindow.IsValid(10, 10));
            Assert.False(BehaviorQuietWindow.IsValid(12, 10));
            Assert.False(BehaviorQuietWindow.IsValid(double.NaN, 10));
            Assert.False(BehaviorQuietWindow.IsValid(10, double.PositiveInfinity));
            Assert.False(BehaviorQuietWindow.IsValid(double.NegativeInfinity, 10));
        }
    }
}
