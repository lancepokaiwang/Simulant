using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Simulant.SimReplay
{
    /// <summary>重播下拉選單的一項：段落，或段落裡的小機制（繁中服分支新增，重播跳轉）。</summary>
    internal sealed class ReplayChapter
    {
        /// <summary>段落列：該段落；小機制列：所屬的進入點段落。null 表示「從頭」。</summary>
        internal ReplaySegment Segment;
        internal bool IsMechanic;
        /// <summary>跳轉的目標點（紀錄時間）：段落是零點，小機制是第一行判定的時間，「從頭」是 0。</summary>
        internal double Target;
        /// <summary>選單顯示的文字（名稱加時間），不含縮排。</summary>
        internal string Label;
        /// <summary>名稱（不含時間），浮動視窗「前往 …」用。</summary>
        internal string Name;
        /// <summary>0 段落，1 小機制。</summary>
        internal int Depth;
    }

    /// <summary>
    /// 從紀錄的判定（J 行）整理出段落與小機制的兩層清單（設計第 5 節）。
    /// 新紀錄用判定記下的段落歸類；舊紀錄歸到「零點 ≤ 判定時間 − 5 秒」的最晚一個進入點（推論規則，和起點規則一致）。
    /// </summary>
    internal static class ReplayChapters
    {
        /// <summary>同名判定相差這麼多秒以內算同一個小機制（每個人或每組各寫一行）〔自訂〕。</summary>
        internal const double MergeWindow = 0.5;

        /// <param name="segmentName">段落的顯示名稱（例如預設的名稱）；傳回 null 時用段落鍵。</param>
        internal static IReadOnlyList<ReplayChapter> Build(SimReplayRecord record, IReadOnlyList<ReplaySegment> segments,
            Func<ReplaySegment, string> segmentName)
        {
            segments = segments ?? new ReplaySegment[0];
            var entries = segments.Where(segment => segment.IsEntryPoint).OrderBy(segment => segment.RecordedOrigin).ToList();
            var groups = new Dictionary<ReplaySegment, List<ReplayChapter>> { [FromStart] = new List<ReplayChapter>() };
            foreach (var entry in entries)
                groups[entry] = new List<ReplayChapter>();

            var legacy = !ReplaySeek.HasSegmentJudgements(record);
            var lastSeen = new Dictionary<(ReplaySegment, string), double>();
            var counts = new Dictionary<(ReplaySegment, string), int>();
            foreach (var judgement in (record?.Judgements ?? new List<JudgementEvent>()).OrderBy(j => j.T))
            {
                if (string.IsNullOrEmpty(judgement.Name))
                    continue;
                var owner = (legacy ? LegacyOwner(entries, judgement.T) : Owner(segments, judgement)) ?? FromStart;
                var key = (owner, judgement.Name);
                if (lastSeen.TryGetValue(key, out var previous) && judgement.T - previous <= MergeWindow)
                {
                    lastSeen[key] = judgement.T;
                    continue;
                }
                lastSeen[key] = judgement.T;
                counts[key] = counts.TryGetValue(key, out var count) ? count + 1 : 1;
                var name = counts[key] == 1 ? judgement.Name
                    : string.Format(CultureInfo.InvariantCulture, "{0} 第 {1} 次", judgement.Name, counts[key]);
                groups[owner].Add(new ReplayChapter
                {
                    Segment = ReferenceEquals(owner, FromStart) ? null : owner,
                    IsMechanic = true,
                    Target = judgement.T,
                    Name = name,
                    Label = name + "（" + ReplaySummary.LengthText(judgement.T) + "）",
                    Depth = 1
                });
            }

            var chapters = new List<ReplayChapter> { new ReplayChapter { Label = "從頭", Name = "從頭" } };
            chapters.AddRange(groups[FromStart]);
            foreach (var entry in entries)
            {
                var name = segmentName?.Invoke(entry) ?? entry.Key;
                if (entry.Occurrence > 0)
                    name += string.Format(CultureInfo.InvariantCulture, " 第 {0} 次", entry.Occurrence + 1);
                chapters.Add(new ReplayChapter
                {
                    Segment = entry,
                    Target = entry.RecordedOrigin,
                    Name = name,
                    Label = name + "（" + ReplaySummary.LengthText(entry.RecordedOrigin) + "）"
                });
                chapters.AddRange(groups[entry]);
            }

            return chapters;
        }

        // 「從頭」那一組的鍵（Dictionary 不接受 null 鍵）。
        private static readonly ReplaySegment FromStart = new ReplaySegment { Key = string.Empty };

        /// <summary>新紀錄：判定的段落往上找到最近的進入點（包含自己）；都不是進入點時為 null（從頭）。</summary>
        private static ReplaySegment Owner(IReadOnlyList<ReplaySegment> segments, JudgementEvent judgement)
        {
            var key = judgement.SegmentKey;
            var occurrence = judgement.SegmentOccurrence;
            for (var depth = 0; depth < 64 && key != null; depth++)
            {
                var segment = segments.FirstOrDefault(s => s.Key == key && s.Occurrence == occurrence);
                if (segment == null)
                    return null;
                if (segment.IsEntryPoint)
                    return segment;
                key = segment.ParentKey;
                occurrence = segment.ParentOccurrence;
            }
            return null;
        }

        /// <summary>舊紀錄：零點 ≤ 判定時間 − 5 秒的最晚一個進入點。</summary>
        private static ReplaySegment LegacyOwner(IReadOnlyList<ReplaySegment> entries, double t)
            => entries.LastOrDefault(entry => entry.RecordedOrigin <= t - ReplaySeek.LegacyStartLead);
    }
}
