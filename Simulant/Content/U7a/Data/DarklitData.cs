using System;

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
            if ((Array.IndexOf(soakers, chainedWater) < 2) == (quadrant < 2))
                (result[quadrant], result[quadrant ^ 2]) = (result[quadrant ^ 2], result[quadrant]);
            return result;
        }
    }
}
