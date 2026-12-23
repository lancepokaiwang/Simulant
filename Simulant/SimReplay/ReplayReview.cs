using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.SimReplay
{
    internal sealed class ReplayReview
    {
        internal double Time;
        internal string Label;
        internal int DeathSlot = -1;
        internal bool Failure;

        internal static ReplaySummary LatestDeath(string directory, uint territory, Func<bool> cancelled)
        {
            foreach (var entry in ReplayLibrary.List(directory))
            {
                if (cancelled()) break;
                try
                {
                    var summary = ReplaySummary.Read(entry.Path);
                    if (!uint.TryParse(summary.Get("territory"), out var zone) || zone != territory ||
                        !int.TryParse(summary.Get("self"), out var self) || self < 0 || summary.Get("demo") == "1") continue;
                    foreach (var line in System.IO.File.ReadLines(entry.Path))
                    {
                        if (cancelled()) return null;
                        if (!line.StartsWith(SimReplayLines.DeathKind + "\t", StringComparison.Ordinal)) continue;
                        var fields = SimReplayFormat.Split(line);
                        if (fields.Length == 3 && int.TryParse(fields[2], out var slot) && slot == self)
                            return summary;
                    }
                }
                catch (FormatException) { }
                catch (System.IO.IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return null;
        }

        internal static double BeforeDeath(double time) => Math.Max(0, time - 10);

        internal static IEnumerable<ReplayReview> Events(SimReplayRecord record, int size, IEnumerable<ReplayChapter> chapters)
        {
            foreach (var life in record.Lives.Where(l => l.Died))
                yield return new ReplayReview { Time = life.T, DeathSlot = life.Slot,
                    Label = ReplayRoles.Slot(life.Slot, size) + " 陣亡" };
            foreach (var lb in record.LimitBreaks)
                yield return new ReplayReview { Time = lb.T, Label = "極限技 LB" + lb.Level };

            var failures = new HashSet<(double, string)>();
            foreach (var j in record.Judgements.Where(j => j.Outcome == "warn" || j.Outcome == "fatal"))
            {
                if (!failures.Add((j.T, j.Name))) continue;
                var roles = string.Join("、", (j.Slots ?? Array.Empty<int>()).Distinct().Select(s => ReplayRoles.Slot(s, size)));
                yield return new ReplayReview { Time = j.T, Failure = true,
                    Label = (j.Outcome == "fatal" ? "致命失誤 " : "機制失誤 ") + j.Name + (roles.Length == 0 ? "" : " · " + roles) };
            }
            foreach (var cast in record.BossCasts.Distinct())
                yield return new ReplayReview { Time = cast.Time, Label = "讀條 " + cast.Name };
            if (record.BossCasts.Count > 0) yield break;
            // 舊檔未記錄首領完整施法表。採用有判定時間的機制及極限技，不虛構起讀時間。
            foreach (var chapter in chapters.Where(c => c.IsMechanic && !failures.Contains((c.Target, c.Name))))
                yield return new ReplayReview { Time = chapter.Target, Label = chapter.Name };
        }
    }
}
