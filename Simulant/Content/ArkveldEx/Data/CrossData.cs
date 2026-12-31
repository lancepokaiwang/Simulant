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

        internal static Step[] Route(Vector2 from, bool diagonal, bool leftFirst)
        {
            // 規劃器的格子沿著東西南北，斜十字先轉回正的再算。
            if (diagonal)
                return Route(ArkveldArena.Rotate(from, 3), false, leftFirst)?.Select(step => new Step(step.Leave, step.Arrive, ArkveldArena.Rotate(step.Spot, -3))).ToArray();
            var strikes = Strikes(false).Where(strike => strike.At < Handover)
                .Concat(BlowData.Strikes(Boss(false), ArkveldArena.HeadingOf(Boss(false), ArkveldArena.Center), leftFirst, true).Select(strike => strike.Delayed(Blow)));
            return RoutePlanner.Plan(from, 0.5, strikes, new[] { new Anchor(Lines[10].At, ArkveldArena.Center) }, ArkveldArena.Center, 0.05f);
        }
    }
}
