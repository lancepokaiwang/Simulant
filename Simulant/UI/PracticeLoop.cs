using System;

namespace Simulant.UI
{
    // 由 UI 計時器輪詢。每次成功啟動的練習只能消費一次完成訊號。
    internal sealed class PracticeLoop
    {
        private DateTime? _nextAt;
        private bool _started;
        internal bool HasNextRound => _started;
        internal int Round { get; private set; }
        internal int Total { get; private set; }

        internal void Begin(int total)
        {
            Cancel();
            Round = 1;
            Total = total;
        }

        internal void Cancel()
        {
            _started = false;
            _nextAt = null;
            Round = Total = 0;
        }

        internal void SessionStarted()
        {
            _nextAt = null;
            _started = Round < Total;
        }

        internal bool TryAdvance(DateTime now, bool preparing, bool completed)
        {
            if (!_started || preparing || !completed)
                return false;
            if (!_nextAt.HasValue)
                _nextAt = now.AddSeconds(3);
            if (now < _nextAt.Value)
                return false;
            _started = false;
            _nextAt = null;
            Round++;
            return true;
        }
    }
}
