using System.Collections.Generic;
using System.Globalization;

namespace Simulant.Core.Logging
{
    /// <summary>摺起來之後新增的錯誤：數量、最早一則、最新一則。</summary>
    internal struct NewErrors
    {
        internal static readonly NewErrors None = new NewErrors();

        internal int Count;
        internal LogItem First;
        internal LogItem Latest;
    }

    /// <summary>
    /// 繁中服分支新增：執行日誌摺起來時的錯誤提示，見 docs/superpowers/specs/2026-12-13-log-collapse-design.md。
    /// 以摺起來那一刻已有的錯誤物件為基準，之後新加進日誌的「錯誤」類才算（不用數量差，
    /// 日誌達到上限丟掉舊的、或被刪除時不會算錯）。「警告」（練習失誤記在這裡）不算。純邏輯，不碰 WinForms。
    /// </summary>
    internal sealed class NewErrorTracker
    {
        private const int MaxDescribeLength = 200;
        private HashSet<LogItem> _baseline;

        internal bool Tracking => _baseline != null;

        /// <summary>開始追蹤；existingErrors 是目前已有的錯誤（null 視為沒有）。</summary>
        internal void Start(IEnumerable<LogItem> existingErrors)
            => _baseline = existingErrors == null ? new HashSet<LogItem>() : new HashSet<LogItem>(existingErrors);

        internal void Stop() => _baseline = null;

        /// <summary>errors 依加入日誌的順序排列。沒有在追蹤時回傳 <see cref="NewErrors.None"/>。</summary>
        internal NewErrors Check(IEnumerable<LogItem> errors)
        {
            if (_baseline == null || errors == null)
                return NewErrors.None;

            var result = NewErrors.None;
            foreach (var item in errors)
            {
                if (item == null || item.Type != LogType.Error || _baseline.Contains(item))
                    continue;

                if (result.Count == 0)
                    result.First = item;
                result.Latest = item;
                result.Count++;
            }

            return result;
        }

        internal static string HintText(int count)
            => "⚠ 外掛錯誤 " + count.ToString(CultureInfo.InvariantCulture) + " 則，點這裡查看";

        /// <summary>提示的滑鼠說明：時間與訊息的第一行（太長就截斷）。</summary>
        internal static string Describe(LogItem item)
        {
            if (item == null)
                return string.Empty;

            var message = item.Message ?? string.Empty;
            var end = message.IndexOfAny(new[] { '\r', '\n' });
            var firstLine = end < 0 ? message : message.Substring(0, end);
            if (firstLine.Length > MaxDescribeLength)
                firstLine = firstLine.Substring(0, MaxDescribeLength) + "…";

            return item.Timestamp.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " " + firstLine;
        }
    }
}
