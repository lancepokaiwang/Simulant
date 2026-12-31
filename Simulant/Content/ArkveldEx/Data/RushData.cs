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

        /// <summary>全隊一起走的路線：第三個圓的邊緣外、進第三圓、三環交界〔攻略〕，實際位置由判定逐次推出來。</summary>
        internal static Step[] Route(Vector2 from, double leave, int start, int pattern, IEnumerable<Strike> extra = null)
            => RoutePlanner.Plan(from, leave, Strikes(start, pattern).Concat(extra ?? Enumerable.Empty<Strike>()), prefer: Landings(start, pattern)[2], preference: 0.05f);
    }
}
