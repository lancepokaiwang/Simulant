using System;
using System.Linq;
using System.Numerics;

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

        // ── 輪盤上的格子 ──
        /// <summary>
        /// 存入第 1 到第 4 格時，那一格與首領之間的連線編號。〔記錄檔〕單獨的青藍之魂只有 0x15B，青藍連魂依序是 0x15B 到 0x15E；
        /// 使用者說明：存放後輪盤上會出現羅馬數字 I 到 IV。〔推論〕羅馬數字就是這四種連線的外觀。
        /// </summary>
        internal const uint FirstSlotTether = 0x15B;
        internal static uint SlotTether(int slot) => FirstSlotTether + (uint)slot;
        /// <summary>青藍連魂：每個標記出現後多久，那一格出現連線。〔記錄檔〕</summary>
        internal const double SlotDelay = 2.72;
        /// <summary>單獨的青藍之魂：讀條開始後多久，第一格出現連線。〔記錄檔〕三次都是 4.74。</summary>
        internal const double SingleSlotAt = 4.74;

        /// <summary>
        /// 輪盤是首領身前一個直立的圓，四個格子在圓上：下、西、上、東（從場地往首領看是順時針）。
        /// 〔記錄檔〕四個格子的實體位置：半徑約 5.1，存入時依序是下（第 1 格）、西、上、東。
        /// 實戰中這四個實體附著在首領的模型上，會跟著首領的動作前後上下移動（Y 約 79.7 到 84.1、圓心高度約 7.5 到 9.8）；
        /// 模擬器不知道怎麼附著，只能放在固定的位置。
        /// 〔記錄檔〕取首領沒有在做大動作時的位置（青藍之魂剛開始讀條、靈魂輪轉剛結束時都是 Y 79.67、圓心高度 7.455）：
        /// 模擬器裡的首領大多維持這個姿勢。先前取的是存入期間的位置（Y 82.9、高度 9.2），使用者實測比輪盤高了一點。
        /// </summary>
        internal const float WheelRadius = 5.116f;
        internal const float WheelY = 79.67f;
        internal const float WheelCenterHeight = 7.455f;

        /// <summary>輪盤上第 position 個位置（0 下、1 西、2 上、3 東）的座標；Z 為高度。</summary>
        internal static Vector3 WheelPosition(int position)
        {
            switch (((position % 4) + 4) % 4)
            {
                case 0: return new Vector3(100, WheelY, WheelCenterHeight - WheelRadius);
                case 1: return new Vector3(100 - WheelRadius, WheelY, WheelCenterHeight);
                case 2: return new Vector3(100, WheelY, WheelCenterHeight + WheelRadius);
                default: return new Vector3(100 + WheelRadius, WheelY, WheelCenterHeight);
            }
        }

        /// <summary>
        /// 輪盤轉到「下一個要放的是第 nextSlot 格」時，第 slot 格在輪盤上的哪個位置：下一個要放的那一格在最下面，其餘照順序排。
        /// 〔記錄檔〕靈魂輪轉後從第 4 格開始的那一次，第 4 格在下、第 1 格在西、第 2 格在上、第 3 格在東。
        /// </summary>
        internal static int WheelPositionOf(int slot, int nextSlot) => ((slot - nextSlot) % 4 + 4) % 4;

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
