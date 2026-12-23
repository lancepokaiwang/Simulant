using System.Numerics;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// P4 死亡輪迴（四連分攤）的分組（繁中服分支新增，2026-12-13）。不碰遊戲，可單元測試（Simulant.Tests/AkhMornDataTests）。
    /// 4＋4 是原作者的做法：MT 組（MT、H1、D1、D3）接希瓦、ST 組接暗之巫女。
    /// 〔攻略〕使用者提供的 PDF（ぬけまる P4 第 6 頁）另有 1＋7：第一次 MT 單吃、第二次 ST 單吃，另一坦帶其餘六人。
    /// </summary>
    internal static class AkhMornData
    {
        /// <summary>
        /// 第 occurrence 次（1：光與暗的龍詩之後；2：時間結晶之後）死亡輪迴時，slot 站哪一側：
        /// 0＝希瓦（光、MT 接）那一側，1＝暗之巫女（暗、ST 接）那一側。隊員編號 MT 0、ST 1、H1 2、H2 3、D1～D4 4～7。
        /// </summary>
        internal static int Side(int slot, bool oneSeven, int occurrence)
        {
            if (!oneSeven)
                return slot % 2;
            var solo = occurrence == 1 ? 0 : 1;
            return slot == solo ? solo : 1 - solo;
        }

        /// <summary>
        /// 死亡輪迴的站位（相對場中，x 往東、y 往南）。4＋4 是原作者的兩側各 5 米、偏南 3 米。
        /// 1＋7（2026-12-23，使用者指定）：七人集合在場中，單吃的坦克站到自己首領那一側的外面。
        /// 〔FF Logs〕9 場裡第一次有 8 場是 1＋7，七人都在場中 2 米內；單吃的坦克有 3 場在西南 (93.4, 106.2) 附近（最多差 1 米），其他在正南、偏西或正東 7～12 米。
        /// 東側（第二次）是照西側鏡射〔推論〕。
        /// </summary>
        internal static Vector2 Offset(int slot, bool oneSeven, int occurrence)
        {
            var x = Side(slot, oneSeven, occurrence) == 0 ? -1 : 1;
            if (!oneSeven)
                return new Vector2(5 * x, 3);
            return slot == (occurrence == 1 ? 0 : 1) ? new Vector2(6.6f * x, 6.2f) : Vector2.Zero;
        }
    }
}
