using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：鎖哭龍閃・改（往返三輪的十字線）。秒數以 43943 起讀為零點〔FF Logs：9 場〕，範圍〔BossMod〕。
    /// 9 場都是正十字、首領在南邊；〔BossMod〕另外記了一組起點在西北與東北的斜十字。
    /// 兩條線的起點剛好是正十字的東邊與南邊轉過去，所以整組（連首領）一起轉、首領在東北〔推論〕；機率不明，設為十分之一〔自訂〕。
    /// </summary>
    internal static class CrossData
    {
        internal const string Name = "鎖哭龍閃・改";
        internal const float Length = 40, MiddleWidth = 8, LineWidth = 4;
        internal const double MiddleHit = 3.47;
        /// <summary>十字軸往外幾公尺、什麼時候判定。往外、在邊緣停一次、折回中央、中央再打一次、再往外。</summary>
        internal static readonly (float Offset, double At)[] Lines =
        {
            (6, 6.06), (10, 8.70), (14, 11.30), (18, 13.95), (18, 16.54), (14, 18.63), (10, 21.26), (6, 23.89), (2, 26.50),
            (2, 29.10), (6, 31.73), (10, 34.36), (14, 36.95), (18, 39.57)
        };
        /// <summary>同時進行的雙敲與咆哮。</summary>
        internal const double Blow = 7.87, Roar = 19.75;
        /// <summary>這之後的線和下一段的三連突進重疊，由下一段播放。</summary>
        internal const double Handover = 35.0;
        /// <summary>首領的位置在八方的哪裡。</summary>
        internal static int Site(bool diagonal) => diagonal ? 1 : 4;
        internal static Vector2 Boss(bool diagonal) => ArkveldArena.Edge(Site(diagonal));

        internal static Strike[] Strikes(bool diagonal)
        {
            var strikes = new List<Strike>();
            var forward = ArkveldArena.HeadingOf(Boss(diagonal), ArkveldArena.Center);
            foreach (var axis in new[] { forward, forward + Math.PI / 2 })
            {
                strikes.Add(Strike.Rect(Name, 43944, 0, MiddleHit, Start(axis, 0), axis, Length, MiddleWidth));
                for (var i = 0; i < Lines.Length; i++)
                    foreach (var side in new[] { -1, 1 })
                    {
                        var (offset, at) = Lines[i];
                        // 折回前在同一個位置停一次的那條用另一個編號，讀條比較長。
                        var pause = i == 4;
                        strikes.Add(Strike.Rect(Name, pause ? 43946u : 43945u, at - (pause ? 1.96 : 0.98), at, Start(axis, side * offset), axis, Length, LineWidth));
                    }
            }
            return strikes.OrderBy(strike => strike.At).ToArray();

            Vector2 Start(double axis, float offset) => ArkveldArena.Center - ArkveldArena.Toward(axis, Length / 2) + ArkveldArena.RightOf(axis, offset);
        }

        internal static Step[] Route(bool diagonal, bool leftFirst)
        {
            // 從攻略「站位總結 2:20～2:50」的 MT 圖示量出，誤差約 1 公尺；圖上首領在北、先打左側，這裡轉成首領在南。
            // 十字軸旁 → 中央十字炸過靠中間 → 第三道線過後到首領的低手側 → 第一刀後對穿 → 折返的線過了到角落 → 等線回到中央，站在十字軸旁 → 中央第二次炸過回正中間。
            // 圖上對穿後站得更靠角落，那裡同時會被折返的線打到，等線的判定只差 0.5 秒，所以先站在線的內側〔自訂〕。
            return new[]
            {
                At(0.5, MiddleHit - 0.95, 5.9f, 6.4f),
                At(MiddleHit + 0.1, Lines[0].At - 0.95, 2.4f, 2.1f),
                At(Lines[1].At + 0.1, Lines[2].At - 0.9, 8.9f, 8.5f),
                At(Lines[2].At + 0.1, Blow + BlowData.FirstHit(true) - 1.0, 9.0f, 13.4f),
                At(Blow + BlowData.FirstHit(true) + 0.08, Blow + BlowData.SecondHit(true) - 1.0, -9.0f, 10.4f),
                At(Lines[5].At + 0.1, Lines[6].At - 0.95, -12.9f, 13.0f),
                At(Lines[7].At + 0.1, Lines[8].At - 0.9, -5.9f, 5.6f),
                At(Lines[9].At + 0.1, Lines[10].At - 0.95, 0, 0)
            };

            Step At(double leave, double arrive, float right, float down)
            {
                var spot = ArkveldArena.Center + new Vector2(leftFirst ? right : -right, down);
                return new Step(leave, arrive, diagonal ? ArkveldArena.Rotate(spot, -3) : spot);
            }
        }
    }
}
