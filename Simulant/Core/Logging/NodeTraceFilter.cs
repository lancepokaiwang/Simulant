using System.Collections.Generic;

namespace Simulant.Core.Logging
{
    /// <summary>
    /// 時間軸節點追蹤的節流：同名節點前幾次全部記錄，之後（例如每 0.1 秒一次的場外檢查）
    /// 每隔一段時間才記一次，並附上期間略過的次數。純邏輯，不碰檔案。
    /// </summary>
    internal sealed class NodeTraceFilter
    {
        private sealed class Entry
        {
            public int Count;
            public int Suppressed;
            public double LastLoggedAt;
        }

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private readonly int _burst;
        private readonly double _interval;

        /// <param name="burst">同名節點不節流的次數。</param>
        /// <param name="interval">超過 burst 後，同名節點兩次記錄之間的最短秒數。</param>
        internal NodeTraceFilter(int burst = 20, double interval = 5)
        {
            _burst = burst;
            _interval = interval;
        }

        /// <summary>回傳這次是否要記錄；suppressed 是上次記錄之後被略過的次數。</summary>
        internal bool ShouldLog(string name, double now, out int suppressed)
        {
            suppressed = 0;
            var key = name ?? string.Empty;
            if (!_entries.TryGetValue(key, out var entry))
                _entries[key] = entry = new Entry { LastLoggedAt = now };

            entry.Count++;
            if (entry.Count > _burst && now - entry.LastLoggedAt < _interval)
            {
                entry.Suppressed++;
                return false;
            }

            suppressed = entry.Suppressed;
            entry.Suppressed = 0;
            entry.LastLoggedAt = now;
            return true;
        }
    }
}
