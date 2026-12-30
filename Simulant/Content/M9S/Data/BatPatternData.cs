using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M9S.Data
{
    /// <summary>
    /// 繁中服分支：蝙蝠踐踏的圓環、蝙蝠與站位，時間以踐踏起讀為零點。
    /// 蝙蝠的爆點、飛行方向與時間取自〔FF Logs〕兩次實例；圓環速度由紀錄中的觸發時間算出〔推論〕。
    /// </summary>
    internal static class BatPatternData
    {
        internal const double StompHit = 4.99;
        internal const float StompRadius = 10;
        /// <summary>圓環開始擴大的時間與速度（公尺／秒）。</summary>
        internal const double RingStart = 5.17, RingSpeed = 2;
        internal const float BlastRadius = 8;
        /// <summary>被詛咒爆炸打到後，受到魔法傷害增加的秒數。</summary>
        internal const float MagicVulnerability = 1.96f;

        /// <summary>蝙蝠落到定位的時間〔實戰影片〕兩次相同；停到起飛才開始繞圈。</summary>
        internal const double BatsAppear = 0.7;
        /// <summary>起飛時得到狀態 1957，之後 4.6、8.1、11.6 秒爆炸〔BossMod〕；用爆炸時間倒推出起飛時間。</summary>
        internal const double BatsDepart = 4.57;
        internal static readonly ushort[] BatRingParam = { 0x25, 0x33, 0x37 };
        /// <summary>隊友看到蝙蝠後調整角度的時間〔自訂〕。</summary>
        internal const double Adjust = 5.8;
        /// <summary>內、中、外三圈蝙蝠的半徑與爆炸時間；讀條比爆炸早 0.98 秒。</summary>
        internal static readonly double[] BatRadius = { 6, 13, 20 };
        internal static readonly double[] BatBlast = { 9.17, 12.65, 16.17 };
        internal const double BatCast = 0.98;
        internal const int BatCount = 10;

        /// <summary>近組引爆、進中間、遠組引爆的時間（由圓環速度算出）。</summary>
        internal const double NearRadius = 11, FarRadius = 18.5;
        internal static readonly double NearBlast = RingStart + NearRadius / RingSpeed;
        internal static readonly double FarBlast = RingStart + FarRadius / RingSpeed;
        internal const double NearRetreatRadius = 2.5, FarRetreatRadius = 10;

        internal static double RingRadius(double seconds) => Math.Max(0, (seconds - RingStart) * RingSpeed);

        /// <summary>坦克與近戰站近組，補師與遠程站遠組〔BossMod〕的分組。</summary>
        internal static bool IsNear(int slot) => slot == 0 || slot == 1 || slot == 4 || slot == 5;

        internal readonly struct Bat
        {
            internal Bat(int ring, double blastHeading, int turn)
            {
                Ring = ring;
                BlastHeading = blastHeading;
                Turn = turn;
            }

            internal int Ring { get; }
            internal double BlastHeading { get; }
            /// <summary>飛行方向：1 時方位角增加（俯視逆時針），-1 相反。</summary>
            internal int Turn { get; }
            internal Vector2 BlastPosition => M9SArena.Polar(BlastHeading, BatRadius[Ring]);

            /// <summary>某個時間的位置：從爆點前 90 度沿圓周飛，開始讀條時到達爆點。</summary>
            internal Vector2 PositionAt(double seconds)
            {
                var arrive = BatBlast[Ring] - BatCast;
                var progress = Math.Max(0, Math.Min(1, (seconds - BatsDepart) / (arrive - BatsDepart)));
                return M9SArena.Polar(BlastHeading - Turn * (1 - progress) * Math.PI / 2, BatRadius[Ring]);
            }
        }

        private static readonly Vector2[][] FirstLog =
        {
            new[] { new Vector2(104, 95.5f), new Vector2(96, 104.5f) },
            new[] { new Vector2(111.2f, 93.6f), new Vector2(88.8f, 93.5f), new Vector2(99.7f, 113) },
            new[] { new Vector2(105.8f, 80.9f), new Vector2(83.6f, 88.6f), new Vector2(84, 111.9f), new Vector2(106.3f, 118.9f), new Vector2(120, 99.6f) }
        };

        private static readonly Vector2[][] SecondLog =
        {
            new[] { new Vector2(94, 100), new Vector2(106, 100) },
            new[] { new Vector2(93.6f, 88.7f), new Vector2(93.5f, 111.2f), new Vector2(113, 99.9f) },
            new[] { new Vector2(119, 106.1f), new Vector2(111.5f, 83.7f), new Vector2(88, 84), new Vector2(81, 106.2f), new Vector2(100.3f, 120) }
        };

        // 各圈的飛行方向：第一次實例的中圈和內外圈相反，第二次三圈相同。
        private static readonly int[] FirstTurns = { -1, 1, -1 };
        private static readonly int[] SecondTurns = { -1, -1, -1 };

        /// <summary>
        /// 十隻蝙蝠。<paramref name="log"/> 是用哪一次實例（0 或 1），<paramref name="quarterTurns"/> 把整個圖形旋轉幾個 90 度。
        /// 紀錄只有兩次實例，旋轉是〔推論〕。
        /// </summary>
        internal static Bat[] Build(int log, int quarterTurns)
        {
            var positions = log == 0 ? FirstLog : SecondLog;
            var turns = log == 0 ? FirstTurns : SecondTurns;
            return positions.SelectMany((ring, index) => ring.Select(position =>
                new Bat(index, M9SArena.HeadingOf(position) + quarterTurns * Math.PI / 2, turns[index]))).ToArray();
        }

        private static readonly double[] StartHeadings =
        {
            Math.PI, 0, -Math.PI / 4, Math.PI / 4, -Math.PI / 2, Math.PI / 2, -Math.PI * 3 / 4, Math.PI * 3 / 4
        };

        /// <summary>還沒看到蝙蝠時的站位：近組正點、遠組斜點，在踐踏範圍外。</summary>
        internal static Vector2 StartPosition(int slot)
            => M9SArena.Polar(StartHeadings[slot], IsNear(slot) ? NearRadius : FarRadius);

        /// <summary>
        /// 看到蝙蝠後每個人引爆詛咒的位置〔自訂〕：近組避開內圈蝙蝠，遠組避開中圈蝙蝠，
        /// 而且任何人的爆炸都打不到別人。找不到時為 null（單元測試確認所有圖形都有解）。
        /// </summary>
        internal static Vector2[] Solve(IReadOnlyList<Bat> bats)
        {
            var result = new Vector2[8];
            var inner = bats.First(bat => bat.Ring == 0).BlastHeading;
            var near = new[] { 0, 5, 1, 4 };
            // 兩隻內圈蝙蝠在對面，近組站在離蝙蝠 52 度的四個點；整組選轉最少的對應。
            var spots = new[] { inner + Rad(52), inner - Rad(52), inner + Math.PI + Rad(52), inner + Math.PI - Rad(52) }
                .OrderBy(heading => M9SArena.AngleDifference(heading, 0)).ToArray();
            var ordered = near.OrderBy(slot => M9SArena.AngleDifference(StartHeadings[slot], 0)).ToArray();
            var shift = Enumerable.Range(0, 4).OrderBy(offset => Enumerable.Range(0, 4)
                .Max(i => Math.Abs(M9SArena.AngleDifference(spots[(i + offset) % 4], StartHeadings[ordered[i]])))).First();
            var nearHeadings = new double[4];
            for (var i = 0; i < 4; i++)
            {
                nearHeadings[i] = spots[(i + shift) % 4];
                result[ordered[i]] = M9SArena.Polar(nearHeadings[i], NearRadius);
            }

            var far = new[] { 2, 3, 6, 7 };
            var middle = bats.Where(bat => bat.Ring == 1).Select(bat => bat.BlastHeading).ToArray();
            var candidates = far.Select(slot => Enumerable.Range(-20, 41).OrderBy(Math.Abs)
                .Select(step => (Heading: StartHeadings[slot] + Rad(step * 3), Turn: Math.Abs(step)))
                .Where(item => middle.All(heading => Apart(item.Heading, heading, 26)) && nearHeadings.All(heading => Apart(item.Heading, heading, 16)))
                .ToArray()).ToArray();

            var chosen = new double[4];
            double[] best = null;
            var bestCost = int.MaxValue;
            Search(0, 0);
            if (best == null)
                return null;
            for (var i = 0; i < 4; i++)
                result[far[i]] = M9SArena.Polar(best[i], FarRadius);
            return result;

            void Search(int index, int cost)
            {
                if (cost >= bestCost)
                    return;
                if (index == 4)
                {
                    best = (double[])chosen.Clone();
                    bestCost = cost;
                    return;
                }
                foreach (var item in candidates[index])
                {
                    if (Enumerable.Range(0, index).Any(i => !Apart(chosen[i], item.Heading, 30)))
                        continue;
                    chosen[index] = item.Heading;
                    Search(index + 1, cost + item.Turn * item.Turn);
                }
            }
        }

        /// <summary>引爆後往中間靠：近組躲中圈蝙蝠，遠組躲外圈蝙蝠。</summary>
        internal static Vector2 Retreat(int slot, Vector2 blastPosition)
            => M9SArena.Polar(M9SArena.HeadingOf(blastPosition), IsNear(slot) ? NearRetreatRadius : FarRetreatRadius);

        private static double Rad(double degrees) => degrees * Math.PI / 180;
        private static bool Apart(double a, double b, double degrees) => Math.Abs(M9SArena.AngleDifference(a, b)) >= Rad(degrees) - 1e-6;
    }
}
