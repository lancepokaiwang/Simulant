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

        // 每個夾角站兩個人：坦補與輸出各一。被點名的站外面，另一個站裡面〔自訂：攻略只說在夾角內分開〕。
        private static readonly int[] Corner = { 3, 1, 2, 0, 2, 1, 3, 0 };   // 0 東北、1 東南、2 西南、3 西北；第二批順時針轉 45 度
        private const float Inner = 10, Outer = 17.6f;

        internal static bool Marked(int slot, int batch, bool supportFirst) => slot < 4 == (batch == 0 == supportFirst);

        internal static Vector2 Spread(int slot, int batch, bool supportFirst)
            => ArkveldArena.Center + ArkveldArena.Toward(Math.PI - (Corner[slot] * 90 + (batch == 0 ? 45 : 90)) * Math.PI / 180, Marked(slot, batch, supportFirst) ? Outer : Inner);

        /// <summary>從踩塔的位置出發。</summary>
        internal static Step[] Route(int pattern, int slot, bool supportFirst)
        {
            var strikes = Strikes();
            return RoutePlanner.Plan(TowerData.Final(pattern, slot), -2.0, strikes.Concat(CrystalData.Explosions(pattern, strikes)),
                new[] { new Anchor(SpreadHits[0], Spread(slot, 0, supportFirst)), new Anchor(SpreadHits[1], Spread(slot, 1, supportFirst)) }, ArkveldArena.Center);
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

        internal static Step[] Route(int slot, int[] order)
        {
            var strikes = Strikes(order);
            return RoutePlanner.Plan(TowerData.Final(TowerData.EastWest, slot), -2.0, strikes.Concat(CrystalData.Explosions(TowerData.EastWest, strikes)), prefer: ArkveldArena.Center, preference: 0.08f);
        }
    }
}
