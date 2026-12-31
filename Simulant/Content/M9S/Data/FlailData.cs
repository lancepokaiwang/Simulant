using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M9S.Data
{
    /// <summary>
    /// 繁中服分支：連枷、鐵釘與來回移動的電鋸。位置與時間取自〔FF Logs〕三場紀錄，範圍取自〔BossMod〕。
    /// 時間都是開怪後的秒數。只有計算，不碰遊戲。
    /// </summary>
    internal static class FlailData
    {
        internal const int Waves = 3;
        internal const float TowerRadius = 3;

        /// <summary>一波的鐵釘位置與兩座坦克塔（連枷落點）。North 是 y 較小的塔。</summary>
        internal readonly struct Wave
        {
            internal readonly Vector2 Doornail, North, South;

            internal Wave(Vector2 doornail, Vector2 a, Vector2 b)
            {
                Doornail = doornail;
                North = a.Y < b.Y ? a : b;
                South = a.Y < b.Y ? b : a;
            }

            internal Vector2 Tower(int index) => index == 0 ? North : South;
        }

        // 每三列是一場紀錄的三波，依序是鐵釘與兩座塔。
        private static readonly Vector2[][] Logged =
        {
            new[] { new Vector2(105, 104), new Vector2(105, 84), new Vector2(95, 104) },
            new[] { new Vector2(95, 96), new Vector2(105, 116), new Vector2(105, 96) },
            new[] { new Vector2(105, 84), new Vector2(95, 104), new Vector2(95, 84) },

            new[] { new Vector2(105, 96), new Vector2(105, 104), new Vector2(105, 84) },
            new[] { new Vector2(95, 104), new Vector2(95, 116), new Vector2(95, 96) },
            new[] { new Vector2(95, 84), new Vector2(105, 104), new Vector2(105, 84) },

            new[] { new Vector2(95, 104), new Vector2(95, 96), new Vector2(95, 116) },
            new[] { new Vector2(105, 96), new Vector2(105, 84), new Vector2(105, 104) },
            new[] { new Vector2(105, 116), new Vector2(95, 96), new Vector2(95, 116) }
        };
        /// <summary>三場各一種，再各轉 180 度。</summary>
        internal const int Patterns = 6;
        /// <summary>第二、三種轉 180 度後正好是對方，不同的只有四種。給選項用，名稱是第一波的位置。</summary>
        internal static readonly int[] Distinct = { 0, 3, 1, 2 };
        internal static readonly string[] DistinctNames = Distinct.Select(pattern =>
        {
            string Name(Vector2 position) => (position.X > M9SArena.Center.X ? "東" : "西") + (PlaceOf(position) % 4 + 1);
            var wave = Build(pattern)[0];
            return $"第一波鐵釘{Name(wave.Doornail)}、塔{Name(wave.North)}與{Name(wave.South)}";
        }).ToArray();

        /// <summary>前三種是紀錄出現過的；後三種是整組繞中央轉 180 度〔推論〕，電鋸的路線轉過去剛好相同。</summary>
        internal static Wave[] Build(int pattern)
        {
            var rotated = pattern >= Patterns / 2;
            Vector2 Turn(Vector2 position) => rotated ? M9SArena.Center * 2 - position : position;
            return Logged.Skip(pattern % (Patterns / 2) * Waves).Take(Waves).Select(wave => new Wave(Turn(wave[0]), Turn(wave[1]), Turn(wave[2]))).ToArray();
        }

        /// <summary>這個位置是八個落點中的第幾個（西側由北到南，再東側）。連枷的場地效果從 0x01 起，鐵釘從 0x12 起。</summary>
        internal static uint PlaceOf(Vector2 position)
            => (uint)((position.X > M9SArena.Center.X ? 4 : 0) + Array.IndexOf(new[] { 84f, 96f, 104f, 116f }, position.Y));

        // ── 被打倒的時間，取自該場紀錄 ──
        internal static readonly double[] DoornailDown = { 304.8, 324.5, 343.4 };
        internal static readonly double[] NorthDown = { 312.3, 322.0, 347.2 };
        internal static readonly double[] SouthDown = { 307.9, 325.5, 348.7 };
        internal const double FlailTargetable = 0.13, DoornailTargetable = 1.02;
        /// <summary>連枷的落下動畫比塔的判定早這麼多秒開始〔實戰影片：落地和塔的判定幾乎同時〕。</summary>
        internal const double FlailDrop = 0.8;

        /// <summary>鐵釘的漏電範圍：落下 4 秒後從半徑 3 開始，每秒大 0.5，最大 10〔BossMod〕。</summary>
        internal const double LeakStart = 4;
        internal static float LeakRadius(int wave, double time)
            => (float)Math.Min(10, 3 + Math.Max(0, time - M9SSchedule.TowerHit[wave] - LeakStart) * 0.5);

        // ── 來回移動的電鋸 ──
        internal const double SawFirst = 289.08, SawInterval = 1.0695;
        internal const int SawHits = 64;
        internal const float SawWidth = 5;

        internal struct Key
        {
            internal readonly double At;
            internal readonly Vector2 Position;
            internal Key(double at, float x, float y)
            {
                At = at;
                Position = new Vector2(x, y);
            }
        }

        // 紀錄中施法者位置的轉折點，中間等速。
        private static readonly Key[] SmallPath =
        {
            new Key(289.1, 107.5f, 80), new Key(304.1, 107.5f, 120), new Key(305.4, 102.5f, 120), new Key(319.7, 102.5f, 80),
            new Key(321.2, 107.5f, 80), new Key(334.8, 107.5f, 120), new Key(337.4, 102.5f, 120), new Key(351.1, 102.5f, 80),
            new Key(352.8, 107.5f, 80), new Key(357.4, 107.5f, 92)
        };
        private static readonly Key[] LargePath =
        {
            new Key(289.1, 118, 110), new Key(301.3, 82, 110), new Key(303.8, 82, 110), new Key(316.3, 118, 110), new Key(317.2, 118, 110),
            new Key(329.0, 82, 110), new Key(330.8, 82, 110), new Key(343.0, 118, 110), new Key(344.6, 118, 110), new Key(356.8, 82, 110)
        };

        /// <summary>四把電鋸：兩把小的沿南北向車道，兩把大的沿 y=90 與 y=110。每種的第二把是第一把繞中央轉 180 度。</summary>
        internal sealed class Saw
        {
            internal readonly bool Large;
            internal readonly Key[] Path;
            internal float Length => Large ? 10 : 5;
            internal uint Action => Large ? 45931u : 45932u;

            internal Saw(bool large, bool opposite)
            {
                Large = large;
                Path = (large ? LargePath : SmallPath)
                    .Select(key => opposite ? new Key(key.At, 200 - key.Position.X, 200 - key.Position.Y) : key).ToArray();
            }

            internal (Vector2 Position, double Heading) At(double time)
            {
                var index = 0;
                while (index < Path.Length - 2 && time >= Path[index + 1].At)
                    index++;
                var from = Path[index];
                var to = Path[index + 1];
                var travel = to.Position - from.Position;
                if (travel == Vector2.Zero)
                    return (from.Position, Math.Atan2(M9SArena.Center.X - from.Position.X, 0));
                var part = (float)Math.Max(0, Math.Min(1, (time - from.At) / (to.At - from.At)));
                return (from.Position + travel * part, Math.Atan2(travel.X, travel.Y));
            }

            /// <summary>前後各多留 behind、ahead 公尺，兩側多留 side 公尺時會不會碰到。</summary>
            internal bool Covers(Vector2 position, double time, float side, float ahead, float behind)
            {
                var (origin, heading) = At(time);
                var forward = M9SArena.Direction(heading);
                var offset = position - origin;
                var along = Vector2.Dot(offset, forward);
                var across = Math.Abs(offset.X * forward.Y - offset.Y * forward.X);
                return along >= -behind && along <= Length + ahead && across <= SawWidth / 2 + side;
            }
        }

        internal static readonly Saw[] Saws = { new Saw(false, false), new Saw(false, true), new Saw(true, false), new Saw(true, true) };

        // ── 隊友的路線 ──
        internal const double RouteStart = 286, RouteEnd = 358;
        private const double Step = 1, Sub = 0.2;
        private const float RunSpeed = 6;
        private const int Reach = 4;
        private const int Columns = 19, Rows = 39;
        private const float FirstX = 91, FirstY = 81;
        private static Vector2 Cell(int index) => new Vector2(FirstX + index % Columns, FirstY + index / Columns);

        /// <summary>這一刻站在這裡安不安全。tank 的塔不算危險，其他人不能進塔。</summary>
        internal static bool IsSafe(Vector2 position, double time, bool tank, Wave[] waves, bool generous)
        {
            var extra = generous ? 0.6f : 0f;
            foreach (var saw in Saws)
                if (time >= SawFirst - 0.5 && saw.Covers(position, time, extra, generous ? 2.2f : 0, generous ? 1.2f : 0))
                    return false;
            for (var wave = 0; wave < Waves; wave++)
            {
                var hit = M9SSchedule.TowerHit[wave];
                if (time >= hit - 0.8 && time <= DoornailDown[wave] + 0.2 &&
                    Vector2.Distance(position, waves[wave].Doornail) < LeakRadius(wave, time) + extra)
                    return false;
                if (!tank && time >= hit - 0.8 && time <= hit + 0.2 &&
                    (Vector2.Distance(position, waves[wave].North) < TowerRadius + extra || Vector2.Distance(position, waves[wave].South) < TowerRadius + extra))
                    return false;
            }
            return true;
        }

        /// <summary>打鐵釘的人：兩位補師與兩位遠程。MT 與 D1 打北邊的連枷，ST 與 D2 打南邊的〔攻略：MMW〕。</summary>
        internal static bool OnDoornail(int slot) => slot == 2 || slot == 3 || slot > 5;

        /// <summary>這名隊員這一刻想站的地方：坦克先踩塔再打連枷，近戰在同一側等塔判定完再靠近，補師與遠程離鐵釘遠一些。</summary>
        internal static Vector2 Wish(int slot, double time, Wave[] waves)
        {
            var side = slot % 2;
            var wave = Enumerable.Range(0, Waves - 1).Where(index => time < M9SSchedule.TowerCast[index + 1]).DefaultIfEmpty(Waves - 1).First();
            if (time > SouthDown[Waves - 1] + 1)
                return M9SArena.Center + new Vector2((slot % 4 - 1.5f) * 2, slot < 4 ? -3 : 3);
            var data = waves[wave];
            var hit = M9SSchedule.TowerHit[wave];
            if (slot < 2)
                return data.Tower(side) + (time <= hit + 0.3 ? Vector2.Zero : Toward(data.Tower(side), 2.5f));
            if (OnDoornail(slot))
                return data.Doornail + Toward(data.Doornail, LeakRadius(wave, Math.Min(time, DoornailDown[wave])) + 4 + slot % 3);
            return data.Tower(side) + Toward(data.Tower(side), time <= hit + 0.3 ? TowerRadius + 1.5f : 2.5f);
        }

        private static Vector2 Toward(Vector2 from, float distance) => Vector2.Normalize(M9SArena.Center - from) * distance;

        internal struct Stop
        {
            internal readonly double Depart;
            internal readonly Vector2 Position;
            internal Stop(double depart, Vector2 position)
            {
                Depart = depart;
                Position = position;
            }
        }

        private static readonly Dictionary<int, Stop[][]> Routes = new Dictionary<int, Stop[][]>();

        /// <summary>八個人的路線：每一站的出發時間與位置。結果只和 pattern 有關，算一次就留著。</summary>
        internal static Stop[][] Solve(int pattern)
        {
            lock (Routes)
            {
                if (!Routes.TryGetValue(pattern, out var routes))
                {
                    var waves = Build(pattern);
                    var safe = new[] { SafeTable(false, waves), SafeTable(true, waves) };
                    routes = Enumerable.Range(0, 8).Select(slot => SolveOne(slot, waves, safe[slot < 2 ? 1 : 0])).ToArray();
                    Routes[pattern] = routes;
                }
                return routes;
            }
        }

        private static int Steps => (int)Math.Round((RouteEnd - RouteStart) / Step);
        private static int SubSteps => (int)Math.Round(Step / Sub);

        private static bool[,] SafeTable(bool tank, Wave[] waves)
        {
            var count = Steps * SubSteps + 1;
            var table = new bool[count, Columns * Rows];
            for (var tick = 0; tick < count; tick++)
                for (var cell = 0; cell < Columns * Rows; cell++)
                    table[tick, cell] = IsSafe(Cell(cell), RouteStart + tick * Sub, tank, waves, true);
            return table;
        }

        /// <summary>在一公尺的格點上逐秒推進，找離想站的地方最近、移動最少，而且整路安全的走法。</summary>
        private static Stop[] SolveOne(int slot, Wave[] waves, bool[,] safe)
        {
            const float danger = 1000;
            var cells = Columns * Rows;
            var cost = Enumerable.Repeat(float.MaxValue, cells).ToArray();
            var start = Enumerable.Range(0, cells).OrderBy(cell => Vector2.DistanceSquared(Cell(cell), Wish(slot, RouteStart, waves))).First();
            cost[start] = 0;
            var from = new int[Steps + 1, cells];

            for (var step = 0; step < Steps; step++)
            {
                var time = RouteStart + (step + 1) * Step;
                var wish = Wish(slot, time, waves);
                // 坦克在判定前後都要待在塔裡，所以判定前一秒與後一秒的格點都不能離開。
                var tower = slot < 2 ? waves.Where((_, wave) => time >= M9SSchedule.TowerHit[wave] - 0.9 && time <= M9SSchedule.TowerHit[wave] + 1.1)
                    .Select(wave => (Vector2?)wave.Tower(slot)).FirstOrDefault() : null;
                var next = Enumerable.Repeat(float.MaxValue, cells).ToArray();
                for (var cell = 0; cell < cells; cell++)
                {
                    if (cost[cell] == float.MaxValue)
                        continue;
                    var x = cell % Columns;
                    var y = cell / Columns;
                    for (var dy = -Reach; dy <= Reach; dy++)
                        for (var dx = -Reach; dx <= Reach; dx++)
                        {
                            var nx = x + dx;
                            var ny = y + dy;
                            var length = (float)Math.Sqrt(dx * dx + dy * dy);
                            if (nx < 0 || ny < 0 || nx >= Columns || ny >= Rows || length > Reach + 0.5f)
                                continue;
                            var target = ny * Columns + nx;
                            var total = cost[cell] + (length > 0 ? 1.5f + length * 0.3f : 0);
                            if (total >= next[target])
                                continue;
                            for (var sub = 1; sub <= SubSteps; sub++)
                            {
                                var part = length == 0 ? 1 : Math.Min(1, sub * (float)Sub * RunSpeed / length);
                                var at = (int)Math.Round(y + dy * part) * Columns + (int)Math.Round(x + dx * part);
                                if (!safe[step * SubSteps + sub, at])
                                    total += danger;
                            }
                            total += tower.HasValue && Vector2.Distance(Cell(target), tower.Value) > 1.5f ? danger : 0;
                            total += Vector2.Distance(Cell(target), wish) * 0.4f;
                            if (total >= next[target])
                                continue;
                            next[target] = total;
                            from[step + 1, target] = cell;
                        }
                }
                cost = next;
            }

            var path = new int[Steps + 1];
            path[Steps] = Array.IndexOf(cost, cost.Min());
            for (var step = Steps; step > 0; step--)
                path[step - 1] = from[step, path[step]];
            var stops = new List<Stop> { new Stop(RouteStart - 1.5, Cell(path[0])) };
            for (var step = 1; step <= Steps; step++)
                if (path[step] != path[step - 1])
                    stops.Add(new Stop(RouteStart + (step - 1) * Step, Cell(path[step])));
            return stops.ToArray();
        }
    }
}
