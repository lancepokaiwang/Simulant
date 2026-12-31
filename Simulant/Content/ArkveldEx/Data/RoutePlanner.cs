using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>走位的一步：<see cref="Leave"/> 出發，最晚 <see cref="Arrive"/> 到，停到下一步出發。</summary>
    internal struct Step
    {
        internal Step(double leave, double arrive, Vector2 spot)
        {
            Leave = leave;
            Arrive = arrive;
            Spot = spot;
        }

        internal double Leave { get; }
        internal double Arrive { get; }
        internal Vector2 Spot { get; }
    }

    /// <summary>某個時間點一定要站在（附近）某處：分散、分攤、踩塔、引導。</summary>
    internal struct Anchor
    {
        internal Anchor(double at, Vector2 spot, float radius = 0.1f, double until = double.NaN)
        {
            At = at;
            Until = double.IsNaN(until) ? at : until;
            Spot = spot;
            Radius = radius;
        }

        internal double At { get; }
        internal double Until { get; }
        internal Vector2 Spot { get; }
        internal float Radius { get; }
    }

    /// <summary>臨時改道時想做到的事：這段時間待在某處附近。</summary>
    internal struct Goal
    {
        internal Goal(double from, double until, Vector2 spot, float reach = 0, bool must = false)
        {
            From = from;
            Until = Math.Max(from, until);
            Spot = spot;
            Reach = reach;
            Must = must;
        }

        internal double From { get; }
        internal double Until { get; }
        internal Vector2 Spot { get; }
        /// <summary>離多遠以內算做到。</summary>
        internal float Reach { get; }
        /// <summary>寧可被打到也要做到（踩塔）。</summary>
        internal bool Must { get; }
    }

    /// <summary>
    /// 在一連串判定之間找一條走得到、每次判定都站得住的路線（逐次判定的動態規劃）。
    /// 判定前 <see cref="Settle"/> 秒就要到位：練習者的位子用過去的位置判定，差距最多 1 秒。
    /// </summary>
    internal static class RoutePlanner
    {
        internal const double Settle = 0.95, MinimumSettle = 0.8;
        /// <summary>判定後多久才出發。</summary>
        internal const double Release = 0.08;
        /// <summary>規劃用的速度；實際趕路約 7.8〔繁中服分支：urgent〕。</summary>
        internal const float Speed = 6.4f, FastSpeed = 7.8f;
        private const float Edge = 1.3f;

        private sealed class Window
        {
            internal double First, Last;
            internal readonly List<Strike> Strikes = new List<Strike>();
            internal readonly List<Anchor> Anchors = new List<Anchor>();
        }

        private static readonly Vector2[] Cells = BuildCells();

        private static Vector2[] BuildCells()
        {
            var cells = new List<Vector2>();
            for (var x = -19; x <= 19; x++)
                for (var y = -19; y <= 19; y++)
                    if (new Vector2(x, y).Length() <= ArkveldArena.Radius - Edge)
                        cells.Add(ArkveldArena.Center + new Vector2(x, y));
            return cells.ToArray();
        }

        /// <param name="from">出發時站的位置。</param>
        /// <param name="start">可以開始移動的時間。</param>
        /// <param name="prefer">想站的地方，只在安全時才有影響。</param>
        /// <returns>找不到路線時傳回 null。</returns>
        internal static Step[] Plan(Vector2 from, double start, IEnumerable<Strike> strikes, IEnumerable<Anchor> anchors = null, Vector2? prefer = null, float preference = 0.15f)
        {
            var hits = strikes.Where(strike => strike.At > start).ToArray();
            var fixedSpots = (anchors ?? Array.Empty<Anchor>()).ToArray();
            foreach (var settle in new[] { Settle, 0.88, MinimumSettle })
                foreach (var margin in new[] { 1.2f, 0.9f, 0.6f })
                    if (Solve(from, start, hits, fixedSpots, prefer, preference, settle, margin) is Step[] found)
                        return found;
            // 一波接一波、停不下來的時候改成邊走邊躲。
            foreach (var margin in new[] { 1.1f, 0.9f, 0.7f, 0.55f })
                if (Weave(from, start, hits, fixedSpots, prefer, preference, margin) is Step[] found)
                    return found;
            return null;
        }

        private const double Tick = 0.32;
        /// <summary>判定前這段時間都不能站在範圍裡；同樣是為了用過去位置判定的練習者。</summary>
        private const double Lead = 0.85, Tail = 0.05;

        /// <summary>以固定的時間間隔找路：每一刻都在還沒判定的範圍外面。</summary>
        private static Step[] Weave(Vector2 from, double start, Strike[] strikes, Anchor[] anchors, Vector2? prefer, float preference, float margin)
        {
            if (strikes.Length == 0)
                return null;
            var end = Math.Max(strikes.Max(strike => strike.At), anchors.Select(anchor => anchor.Until).DefaultIfEmpty(start).Max()) + Tail;
            var ticks = (int)Math.Ceiling((end - start) / Tick) + 1;
            var cells = Cells.Concat(anchors.Select(anchor => anchor.Spot)).Concat(new[] { from }).ToArray();
            var stride = (float)Tick * Speed;
            var near = cells.Select(cell => Enumerable.Range(0, cells.Length).Where(i => Vector2.Distance(cells[i], cell) <= stride + 0.01f).ToArray()).ToArray();
            var cost = Enumerable.Repeat(float.PositiveInfinity, cells.Length).ToArray();
            cost[cells.Length - 1] = 0;
            var parents = new List<int[]>();
            for (var tick = 1; tick < ticks; tick++)
            {
                var time = start + tick * Tick;
                // 這一刻與前一刻之間會判定、或快要判定的範圍。
                var live = strikes.Where(strike => time >= strike.At - Lead && time - Tick <= strike.At + Tail).ToArray();
                var held = anchors.Where(anchor => time >= anchor.At - Settle && time - Tick <= anchor.Until).ToArray();
                var next = new float[cells.Length];
                var parent = new int[cells.Length];
                var any = false;
                for (var i = 0; i < cells.Length; i++)
                {
                    next[i] = float.PositiveInfinity;
                    var cell = cells[i];
                    if (held.Any(anchor => Vector2.Distance(cell, anchor.Spot) > anchor.Radius) || live.Any(strike => strike.Hits(cell, margin)))
                        continue;
                    var tight = live.Any(strike => strike.Hits(cell, margin + 0.6f)) ? 0.4f : 0;
                    var wish = prefer is Vector2 wanted ? Vector2.Distance(cell, wanted) * preference * 0.25f : 0;
                    foreach (var j in near[i])
                    {
                        if (float.IsInfinity(cost[j]) || live.Any(strike => strike.Hits(cells[j], margin)))
                            continue;
                        var distance = Vector2.Distance(cells[j], cell);
                        var total = cost[j] + distance + (distance > 0.01f ? 0.1f : 0) + tight + wish;
                        if (total >= next[i])
                            continue;
                        next[i] = total;
                        parent[i] = j;
                        any = true;
                    }
                }
                if (!any)
                    return null;
                parents.Add(parent);
                cost = next;
            }

            var route = new Vector2[ticks];
            var index = Enumerable.Range(0, cells.Length).OrderBy(i => cost[i]).First();
            for (var tick = ticks - 1; tick >= 0; tick--)
            {
                route[tick] = cells[index];
                if (tick > 0)
                    index = parents[tick - 1][index];
            }
            // 把一小步一小步併成幾段直線。
            var steps = new List<Step>();
            // 一開始就要站著等時也要有一步，否則隊友在第一次出發前沒有指令，會自己走回首領身邊。
            if (Vector2.Distance(route[0], route[1]) < 0.05f)
                steps.Add(new Step(start, start, from));
            for (var tick = 0; tick < ticks - 1;)
            {
                if (Vector2.Distance(route[tick], route[tick + 1]) < 0.05f)
                {
                    tick++;
                    continue;
                }
                var last = tick + 1;
                for (var to = tick + 2; to < ticks; to++)
                    if (Clear(route[tick], route[to], start + tick * Tick, start + to * Tick))
                        last = to;
                    else if (to > tick + 12)
                        break;
                // 提早停下來就不必算到最後一刻。
                while (last > tick + 1 && Vector2.Distance(route[last], route[last - 1]) < 0.05f)
                    last--;
                steps.Add(new Step(start + tick * Tick, start + last * Tick, route[last]));
                tick = last;
            }
            return steps.ToArray();

            bool Clear(Vector2 begin, Vector2 goal, double leave, double arrive)
            {
                var length = Vector2.Distance(begin, goal);
                if (length > (arrive - leave) * Speed + 0.01)
                    return false;
                for (var time = leave; time <= arrive + 0.001; time += 0.05)
                    foreach (var pace in new[] { Speed, FastSpeed })
                    {
                        var spot = length < 0.01f ? goal : begin + (goal - begin) * Math.Min(1, (float)(time - leave) * pace / length);
                        if (strikes.Any(strike => time >= strike.At - Lead && time <= strike.At + Tail && strike.Hits(spot, margin - 0.15f))
                            || anchors.Any(anchor => time >= anchor.At - Settle && time <= anchor.Until && Vector2.Distance(spot, anchor.Spot) > anchor.Radius))
                            return false;
                    }
                return true;
            }
        }

        private static Step[] Solve(Vector2 from, double start, Strike[] strikes, Anchor[] anchors, Vector2? prefer, float preference, double settle, float margin)
        {
            var windows = Windows(strikes, anchors);
            if (windows.Count == 0)
                return Array.Empty<Step>();
            // 定點不一定落在格子上，另外加進候選。
            var cells = Cells.Concat(anchors.Select(anchor => anchor.Spot)).Concat(new[] { from }).ToArray();
            var cost = new float[cells.Length];
            var parents = new List<int[]>();
            for (var i = 0; i < cells.Length; i++)
                cost[i] = float.PositiveInfinity;
            cost[cells.Length - 1] = 0;
            var free = start;
            foreach (var window in windows)
            {
                var reach = (float)Math.Max(0, window.First - settle - free) * Speed;
                var next = new float[cells.Length];
                var parent = new int[cells.Length];
                var any = false;
                var sources = Enumerable.Range(0, cells.Length).Where(i => !float.IsInfinity(cost[i])).ToArray();
                for (var i = 0; i < cells.Length; i++)
                {
                    next[i] = float.PositiveInfinity;
                    var cell = cells[i];
                    if (window.Anchors.Any(anchor => Vector2.Distance(cell, anchor.Spot) > anchor.Radius) || window.Strikes.Any(strike => strike.Hits(cell, margin)))
                        continue;
                    // 離範圍越遠越好，超過 2.2 公尺就不再加分。
                    var tight = window.Strikes.Any(strike => strike.Hits(cell, margin + 1)) ? 1.2f : 0;
                    var wish = prefer is Vector2 wanted ? Vector2.Distance(cell, wanted) * preference : 0;
                    foreach (var j in sources)
                    {
                        var distance = Vector2.Distance(cells[j], cell);
                        if (distance > reach + 0.01f)
                            continue;
                        // 移動本身有代價，少走幾次比較像人走的路。
                        var total = cost[j] + distance + (distance > 0.01f ? 0.8f : 0) + tight + wish;
                        if (total < next[i])
                        {
                            next[i] = total;
                            parent[i] = j;
                            any = true;
                        }
                    }
                }
                if (!any)
                    return null;
                parents.Add(parent);
                cost = next;
                free = window.Last + Release;
            }

            var index = Enumerable.Range(0, cells.Length).OrderBy(i => cost[i]).First();
            var route = new Vector2[windows.Count];
            for (var i = windows.Count - 1; i >= 0; i--)
            {
                route[i] = cells[index];
                index = parents[i][index];
            }
            var steps = new List<Step>();
            var at = from;
            var leave = start;
            for (var i = 0; i < windows.Count; i++)
            {
                if (Vector2.Distance(route[i], at) > 0.05f || i == 0)
                    steps.Add(new Step(leave, Math.Max(leave, windows[i].First - settle), route[i]));
                at = route[i];
                leave = windows[i].Last + Release;
            }
            return steps.ToArray();
        }

        /// <summary>把靠得很近、中間來不及移動的判定併成一段。</summary>
        private static List<Window> Windows(Strike[] strikes, Anchor[] anchors)
        {
            var events = strikes.Select(strike => (strike.At, Until: strike.At, Strike: strike, Anchor: (Anchor?)null))
                .Concat(anchors.Select(anchor => (anchor.At, anchor.Until, Strike: (Strike)null, Anchor: (Anchor?)anchor))).OrderBy(item => item.At);
            var windows = new List<Window>();
            foreach (var item in events)
            {
                var last = windows.LastOrDefault();
                if (last == null || item.At > last.Last + 0.25)
                    windows.Add(last = new Window { First = item.At, Last = item.Until });
                last.Last = Math.Max(last.Last, item.Until);
                if (item.Strike != null)
                    last.Strikes.Add(item.Strike);
                if (item.Anchor is Anchor anchor)
                    last.Anchors.Add(anchor);
            }
            return windows;
        }

        private const float HitCost = 100, MustCost = 500, KeepCost = 30, GoalCost = 0.3f;

        private static readonly Lazy<int[][]> Near = new Lazy<int[][]>(() => Cells.Select(cell
            => Enumerable.Range(0, Cells.Length).Where(i => Vector2.Distance(Cells[i], cell) <= (float)Tick * Speed + 0.01f).ToArray()).ToArray());

        /// <summary>隊員接到指令後最多晚這麼久才走到算出來的位置〔離線實測：約 0.2 秒〕。</summary>
        private const double Lag = 0.25;

        /// <summary>照原定的步驟繼續走，會不會被這些範圍打到；趕路的速度快慢與起步的延遲都算。</summary>
        internal static bool Clear(Vector2 from, double now, IReadOnlyList<Step> steps, IEnumerable<Strike> strikes, float margin = 0.1f)
            => !strikes.Any(strike => strike.At > now && new[] { Speed, FastSpeed }.Any(pace
                => new[] { -Lag, 0.05 }.Any(shift => strike.Hits(PositionAt(from, steps, Math.Max(now, strike.At + shift), pace), margin))));

        /// <summary>
        /// 有人把範圍放在別人的路上時，臨時重算一條路。和 <see cref="Plan"/> 不同，一定會有結果：
        /// 躲不掉時選代價最小的，漏塔比被打到嚴重，被打到比站錯位置嚴重。
        /// </summary>
        /// <param name="keep">自己腳下會放範圍的時間與不要放到的地方。</param>
        internal static Step[] Detour(Vector2 from, double now, IReadOnlyList<Goal> goals, IEnumerable<Strike> strikes, IEnumerable<(double At, Vector2 Spot, float Distance)> keep = null)
        {
            var samples = new List<(double At, Func<Vector2, float> Cost)>();
            foreach (var strike in strikes.Where(strike => strike.At > now))
                foreach (var shift in new[] { -Lag, 0.05 })
                    samples.Add((Math.Max(now, strike.At + shift), spot => strike.Hits(spot, 0.3f) ? HitCost : strike.Hits(spot, 0.9f) ? 2 : 0));
            foreach (var goal in goals.Where(goal => goal.Until > now))
                for (var time = Math.Max(now, goal.From); time < goal.Until + 0.001; time += Tick)
                    samples.Add((time, spot =>
                    {
                        var distance = Vector2.Distance(spot, goal.Spot);
                        return distance * GoalCost + (goal.Must && distance > goal.Reach ? MustCost : 0);
                    }));
            foreach (var (at, avoid, distance) in (keep ?? Array.Empty<(double, Vector2, float)>()).Where(item => item.At > now))
                samples.Add((at, spot => Vector2.Distance(spot, avoid) < distance ? KeepCost : 0));
            if (samples.Count == 0)
                return Array.Empty<Step>();

            var ticks = (int)Math.Ceiling((samples.Max(sample => sample.At) - now) / Tick) + 1;
            var groups = Enumerable.Range(0, ticks).Select(tick => samples.Where(sample => (int)Math.Ceiling((sample.At - now) / Tick - 0.0001) == tick)
                .Select(sample => ((float)((sample.At - now) / Tick) - (tick - 1), sample.Cost)).ToArray()).ToArray();
            var cost = Cells.Select(cell => Vector2.Distance(cell, from) <= (float)Tick * Speed ? Pay(1, from, cell) : float.PositiveInfinity).ToArray();
            var parents = new List<int[]>();
            for (var tick = 2; tick < ticks; tick++)
            {
                var next = new float[Cells.Length];
                var parent = new int[Cells.Length];
                for (var i = 0; i < Cells.Length; i++)
                {
                    next[i] = float.PositiveInfinity;
                    foreach (var j in Near.Value[i])
                    {
                        if (cost[j] >= next[i])
                            continue;
                        var total = cost[j] + Pay(tick, Cells[j], Cells[i]);
                        if (total >= next[i])
                            continue;
                        next[i] = total;
                        parent[i] = j;
                    }
                }
                parents.Add(parent);
                cost = next;
            }
            var route = new Vector2[ticks];
            route[0] = from;
            var index = Enumerable.Range(0, Cells.Length).OrderBy(i => cost[i]).First();
            for (var tick = ticks - 1; tick > 0; tick--)
            {
                route[tick] = Cells[index];
                if (tick > 1)
                    index = parents[tick - 2][index];
            }

            var steps = new List<Step>();
            for (var tick = 0; tick < ticks - 1;)
            {
                if (tick > 0 && Vector2.Distance(route[tick], route[tick + 1]) < 0.05f)
                {
                    tick++;
                    continue;
                }
                var last = tick + 1;
                var paid = Pay(tick + 1, route[tick], route[tick + 1]);
                for (var to = tick + 2; to < ticks; to++)
                {
                    paid += Pay(to, route[to - 1], route[to]);
                    if (Straight(tick, to) <= paid + 0.5f)
                        last = to;
                }
                while (last > tick + 1 && Vector2.Distance(route[last], route[last - 1]) < 0.05f)
                    last--;
                steps.Add(new Step(now + tick * Tick, now + last * Tick, route[last]));
                tick = last;
            }
            return steps.ToArray();

            // 這一小段時間裡從 begin 走到 end 的代價。
            float Pay(int tick, Vector2 begin, Vector2 end)
            {
                var distance = Vector2.Distance(begin, end);
                var total = distance * 0.1f + (distance > 0.05f ? 0.05f : 0);
                if (tick < groups.Length)
                    foreach (var (part, price) in groups[tick])
                        total += price(begin + (end - begin) * Math.Max(0, part));
                return total;
            }

            // 從第 a 刻直線走到第 b 刻的位置，快慢兩種速度中較差的代價；走不到就是無限大。
            float Straight(int a, int b)
            {
                var length = Vector2.Distance(route[a], route[b]);
                if (length > (b - a) * Tick * Speed + 0.01)
                    return float.PositiveInfinity;
                return new[] { Speed, FastSpeed }.Max(pace => length * 0.1f + 0.05f + samples.Where(sample => sample.At > now + a * Tick && sample.At <= now + b * Tick + 0.001)
                    .Sum(sample => sample.Cost(length < 0.01f ? route[b] : route[a] + (route[b] - route[a]) * Math.Min(1, (float)(sample.At - now - a * Tick) * pace / length))));
            }
        }

        /// <summary>照這些步驟走，time 時會在哪裡（以規劃速度直線移動）。</summary>
        internal static Vector2 PositionAt(Vector2 from, IReadOnlyList<Step> steps, double time, float speed = Speed)
        {
            var at = from;
            for (var i = 0; i < steps.Count; i++)
            {
                if (time <= steps[i].Leave)
                    return at;
                var end = i + 1 < steps.Count ? Math.Min(time, steps[i + 1].Leave) : time;
                var distance = Vector2.Distance(at, steps[i].Spot);
                var walked = (float)(end - steps[i].Leave) * speed;
                at = walked >= distance ? steps[i].Spot : at + (steps[i].Spot - at) * (walked / distance);
            }
            return at;
        }
    }
}
