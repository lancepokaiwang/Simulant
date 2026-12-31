using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.ACT
{
    /// <summary>按 OverlayPlugin 的游戏战斗状态变化区分相邻两轮模拟。</summary>
    internal sealed class ACTCombatStart
    {
        private readonly object _gate = new object();
        private TaskCompletionSource<bool> _nextEntry = new TaskCompletionSource<bool>();
        private TaskCompletionSource<bool> _pendingExit;

        internal void Read(string line)
        {
            // 260 的四个字段依次是 ACT 状态、游戏状态、ACT 是否变化、游戏是否变化。
            var fields = line.Split('|');
            if (fields.Length < 6 || fields[5] != "1")
                return;

            lock (_gate)
            {
                if (fields[3] == "1")
                {
                    _pendingExit = _pendingExit ?? new TaskCompletionSource<bool>();
                    _nextEntry.SetResult(true);
                    _nextEntry = new TaskCompletionSource<bool>();
                }
                else if (fields[3] == "0")
                {
                    _pendingExit?.SetResult(true);
                    _pendingExit = null;
                }
            }
        }

        /// <summary>
        /// 繁中服分支：原作者等不到日誌時中止開場；這裡改成照樣進戰、傳回警告（沒裝或沒開 OverlayPlugin 時仍可練習）。
        /// </summary>
        /// <returns>等不到日誌時的說明；一切正常時為 null。</returns>
        internal string Wait(Action enterCombat, CancellationToken cancellation, int timeout = 1000)
        {
            // 快速重开时，若上一轮脱战尚未被轮询到，立即进战会让两轮之间的状态变化消失。
            Task exit;
            lock (_gate)
                exit = _pendingExit?.Task;
            var missedExit = exit != null && !exit.Wait(timeout, cancellation);
            if (missedExit)
                lock (_gate)
                    // 沒等到的脫戰不再等，下一輪不會為同一次多等一秒。
                    if (_pendingExit?.Task == exit)
                        _pendingExit = null;

            // 在请求进战前取出本轮信号，避免漏掉调用期间到达的日志。
            Task entry;
            lock (_gate)
                entry = _nextEntry.Task;
            cancellation.ThrowIfCancellationRequested();
            enterCombat();
            var missedEntry = !entry.Wait(timeout, cancellation);
            if (missedEntry)
                return "沒有收到遊戲進戰日誌（104），觸發器不一定會初始化。請檢查 OverlayPlugin 是否已啟用並正常運作；不使用觸發器時可以關閉「生成 ACT 日誌」。";
            return missedExit ? "沒有收到上一輪的遊戲脫戰日誌（104），觸發器不一定會重置。請檢查 OverlayPlugin。" : null;
        }
    }
}
