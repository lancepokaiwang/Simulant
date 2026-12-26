using System;
using System.Linq;
using System.Numerics;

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
        // ── 天光輪迴的站位（繁中服分支，2026-12-23，使用者指定）──都是相對場中的位移，x 往東、y 往南。
        /// <summary>
        /// 天光輪迴出現前的站位：從場中看向希瓦，隊伍在右手邊的斜點標點、MT 在左手邊的斜點標點（讓近戰打得到身位）。
        /// 〔記錄檔〕絕伊甸 2026-12-23：希瓦在北，隊伍七人在 (107, 93)、MT 在 (93.4, 92.9)。〔FF Logs〕9 場有 7 場的圓圈也落在希瓦兩側的 (±7, ±7)。
        /// 希瓦在南時的左右〔推論〕：記錄檔只有北側一次，照同一個視角旋轉。
        /// </summary>
        internal static Vector2 AkhRhaiStack(bool shivaSouth, bool mainTank)
        {
            var y = shivaSouth ? 7 : -7;
            var x = shivaSouth ? -7 : 7;
            return new Vector2(mainTank ? -x : x, y);
        }

        /// <summary>圓圈出現後離開的位置。〔記錄檔〕同一次：隊伍回場中，MT 沿著自己那一側走到對面的斜點 (93, 107.5)。</summary>
        internal static Vector2 AkhRhaiEscape(bool shivaSouth, bool mainTank)
        {
            if (!mainTank)
                return Vector2.Zero;
            var stack = AkhRhaiStack(shivaSouth, true);
            return new Vector2(stack.X, -stack.Y);
        }

        // ── 光之束縛與真夜舞蹈（繁中服分支，2026-12-23）──秒數是 P4-1 自己的時間軸。
        internal const double TetherAt = 12.76;
        /// <summary>〔FF Logs〕光之束縛附加到移除，9 場都是 14.0 秒（原本 27.3 秒才解除，晚約 0.5 秒）。</summary>
        internal const float TetherSeconds = 14;
        internal const double TetherEndsAt = TetherAt + TetherSeconds;

        // ── 光之束縛的連線距離（繁中服分支，2026-12-26，使用者要求）──
        /// <summary>
        /// 相連兩人近於這個距離就拉斷。〔攻略〕Tuufless 的絕伊甸筆記寫「約 8 米」。
        /// 〔記錄檔〕絕伊甸沒有太近拉斷的樣本；沒拉斷的場次最短約 9～10 米，和攻略不衝突。
        /// </summary>
        internal const float TetherMinDistance = 8;
        /// <summary>
        /// 相連兩人遠於這個距離就拉斷。〔攻略〕同上，寫「約 26 米」。
        /// 〔記錄檔〕絕伊甸 2026-12-25 的第二份記錄：碎靈一擊分散時一條線拉到 30.9 米而拉斷，同一刻另一條約 26.1 米還沒拉斷；
        /// 其他場次沒拉斷的最長是 25.5 米。所以確切門檻在 26～31 米之間，這裡取攻略的值。
        /// </summary>
        internal const float TetherMaxDistance = 26;
        /// <summary>〔記錄檔〕同一次：拉斷的兩人先各放一次光之束縛，約 0.89 秒後其餘三人也各放一次，全員陣亡。</summary>
        internal const double TetherCollapseDelay = 0.89;
        /// <summary>
        /// 連線的假隊友最晚進塔的時間：要在轉為光之束縛之前就位，否則還在換位時會近於 8 米。
        /// 原本和無線的人一樣是 14.9 秒，模擬重播量到轉換當下只有 5～6 米。〔記錄檔〕實戰連線後約 6 秒（11.8 秒）都已站開。
        /// </summary>
        internal const double ChainedInPlaceAt = TetherAt - 0.26;

        /// <summary>相連兩人的距離會不會拉斷：沒事傳回 null，否則傳回原因。</summary>
        internal static string TetherFault(float distance)
            => distance < TetherMinDistance ? "距離過近" : distance > TetherMaxDistance ? "距離過遠" : null;

        /// <summary>
        /// 引導真夜舞蹈（最遠）的坦克位置：安全側的正東或正西 18 米。〔FF Logs〕9 場有 8 場在正東或正西 15～19 米。
        /// 原本是 (±15, 11)；其他人改成等連線消失才集合後，那裡可能不比北側的隊員遠。
        /// </summary>
        internal static Vector2 FarBait(bool rightSafe) => new Vector2(rightSafe ? 18 : -18, 0);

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
