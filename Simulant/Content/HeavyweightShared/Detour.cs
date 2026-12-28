using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.HeavyweightShared
{
    /// <summary>繁中服分支：隊友走位時繞開地上的危險圈。</summary>
    internal static class Detour
    {
        private const int Around = 12;

        /// <summary>傳回途經點；直線走得到或繞不過去時是空的。起點或終點在圈裡的那個圈不列入。</summary>
        internal static Vector2[] Plan(Vector2 from, Vector2 to, IReadOnlyList<(Vector2 Center, float Radius)> circles, Func<Vector2, bool> allowed)
        {
            var blocks = circles.Where(circle => Vector2.Distance(from, circle.Center) > circle.Radius && Vector2.Distance(to, circle.Center) > circle.Radius).ToArray();
            bool Clear(Vector2 a, Vector2 b) => blocks.All(circle => SegmentDistance(circle.Center, a, b) >= circle.Radius);
            if (Clear(from, to))
                return Array.Empty<Vector2>();

            var nodes = new List<Vector2> { from, to };
            foreach (var circle in blocks)
                for (var i = 0; i < Around; i++)
                {
                    var angle = Math.PI * 2 * i / Around;
                    var node = circle.Center + new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle)) * (circle.Radius * 1.08f);
                    if (allowed(node) && blocks.All(other => Vector2.Distance(node, other.Center) >= other.Radius))
                        nodes.Add(node);
                }

            var cost = Enumerable.Repeat(float.PositiveInfinity, nodes.Count).ToArray();
            var previous = new int[nodes.Count];
            var done = new bool[nodes.Count];
            cost[0] = 0;
            while (true)
            {
                var current = -1;
                for (var i = 0; i < nodes.Count; i++)
                    if (!done[i] && !float.IsPositiveInfinity(cost[i]) && (current < 0 || cost[i] < cost[current]))
                        current = i;
                if (current < 0)
                    return Array.Empty<Vector2>();
                if (current == 1)
                    break;
                done[current] = true;
                for (var i = 0; i < nodes.Count; i++)
                {
                    var next = cost[current] + Vector2.Distance(nodes[current], nodes[i]);
                    if (done[i] || next >= cost[i] || !Clear(nodes[current], nodes[i]))
                        continue;
                    cost[i] = next;
                    previous[i] = current;
                }
            }

            var path = new List<Vector2>();
            for (var node = previous[1]; node != 0; node = previous[node])
                path.Insert(0, nodes[node]);
            return path.ToArray();
        }

        internal static float SegmentDistance(Vector2 point, Vector2 a, Vector2 b)
        {
            var line = b - a;
            var length = line.LengthSquared();
            var along = length < 0.0001f ? 0 : Math.Max(0, Math.Min(1, Vector2.Dot(point - a, line) / length));
            return Vector2.Distance(point, a + line * along);
        }
    }
}
