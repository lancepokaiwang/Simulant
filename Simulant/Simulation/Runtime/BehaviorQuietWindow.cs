using System;
using System.Collections.Generic;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 模擬隊員的「停手時段」（繁中服分支（2026-12-19）新增，絕 亞歷山大殲滅戰 P4 行動／靜止命令：〔攻略〕靜止命令判定那一刻
    /// 不能移動、轉身、用技能或普攻，模擬隊員要看得出在那段時間完全不動）。
    /// 時段 [from, until] 用會話的絕對秒數（和排程器、MoveForMechanic 的時間相同），到 until 自動失效，不需要另外恢復。
    /// 可以有好幾段：重疊或相接的時段合成一段，不相連的分開保存，兩段之間的空檔照常出手（見 <see cref="Merge"/>）。
    /// 從呼叫 SimActor.HoldStill 起到最後一段的結束為止（<see cref="InEffect"/>），SimActorBehaviorController 不轉向目標、不閒晃、不回近戰；
    /// 出手只擋「會碰到任何一段」的動作（<see cref="BlocksAction"/>），所以時段開始前與兩段之間還能照常攻擊。
    /// 不依賴遊戲記憶體，Simulant.Tests 有單元測試。
    /// </summary>
    internal readonly struct BehaviorQuietWindow
    {
        /// <summary>
        /// 出手後動作還要持續多久（秒），加在讀條秒數後面判斷會不會碰到停手時段。〔自訂〕
        /// 瞬發戰技的出招動作約 0.6 秒（PlayerActionRules 查不到表時的動畫鎖）；
        /// 模擬隊員的讀條在讀條條結束後 0.3 秒出招（SimActor.Cast）。取 0.7 秒當折衷。
        /// </summary>
        internal const double ActionTailSeconds = 0.7;

        // 依開始時間排序、互不重疊也不相接的時段：[from0, until0, from1, until1, …]。null 表示沒有時段（預設值）。
        private readonly double[] _bounds;

        internal BehaviorQuietWindow(double from, double until)
            => _bounds = new[] { from, until };

        private BehaviorQuietWindow(double[] bounds)
            => _bounds = bounds != null && bounds.Length > 0 ? bounds : null;

        /// <summary>沒有停手時段（預設值）：任何時刻都不生效，行為與原本相同。</summary>
        internal static BehaviorQuietWindow None => default(BehaviorQuietWindow);

        /// <summary>保存中的時段數（測試與日誌用）。</summary>
        internal int SegmentCount => _bounds == null ? 0 : _bounds.Length / 2;

        /// <summary>最早一段的開始（會話絕對秒數）；沒有時段時為負無限大。</summary>
        internal double From => _bounds == null ? double.NegativeInfinity : _bounds[0];

        /// <summary>最後一段的結束（會話絕對秒數），也就是停手影響的終點；沒有時段時為負無限大。</summary>
        internal double Until => _bounds == null ? double.NegativeInfinity : _bounds[_bounds.Length - 1];

        /// <summary>第 <paramref name="index"/> 段（0 是最早的）的開始與結束。</summary>
        internal (double From, double Until) Segment(int index) => (_bounds[2 * index], _bounds[2 * index + 1]);

        /// <summary>
        /// 這一刻是否還在停手的影響範圍內：從呼叫起（包含時段開始前的準備期與兩段之間的空檔）到最後一段結束為止。
        /// 這段時間不轉向目標、不閒晃、不回近戰。
        /// </summary>
        internal bool InEffect(double now) => now < Until;

        /// <summary>
        /// 現在開始一個讀條 <paramref name="castSeconds"/> 秒（瞬發為 0）的動作，會不會碰到任何一段停手時段；會碰到就不開始。
        /// 已經在讀的條不受影響（不打斷）。
        /// </summary>
        internal bool BlocksAction(double now, double castSeconds)
            => TryGetBlockingSegment(now, castSeconds, out _, out _);

        /// <summary>
        /// 同 <see cref="BlocksAction"/>，另外傳回擋住這個動作的第一段時段（呼叫端用來把下一次出手排到這段結束之後）。
        /// </summary>
        internal bool TryGetBlockingSegment(double now, double castSeconds, out double from, out double until)
        {
            if (_bounds != null)
            {
                var end = now + Math.Max(0, castSeconds) + ActionTailSeconds;
                for (var i = 0; i < _bounds.Length; i += 2)
                {
                    if (now < _bounds[i + 1] && end > _bounds[i])
                    {
                        from = _bounds[i];
                        until = _bounds[i + 1];
                        return true;
                    }
                }
            }

            from = until = double.NaN;
            return false;
        }

        /// <summary>
        /// 加上一段新的停手時段 [from, until]。已經到期（結束不晚於 <paramref name="now"/>）的時段先丟掉；
        /// 新時段和保存中的時段重疊或相接時合成一段（只會變長、不會縮短），不相連時分開保存，兩段之間的空檔照常出手。
        /// </summary>
        internal BehaviorQuietWindow Merge(double now, double from, double until)
        {
            var spans = new List<(double From, double Until)>();
            if (_bounds != null)
                for (var i = 0; i < _bounds.Length; i += 2)
                    if (_bounds[i + 1] > now)
                        spans.Add((_bounds[i], _bounds[i + 1]));

            spans.Add((from, until));
            spans.Sort((a, b) => a.From.CompareTo(b.From));

            var merged = new List<double>(spans.Count * 2);
            foreach (var span in spans)
            {
                var last = merged.Count - 1;
                if (last > 0 && span.From <= merged[last])
                    merged[last] = Math.Max(merged[last], span.Until);
                else
                {
                    merged.Add(span.From);
                    merged.Add(span.Until);
                }
            }

            return new BehaviorQuietWindow(merged.ToArray());
        }

        /// <summary>參數檢查：兩個時間都要是有限數，而且結束不能早於開始。</summary>
        internal static bool IsValid(double from, double until)
            => !double.IsNaN(from) && !double.IsInfinity(from) && !double.IsNaN(until) && !double.IsInfinity(until) && until >= from;

        /// <summary>寫日誌用：「100.000～102.000、110.000～112.000」。</summary>
        public override string ToString()
        {
            if (_bounds == null)
                return "（無）";

            var parts = new string[SegmentCount];
            for (var i = 0; i < parts.Length; i++)
                parts[i] = FormattableString.Invariant($"{_bounds[2 * i]:0.000}～{_bounds[2 * i + 1]:0.000}");
            return string.Join("、", parts);
        }
    }
}
