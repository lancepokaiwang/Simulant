using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：三連突進與同心圓。秒數以 43909 起讀為零點〔FF Logs：9 場中位數〕，範圍取自〔BossMod〕。
    /// 三個落點有四種排法，其他起點是整組旋轉〔FF Logs：9 場三輪〕。
    /// </summary>
    internal static class RushData
    {
        internal const int Patterns = 4;
        internal const float DashWidth = 12;
        internal static readonly double[] DashHits = { 5.97, 8.06, 10.15 };
        /// <summary>預兆線與落點圓的起讀間隔；三次都一樣。</summary>
        internal static readonly double[] TelegraphCasts = { 0, 2.05, 4.05 };
        internal const double LineTelegraph = 2.5, CircleTelegraph = 3.5;
        internal const double FirstRing = 7.53, RingInterval = 2.0;
        /// <summary>每一環在自己判定前約 1.8 秒才亮，不會四環一起亮〔實戰影片量測，誤差 0.2 秒〕。</summary>
        internal const double OmenLead = 1.8;
        internal static readonly uint[] RingActions = { 43911, 43912, 43913, 43914 };
        internal static readonly float[] RingEdges = { 0, 8, 14, 20, 26 };
        /// <summary>跳回場中；護龍亂擊之後的兩次晚半秒〔FF Logs：27 次〕。</summary>
        internal static double Recenter(bool late) => late ? 17.05 : 16.5;
        internal const double End = 17.6;
        internal const string DashName = "三連突進", RingName = "擴散環";

        // 起點在北邊時的三個落點。
        private static readonly Vector2[][] Base =
        {
            new[] { new Vector2(100, 114), new Vector2(112, 92), new Vector2(88, 92) },
            new[] { new Vector2(100, 114), new Vector2(88, 92), new Vector2(112, 92) },
            new[] { new Vector2(112, 108), new Vector2(88, 108), new Vector2(100, 86) },
            new[] { new Vector2(88, 108), new Vector2(112, 108), new Vector2(100, 86) }
        };

        internal static Vector2[] Landings(int start, int pattern) => Base[pattern].Select(spot => ArkveldArena.Rotate(spot, start)).ToArray();

        internal static Strike[] Strikes(int start, int pattern)
        {
            var strikes = new List<Strike>();
            var landings = Landings(start, pattern);
            var from = ArkveldArena.Edge(start);
            for (var i = 0; i < landings.Length; i++)
            {
                strikes.Add(Strike.Rect(DashName, i == 0 ? 43909u : 43910u, DashHits[i], DashHits[i], from, ArkveldArena.HeadingOf(from, landings[i]), Vector2.Distance(from, landings[i]), DashWidth));
                from = landings[i];
                for (var ring = 0; ring < 4; ring++)
                {
                    var at = FirstRing + (i + ring) * RingInterval;
                    strikes.Add((ring == 0 ? Strike.Circle(RingName, RingActions[0], TelegraphCasts[i], at, landings[i], RingEdges[1])
                        : Strike.Ring(RingName, RingActions[ring], TelegraphCasts[i], at, landings[i], RingEdges[ring], RingEdges[ring + 1])).Lit(OmenLead));
                }
            }
            return strikes.OrderBy(strike => strike.At).ToArray();
        }

        // 起點在北邊時，每種排法的三個位置：第三個圓旁邊靠首領那一側、第三圓裡、三組環的交界。
        // 排法 1 從攻略「站位總結 0:06～0:24」的 ST 圖示量出，誤差約 1 公尺；排法 0 是左右相反，2、3 照同樣的規則換算〔推論〕。
        private static readonly Vector2[][] Stands =
        {
            new[] { new Vector2(91.5f, 83.6f), new Vector2(89.1f, 88.1f), new Vector2(96.4f, 92.6f) },
            new[] { new Vector2(108.5f, 83.6f), new Vector2(110.9f, 88.1f), new Vector2(103.6f, 92.6f) },
            new[] { new Vector2(91, 84), new Vector2(95, 86.5f), new Vector2(97.5f, 94.4f) },
            new[] { new Vector2(109, 84), new Vector2(105, 86.5f), new Vector2(102.5f, 94.4f) }
        };

        internal static Vector2 Stand(int start, int pattern, int index) => ArkveldArena.Rotate(Stands[pattern][index], start);

        /// <summary>全隊一起走的路線〔攻略〕：第三個圓的邊緣外 → 第三圓炸過進圓裡 → 它的第一環炸過到三環交界，停到結束。</summary>
        internal static Step[] Route(double leave, int start, int pattern)
        {
            double third = FirstRing + 2 * RingInterval, next = third + RingInterval;
            return new[]
            {
                new Step(leave, DashHits[0] - 0.95, Stand(start, pattern, 0)),
                new Step(third + RoutePlanner.Release, next - 0.95, Stand(start, pattern, 1)),
                new Step(next + RoutePlanner.Release, next + 1.5, Stand(start, pattern, 2))
            };
        }
    }
}
