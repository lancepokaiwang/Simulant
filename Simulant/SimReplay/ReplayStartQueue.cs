namespace Simulant.SimReplay
{
    /// <summary>
    /// 重播開始的排隊（繁中服分支新增，重播跳轉）。開始重播要先恢復場地（非同步、要等），
    /// 這段期間又按播放或跳轉時，不另外開始，記下來交給進行中的那次；只留最新的一次。只在介面執行緒使用。
    /// </summary>
    internal sealed class ReplayStartQueue<T>
    {
        private bool _busy;
        private bool _hasPending;
        private T _pending;

        /// <summary>有一次開始正在進行（恢復場地中）。</summary>
        internal bool IsBusy => _busy;

        /// <summary>沒有在開始中時成為負責開始的那次並傳回 true；開始中時記下 request（覆蓋較舊的）並傳回 false。</summary>
        internal bool TryBegin(T request)
        {
            if (!_busy)
            {
                _busy = true;
                return true;
            }

            _pending = request;
            _hasPending = true;
            return false;
        }

        /// <summary>取出開始中收到的最新請求；沒有時傳回 false。</summary>
        internal bool TakePending(out T request)
        {
            request = _pending;
            var had = _hasPending;
            _pending = default(T);
            _hasPending = false;
            return had;
        }

        /// <summary>負責開始的那次結束（成功或放棄）；還沒取出的請求一併丟掉。</summary>
        internal void End()
        {
            _busy = false;
            _pending = default(T);
            _hasPending = false;
        }
    }
}
