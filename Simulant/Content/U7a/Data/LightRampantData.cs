using System.Numerics;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕伊甸 P2-3 光之失控「日野」解法放光圈（光之錘）的路線（繁中服分支新增）。
    /// <para>座標以場中為原點、x 往東、y 往南，是轉 60 度之前的值；P23光之失控 用 Rotate（RotateDir(1, 6)）轉到場上，
    /// 另一人點對稱。沒鏡射的那一側從 3 號點（西南）前起跑，鏡射的從 1 號點（東北）前起跑。</para>
    /// <para>來源代號：〔FF Logs〕公開記錄 XvkrZjypRhYqGa8T 第 12 場（第一輪兩人分別在東北、西南方，離場中 3.35／3.37 米）；
    /// 〔使用者〕使用者實際站位與回報；〔自訂〕為了讓 NPC 跑得到、不互相打到而定的數值。</para>
    /// </summary>
    internal static class LightRampantData
    {
        /// <summary>光之錘的半徑，和 P23光之失控.PuddleRadius 相同。〔原作者〕</summary>
        internal const float HammerRadius = 6;

        /// <summary>
        /// 第一輪落點離場中的距離：在 1、3 號點（離場中 10 米）前面靠近場中的位置。
        /// 〔FF Logs〕3.35／3.37 米；取 3.5 米讓兩人相距 7 米，留一點餘裕。〔自訂〕
        /// 2026-12-13 使用者回報原本的 8 米太外面（使用者自己站在約 2 米處，並說明自己可能站太裡面）。
        /// </summary>
        internal const float JpFirstDropRadius = 3.5f;

        /// <summary>
        /// 第一輪落點的隨機誤差。兩人只相距 7 米，原作者的 1 米誤差會讓兩人最近只差 5 米而互相打到；
        /// 0.25 米時最近 6.5 米，仍在對方光圈外。〔自訂〕
        /// </summary>
        internal const float JpFirstDropTolerance = 0.25f;

        /// <summary>
        /// 五個落點。第一個在 1、3 號點正前方；第二個和 2026-12-12 的方位相同（轉後 87°／267°），
        /// 改到離場中 8.9 米，讓前兩個落點相距約 6.7 米，和原作者路線每一步的距離（6.64～6.71 米）相同，NPC 跑得到。〔自訂〕
        /// 第三個以後沿用原作者路線。
        /// </summary>
        internal static readonly Vector2[] JpTrail =
        {
            new Vector2(-3.3807f, -0.9059f), new Vector2(-4.8473f, -7.4642f), new Vector2(1.33f, -8),
            new Vector2(7.66f, -10), new Vector2(14, -12)
        };
    }
}
