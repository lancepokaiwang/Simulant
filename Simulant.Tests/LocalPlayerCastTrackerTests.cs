using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 本機角色讀條在出手紀錄裡何時結束、算讀完還是取消（繁中服分支（2026-12-19），絕 亞歷山大殲滅戰 P4 靜止命令）。
    /// 照 SimActionService 的用法：開始讀條時 Begin，交給結算時 MarkCompleted，客戶端確實在讀時 MarkSeen，
    /// 每一輪處理完用還在等待結算的讀條請求（_pendingCast）呼叫 EndIfNotPending。
    /// </summary>
    public class LocalPlayerCastTrackerTests
    {
        [Fact]
        public void Nothing_ends_while_the_cast_is_still_pending()
        {
            var tracker = new LocalPlayerCastTracker();
            var request = new object();
            Assert.True(tracker.Begin(request).IsNone);
            tracker.MarkSeen(request);

            Assert.True(tracker.EndIfNotPending(request).IsNone);
            Assert.Same(request, tracker.Current);
        }

        [Fact]
        public void A_cast_handed_to_resolution_ends_as_completed()
        {
            // 進入滑步窗口：QueueCapturedResult 之後 _pendingCast 清空。
            var tracker = new LocalPlayerCastTracker();
            var request = new object();
            tracker.Begin(request);
            tracker.MarkSeen(request);
            tracker.MarkCompleted(request);

            var end = tracker.EndIfNotPending(null);
            Assert.Same(request, end.Request);
            Assert.True(end.Completed);
            Assert.False(end.Discard);
            Assert.Null(tracker.Current);
        }

        [Fact]
        public void A_cast_cleared_without_resolution_ends_as_cancelled()
        {
            // 移動、主動取消、被打斷：_pendingCast 清空但沒有交給結算。
            var tracker = new LocalPlayerCastTracker();
            var request = new object();
            tracker.Begin(request);
            tracker.MarkSeen(request);

            var end = tracker.EndIfNotPending(null);
            Assert.Same(request, end.Request);
            Assert.False(end.Completed);
            Assert.False(end.Discard);
        }

        [Fact]
        public void A_cast_the_client_never_started_is_discarded()
        {
            // 送出讀條請求，但客戶端從來沒有讀（請求被退回）：不留一段很短的假讀條。
            var tracker = new LocalPlayerCastTracker();
            var request = new object();
            tracker.Begin(request);

            var end = tracker.EndIfNotPending(null);
            Assert.Same(request, end.Request);
            Assert.True(end.Discard);
        }

        [Fact]
        public void A_completed_cast_is_kept_even_if_never_seen_casting()
        {
            // 兩次輪詢之間就讀完的情況（客戶端已經不在讀條，但讀條時間已經走完）仍然算讀完。
            var tracker = new LocalPlayerCastTracker();
            var request = new object();
            tracker.Begin(request);
            tracker.MarkCompleted(request);

            var end = tracker.EndIfNotPending(null);
            Assert.True(end.Completed);
            Assert.False(end.Discard);
        }

        [Fact]
        public void Starting_the_next_cast_in_the_same_round_ends_the_previous_one()
        {
            var tracker = new LocalPlayerCastTracker();
            var first = new object();
            var second = new object();
            tracker.Begin(first);
            tracker.MarkSeen(first);

            // 同一輪裡下一招的請求先開始：上一段在 Begin 時結束（沒有交給結算，算取消）。
            var previous = tracker.Begin(second);
            Assert.Same(first, previous.Request);
            Assert.False(previous.Completed);
            Assert.False(previous.Discard);
            Assert.Same(second, tracker.Current);

            // 這一輪結束時 _pendingCast 是第二招，不再結束任何東西。
            Assert.True(tracker.EndIfNotPending(second).IsNone);
            // 第二招換成別的請求（例如第三招）時就結束。
            Assert.Same(second, tracker.EndIfNotPending(new object()).Request);
        }

        [Fact]
        public void Marks_for_other_requests_are_ignored()
        {
            var tracker = new LocalPlayerCastTracker();
            var request = new object();
            tracker.Begin(request);
            tracker.MarkSeen(new object());
            tracker.MarkCompleted(new object());
            tracker.MarkSeen(null);
            tracker.MarkCompleted(null);

            var end = tracker.End();
            Assert.False(end.Completed);
            Assert.True(end.Discard);
        }

        [Fact]
        public void Beginning_the_same_request_twice_keeps_its_state()
        {
            var tracker = new LocalPlayerCastTracker();
            var request = new object();
            tracker.Begin(request);
            tracker.MarkCompleted(request);

            Assert.True(tracker.Begin(request).IsNone);
            Assert.True(tracker.End().Completed);
            Assert.True(tracker.Begin(null).IsNone);
            Assert.Null(tracker.Current);
        }

        [Fact]
        public void Ending_without_a_cast_returns_none()
        {
            var tracker = new LocalPlayerCastTracker();
            Assert.True(tracker.End().IsNone);
            Assert.True(tracker.EndIfNotPending(null).IsNone);
            Assert.True(tracker.EndIfNotPending(new object()).IsNone);
        }

        [Fact]
        public void State_is_reset_for_the_next_cast()
        {
            var tracker = new LocalPlayerCastTracker();
            var first = new object();
            tracker.Begin(first);
            tracker.MarkSeen(first);
            tracker.MarkCompleted(first);
            tracker.End();

            var second = new object();
            tracker.Begin(second);
            var end = tracker.End();
            Assert.False(end.Completed);
            Assert.True(end.Discard);
        }
    }
}
