using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 把重播檔的行寫進檔案（繁中服分支新增）。呼叫端（排程執行緒、遊戲執行緒）只把行放進佇列，
    /// 實際寫檔在專用的背景執行緒進行，磁碟再慢也不會卡住模擬。
    /// 任何錯誤（開不了檔、寫入失敗、佇列滿了）都只回報一次並停止記錄，不會丟例外給呼叫端。
    /// </summary>
    internal sealed class SimReplayWriter : IDisposable
    {
        private readonly BlockingCollection<string> _queue;
        private readonly Func<TextWriter> _open;
        private readonly Action<string> _reportFailure;
        private readonly Thread _thread;
        // Write 與 Finish 共用：Finish 放進最後幾行並停止收件是一次完成的，其他執行緒的行不會排在最後一行之後。
        private readonly object _sync = new object();
        private volatile bool _failed;
        private int _reported;

        /// <param name="open">第一次寫入時在背景執行緒呼叫，回傳要寫入的 TextWriter。</param>
        /// <param name="reportFailure">失敗時呼叫一次，參數是原因。</param>
        /// <param name="capacity">佇列最多暫存幾行；滿了代表寫檔跟不上，停止記錄。</param>
        internal SimReplayWriter(Func<TextWriter> open, Action<string> reportFailure, int capacity = 200000)
        {
            _open = open ?? throw new ArgumentNullException(nameof(open));
            _reportFailure = reportFailure;
            _queue = new BlockingCollection<string>(new ConcurrentQueue<string>(), capacity);
            _thread = new Thread(Run)
            {
                IsBackground = true,
                Name = "Simulant replay writer"
            };
            _thread.Start();
        }

        internal bool Failed => _failed;

        internal void Write(string line)
        {
            if (_failed || line == null)
                return;

            bool added;
            lock (_sync)
            {
                if (_queue.IsAddingCompleted)
                    return;
                added = _queue.TryAdd(line);
            }

            if (!added)
                Fail("寫檔速度跟不上，暫存的資料已滿。");
        }

        /// <summary>放進最後幾行（之後的 Write 一律不寫），然後和 Complete 一樣等寫完。只有第一次呼叫會放行。</summary>
        internal bool Finish(IEnumerable<string> lastLines, int timeoutMilliseconds)
        {
            var overflow = false;
            lock (_sync)
            {
                if (!_queue.IsAddingCompleted)
                {
                    if (!_failed)
                        foreach (var line in lastLines ?? Enumerable.Empty<string>())
                            if (line != null && !_queue.TryAdd(line))
                            {
                                overflow = true;
                                break;
                            }
                    _queue.CompleteAdding();
                }
            }

            if (overflow)
                Fail("寫檔速度跟不上，暫存的資料已滿。");
            return _thread.Join(timeoutMilliseconds);
        }

        /// <summary>寫完剩下的行並關檔。可以重複呼叫；逾時傳回 false（背景執行緒仍會繼續寫完）。</summary>
        internal bool Complete(int timeoutMilliseconds)
        {
            lock (_sync)
                _queue.CompleteAdding();

            return _thread.Join(timeoutMilliseconds);
        }

        public void Dispose() => Complete(1000);

        private void Run()
        {
            TextWriter writer = null;
            try
            {
                foreach (var line in _queue.GetConsumingEnumerable())
                {
                    if (_failed)
                        continue;

                    try
                    {
                        if (writer == null)
                            writer = _open() ?? throw new IOException("沒有可以寫入的檔案。");

                        writer.WriteLine(line);
                        // 佇列空了就把緩衝寫進磁碟，插件或遊戲中途結束時檔案仍然盡量完整。
                        if (_queue.Count == 0)
                            writer.Flush();
                    }
                    catch (Exception error)
                    {
                        Fail(error.Message);
                    }
                }
            }
            finally
            {
                try
                {
                    writer?.Dispose();
                }
                catch (Exception error)
                {
                    Fail(error.Message);
                }
            }
        }

        private void Fail(string reason)
        {
            _failed = true;

            // 清掉還沒寫的行，釋放記憶體。
            while (_queue.TryTake(out _))
            {
            }

            if (Interlocked.Exchange(ref _reported, 1) != 0)
                return;

            try
            {
                _reportFailure?.Invoke(reason);
            }
            catch
            { /* 回報失敗不能影響呼叫端。 */
            }
        }
    }
}
