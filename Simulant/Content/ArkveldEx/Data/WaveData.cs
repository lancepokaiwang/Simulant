using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：波狀龍閃。第一輪塔後從中央往四方推（秒數以 43859 為零點），第三輪塔後從東邊往西推（以 43951 起讀為零點）。
    /// 位置與時間〔FF Logs：9 場〕，半徑〔BossMod〕〔遊戲資料〕。
    /// </summary>
    internal static class CenterWaveData
    {
        internal const float Radius = 6;
        internal static readonly double[] FirstHits = { 8.10, 15.14, 23.20, 31.25 };
        internal const double CastSeconds = 4.97, Interval = 1.07;
        private static readonly float[] Distances = { 6, 14, 22 };
        internal const string Name = "波狀龍閃";
        /// <summary>兩批龍光擴散，各點四人：坦克與補師一批、輸出一批，先後隨機〔FF Logs：9 場〕。</summary>
        internal static readonly double[] SpreadCasts = { 15.18, 23.24 }, SpreadHits = { 23.15, 31.21 };
        internal const double End = 33.6;

        /// <summary>單數輪打正方向、雙數輪打斜方向，固定不變〔FF Logs：9 場〕。</summary>
        internal static double Heading(int round, int arm) => Math.PI - (round % 2 * 45 + arm * 90) * Math.PI / 180;

        internal static Strike[] Strikes()
            => (from round in Enumerable.Range(0, 4)
                from step in Enumerable.Range(0, 3)
                from arm in Enumerable.Range(0, 4)
                let at = FirstHits[round] + step * Interval
                select new Strike
                {
                    Name = Name, Action = step == 0 ? 43926u : 43927u, Cast = step == 0 ? at - CastSeconds : at, At = at, Shape = StrikeShape.Circle, Size = Radius,
                    Origin = ArkveldArena.Center + ArkveldArena.Toward(Heading(round, arm), Distances[step]), Heading = Heading(round, arm)
                }).ToArray();

        // 前兩輪分成兩團〔攻略 8:37～8:59 的圖：MT 與 ST 各在一邊〕：第一輪離開大結晶，南北型在西北與東南、東西型在西南與東北；第二輪到正北與正南。
        // 圖上只有坦克，其他人跟塔離得近的那一邊〔推論〕。東西型沒有圖，照同樣的規則轉 90 度〔推論〕。
        private static readonly int[][] NorthTeam = { new[] { 0, 2, 4, 6 }, new[] { 1, 3, 6, 7 } };
        private static readonly Vector2[][] FirstCorner = { new[] { new Vector2(89.5f, 85.2f), new Vector2(112, 113.5f) }, new[] { new Vector2(114.8f, 89.5f), new Vector2(86.5f, 112) } };
        private const float SecondDistance = 11;

        internal static bool North(int pattern, int slot) => Array.IndexOf(NorthTeam[pattern], slot) >= 0;
        internal static Vector2 First(int pattern, int slot) => FirstCorner[pattern][North(pattern, slot) ? 0 : 1];
        internal static Vector2 Second(int pattern, int slot) => ArkveldArena.Edge(North(pattern, slot) ? 0 : 4, SecondDistance);

        // 後兩輪每個夾角站兩個人：坦補與輸出各一。被點名的站外面，另一個站裡面〔自訂：攻略只說在夾角處分散〕。
        // 0 東北、1 東南、2 西南、3 西北；第二批順時針轉 45 度。北邊那團去北邊的兩角。
        private static readonly int[][] Corner = { new[] { 3, 1, 0, 2, 3, 1, 0, 2 }, new[] { 1, 3, 2, 0, 2, 1, 3, 0 } };
        private const float Inner = 10, Outer = 17.6f;

        internal static bool Marked(int slot, int batch, bool supportFirst) => slot < 4 == (batch == 0 == supportFirst);

        internal static Vector2 Spread(int pattern, int slot, int batch, bool supportFirst)
            => ArkveldArena.Center + ArkveldArena.Toward(Math.PI - (Corner[pattern][slot] * 90 + (batch == 0 ? 45 : 90)) * Math.PI / 180, Marked(slot, batch, supportFirst) ? Outer : Inner);

        /// <summary>從踩塔的位置出發。</summary>
        internal static Step[] Route(int pattern, int slot, bool supportFirst)
        {
            var strikes = Strikes();
            return RoutePlanner.Plan(TowerData.Final(pattern, slot), -2.0, strikes.Concat(CrystalData.Explosions(pattern, strikes)),
                new[]
                {
                    new Anchor(FirstHits[0], First(pattern, slot), until: FirstHits[0] + 2 * Interval), new Anchor(FirstHits[1], Second(pattern, slot), until: FirstHits[1] + 2 * Interval),
                    new Anchor(SpreadHits[0], Spread(pattern, slot, 0, supportFirst)), new Anchor(SpreadHits[1], Spread(pattern, slot, 1, supportFirst))
                }, ArkveldArena.Center);
        }
    }

    /// <summary>六條線從東邊的場邊往西推，分三批各兩條。同一區相鄰的兩條不會同一批，共 48 種〔FF Logs：9 場都符合〕。</summary>
    internal static class SideWaveData
    {
        internal const double RoarHit = 4.98;
        internal static readonly double[] Casts = { 2.04, 5.02, 8.00 }, FirstHits = { 10.01, 12.99, 15.98 };
        internal const double FirstInterval = 1.12, Interval = 1.07;
        internal const int Steps = 6;
        internal const float Radius = 6, StartX = 120, Spacing = 8;
        internal static readonly float[] Rows = { 80, 88, 96, 104, 112, 120 };
        internal const double End = 21.4;
        /// <summary>起讀後幾秒點單分攤。</summary>
        internal const double NextCharge = 19.83;

        internal static readonly int[][] Orders = BuildOrders();

        /// <summary>每個元素是六條線各在第幾批。</summary>
        private static int[][] BuildOrders()
        {
            var orders = new List<int[]>();
            for (var code = 0; code < 729; code++)
            {
                var batch = new int[6];
                for (int i = 0, rest = code; i < 6; i++, rest /= 3)
                    batch[i] = rest % 3;
                if (Enumerable.Range(0, 3).All(value => batch.Count(item => item == value) == 2) && batch[0] != batch[1] && batch[2] != batch[3] && batch[4] != batch[5])
                    orders.Add(batch);
            }
            return orders.ToArray();
        }

        internal static Strike[] Strikes(int[] order)
            => (from row in Enumerable.Range(0, 6)
                from step in Enumerable.Range(0, Steps)
                let at = FirstHits[order[row]] + (step == 0 ? 0 : FirstInterval + (step - 1) * Interval)
                select new Strike
                {
                    Name = CenterWaveData.Name, Action = step == 0 ? 43952u : 43953u, Cast = step == 0 ? Casts[order[row]] : at, At = at, Shape = StrikeShape.Circle, Size = Radius,
                    Origin = new Vector2(StartX - step * Spacing, Rows[row]), Heading = -Math.PI / 2
                }).OrderBy(strike => strike.At).ToArray();

        /// <summary>離第三批那兩條線的中線多近才算站在線上。</summary>
        internal const float LaneReach = 4;
        /// <summary>離第三批最近的那條線多遠。</summary>
        internal static float FromThirdLane(int[] order, Vector2 spot) => Enumerable.Range(0, 6).Where(row => order[row] == 2).Min(row => Math.Abs(spot.Y - Rows[row]));

        // 每種順序（和 Orders 同一個次序，註解是由北往南各在第幾批）的起點、離開起點的時間、最後的位置、到位的時間。
        // 最後的位置照攻略示範的那一種（第二、一、二、三、一、三批，停在約 (104, 111)）：場中央偏東、不在第三批的線上、離起點近。
        // 其他順序照同樣的規則逐一規劃過才填進來〔推論〕；null 是前兩批過後來不及走到，用下面算的路線〔自訂〕。
        private static readonly float[][] Guide =
        {
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 3、2、3、1、2、1
            new[] { 98, 96, 13.38f, 104, 104, 17.4f }, // 2、3、3、1、2、1
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 3、1、3、2、2、1
            null, // 1、3、3、2、2、1
            new[] { 97, 104, 13.38f, 104, 96, 17.4f }, // 3、2、1、3、2、1
            new[] { 97, 104, 13.38f, 104, 96, 17.4f }, // 2、3、1、3、2、1
            null, // 3、1、2、3、2、1
            null, // 1、3、2、3、2、1
            new[] { 95, 113, 13.38f, 102, 104, 17.4f }, // 3、2、2、1、3、1
            new[] { 100, 88, 14.58f, 104, 96, 17.4f }, // 2、3、2、1、3、1
            new[] { 95, 112, 13.38f, 104, 104, 17.4f }, // 3、2、1、2、3、1
            new[] { 100, 88, 14.58f, 104, 96, 17.4f }, // 2、3、1、2、3、1
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 2、1、3、2、3、1
            null, // 1、2、3、2、3、1
            null, // 2、1、2、3、3、1
            null, // 1、2、2、3、3、1
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 3、2、3、1、1、2
            new[] { 98, 96, 13.38f, 104, 104, 17.4f }, // 2、3、3、1、1、2
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 3、1、3、2、1、2
            new[] { 98, 96, 12.58f, 102, 104, 17.85f }, // 1、3、3、2、1、2
            new[] { 97, 104, 13.38f, 104, 96, 17.4f }, // 3、2、1、3、1、2
            new[] { 97, 104, 13.38f, 104, 96, 17.4f }, // 2、3、1、3、1、2
            new[] { 97, 104, 13.38f, 104, 112, 17.4f }, // 3、1、2、3、1、2
            new[] { 97, 104, 13.38f, 104, 112, 17.4f }, // 1、3、2、3、1、2
            new[] { 95, 113, 13.38f, 102, 104, 17.4f }, // 3、1、2、1、3、2
            new[] { 100, 88, 14.58f, 104, 96, 17.4f }, // 1、3、2、1、3、2
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 2、1、3、1、3、2
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 1、2、3、1、3、2
            new[] { 95, 112, 13.38f, 104, 104, 17.4f }, // 3、1、1、2、3、2
            new[] { 100, 88, 14.58f, 104, 96, 17.4f }, // 1、3、1、2、3、2
            new[] { 97, 104, 13.38f, 104, 96, 17.4f }, // 2、1、1、3、3、2
            new[] { 97, 104, 13.38f, 104, 96, 17.4f }, // 1、2、1、3、3、2
            null, // 3、2、2、1、1、3
            new[] { 100, 88, 14.58f, 104, 96, 17.4f }, // 2、3、2、1、1、3
            new[] { 99, 83, 12.58f, 104, 88, 17.4f }, // 3、2、1、2、1、3
            new[] { 100, 88, 14.58f, 104, 96, 17.4f }, // 2、3、1、2、1、3
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 2、1、3、2、1、3
            new[] { 98, 96, 12.58f, 102, 104, 17.85f }, // 1、2、3、2、1、3
            new[] { 97, 104, 13.38f, 104, 112, 17.4f }, // 2、1、2、3、1、3
            new[] { 97, 104, 13.38f, 104, 112, 17.4f }, // 1、2、2、3、1、3
            new[] { 99, 117, 14.58f, 103, 112, 17.4f }, // 3、1、2、1、2、3
            new[] { 100, 88, 14.58f, 104, 96, 17.4f }, // 1、3、2、1、2、3
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 2、1、3、1、2、3
            new[] { 98, 96, 13.38f, 104, 88, 17.4f }, // 1、2、3、1、2、3
            new[] { 99, 117, 14.58f, 103, 112, 17.4f }, // 3、1、1、2、2、3
            new[] { 100, 88, 14.58f, 104, 96, 17.4f }, // 1、3、1、2、2、3
            new[] { 97, 104, 13.38f, 104, 96, 17.4f }, // 2、1、1、3、2、3
            new[] { 97, 104, 13.38f, 104, 96, 17.4f } // 1、2、1、3、2、3
        };

        internal static bool FollowsGuide(int[] order) => Guide[IndexOf(order)] != null;
        private static int IndexOf(int[] order) => Array.FindIndex(Orders, item => item.SequenceEqual(order));

        /// <summary>
        /// 「三穿一」〔攻略 18:30～18:50〕：先站在第三批箭頭的直線上，離開前兩批會引爆的結晶；前兩批都過去後，切進已經炸完的空地，讓過第三批。
        /// 圖上只示範一種順序，其他順序照同樣的規則換算（<see cref="Guide"/>）；換算不出來的才在線上找最晚被打到、又靠近場中央的點。
        /// </summary>
        internal static Step[] Route(int slot, int[] order)
        {
            var strikes = Strikes(order);
            var all = strikes.Concat(CrystalData.Explosions(TowerData.EastWest, strikes)).ToArray();
            var from = TowerData.Final(TowerData.EastWest, slot);
            if (Guide[IndexOf(order)] is float[] guide
                && RoutePlanner.Plan(from, -2.0, all, new[]
                {
                    new Anchor(FirstHits[0] - 0.1, new Vector2(guide[0], guide[1]), until: guide[2]),
                    new Anchor(guide[5], new Vector2(guide[3], guide[4]), until: End)
                }, ArkveldArena.Center, 0.08f) is Step[] taught)
                return taught;
            var spots = from x in Enumerable.Range(-14, 25)
                        from y in Enumerable.Range(-17, 35)
                        let spot = ArkveldArena.Center + new Vector2(x, y)
                        where ArkveldArena.Contains(spot, 2) && FromThirdLane(order, spot) <= LaneReach
                        let hit = all.Where(strike => strike.Hits(spot, 0.8f)).Select(strike => strike.At).DefaultIfEmpty(double.PositiveInfinity).Min()
                        where hit >= Casts[2] + 4.9
                        orderby Math.Min(hit, FirstHits[2]) * 2 - Vector2.Distance(spot, ArkveldArena.Center) * 0.25 - FromThirdLane(order, spot) * 0.3 descending
                        select (spot, hit);
            foreach (var (spot, hit) in spots.Take(30))
                foreach (var early in new[] { 0, 0.6, 1.2, 2 })
                {
                    var until = Math.Min(hit - 0.95, FirstHits[2] - 1.4) - early;
                    if (until > FirstHits[0]
                        && RoutePlanner.Plan(from, -2.0, all, new[] { new Anchor(FirstHits[0] - 0.1, spot, until: until) }, ArkveldArena.Center, 0.08f) is Step[] route)
                        return route;
                }
            return RoutePlanner.Plan(from, -2.0, all, prefer: ArkveldArena.Center, preference: 0.08f);
        }
    }
}
