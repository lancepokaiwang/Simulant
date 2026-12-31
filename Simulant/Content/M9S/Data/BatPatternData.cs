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
        /// <summary>隊友看到蝙蝠落地後開始移動的時間〔自訂〕。</summary>
        internal const double Adjust = BatsAppear + 0.4;
        /// <summary>內、中、外三圈蝙蝠的半徑與爆炸時間；讀條比爆炸早 0.98 秒。</summary>
        internal static readonly double[] BatRadius = { 6, 13, 20 };
        internal static readonly double[] BatBlast = { 9.17, 12.65, 16.17 };
        internal const double BatCast = 0.98;
        internal const int BatCount = 10;

        // ── 走位〔攻略：MMW〕──
        /// <summary>坦克與近戰等踐踏判定的距離：踐踏半徑 10 以外。</summary>
        internal const double WaitRadius = 11.5;
        /// <summary>MT 踐踏判定後往場中跑，途中撞圈；離 ST 要超過爆炸半徑，不能跑過頭。</summary>
        internal const double MainTankRadius = 2.2;
        /// <summary>兩位坦克之後留在安全點的距離，ST 在這裡等圈自己擴到。</summary>
        internal const double TankRadius = 9;
        /// <summary>D1、D2 等內圈蝙蝠爆完，往左右相鄰的標點撞圈。</summary>
        internal const double MeleeRadius = 11, MeleeSpread = 45;
        /// <summary>遠程的角落（正方形場地）與圓形場地的等待距離。</summary>
        internal const double CornerRadius = 24.5, CircleRadius = 18.5;
        /// <summary>引爆後往場內退的距離。</summary>
        internal const double NearRetreatRadius = 2.5, FarRetreatRadius = 8;
        /// <summary>MT 往場內時離首領中心至少這麼遠，最遠退到離場中多遠（中圈蝙蝠炸到離場中 5 公尺）〔自訂〕。</summary>
        internal const double TankGap = 1.5, TankRetreatLimit = 4.2;

        /// <summary>
        /// MT 往場內的位置。首領通常就停在那一側離場中約 2.7 公尺，走到原本的 2.5 公尺會站進首領正中心，
        /// 首領的面向就由幾公分決定，接著的半月斬會朝著沒道理的方向；所以停在首領外側，首領不用轉身。
        /// </summary>
        internal static Vector2 TankRetreat(double heading, Vector2 boss)
        {
            for (var radius = NearRetreatRadius; radius < TankRetreatLimit; radius += 0.1)
                if (Vector2.Distance(M9SArena.Polar(heading, radius), boss) >= TankGap)
                    return M9SArena.Polar(heading, radius);
            return M9SArena.Polar(heading, TankRetreatLimit);
        }

        internal static double RingRadius(double seconds) => Math.Max(0, (seconds - RingStart) * RingSpeed);

        /// <summary>坦克與近戰在內圈蝙蝠的安全點，補師與遠程在自己的角落〔攻略：MMW〕。</summary>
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

        /// <summary>遠程各自的角落：D3 西北、D4 東北、H1 西南、H2 東南〔攻略：MMW〕。</summary>
        private static double CornerHeading(int slot)
            => slot == 6 ? -Math.PI * 3 / 4 : slot == 7 ? Math.PI * 3 / 4 : slot == 2 ? -Math.PI / 4 : Math.PI / 4;

        /// <summary>還沒看到蝙蝠時的站位：坦克先到東北、近戰先到西南，遠程先到自己的角落。</summary>
        internal static Vector2 StartPosition(int slot, bool square)
            => IsNear(slot) ? M9SArena.Polar((slot < 2 ? Math.PI * 3 / 4 : -Math.PI / 4) + Aside(slot), WaitRadius)
                : M9SArena.Polar(CornerHeading(slot), square ? CornerRadius : CircleRadius);

        /// <summary>兩個人站同一點時各往旁邊錯開一點。</summary>
        private static double Aside(int slot) => Rad(slot == 0 || slot == 4 ? -4 : 4);

        internal sealed class Plan
        {
            /// <summary>躲踐踏與等內圈蝙蝠的位置、撞圈的位置、撞圈之後的位置。</summary>
            internal readonly Vector2[] Wait = new Vector2[8], Blast = new Vector2[8], Retreat = new Vector2[8];
        }

        /// <summary>
        /// 內圈蝙蝠的刷新點就是安全點（之後轉 90 度才爆）：坦克站 A、1、B、2 那半場的一隻，近戰站 C、3、D、4 那半場的一隻〔攻略：MMW〕。
        /// 圓形場地沒有角落，遠程要看中圈蝙蝠挪開；挪多少由程式找最少的〔推論〕。找不到時為 null（單元測試確認所有圖形都有解）。
        /// </summary>
        internal static Plan Solve(IReadOnlyList<Bat> bats, bool square)
        {
            var plan = new Plan();
            var starts = bats.Where(bat => bat.Ring == 0).Select(bat => M9SArena.HeadingOf(bat.PositionAt(0))).ToArray();
            // 半場的中線是正北偏東 22.5 度，四種圖形都剛好一隻在這一側。
            var tanks = starts.OrderBy(heading => Math.Abs(M9SArena.AngleDifference(heading, Rad(157.5)))).First();
            var melee = tanks + Math.PI;
            for (var slot = 0; slot < 2; slot++)
            {
                plan.Wait[slot] = M9SArena.Polar(tanks + Aside(slot), WaitRadius);
                plan.Blast[slot] = M9SArena.Polar(tanks + Aside(slot), slot == 0 ? MainTankRadius : TankRadius);
                plan.Retreat[slot] = M9SArena.Polar(tanks + Aside(slot), slot == 0 ? TankRadius : NearRetreatRadius);
            }
            for (var slot = 4; slot < 6; slot++)
            {
                // 面向場中，D1 往左、D2 往右。
                var spot = melee + Rad(slot == 4 ? -MeleeSpread : MeleeSpread);
                plan.Wait[slot] = M9SArena.Polar(melee + Aside(slot), WaitRadius);
                plan.Blast[slot] = M9SArena.Polar(spot, MeleeRadius);
                plan.Retreat[slot] = M9SArena.Polar(spot, NearRetreatRadius);
            }

            var far = new[] { 2, 3, 6, 7 };
            var headings = square ? far.Select(CornerHeading).ToArray() : CircleHeadings(bats, far, new[] { melee - Rad(MeleeSpread), melee + Rad(MeleeSpread) });
            if (headings == null)
                return null;
            for (var i = 0; i < far.Length; i++)
            {
                plan.Wait[far[i]] = M9SArena.Polar(headings[i], square ? CornerRadius : CircleRadius);
                plan.Blast[far[i]] = plan.Retreat[far[i]] = M9SArena.Polar(headings[i], FarRetreatRadius);
            }
            return plan;
        }

        private static double[] CircleHeadings(IReadOnlyList<Bat> bats, int[] far, double[] melee)
        {
            var middle = bats.Where(bat => bat.Ring == 1).Select(bat => bat.BlastHeading).ToArray();
            var candidates = far.Select(slot => Enumerable.Range(-20, 41).OrderBy(Math.Abs)
                .Select(step => (Heading: CornerHeading(slot) + Rad(step * 3), Turn: Math.Abs(step)))
                .Where(item => middle.All(heading => Apart(item.Heading, heading, 26)) && melee.All(heading => Apart(item.Heading, heading, 22)))
                .ToArray()).ToArray();
            var chosen = new double[4];
            double[] best = null;
            var bestCost = int.MaxValue;
            Search(0, 0);
            return best;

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
                    if (Enumerable.Range(0, index).Any(i => !Apart(chosen[i], item.Heading, 35)))
                        continue;
                    chosen[index] = item.Heading;
                    Search(index + 1, cost + item.Turn * item.Turn);
                }
            }
        }

        // ── 隊友換位的時間 ──
        /// <summary>踐踏判定後 MT 起跑；MT 撞完圈後 ST 靠到等圈的位置，MT 退回去。</summary>
        internal const double MainTankRun = StompHit + 0.06, MainTankBack = 6.75;
        internal static readonly double MeleeRun = BatBlast[0] + 0.05, FarRun = BatBlast[1] + 0.12;
        /// <summary>自己撞完圈後往場內走，躲中圈蝙蝠。</summary>
        internal const double TanksIn = 10.1, MeleeIn = 11.0;

        private static double Rad(double degrees) => degrees * Math.PI / 180;
        private static bool Apart(double a, double b, double degrees) => Math.Abs(M9SArena.AngleDifference(a, b)) >= Rad(degrees) - 1e-6;
    }
}
