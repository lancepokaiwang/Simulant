using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>模擬隊員的停手時段規則（繁中服分支（2026-12-19），絕亞 P4 行動／靜止命令）。</summary>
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

            // 結構的預設值（Until = 0）在會話時間（從 0 開始）裡也不會生效。
            var empty = default(BehaviorQuietWindow);
            Assert.False(empty.InEffect(0));
            Assert.False(empty.BlocksAction(0, 1.7));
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
        public void Merging_while_pending_only_extends_and_after_expiry_replaces()
        {
            var window = new BehaviorQuietWindow(10, 12);

            var overlapping = window.Merge(11, 11.5, 13);
            Assert.Equal(10, overlapping.From);
            Assert.Equal(13, overlapping.Until);

            var shorter = window.Merge(9, 10.5, 11);
            Assert.Equal(10, shorter.From);
            Assert.Equal(12, shorter.Until);

            // 還沒到期時連兩段之間的空檔也停手（只會變長）。
            var later = window.Merge(11, 20, 22);
            Assert.Equal(10, later.From);
            Assert.Equal(22, later.Until);

            var replaced = window.Merge(12.5, 20, 22);
            Assert.Equal(20, replaced.From);
            Assert.Equal(22, replaced.Until);

            var first = BehaviorQuietWindow.None.Merge(3, 7, 9);
            Assert.Equal(7, first.From);
            Assert.Equal(9, first.Until);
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
