using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.HeavyweightShared
{
    /// <summary>
    /// 繁中服分支：阿卡狄亞零式登天鬥技場 重量級1~4 各層共用的安全點搜尋。在格點裡找離希望位置最近、又通過條件的點。
    /// 只決定模擬隊員站哪裡，不影響判定。只有計算，不碰遊戲，方便單元測試。
    /// </summary>
    internal static class SafeSpotFinder
    {
        private static IEnumerable<Vector2> Grid(Vector2 center, float halfSize, float step)
        {
            var count = (int)Math.Floor(halfSize / step);
            for (var x = -count; x <= count; x++)
                for (var y = -count; y <= count; y++)
                    yield return center + new Vector2(x * step, y * step);
        }

        /// <summary>離 <paramref name="near"/> 最近的安全點；沒有安全點時為 null。</summary>
        internal static Vector2? Nearest(Vector2 near, Vector2 center, float halfSize, Func<Vector2, bool> isSafe, float step = 0.5f)
        {
            if (isSafe(near))
                return near;

            Vector2? best = null;
            var bestDistance = float.MaxValue;
            foreach (var point in Grid(center, halfSize, step))
            {
                var distance = Vector2.DistanceSquared(near, point);
                if (distance >= bestDistance || !isSafe(point))
                    continue;
                best = point;
                bestDistance = distance;
            }
            return best;
        }

        /// <summary>連續兩次傷害各找一個安全點，讓中間換位的距離最短，再比較第一點離 <paramref name="near"/> 多遠。</summary>
        internal static (Vector2 First, Vector2 Second)? NearestPair(Vector2 near, Vector2 center, float halfSize,
            Func<Vector2, bool> firstSafe, Func<Vector2, bool> secondSafe, float step = 0.5f)
        {
            var first = new List<Vector2>();
            var second = new List<Vector2>();
            foreach (var point in Grid(center, halfSize, step))
            {
                if (firstSafe(point))
                    first.Add(point);
                if (secondSafe(point))
                    second.Add(point);
            }

            (Vector2, Vector2)? best = null;
            var bestCost = float.MaxValue;
            foreach (var a in first)
            {
                var approach = Vector2.Distance(near, a) * 0.2f;
                if (approach >= bestCost)
                    continue;
                foreach (var b in second)
                {
                    var cost = approach + Vector2.Distance(a, b);
                    if (cost >= bestCost)
                        continue;
                    bestCost = cost;
                    best = (a, b);
                }
            }
            return best;
        }
    }
}
