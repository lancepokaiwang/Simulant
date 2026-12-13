using System;
using System.Threading;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 浮動視窗和它所屬的重播之間的連結（繁中服分支新增，最終審查 I-1）。
    /// 外掛自己關掉視窗（開始下一場、換一個重播）之前先 <see cref="Detach"/>，
    /// 視窗關閉時送出的「停止」就不會停掉剛開始的模擬；使用者按 ✕ 時連結還在，照常停止。
    /// 在關閉視窗的同一個執行緒上、關閉之前呼叫 Detach，所以不需要等待另一個執行緒。
    /// </summary>
    internal sealed class ReplayWindowLink
    {
        private int _detached;

        internal bool IsDetached => Volatile.Read(ref _detached) != 0;

        internal void Detach() => Interlocked.Exchange(ref _detached, 1);

        /// <summary>包裝一個動作：連結斷開之後呼叫就什麼都不做。</summary>
        internal Action Guard(Action action) => () =>
        {
            if (!IsDetached)
                action?.Invoke();
        };
    }
}
