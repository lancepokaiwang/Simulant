using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M9S.Data
{
    /// <summary>繁中服分支：乙太流失的扇形、分散與十字。時間以首領起讀為零點，取自〔FF Logs〕。</summary>
    internal static class AetherDrainData
    {
        internal const int Steps = 4;
        internal static readonly double[] FanHit = { 13.02, 14.98, 16.98, 18.99 };
        internal const double FanCast = 9;
        internal const float FanRadius = 40, FanAngle = 45;
        internal static readonly double[] SpreadMark = { 10.03, 12.03, 14.04, 16.05 };
        internal static readonly double[] SpreadHit = { 15.02, 17.03, 19.03, 21.04 };
        internal const float SpreadRadius = 6;
        /// <summary>十字在分散後 0.49 秒開始讀條。</summary>
        internal const double CrossCastAfterSpread = 0.49;
        internal static readonly double[] CrossHit = { 29.51, 31.52, 33.52, 35.53 };
        /// <summary>十字每一臂的長度與完整寬度。</summary>
        internal const float CrossLength = 40, CrossWidth = 10;

        /// <summary>被點名的人貼著場邊放；還沒點到與放完的人在內側等，距離是〔自訂〕。</summary>
        internal const double EdgeRadius = 18.7, WaitRadius = 9;
        // 兩種距離往旁邊讓的寬度都約 1 公尺。場邊不能讓太多，十字才不會蓋到場中。
        private const double EdgeDodge = 3, WaitDodge = 7;

        /// <summary>
        /// 每個位置固定的方位角，剛好在兩個扇形的交界：北邊 MT 左 ST 右，西邊 D3 上 H1 下，東邊 D4 上 H2 下，南邊 D1 左 D2 右〔攻略：MMW〕。
        /// </summary>
        internal static readonly double[] StandHeadings = new[] { -157.5, 157.5, -67.5, 67.5, -22.5, 22.5, -112.5, 112.5 }
            .Select(degrees => degrees * Math.PI / 180).ToArray();

        /// <summary>第 step 組扇形的方位角（另一個在正對面）。每組轉 45 度；起點與方向是〔推論〕。</summary>
        internal static double FanHeading(int step, int startEighth, bool clockwise)
            => (startEighth + (clockwise ? -step : step)) * Math.PI / 4;

        internal static bool InFan(double heading, double fanHeading, double marginDegrees = 0)
        {
            var difference = Math.Abs(M9SArena.AngleDifference(heading, fanHeading));
            difference = Math.Min(difference, Math.PI - difference);
            return difference < (FanAngle / 2 + marginDegrees) * Math.PI / 180;
        }

        /// <summary>第 group 組被點名的人，從哪一組扇形前走到場邊、到哪一組扇形後才放完。</summary>
        internal static bool AtEdge(int group, int step) => step == group || step == group + 1;

        /// <summary>這一組扇形判定時的站位：扇形貼著自己的位置時，往另一邊挪一點。</summary>
        internal static Vector2 StandPosition(int slot, double? fanHeading, bool edge)
        {
            var heading = StandHeadings[slot];
            if (fanHeading is double fan && InFan(heading, fan, 1))
            {
                var fromFan = M9SArena.AngleDifference(heading, fan);
                if (Math.Abs(fromFan) > Math.PI / 2)
                    fromFan = M9SArena.AngleDifference(heading, fan + Math.PI);
                heading += Math.Sign(fromFan) * (edge ? EdgeDodge : WaitDodge) * Math.PI / 180;
            }
            return M9SArena.Polar(heading, edge ? EdgeRadius : WaitRadius);
        }

        internal static bool InCross(Vector2 position, Vector2 center, double heading, float margin)
        {
            var offset = position - center;
            var forward = Math.Abs(Vector2.Dot(offset, M9SArena.Direction(heading)));
            var side = Math.Abs(Vector2.Dot(offset, M9SArena.Direction(heading + Math.PI / 2)));
            var length = CrossLength + margin;
            var width = CrossWidth / 2 + margin;
            return forward < length && side < width || side < length && forward < width;
        }

        /// <summary>
        /// 依序躲各組十字的位置。沒有人放歪的話場中一定安全，全員在首領腳下集合就好〔攻略：MMW〕；
        /// 有人放歪時才另外找〔自訂〕。所有十字在第一組爆炸之前就都看得到，所以整條路線一起選，讓每次換位都短。
        /// 某一組完全沒有安全點時為 null。
        /// </summary>
        internal static Vector2[] SolveCrosses(Vector2 from, IReadOnlyList<(Vector2 Center, double Heading)[]> groups)
        {
            if (groups.All(group => group.All(cross => !InCross(from, cross.Center, cross.Heading, 0.6f))))
                return Enumerable.Repeat(from, groups.Count).ToArray();

            var points = new List<Vector2>[groups.Count];
            var costs = new float[groups.Count][];
            var previous = new int[groups.Count][];
            for (var step = 0; step < groups.Count; step++)
            {
                points[step] = SafePoints(groups[step]);
                if (points[step].Count == 0)
                    return null;
                costs[step] = new float[points[step].Count];
                previous[step] = new int[points[step].Count];
                for (var i = 0; i < points[step].Count; i++)
                {
                    // 第一組之前有八秒可以走，距離幾乎不計。
                    if (step == 0)
                    {
                        costs[0][i] = Vector2.DistanceSquared(from, points[0][i]) * 0.05f;
                        continue;
                    }
                    costs[step][i] = float.MaxValue;
                    for (var j = 0; j < points[step - 1].Count; j++)
                    {
                        var distance = Vector2.DistanceSquared(points[step - 1][j], points[step][i]);
                        // 平方再平方，優先壓低最長的一次換位。
                        var cost = costs[step - 1][j] + distance * distance * 0.01f;
                        if (cost >= costs[step][i])
                            continue;
                        costs[step][i] = cost;
                        previous[step][i] = j;
                    }
                }
            }

            var result = new Vector2[groups.Count];
            var last = groups.Count - 1;
            var index = Array.IndexOf(costs[last], costs[last].Min());
            for (var step = last; step >= 0; step--)
            {
                result[step] = points[step][index];
                index = previous[step][index];
            }
            return result;
        }

        private static List<Vector2> SafePoints((Vector2 Center, double Heading)[] crosses)
        {
            foreach (var margin in new[] { 1.2f, 0.6f })
            {
                var points = new List<Vector2>();
                for (var x = -19; x <= 19; x++)
                    for (var y = -19; y <= 19; y++)
                    {
                        var position = M9SArena.Center + new Vector2(x, y);
                        if (M9SArena.Contains(position, M9SArenaShape.Circle, 1.2f)
                            && crosses.All(cross => !InCross(position, cross.Center, cross.Heading, margin)))
                            points.Add(position);
                    }
                if (points.Count > 0)
                    return points;
            }
            return new List<Vector2>();
        }
    }
}
