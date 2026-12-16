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
        /// <summary>紀錄是自然結束（完成或失敗）時，重播多等這麼久讓它自己結束；過了才由驅動結束。</summary>
        internal const double NaturalEndGrace = 2;

        /// <summary>
        /// 重播要在紀錄的哪個時間結束：段落在紀錄結束之前就結束時停在段落結尾；
        /// 自然結束的紀錄多等 <see cref="NaturalEndGrace"/> 秒（失敗或完成的時間可能差一點）；手動停止的紀錄停在停止的時間；
        /// 沒有結尾（插件中途關閉）時停在最後一筆軌跡。
        /// 從段落開始時，單獨的預設自己演完（completedAt，紀錄的時鐘）也停，同樣多等 <see cref="NaturalEndGrace"/> 秒。
        /// </summary>
        /// <param name="toRecordEnd">最上層預設接續（繁中服分支，重播跳轉）：一律播到紀錄結尾，不看段落結尾與 completedAt。</param>
        internal static double StopAt(SimReplayRecord record, ReplaySegment start, double? completedAt = null, bool toRecordEnd = false)
        {
            if (toRecordEnd)
                return StopAt(record, null);
            var end = record.End?.T ?? (record.Party.Count > 0 ? record.Party[record.Party.Count - 1].T : 0);
            var natural = record.End != null && (record.End.Result == "completed" || record.End.Result == "failed");
            var segmentEnd = start?.RecordedEnd;
            var stop = segmentEnd.HasValue && segmentEnd.Value < end - 0.01 ? segmentEnd.Value
                : natural ? end + NaturalEndGrace : end;
            // 單獨的預設演完之後是父預設的內容（例如 P5-3 之後的潘朵拉魔盒），不屬於這一段。
            return start != null && completedAt.HasValue ? Math.Min(stop, completedAt.Value + NaturalEndGrace) : stop;
        }

        /// <summary>
        /// 結束時拿紀錄比對到哪個時間為止（紀錄的時鐘）：重播到的時間、段落結尾，以及從段落開始時單獨的預設演完的時間，取最早的。
        /// 之後的判定與失敗屬於父預設，重播不會出現，不算差異。
        /// </summary>
        internal static double ComparisonEnd(double now, ReplaySegment start, double? completedAt, bool toRecordEnd = false)
        {
            if (toRecordEnd)
                return now;
            var end = Math.Min(now, start?.RecordedEnd ?? double.PositiveInfinity);
            return start != null && completedAt.HasValue ? Math.Min(end, completedAt.Value) : end;
        }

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
