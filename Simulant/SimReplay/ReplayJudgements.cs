using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 把重播中的判定對照紀錄（繁中服分支新增）：同一個名稱的第 n 次對紀錄裡同名的第 n 次；
    /// 結果或命中的位子不同就是一項差異。
    /// </summary>
    internal sealed class ReplayJudgements
    {
        private readonly object _gate = new object();
        private readonly Dictionary<string, List<JudgementEvent>> _recorded = new Dictionary<string, List<JudgementEvent>>();
        private readonly Dictionary<string, int> _seen = new Dictionary<string, int>();
        private readonly int _partySize;
        private int _extra;

        /// <param name="fromTime">從段落開始重播時，紀錄裡這個時間之前的判定不算。</param>
        /// <param name="excluded">傳回 true 的紀錄判定不參與比對（繁中服分支，重播跳轉：被略過的段落的判定）。</param>
        internal ReplayJudgements(IEnumerable<JudgementEvent> recorded, double fromTime = double.NegativeInfinity, int partySize = 8,
            System.Func<JudgementEvent, bool> excluded = null)
        {
            _partySize = partySize;
            foreach (var judgement in (recorded ?? new JudgementEvent[0])
                .Where(j => j?.Name != null && j.T >= fromTime && excluded?.Invoke(j) != true).OrderBy(j => j.T))
            {
                if (!_recorded.TryGetValue(judgement.Name, out var list))
                    _recorded[judgement.Name] = list = new List<JudgementEvent>();
                list.Add(judgement);
            }
        }

        /// <summary>重播中出現、紀錄裡沒有對應的判定次數。</summary>
        internal int ExtraCount
        {
            get
            {
                lock (_gate)
                    return _extra;
            }
        }

        /// <summary>重播中做了一次判定。和紀錄不同時傳回差異說明；相同或紀錄沒有這一筆時傳回 null。</summary>
        internal string Observe(double recordedTime, string name, string outcome, IReadOnlyList<int> slots)
        {
            lock (_gate)
            {
                name = name ?? string.Empty;
                _seen.TryGetValue(name, out var index);
                _seen[name] = index + 1;
                if (!_recorded.TryGetValue(name, out var list) || index >= list.Count)
                {
                    _extra++;
                    return null;
                }

                var expected = list[index];
                var expectedSlots = new HashSet<int>(expected.Slots ?? new int[0]);
                var actualSlots = new HashSet<int>(slots ?? new int[0]);
                var sameOutcome = expected.Outcome == outcome;
                var sameSlots = expectedSlots.SetEquals(actualSlots);
                if (sameOutcome && sameSlots)
                    return null;

                var text = Title(expected, index) + "：";
                if (!sameOutcome)
                    text += "紀錄" + OutcomeText(expected.Outcome) + "，重播" + OutcomeText(outcome);
                if (!sameSlots)
                    text += (sameOutcome ? "命中的位子不同" : "；命中的位子也不同") +
                        "，紀錄 " + Slots(expectedSlots) + "，重播 " + Slots(actualSlots);
                return text;
            }
        }

        /// <summary>紀錄裡在 untilTime 之前、重播卻沒有出現的判定。</summary>
        internal IReadOnlyList<string> Unmatched(double untilTime)
        {
            lock (_gate)
            {
                var missing = new List<(double T, string Text)>();
                foreach (var pair in _recorded)
                {
                    _seen.TryGetValue(pair.Key, out var seen);
                    for (var i = seen; i < pair.Value.Count; i++)
                        if (pair.Value[i].T <= untilTime)
                            missing.Add((pair.Value[i].T, Title(pair.Value[i], i) + "：重播沒有出現這個判定"));
                }

                return missing.OrderBy(item => item.T).Select(item => item.Text).ToArray();
            }
        }

        internal static string OutcomeText(string outcome)
        {
            switch (outcome)
            {
                case "ok": return "成功";
                case "warn": return "失誤";
                case "fatal": return "失敗";
                case "skip": return "略過";
                default: return outcome ?? "（無）";
            }
        }

        private static string Title(JudgementEvent judgement, int index)
            => string.Format(CultureInfo.InvariantCulture, "「{0}」第 {1} 次（紀錄第 {2:0} 秒）", judgement.Name, index + 1, judgement.T);

        private string Slots(IEnumerable<int> slots)
        {
            var names = slots.OrderBy(slot => slot).Select(slot => ReplayRoles.Slot(slot, _partySize)).ToArray();
            return names.Length == 0 ? "無" : string.Join("、", names);
        }
    }
}
