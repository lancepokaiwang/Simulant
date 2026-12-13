using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Simulant.Core.Logging
{
    /// <summary>
    /// 把插件紀錄同步寫進 .log 檔，方便事後追查問題。
    /// <para>呼叫端（包含遊戲執行緒上的回呼）只把文字放進佇列，實際寫檔在專用的背景執行緒進行，磁碟再慢也不會卡住模擬。</para>
    /// <para>每次啟動插件用一個新檔；單檔超過上限就換下一個，舊檔只保留最近幾個。任何寫檔錯誤都只會停用日誌檔，不會影響插件其他功能。</para>
    /// </summary>
    internal sealed class FileLog : IDisposable
    {
        /// <summary>資料夾內保留的日誌檔數量（含本次）。</summary>
        internal const int RetainedFiles = 20;
        /// <summary>單一檔案的大小上限。</summary>
        internal const long MaxPartBytes = 10L * 1024 * 1024;
        /// <summary>單次啟動最多寫幾個檔案；超過後本次啟動不再寫入。</summary>
        internal const int MaxParts = 5;
        private const int QueueCapacity = 20000;

        private readonly BlockingCollection<string> _queue =
            new BlockingCollection<string>(new ConcurrentQueue<string>(), QueueCapacity);
        private readonly Func<string> _resolveDirectory;
        private readonly Func<IEnumerable<string>> _header;
        private readonly Action<string> _reportFailure;
        private readonly string _userProfile;
        private readonly DateTime _startedAt;
        private readonly Thread _writer;
        private readonly Action<string> _traceSink;
        private int _dropped;
        private volatile bool _enabled;
        private volatile bool _failed;
        private volatile bool _disposed;
        private volatile string _directory;
        private volatile string _currentPath;

        /// <summary>日誌資料夾。第一次寫檔後才確定，之前為 null。</summary>
        internal string Directory => _directory;
        /// <summary>目前寫入中的檔案。尚未寫入時為 null。</summary>
        internal string CurrentPath => _currentPath;
        internal bool Enabled => _enabled && !_failed && !_disposed;

        /// <param name="resolveDirectory">回傳日誌資料夾；在背景執行緒第一次寫檔時呼叫。</param>
        /// <param name="header">每個檔案開頭的環境資訊。</param>
        /// <param name="reportFailure">寫檔失敗時通知一次（只應寫到插件紀錄頁，不能再寫回日誌檔）。</param>
        internal FileLog(Func<string> resolveDirectory, Func<IEnumerable<string>> header, Action<string> reportFailure, bool enabled)
        {
            _resolveDirectory = resolveDirectory ?? throw new ArgumentNullException(nameof(resolveDirectory));
            _header = header;
            _reportFailure = reportFailure;
            _enabled = enabled;
            _startedAt = DateTime.Now;

            try
            {
                _userProfile = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
            }
            catch
            {
                _userProfile = null;
            }

            _traceSink = Trace;
            _writer = new Thread(Run)
            {
                IsBackground = true,
                Name = "Simulant file log"
            };
            _writer.Start();
            SimTrace.Attach(enabled ? _traceSink : null);
        }

        internal void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (enabled && !_failed && !_disposed)
                SimTrace.Attach(_traceSink);
            else
                SimTrace.Detach(_traceSink);
        }

        /// <summary>寫入一筆插件紀錄。</summary>
        internal void Write(LogType type, string message) => Enqueue(LogFileFormat.LevelTag(type), message);

        /// <summary>寫入一筆只存在於日誌檔的追蹤訊息。</summary>
        internal void Trace(string message) => Enqueue(LogFileFormat.TraceTag, message);

        private void Enqueue(string tag, string message)
        {
            if (!Enabled || string.IsNullOrEmpty(message))
                return;

            try
            {
                var line = LogFileFormat.FormatLine(DateTime.Now, tag, LogFileFormat.Redact(message, _userProfile));
                // 佇列滿時直接丟棄並計數，絕不阻塞呼叫端。
                if (!_queue.TryAdd(line))
                    Interlocked.Increment(ref _dropped);
            }
            catch
            { /* 佇列已關閉或格式化失敗：紀錄本身不能造成新的錯誤。 */
            }
        }

        private void Run()
        {
            StreamWriter writer = null;
            long written = 0;
            var part = 1;
            var capped = false;

            try
            {
                foreach (var line in _queue.GetConsumingEnumerable())
                {
                    if (_failed || capped)
                        continue;

                    try
                    {
                        if (writer == null)
                        {
                            writer = Open(part, out written);
                            written += WriteLine(writer, LogFileFormat.FormatLine(DateTime.Now, "INFO ",
                                part == 1 ? "==== 仿生石日誌開始 ====" : "==== 接續上一個檔案（第 " + part + " 個） ===="));
                            if (_header != null)
                                foreach (var item in _header())
                                    written += WriteLine(writer, LogFileFormat.FormatLine(DateTime.Now, "INFO ",
                                        LogFileFormat.Redact(item, _userProfile)));
                        }

                        var dropped = Interlocked.Exchange(ref _dropped, 0);
                        if (dropped != 0)
                            written += WriteLine(writer, LogFileFormat.FormatLine(DateTime.Now, "WARN ",
                                "日誌佇列一度塞滿，略過了 " + dropped + " 筆紀錄。"));

                        written += WriteLine(writer, line);

                        // 佇列清空時才落盤：平時幾乎即時，大量輸出時自動批次。
                        if (_queue.Count == 0)
                            writer.Flush();

                        if (written < MaxPartBytes)
                            continue;

                        if (part >= MaxParts)
                        {
                            WriteLine(writer, LogFileFormat.FormatLine(DateTime.Now, "WARN ",
                                "本次啟動的日誌已達大小上限，之後的紀錄不再寫入檔案。重新載入插件後會開始新的日誌。"));
                            capped = true;
                        }

                        writer.Flush();
                        writer.Dispose();
                        writer = null;
                        part++;
                    }
                    catch (Exception error)
                    {
                        Fail(error);
                        try
                        {
                            writer?.Dispose();
                        }
                        catch
                        { /* 檔案已經出錯，關閉失敗不需要再處理。 */
                        }

                        writer = null;
                    }
                }
            }
            catch
            { /* 背景執行緒不能把例外丟回 ACT。 */
            }
            finally
            {
                try
                {
                    writer?.Dispose();
                }
                catch
                { /* 同上。 */
                }
            }
        }

        private StreamWriter Open(int part, out long existingBytes)
        {
            if (_directory == null)
            {
                var directory = _resolveDirectory();
                if (string.IsNullOrWhiteSpace(directory))
                    throw new InvalidOperationException("無法決定日誌資料夾。");

                System.IO.Directory.CreateDirectory(directory);
                _directory = directory;
                RemoveExpired(directory);
            }

            var path = Path.Combine(_directory, LogFileFormat.FileName(_startedAt, part));
            // 允許其他程式同時讀取（記事本、檔案同步工具），也允許使用者直接刪除。
            var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            existingBytes = stream.Length;
            _currentPath = path;
            // 帶 BOM 的 UTF-8：舊版記事本在繁體中文 Windows 上才不會誤判成 Big5。
            return new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }

        private static long WriteLine(StreamWriter writer, string line)
        {
            writer.WriteLine(line);
            return Encoding.UTF8.GetByteCount(line) + 2;
        }

        /// <summary>只刪除本插件自己命名規則的舊檔，刪不掉就略過。</summary>
        private static void RemoveExpired(string directory)
        {
            try
            {
                var names = System.IO.Directory.GetFiles(directory, LogFileFormat.FilePrefix + "*" + LogFileFormat.FileExtension)
                    .Select(Path.GetFileName);
                // 本次即將建立一個新檔，所以舊檔保留 RetainedFiles - 1 個。
                foreach (var name in LogFileFormat.SelectExpired(names, RetainedFiles - 1))
                {
                    try
                    {
                        File.Delete(Path.Combine(directory, name));
                    }
                    catch
                    { /* 檔案被占用時留到下次。 */
                    }
                }
            }
            catch
            { /* 清理舊檔失敗不影響本次紀錄。 */
            }
        }

        private void Fail(Exception error)
        {
            if (_failed)
                return;

            _failed = true;
            SimTrace.Detach(_traceSink);

            try
            {
                _reportFailure?.Invoke("寫入日誌檔失敗，本次啟動不再輸出日誌檔（插件其他功能不受影響）：" + error.Message);
            }
            catch
            { /* 回報失敗也不能影響呼叫端。 */
            }
        }

        /// <summary>等待佇列裡的紀錄寫進檔案，最多等指定的毫秒數。在程序即將結束時與建立錯誤回報前使用。</summary>
        internal void Drain(int milliseconds)
        {
            try
            {
                var deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
                while (_queue.Count > 0 && DateTime.UtcNow < deadline)
                    Thread.Sleep(10);
                // 最後一筆從佇列取出到落盤之間還有一小段時間。
                Thread.Sleep(30);
            }
            catch
            { /* 等待失敗不需要處理。 */
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            SimTrace.Detach(_traceSink);

            try
            {
                _queue.CompleteAdding();
                // 把佇列裡剩下的紀錄寫完；最多等兩秒，避免卸載插件時卡住 ACT。
                _writer.Join(2000);
            }
            catch
            { /* 卸載流程不能因日誌而失敗。 */
            }
        }
    }
}
