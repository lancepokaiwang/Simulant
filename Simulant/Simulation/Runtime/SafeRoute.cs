using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 繁中服分支（2026-12-28）新增：模擬隊員走路時繞開地上的危險區（火、漩渦、場地缺口）。由副本提供每個位置的代價，沒有提供的副本行為不變。
    /// 之前只檢查目的地，回近戰、閒晃、隨機繞路和一般走位都會直接穿過危險區。
    /// </summary>
    internal sealed class SafeRoute
    {
        /// <summary><see cref="Soon"/> 是還沒開始傷人的危險區（剛留下的火），離開時可以穿過，但不停在裡面。</summary>
        internal const int Safe = 1, Soon = 4, Danger = 40, Void = 1000;
        private const float Cell = 0.5f, Step = 0.25f;
        private const int Limit = 12000;

        private readonly Func<Vector2, int> _cost;

        internal SafeRoute(Func<Vector2, int> cost) => _cost = cost ?? throw new ArgumentNullException(nameof(cost));

        internal bool IsSafe(Vector2 position) => _cost(position) <= Safe;

        /// <summary>直線上危險路段的加權長度，完全安全時為零。</summary>
        internal double Exposure(Vector2 from, Vector2 to)
        {
            var length = Vector2.Distance(from, to);
            var steps = Math.Max(1, (int)Math.Ceiling(length / Step));
            double exposure = 0;
            for (var i = 1; i <= steps; i++)
                exposure += (_cost(Vector2.Lerp(from, to, (float)i / steps)) - Safe) * (length / steps);
            return exposure;
        }

        /// <summary>途經點（不含起點與終點）。直線安全，或繞路也沒有比較安全時是空的。</summary>
        internal Vector2[] Plan(Vector2 from, Vector2 to)
        {
            var straight = Exposure(from, to);
            if (straight <= 0)
                return Array.Empty<Vector2>();

            // 兩個安全的格子之間仍可能切過很窄的危險區（扇形火的尖端）。搜尋時每一步都查會多問好幾倍的位置，
            // 所以找到路之後才查；真的切過去就記下那一步的代價重找。
            var crossings = new Dictionary<(int, int), int>();
            List<Vector2> path = null;
            for (var attempt = 0; attempt < 6; attempt++)
            {
                path = Search(from, to, crossings);
                if (path == null)
                    return Array.Empty<Vector2>();
                var found = false;
                // 最後一段接到終點，不在格子上，不查。
                for (var i = 1; i < path.Count - 1; i++)
                {
                    var middle = (path[i - 1] + path[i]) / 2;
                    var weight = _cost(middle);
                    if (weight <= Math.Max(_cost(path[i - 1]), _cost(path[i])))
                        continue;
                    crossings[((int)Math.Round((middle.X - from.X) / Cell * 2), (int)Math.Round((middle.Y - from.Y) / Cell * 2))] = weight;
                    found = true;
                }
                if (!found)
                    break;
            }

            // 拉直：只要不增加暴露，就跳過中間的格子。
            var points = new List<Vector2> { from };
            for (var i = 0; i < path.Count - 1;)
            {
                var next = i + 1;
                double along = Exposure(path[i], path[next]);
                for (var j = i + 2; j < path.Count; j++)
                {
                    along += Exposure(path[j - 1], path[j]);
                    if (Exposure(path[i], path[j]) <= along + 0.01)
                        next = j;
                }
                points.Add(path[next]);
                i = next;
            }

            double total = 0;
            for (var i = 1; i < points.Count; i++)
                total += Exposure(points[i - 1], points[i]);
            return total < straight - 0.5 ? points.Skip(1).Take(points.Count - 2).ToArray() : Array.Empty<Vector2>();
        }

        /// <summary>最近的安全位置；八公尺內沒有時傳回 null。</summary>
        internal Vector2? Refuge(Vector2 from)
        {
            for (var radius = 0.5f; radius <= 8; radius += 0.5f)
                for (var i = 0; i < 24; i++)
                {
                    var angle = Math.PI * 2 * i / 24;
                    var spot = from + new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle)) * radius;
                    if (IsSafe(spot))
                        return spot;
                }
            return null;
        }

        private List<Vector2> Search(Vector2 from, Vector2 to, Dictionary<(int, int), int> crossings)
        {
            Vector2 At((int X, int Y) cell) => from + new Vector2(cell.X, cell.Y) * Cell;
            var goal = ((int)Math.Round((to.X - from.X) / Cell), (int)Math.Round((to.Y - from.Y) / Cell));
            var cost = new Dictionary<(int, int), double> { [(0, 0)] = 0 };
            var weights = new Dictionary<(int, int), int>();
            var previous = new Dictionary<(int X, int Y), (int X, int Y)>();
            var closed = new HashSet<(int, int)>();
            var open = new SortedSet<(double Total, int X, int Y)> { (0, 0, 0) };

            while (open.Count > 0 && closed.Count < Limit)
            {
                var top = open.Min;
                open.Remove(top);
                var current = (top.X, top.Y);
                if (!closed.Add(current))
                    continue;
                if (current == goal)
                {
                    var path = new List<Vector2> { to };
                    for (var node = current; node != (0, 0);)
                    {
                        node = previous[node];
                        path.Insert(0, node == (0, 0) ? from : At(node));
                    }
                    return path;
                }
                for (var dx = -1; dx <= 1; dx++)
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        var next = (current.X + dx, current.Y + dy);
                        if (dx == 0 && dy == 0 || closed.Contains(next))
                            continue;
                        if (!weights.TryGetValue(next, out var weight))
                            weights[next] = weight = _cost(At(next));
                        if (crossings.Count > 0 && crossings.TryGetValue((current.X + next.Item1, current.Y + next.Item2), out var crossing))
                            weight = Math.Max(weight, crossing);
                        var reached = cost[current] + Math.Sqrt(dx * dx + dy * dy) * Cell * weight;
                        if (cost.TryGetValue(next, out var known) && known <= reached)
                            continue;
                        cost[next] = reached;
                        previous[next] = current;
                        double gx = goal.Item1 - next.Item1, gy = goal.Item2 - next.Item2;
                        open.Add((reached + Math.Sqrt(gx * gx + gy * gy) * Cell, next.Item1, next.Item2));
                    }
            }
            return null;
        }
    }
}
