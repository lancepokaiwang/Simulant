using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.SimReplay
{
    /// <summary>一次重播從哪裡開始、到哪裡自動暫停（繁中服分支新增，重播跳轉）。</summary>
    internal sealed class ReplayStartPlan
    {
        /// <summary>從這個段落開始；null 表示從頭。</summary>
        internal ReplaySegment Start;
        /// <summary>使用者選的點（紀錄時間）。</summary>
        internal double Target;
        /// <summary>播到這個紀錄時間自動暫停；null 表示不暫停。</summary>
        internal double? PauseAt;
        /// <summary>浮動視窗「前往 …」用的名稱；可為 null。</summary>
        internal string TargetLabel;
    }

    /// <summary>
    /// 重播跳轉的起點規則（繁中服分支新增，設計 docs/superpowers/specs/2026-12-16-replay-seek-design.md 第 1 節）。
    /// 跳到的點不是段落開頭時，從包含它的段落開頭開始播，一路播下去。
    /// 2026-12-16 使用者更正：不再在目標點自動暫停（原本設計的選項 b），PauseAt 一律是 null。
    /// </summary>
    internal static class ReplaySeek
    {
        /// <summary>選小機制時，起點至少要包含判定前幾秒〔自訂〕（2026-12-16 起不再暫停，只影響選哪個段落開始）。</summary>
        internal const double ChapterPauseLead = 5;
        /// <summary>舊紀錄（判定沒有段落欄位）選起點時，目標點往前算幾秒〔推論：避開段落重疊的尾巴〕。</summary>
        internal const double LegacyStartLead = 5;
        /// <summary>準備時間內首領和紀錄差超過幾米才照紀錄放〔自訂〕：小誤差不動，免得抖動。</summary>
        internal const float LeadInDistance = 1;

        /// <summary>
        /// 最上層接續時，段落零點之前的準備時間（<paramref name="origin"/> 是段落零點的紀錄時間）。
        /// 這幾秒照紀錄播，但上層在零點之前的節點都略過，首領的跳躍、回中不會執行，所以位置要照紀錄。
        /// </summary>
        internal static bool InLeadIn(bool rootSeek, double? origin, double t) => rootSeek && origin.HasValue && t < origin.Value;

        // 目標點等於起點零點時視為「從段落開頭」，不暫停。
        private const double SameTime = 0.001;

        /// <param name="target">使用者選的點（紀錄時間）。</param>
        /// <param name="pauseLead">起點至少要包含目標點前幾秒：小機制用 <see cref="ChapterPauseLead"/>，點或拖曳進度條用 0。</param>
        internal static ReplayStartPlan PlanFor(SimReplayRecord record, IReadOnlyList<ReplaySegment> segments,
            double target, double pauseLead, string targetLabel = null)
        {
            var end = RecordedEnd(record);
            target = Math.Max(0, Math.Min(end, target));
            var watchFrom = Math.Max(0, target - Math.Max(0, pauseLead));
            var start = ChooseStart(record, segments ?? new ReplaySegment[0], target, watchFrom);
            return new ReplayStartPlan
            {
                Start = start,
                Target = target,
                PauseAt = null,
                TargetLabel = targetLabel
            };
        }

        private static ReplaySegment ChooseStart(SimReplayRecord record, IReadOnlyList<ReplaySegment> segments, double target, double watchFrom)
        {
            var candidates = segments.Where(segment => segment.IsEntryPoint).OrderByDescending(segment => segment.RecordedOrigin);
            if (!HasSegmentJudgements(record))
            {
                // 選段落（目標點就是某個進入點的零點）時從那一段開始，和舊版「從這段開始」相同；其他點用 5 秒規則。
                var exact = candidates.FirstOrDefault(segment => Math.Abs(segment.RecordedOrigin - target) < SameTime &&
                    segment.RecordedOrigin <= watchFrom + SameTime);
                return exact ?? candidates.FirstOrDefault(segment => segment.RecordedOrigin <= target - LegacyStartLead + SameTime &&
                    segment.RecordedOrigin <= watchFrom + SameTime);
            }

            var lastJudgement = new Dictionary<(string, int), double>();
            foreach (var judgement in record.Judgements)
            {
                if (judgement.SegmentKey == null)
                    continue;
                var key = (judgement.SegmentKey, judgement.SegmentOccurrence);
                lastJudgement[key] = lastJudgement.TryGetValue(key, out var t) ? Math.Max(t, judgement.T) : judgement.T;
            }

            foreach (var candidate in candidates)
            {
                if (candidate.RecordedOrigin > watchFrom + SameTime)
                    continue;
                // 設計第 1 節：從這一段開始會略過的段落，最後一個判定都要在這一段的零點以前（重疊的尾巴不能被切掉，
                // 否則尾巴造成的陣亡、易傷都不會發生，後面的結果和紀錄不同）。
                var cutsTail = Skipped(segments, candidate).Any(skipped =>
                    lastJudgement.TryGetValue(skipped, out var last) && last >= candidate.RecordedOrigin);
                if (!cutsTail)
                    return candidate;
            }

            return null;
        }

        /// <summary>從 start 開始時整個不執行的段落：零點比它早、不是它的祖先的段落，以及這些段落的子孫。</summary>
        internal static ISet<(string Key, int Occurrence)> Skipped(IReadOnlyList<ReplaySegment> segments, ReplaySegment start)
        {
            var skipped = new HashSet<(string, int)>();
            if (start == null || segments == null)
                return skipped;

            var self = (start.Key, start.Occurrence);
            var ancestors = Ancestors(segments, start);
            var startIndex = IndexOf(segments, start);
            for (var i = 0; i < segments.Count; i++)
            {
                var key = (segments[i].Key, segments[i].Occurrence);
                if (key.Equals(self) || ancestors.Contains(key))
                    continue;
                var earlier = segments[i].RecordedOrigin < start.RecordedOrigin ||
                    segments[i].RecordedOrigin == start.RecordedOrigin && i < startIndex;
                if (earlier)
                    skipped.Add(key);
            }

            // 被略過段落的子孫也不執行（即使零點比起點晚）。
            var parents = segments.ToDictionary(segment => (segment.Key, segment.Occurrence),
                segment => segment.ParentKey == null ? ((string, int)?)null : (segment.ParentKey, segment.ParentOccurrence));
            foreach (var segment in segments)
            {
                var key = (segment.Key, segment.Occurrence);
                if (skipped.Contains(key) || key.Equals(self))
                    continue;
                var current = key;
                for (var depth = 0; depth < 64 && parents.TryGetValue(current, out var parent) && parent.HasValue; depth++)
                {
                    if (skipped.Contains(parent.Value))
                    {
                        skipped.Add(key);
                        break;
                    }
                    current = parent.Value;
                }
            }

            return skipped;
        }

        /// <summary>start 的所有祖先（包含最上層）。</summary>
        internal static ISet<(string Key, int Occurrence)> Ancestors(IReadOnlyList<ReplaySegment> segments, ReplaySegment start)
        {
            var ancestors = new HashSet<(string, int)>();
            if (start == null)
                return ancestors;

            var known = new HashSet<(string, int)>(segments.Select(segment => (segment.Key, segment.Occurrence)));
            var byKey = segments.ToDictionary(segment => (segment.Key, segment.Occurrence));
            var parentKey = start.ParentKey;
            var parentOccurrence = start.ParentOccurrence;
            for (var depth = 0; depth < 64 && parentKey != null; depth++)
            {
                var key = (parentKey, parentOccurrence);
                if (!ancestors.Add(key) || !known.Contains(key))
                    break;
                parentKey = byKey[key].ParentKey;
                parentOccurrence = byKey[key].ParentOccurrence;
            }

            return ancestors;
        }

        /// <summary>
        /// 從 start 接續時不拿來比對的紀錄判定：新紀錄是被略過段落的判定；
        /// 舊紀錄是起點零點後 <see cref="LegacyStartLead"/> 秒內的判定（可能是被略過段落的尾巴，〔推論〕寧可少報差異）。
        /// </summary>
        internal static Func<JudgementEvent, bool> ExcludedJudgements(SimReplayRecord record, IReadOnlyList<ReplaySegment> segments,
            ReplaySegment start)
        {
            if (start == null)
                return _ => false;
            if (!HasSegmentJudgements(record))
            {
                var from = start.RecordedOrigin;
                return judgement => judgement.T >= from && judgement.T < from + LegacyStartLead;
            }
            var skipped = Skipped(segments, start);
            return judgement => judgement.SegmentKey != null && skipped.Contains((judgement.SegmentKey, judgement.SegmentOccurrence));
        }

        /// <summary>這份紀錄的判定有沒有記段落（新紀錄）。</summary>
        internal static bool HasSegmentJudgements(SimReplayRecord record)
            => record?.Judgements.Any(judgement => judgement.SegmentKey != null) == true;

        /// <summary>紀錄結束的時間：END 行，沒有時是最後一筆軌跡。</summary>
        /// <summary>
        /// 最上層接續時，起點之前最後一次狀態變化的結果（例如首領的跟隨方式）。
        /// 只算時間早於 cut 的變化（cut 當下及之後的節點會照常執行）；同一時間依清單順序，後面的為準。
        /// </summary>
        internal static T StateAt<T>(double cut, T initial, IEnumerable<(double At, T State)> changes)
        {
            var state = initial;
            var latest = double.NegativeInfinity;
            foreach (var change in changes ?? Enumerable.Empty<(double, T)>())
            {
                if (change.At >= cut || change.At < latest)
                    continue;
                latest = change.At;
                state = change.State;
            }
            return state;
        }

        internal static double RecordedEnd(SimReplayRecord record)
            => record?.End?.T ?? (record != null && record.Party.Count > 0 ? record.Party[record.Party.Count - 1].T : 0);

        private static int IndexOf(IReadOnlyList<ReplaySegment> segments, ReplaySegment segment)
        {
            for (var i = 0; i < segments.Count; i++)
                if (segments[i].Key == segment.Key && segments[i].Occurrence == segment.Occurrence)
                    return i;
            return -1;
        }
    }
}
