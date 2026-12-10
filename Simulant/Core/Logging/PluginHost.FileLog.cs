using Simulant.Core.Logging;
using Simulant.Game;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Simulant.Core
{
    // 日誌檔相關的宿主邏輯集中在這個檔案（繁中服分支新增），PluginHost.cs 只保留幾個呼叫點，方便日後合併上游。
    public sealed partial class PluginHost
    {
        /// <summary>日誌資料夾的名稱，建立在外掛 DLL 所在的資料夾底下。</summary>
        internal const string LogFolderName = "SimulantLogs";

        internal FileLog FileLog { get; private set; }

        /// <summary>在讀取配置之前啟動，讓配置讀取失敗也能留下紀錄；讀完配置後再依設定決定是否繼續輸出。</summary>
        private void StartFileLog()
        {
            try
            {
                FileLog = new FileLog(ResolveLogDirectory, DescribeEnvironment, ReportFileLogFailure, enabled: true);
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
                TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
            }
            catch (Exception error)
            {
                PluginLog.Add(LogType.Warning, "啟動日誌檔失敗，本次不輸出日誌檔：" + error.Message);
            }
        }

        private void StopFileLog()
        {
            try
            {
                AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
                TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
                FileLog?.Write(LogType.Runtime, "外掛已解除安裝，日誌結束。");
                FileLog?.Dispose();
            }
            catch
            { /* 卸載流程不能因日誌而失敗。 */
            }
        }

        /// <summary>
        /// 優先使用外掛 DLL 所在的資料夾；取不到時退回 ACT 的 Config 資料夾。
        /// 由日誌的背景執行緒在第一次寫檔時呼叫。
        /// </summary>
        private string ResolveLogDirectory()
        {
            string pluginDirectory = null;

            try
            {
                var location = typeof(PluginMain).Assembly.Location;
                if (!string.IsNullOrEmpty(location))
                    pluginDirectory = Path.GetDirectoryName(location);
            }
            catch
            { /* 改用下一個來源。 */
            }

            if (string.IsNullOrEmpty(pluginDirectory))
            {
                try
                {
                    var file = PluginFilePath;
                    if (!string.IsNullOrEmpty(file))
                        pluginDirectory = Path.GetDirectoryName(file);
                }
                catch
                { /* 改用下一個來源。 */
                }
            }

            if (string.IsNullOrEmpty(pluginDirectory))
                pluginDirectory = Path.Combine(Application.StartupPath, "Config");

            return Path.Combine(pluginDirectory, LogFolderName);
        }

        /// <summary>每個日誌檔開頭的環境資訊。不包含電腦名稱、帳號名稱與任何路徑。</summary>
        private IEnumerable<string> DescribeEnvironment()
        {
            yield return "外掛版本：" + typeof(PluginMain).Assembly.GetName().Version;
            yield return "作業系統：" + System.Environment.OSVersion.VersionString + (System.Environment.Is64BitProcess ? "，64 位元程序" : "，32 位元程序");
            yield return ".NET：" + RuntimeInformation.FrameworkDescription;
            yield return "ACT 版本：" + Application.ProductVersion;
            yield return FormattableString.Invariant(
                $"介面語系：{CultureInfo.CurrentUICulture.Name}，系統字碼頁：{Encoding.Default.CodePage}");
            yield return "追蹤訊息（TRACE）只寫在這個檔案，不會出現在外掛的執行日誌頁。";
        }

        /// <summary>寫檔失敗只顯示在執行日誌頁；此時日誌檔已停用，不會再寫回檔案。</summary>
        private void ReportFileLogFailure(string message)
        {
            PluginLog.Add(LogType.Warning, message);
            _ui?.RefreshLogView();
        }

        /// <summary>連上遊戲後記下客戶端版型，回報問題時不必再問使用者是哪個伺服器。</summary>
        private void LogClientLayout()
            => LogRuntime("客戶端版型：" + (ClientLayout.IsLegacy73 ? "7.3x 分支（繁中服）" : "7.58（國服／國際服）")
                + "，遊戲資料語言：" + (_gameData?.Language.ToString() ?? "尚未載入"));

        /// <summary>在檔案總管開啟日誌資料夾。</summary>
        internal void OpenLogFolder()
        {
            try
            {
                var directory = FileLog?.Directory ?? ResolveLogDirectory();
                Directory.CreateDirectory(directory);
                Process.Start(new ProcessStartInfo(directory)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception error)
            {
                LogWarning("開啟日誌資料夾失敗：" + error.Message);
            }
        }

        // ACT 是多個外掛共用的程序，只記錄堆疊裡有本外掛程式碼的例外。
        private static bool IsFromSimulant(Exception error)
            => error != null && error.ToString().IndexOf("Simulant.", StringComparison.Ordinal) >= 0;

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            try
            {
                var error = e.ExceptionObject as Exception;
                if (!IsFromSimulant(error))
                    return;

                FileLog?.Write(LogType.Error, "未處理的例外" + (e.IsTerminating ? "（ACT 即將結束）" : string.Empty) + "：" + error);
                // 程序可能馬上結束，給背景執行緒一點時間把這一筆寫進檔案。
                FileLog?.Drain(500);
            }
            catch
            { /* 例外處理常式本身不能再丟例外。 */
            }
        }

        private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            try
            {
                if (IsFromSimulant(e.Exception))
                    FileLog?.Write(LogType.Error, "背景工作有未被處理的例外：" + e.Exception);
            }
            catch
            { /* 同上。 */
            }
        }
    }
}
