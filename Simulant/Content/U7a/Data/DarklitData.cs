using System;
using System.Linq;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// P4-1 光與暗的龍詩的純計算（繁中服分支新增，2026-12-13）：兩個暗水同排時的換位。
    /// 不碰遊戲，可單元測試（Simulant.Tests/DarklitDataTests）。
    /// 規則和原作者 P41光与暗的龙诗.AssignPositions 裡的寫法相同，抽出來是為了讓「換水時機」選項能同時保留換位前、換位後兩份位置。
    /// 〔攻略〕使用者提供的 PDF（ぬけまる P4 第 5 頁）：「若兩水在不同排，保持原排。若同排，僅無線水與另一排同側無線鄰居互換。」
    /// </summary>
    internal static class DarklitData
    {
        /// <summary>
        /// 兩個暗水同在北排或同在南排時，無線水和另一排同側（同為西或同為東）的無線隊友交換。
        /// baiters（無線四人）與 soakers（踩塔四人）都依左上、右上、左下、右下排列；
        /// chainedWater、unchainedWater 是有線、無線兩個暗水的隊員編號。傳回交換後的無線四人（新陣列，不改 baiters）。
        /// </summary>
        internal static int[] SwapWater(int[] baiters, int[] soakers, int chainedWater, int unchainedWater)
        {
            var result = (int[])baiters.Clone();
            var quadrant = Array.IndexOf(result, unchainedWater);
            if (SameRow(soakers, baiters, chainedWater, unchainedWater))
                (result[quadrant], result[quadrant ^ 2]) = (result[quadrant ^ 2], result[quadrant]);
            return result;
        }

        /// <summary>有線水踩的塔（北或南）和無線水原本引導的排（北或南）相同，也就是要換位。</summary>
        internal static bool SameRow(int[] soakers, int[] baiters, int chainedWater, int unchainedWater)
            => (Array.IndexOf(soakers, chainedWater) < 2) == (Array.IndexOf(baiters, unchainedWater) < 2);

        /// <summary>
        /// 「暗水位置」選項（繁中服分支新增，2026-12-13，使用者想指定要不要換位來練習）〔自訂〕。
        /// waters：{有線水, 無線水}；sameRow：null 隨機（照抽到的，不改）、true 兩水同排（要換位）、false 不同排。
        /// 抽到的不符合時只改一個人：練習者自己帶無線水就改有線水，否則改無線水；練習者沒帶水就不會被改成帶水。
        /// 一排有兩個人，排除練習者後每一排至少還有一個人，所以一定找得到。
        /// </summary>
        internal static int[] ArrangeWaters(int[] waters, int[] soakers, int[] baiters, bool? sameRow, int self, Random random)
        {
            if (sameRow == null || SameRow(soakers, baiters, waters[0], waters[1]) == sameRow.Value)
                return waters;
            var result = (int[])waters.Clone();
            if (waters[1] == self)
            {
                var candidates = soakers.Where(i => i != self && SameRow(soakers, baiters, i, waters[1]) == sameRow.Value).ToArray();
                result[0] = candidates[random.Next(candidates.Length)];
            }
            else
            {
                var candidates = baiters.Where(i => i != self && SameRow(soakers, baiters, waters[0], i) == sameRow.Value).ToArray();
                result[1] = candidates[random.Next(candidates.Length)];
            }
            return result;
        }
    }
}
