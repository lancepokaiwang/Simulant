using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M9S.Data
{
    /// <summary>
    /// 繁中服分支：不死者死鬥的蝙蝠與血腥抓撓。角度都是從正北起順時針的度數。
    /// 時間取自〔FF Logs〕，範圍取自〔BossMod〕。只有計算，不碰遊戲。
    /// </summary>
    internal static class DeathmatchData
    {
        internal const float TowerRadius = 6, BatDistance = 12;
        /// <summary>離自己的蝙蝠超過這個距離會爆炸。紀錄中三個人都在剛超過 10 公尺時被炸〔FF Logs〕。</summary>
        internal const float TetherLimit = 10;
        internal const double TetherAt = 0.45;

        // ── 抓撓 ──
        internal const int Scratches = 5, Cones = 8;
        internal const float ConeAngle = 30, ConeLength = 40;
        internal const double FirstHit = 2.98, HitInterval = 2.4075;
        /// <summary>第幾下抓撓的判定時間，從讀條開始算。</summary>
        internal static double HitAt(int index) => FirstHit + index * HitInterval;

        /// <summary>第一下的八個扇形對著八方或偏 22.5 度，之後每下交替〔FF Logs〕。</summary>
        internal static double ConeOffset(int index, bool shifted) => (index % 2 == 0) == shifted ? 22.5 : 0;

        internal static bool InCone(Vector2 position, double offset, float margin)
        {
            var away = position - M9SArena.Center;
            var degrees = Bearing(position);
            var nearest = Math.Abs((degrees - offset + 360 * 2 + 22.5) % 45 - 22.5);
            // 離扇形邊線的距離，換算成公尺。
            return nearest <= ConeAngle / 2 || Math.Sin((nearest - ConeAngle / 2) * Math.PI / 180) * away.Length() < margin;
        }

        internal static double Bearing(Vector2 position) => (540 - M9SArena.HeadingOf(position) * 180 / Math.PI) % 360;

        // ── 蝙蝠 ──
        /// <summary>
        /// 蝙蝠在讀條開始 2.34 秒後出發，12 秒繞半圈。這兩個數字是用「離開 10 公尺就爆炸」和隊員的位置反推的〔推論〕。
        /// </summary>
        internal const double BatDepart = 2.34, BatTravel = 12;
        internal const float CircleRadius = 7, DonutInner = 4, DonutOuter = 15;

        internal static double BatBearing(double start, int direction, double sinceCast)
            => start + direction * 180 * Math.Max(0, Math.Min(1, (sinceCast - BatDepart) / BatTravel));

        internal static Vector2 BatPosition(double start, int direction, double sinceCast)
            => CellData.At(BatBearing(start, direction, sinceCast), BatDistance);

        /// <summary>抓撓時站的距離：空隙只有 15 度，站太裡面會擠不下。</summary>
        internal const float StandDistance = 7;

        /// <summary>五下抓撓各站哪個方位。有蝙蝠時跟著蝙蝠走，沒有時只求少移動；near 是開始時的方位。</summary>
        internal static double[] Solve(double near, int? direction, bool shifted)
        {
            var best = default(double[]);
            var bestCost = double.MaxValue;
            var path = new double[Scratches];
            Search(0, near, 0);
            return best;

            void Search(int index, double previous, double cost)
            {
                if (cost >= bestCost)
                    return;
                if (index == Scratches)
                {
                    best = (double[])path.Clone();
                    bestCost = cost;
                    return;
                }
                var target = direction.HasValue ? BatBearing(near, direction.Value, HitAt(index)) : previous;
                for (var gap = 0; gap < Cones; gap++)
                {
                    var bearing = ConeOffset(index, shifted) + 22.5 + gap * 45;
                    var away = Math.Abs(Difference(bearing, target));
                    var step = Math.Abs(Difference(bearing, previous));
                    // 蝙蝠在判定的前後都不能離太遠：下一下之前還會再走 36 度。
                    if (direction.HasValue && away > 40)
                        continue;
                    path[index] = bearing;
                    Search(index + 1, bearing, cost + away * away * (direction.HasValue ? 1 : 0) + step * step * 0.2);
                }
            }
        }

        internal static double Difference(double a, double b) => ((a - b) % 360 + 540) % 360 - 180;

        /// <summary>
        /// 蝙蝠爆炸時站的地方：自己的蝙蝠放圓形就站中央偏自己這一側（離它 8 公尺），放月環就貼到蝙蝠身上。
        /// 另一隻永遠在正對面，兩種位置都同時躲得過它。
        /// </summary>
        internal static Vector2 BurstSpot(double batBearing, bool donut) => CellData.At(batBearing, donut ? BatDistance - 2.5 : BatDistance - 8.2);

        /// <summary>
        /// 每個人連到哪一隻蝙蝠：從最近的一對開始配，每隻最多四個人。陣亡的人（沒有位置）是 -1。
        /// </summary>
        internal static int[] AssignBats(Vector2?[] party, Vector2[] bats)
        {
            var result = Enumerable.Repeat(-1, party.Length).ToArray();
            var pairs = Enumerable.Range(0, party.Length).Where(slot => party[slot] != null)
                .SelectMany(slot => Enumerable.Range(0, bats.Length).Select(bat => (Slot: slot, Bat: bat, Distance: Vector2.Distance(party[slot].Value, bats[bat]))))
                .OrderBy(pair => pair.Distance);
            foreach (var pair in pairs)
                if (result[pair.Slot] < 0 && result.Count(bat => bat == pair.Bat) < party.Length / bats.Length)
                    result[pair.Slot] = pair.Bat;
            return result;
        }
    }
}
