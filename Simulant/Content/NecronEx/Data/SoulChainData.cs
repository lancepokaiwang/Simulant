using System;
using System.Linq;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「青藍連魂＋靈魂輪轉＋二重／四重青藍浪潮」的資料（繁中服分支新增）。時間單位為秒，以青藍連魂開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10）中的三次（打完的那場兩次、最後一場一次）；〔攻略〕xivstrat.cn；〔推論〕由記錄檔推得。</para>
    /// </summary>
    internal static class SoulChainData
    {
        // ── 時間 ──〔記錄檔〕三次的時間相同
        internal const float CastShown = 14.7f;
        /// <summary>四個標記依序出現在首領身上的時間，代表依序存入輪盤的第 1 到第 4 格。</summary>
        internal static readonly double[] MarkerAt = { 0.94, 4.47, 7.95, 11.47 };
        internal const double CastEffectAt = 15.00;
        /// <summary>靈魂輪轉開始讀條。</summary>
        internal const double SpinCastAt = 18.17;
        internal const float SpinCastShown = 2.7f;
        /// <summary>靈魂輪轉讀條結算，輪盤轉到新的起點。</summary>
        internal const double SpinEffectAt = 21.16;
        /// <summary>二重／四重青藍浪潮開始讀條。</summary>
        internal const double TideCastAt = 24.33;
        internal const float TideCastShown = 7.7f;
        internal const double TideEffectAt = 32.33;
        /// <summary>四個儲存的技能依序開始讀條的時間（各 0.7 秒），相隔約 2.8 秒。</summary>
        internal static readonly double[] ReleaseCastAt = { 32.55, 35.37, 38.18, 41.00 };
        /// <summary>讀條開始到結算。</summary>
        internal const double ReleaseDelay = 0.98;
        /// <summary>讀條開始到輪盤轉到下一格。</summary>
        internal const double AdvanceDelay = 1.12;
        /// <summary>扇形分攤結算，和第四個技能幾乎同時。</summary>
        internal const double WavesAt = 42.16;
        /// <summary>輪盤消失。</summary>
        internal const double ClearAt = 43.77;

        // ── 輪盤 ──
        /// <summary>
        /// 輪盤指向第 1 到第 4 格時首領的模型狀態（ActorControl 0x3F 的參數）。
        /// 〔推論〕三次記錄裡，指向同一格時的數值都相同（第 2 格 147、第 3 格 65、第 4 格 22、第 1 格 21），和那一格存的是什麼技能無關；
        /// 每放完一個技能就照 147 → 65 → 22 → 21 的順序換到下一個，四個都放完後變成 0。
        /// </summary>
        internal static readonly uint[] PointerState = { 21, 147, 65, 22 };

        /// <summary>
        /// 靈魂輪轉之後可能的起點（從 0 算起的格數）。〔記錄檔〕出現過第 2 格（兩次）與第 4 格（一次）；〔攻略〕的例子是第 3 格。
        /// 從第 1 格開始（等於沒轉）沒有出現過，不列入。
        /// </summary>
        internal static readonly int[] StartSlots = { 1, 2, 3 };

        /// <summary>釋放的順序：從 startSlot 那一格開始，照存入的順序繞一圈。</summary>
        internal static SoulKind[] ReleaseOrder(SoulKind[] stored, int startSlot)
            => Enumerable.Range(0, stored.Length).Select(index => stored[(startSlot + index) % stored.Length]).ToArray();

        /// <summary>放完第 released 個技能之後輪盤指向哪一格的狀態；四個都放完後為 0。</summary>
        internal static uint StateAfter(int startSlot, int released)
            => released >= PointerState.Length ? 0 : PointerState[(startSlot + released) % PointerState.Length];

        /// <summary>隨機排列四種技能的存入順序。</summary>
        internal static SoulKind[] Shuffle(Random random)
        {
            var kinds = new[] { SoulKind.Circle, SoulKind.Donut, SoulKind.Wings, SoulKind.Tail };
            for (var i = kinds.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var swap = kinds[i];
                kinds[i] = kinds[j];
                kinds[j] = swap;
            }
            return kinds;
        }
    }
}
