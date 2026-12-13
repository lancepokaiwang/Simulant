using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.SimReplay
{
    /// <summary>紀錄裡的一個段落（繁中服分支新增）。</summary>
    internal sealed class ReplaySegment
    {
        internal string Key;
        internal int Occurrence;
        internal string ParentKey;
        internal int ParentOccurrence = -1;
        internal int Seed;
        /// <summary>段落第一次設定的零點（紀錄的時鐘）。</summary>
        internal double RecordedOrigin;
        /// <summary>下一個不是自己子孫的段落零點；沒有時是紀錄結束的時間。</summary>
        internal double RecordedEnd;
        /// <summary>可以從這一段開始重播：有單獨的段落預設，而且不是根段落。</summary>
        internal bool IsEntryPoint;
    }

    internal static class ReplaySegments
    {
        /// <param name="hasStandalonePreset">這個段落鍵（預設類型的完整名稱）有沒有可以單獨執行的預設。</param>
        internal static IReadOnlyList<ReplaySegment> Build(SimReplayRecord record, Func<string, bool> hasStandalonePreset)
        {
            if (record == null)
                return new ReplaySegment[0];

            var origins = new Dictionary<(string, int), double>();
            foreach (var anchor in record.Anchors)
                if (!origins.ContainsKey((anchor.SegmentKey, anchor.Occurrence)))
                    origins[(anchor.SegmentKey, anchor.Occurrence)] = anchor.Origin;

            var parents = new Dictionary<(string, int), (string, int)?>();
            var segments = new List<ReplaySegment>();
            foreach (var entry in record.Segments)
            {
                var key = (entry.SegmentKey, entry.Occurrence);
                if (parents.ContainsKey(key))
                    continue;

                parents[key] = entry.ParentKey == null ? ((string, int)?)null : (entry.ParentKey, entry.ParentOccurrence);
                if (!origins.TryGetValue(key, out var origin))
                    continue;

                segments.Add(new ReplaySegment
                {
                    Key = entry.SegmentKey,
                    Occurrence = entry.Occurrence,
                    ParentKey = entry.ParentKey,
                    ParentOccurrence = entry.ParentOccurrence,
                    Seed = entry.Seed,
                    RecordedOrigin = origin,
                    IsEntryPoint = entry.ParentKey != null && (hasStandalonePreset?.Invoke(entry.SegmentKey) ?? false)
                });
            }

            // OrderBy 是穩定排序：零點相同時維持檔案順序（父段落先寫）。
            var ordered = segments.OrderBy(segment => segment.RecordedOrigin).ToList();
            var end = record.End?.T ?? (record.Party.Count > 0 ? record.Party.Max(frame => frame.T) : 0);
            for (var i = 0; i < ordered.Count; i++)
            {
                var self = (ordered[i].Key, ordered[i].Occurrence);
                ordered[i].RecordedEnd = end;
                for (var j = i + 1; j < ordered.Count; j++)
                {
                    if (IsDescendant((ordered[j].Key, ordered[j].Occurrence), self, parents))
                        continue;

                    ordered[i].RecordedEnd = Math.Max(ordered[i].RecordedOrigin, ordered[j].RecordedOrigin);
                    break;
                }
            }

            return ordered;
        }

        private static bool IsDescendant((string, int) candidate, (string, int) ancestor, Dictionary<(string, int), (string, int)?> parents)
        {
            var current = candidate;
            // 防止壞掉的紀錄形成迴圈。
            for (var depth = 0; depth < 64; depth++)
            {
                if (!parents.TryGetValue(current, out var parent) || !parent.HasValue)
                    return false;
                if (parent.Value.Equals(ancestor))
                    return true;
                current = parent.Value;
            }

            return false;
        }
    }
}
