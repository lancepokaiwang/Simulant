using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Simulant.Core.Logging
{
    /// <summary>
    /// 日誌檔的文字格式、檔名與保留規則。全部是不碰檔案系統的純函式，方便單元測試。
    /// </summary>
    internal static class LogFileFormat
    {
        internal const string FilePrefix = "Simulant-";
        internal const string FileExtension = ".log";
        /// <summary>只寫進日誌檔、不顯示在插件紀錄頁的追蹤訊息（時間軸節點、機制判定）。</summary>
        internal const string TraceTag = "TRACE";
        internal const string ProfilePlaceholder = "%USERPROFILE%";
        private const string ContinuationIndent = "    ";

        /// <summary>固定五個字元的級別標記，方便用文字工具篩選。</summary>
        internal static string LevelTag(LogType type)
        {
            switch (type)
            {
                case LogType.Error:
                    return "ERROR";
                case LogType.Warning:
                    return "WARN ";
                case LogType.Runtime:
                    return "RUN  ";
                case LogType.Sim:
                    return "SIM  ";
                case LogType.Verbose:
                    return "VERB ";
                default:
                    return "?????";
            }
        }

        /// <summary>一筆紀錄的完整文字。多行訊息的後續行縮排，仍可看出屬於同一筆。</summary>
        internal static string FormatLine(DateTime timestamp, string tag, string message)
            => timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + " [" + tag + "] " + IndentContinuation(message);

        internal static string IndentContinuation(string message)
        {
            if (string.IsNullOrEmpty(message))
                return string.Empty;

            if (message.IndexOf('\n') < 0 && message.IndexOf('\r') < 0)
                return message;

            var lines = message.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            return string.Join(System.Environment.NewLine + ContinuationIndent, lines);
        }

        /// <summary>
        /// 把使用者個人資料夾的路徑換成 %USERPROFILE%，避免日誌檔帶出 Windows 帳號名稱。
        /// 其他路徑（例如遊戲安裝位置）照原樣保留。
        /// </summary>
        internal static string Redact(string text, string userProfile)
        {
            // 過短的路徑（例如磁碟機根目錄）不替換，以免誤傷一般文字。
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(userProfile) || userProfile.TrimEnd('\\', '/').Length < 4)
                return text;

            var profile = userProfile.TrimEnd('\\', '/');
            var index = text.IndexOf(profile, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                return text;

            var builder = new StringBuilder(text.Length);
            var start = 0;
            while (index >= 0)
            {
                builder.Append(text, start, index - start).Append(ProfilePlaceholder);
                start = index + profile.Length;
                index = text.IndexOf(profile, start, StringComparison.OrdinalIgnoreCase);
            }

            return builder.Append(text, start, text.Length - start).ToString();
        }

        /// <summary>每次啟動插件用一個檔案；單檔過大時依序加上 .2、.3……</summary>
        internal static string FileName(DateTime startedAt, int part)
        {
            var stem = FilePrefix + startedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            return part <= 1 ? stem + FileExtension : stem + "." + part.ToString(CultureInfo.InvariantCulture) + FileExtension;
        }

        internal static bool IsLogFileName(string name)
            => !string.IsNullOrEmpty(name)
                && name.StartsWith(FilePrefix, StringComparison.OrdinalIgnoreCase)
                && name.EndsWith(FileExtension, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// 回傳應刪除的舊日誌檔名：只看本插件自己的檔案，保留檔名（即啟動時間）最新的 keep 個。
        /// </summary>
        internal static IReadOnlyList<string> SelectExpired(IEnumerable<string> fileNames, int keep)
        {
            if (fileNames == null)
                return Array.Empty<string>();

            return fileNames.Where(IsLogFileName)
                .OrderByDescending(name => name, StringComparer.OrdinalIgnoreCase)
                .Skip(Math.Max(0, keep))
                .ToArray();
        }
    }
}
