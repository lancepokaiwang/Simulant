namespace Simulant.Simulation.Runtime
{
    /// <summary>讀條在出手紀錄裡怎麼結束（繁中服分支（2026-12-19）新增，見 <see cref="LocalPlayerCastTracker"/>）。</summary>
    internal readonly struct LocalPlayerCastEnd
    {
        internal LocalPlayerCastEnd(object request, bool completed, bool discard)
        {
            Request = request;
            Completed = completed;
            Discard = discard;
        }

        /// <summary>沒有要結束的讀條。</summary>
        internal static LocalPlayerCastEnd None => default(LocalPlayerCastEnd);

        /// <summary>要結束的讀條請求；null 表示沒有。</summary>
        internal object Request { get; }

        /// <summary>讀完（外掛已經結算），不是被取消。</summary>
        internal bool Completed { get; }

        /// <summary>沒有讀完，客戶端也從來沒有真的開始讀這個條（例如請求被退回）：紀錄要丟掉，不留一段很短的假讀條。</summary>
        internal bool Discard { get; }

        internal bool IsNone => Request == null;
    }

    /// <summary>
    /// 本機角色出手紀錄裡「目前這段讀條」的狀態（繁中服分支（2026-12-19）新增，絕 亞歷山大殲滅戰 P4 靜止命令）。
    /// 從 SimActionService 抽出來的純邏輯，方便單元測試：SimActionService 不改原作者判斷讀條結束的程式，
    /// 而是在每一輪處理完技能請求後比對「還在等待結算的讀條請求（_pendingCast）」有沒有換掉，換掉了就結束這段讀條。
    /// 讀完與否看這一輪有沒有把它交給結算（QueueCapturedResult → <see cref="MarkCompleted"/>）；
    /// 客戶端有沒有真的在讀這個條看讀條的位移追蹤（_castOrigin）有沒有對上它的序號（<see cref="MarkSeen"/>）。
    /// 不是執行緒安全的，呼叫端要和 _pendingCast 一樣在 SimActionService._gate 內使用。
    /// </summary>
    internal sealed class LocalPlayerCastTracker
    {
        private object _request;
        private bool _completed, _seen;

        /// <summary>目前記著、還沒結束的讀條請求；沒有時為 null。</summary>
        internal object Current => _request;

        /// <summary>
        /// 開始記一段新的讀條。傳回要先結束的上一段（沒有，或是同一個請求時為 <see cref="LocalPlayerCastEnd.None"/>）。
        /// 正常情況下上一段在前一輪就已經結束，這裡只是保險。
        /// </summary>
        internal LocalPlayerCastEnd Begin(object request)
        {
            if (request == null || ReferenceEquals(request, _request))
                return LocalPlayerCastEnd.None;

            var previous = End();
            _request = request;
            _completed = false;
            _seen = false;
            return previous;
        }

        /// <summary>這個讀條請求已經交給結算（讀完）。不是目前這段時不做事。</summary>
        internal void MarkCompleted(object request)
        {
            if (request != null && ReferenceEquals(request, _request))
                _completed = true;
        }

        /// <summary>客戶端確實在讀這個條。不是目前這段時不做事。</summary>
        internal void MarkSeen(object request)
        {
            if (request != null && ReferenceEquals(request, _request))
                _seen = true;
        }

        /// <summary>
        /// 一輪處理完之後呼叫：目前這段已經不是還在等待結算的讀條請求（<paramref name="pending"/>）時就結束它。
        /// 讀完、取消、被打斷、換成下一招都會讓 pending 換掉或清空。
        /// </summary>
        internal LocalPlayerCastEnd EndIfNotPending(object pending)
            => _request != null && !ReferenceEquals(pending, _request) ? End() : LocalPlayerCastEnd.None;

        /// <summary>結束目前這段（不再追蹤讀條時）。沒有時傳回 <see cref="LocalPlayerCastEnd.None"/>。</summary>
        internal LocalPlayerCastEnd End()
        {
            if (_request == null)
                return LocalPlayerCastEnd.None;

            var end = new LocalPlayerCastEnd(_request, _completed, discard: !_completed && !_seen);
            _request = null;
            _completed = false;
            _seen = false;
            return end;
        }
    }
}
