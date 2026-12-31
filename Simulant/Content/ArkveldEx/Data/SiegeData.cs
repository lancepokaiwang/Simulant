using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：兩色突進、鎖哭龍閃（行進線與黃圈）、另一色突進。秒數以第一次突進起讀為零點〔FF Logs：9 場中位數〕，範圍取自〔BossMod〕。
    /// 白線接著炸中間（往外站），紅線接著炸兩側（進中線）；兩次的顏色一定相反〔FF Logs：9 場〕〔攻略〕。
    /// </summary>
    internal static class SiegeData
    {
        internal struct Timing
        {
            internal double Boss, Line, Glow, StackCast, Judge, Rattle, Second;
        }

        internal static readonly Timing Early = new Timing { Boss = 4.99, Line = 6.46, Glow = 7.17, StackCast = 2.0, Judge = 9.98, Rattle = 10.99, Second = 17.80 };
        internal static readonly Timing Late = new Timing { Boss = 3.97, Line = 5.48, Glow = 6.19, StackCast = 1.03, Judge = 9.0, Rattle = 10.01, Second = 16.80 };
        internal static Timing Of(bool late) => late ? Late : Early;

        internal struct Set
        {
            internal uint Visual, Line, Glow, Stack;
            internal uint[] After;
        }

        internal static Set Actions(bool red, bool late)
            => red ? late ? new Set { Visual = 45098, Line = 45101, Glow = 45104, Stack = 43907, After = new uint[] { 45102, 45103 } }
                    : new Set { Visual = 43902, Line = 43903, Glow = 45111, Stack = 43907, After = new uint[] { 43904, 43905 } }
                : late ? new Set { Visual = 45097, Line = 45099, Glow = 45126, Stack = 43906, After = new uint[] { 45100 } }
                    : new Set { Visual = 43899, Line = 43900, Glow = 45125, Stack = 43906, After = new uint[] { 43901 } };

        internal const float LineWidth = 8, MiddleWidth = 16, SideWidth = 18, SideOffset = 13, Length = 40, StackRadius = 6, PuddleRadius = 6;
        internal const string LineName = "突進", MiddleName = "突進後的中線", SideName = "突進後的兩側", RattleName = "鎖哭龍閃（行進線）";

        /// <summary>一次突進的範圍。start 是起點在八方的哪裡。</summary>
        internal static Strike[] Charge(int start, bool red, bool late, double offset = 0)
        {
            var time = Of(late);
            var set = Actions(red, late);
            var from = ArkveldArena.Edge(start);
            var heading = ArkveldArena.HeadingOf(from, ArkveldArena.Center);
            var strikes = new List<Strike> { Strike.Rect(LineName, set.Line, offset, offset + time.Line, from, heading, Length, LineWidth) };
            if (red)
                for (var side = 0; side < 2; side++)
                    strikes.Add(Strike.Rect(SideName, set.After[side], offset, offset + time.Judge + 0.02, from + ArkveldArena.RightOf(heading, side == 0 ? SideOffset : -SideOffset), heading, Length, SideWidth));
            else
                strikes.Add(Strike.Rect(MiddleName, set.After[0], offset, offset + time.Judge, from, heading, Length, MiddleWidth));
            return strikes.ToArray();
        }

        // 行進線：從首領的新位置往對面推，每條前進 8 公尺〔BossMod〕〔FF Logs〕。
        internal static readonly double[] LineHits = { 2.49, 5.08, 7.67, 10.26, 12.85 };
        /// <summary>兩次腳下黃圈起讀的時間，都是點全體活著的人〔FF Logs〕；<see cref="PuddleSeconds"/> 秒後爆。</summary>
        internal static readonly double[] PuddleCasts = { 0, 2.0 };
        internal const double PuddleSeconds = 4.99;

        internal static Strike[] Rattle(int boss, double offset = 0)
        {
            var from = ArkveldArena.Edge(boss);
            var heading = ArkveldArena.HeadingOf(from, ArkveldArena.Center);
            return LineHits.Select((at, i) => Strike.Rect(RattleName, i == 0 ? 43940u : 43941u, offset + (i == 0 ? 0 : at - 0.98), offset + at,
                from + ArkveldArena.Toward(heading, 8 * i), heading, 8, 40)).ToArray();
        }

        // ── 站位 ──〔攻略〕MT 組（MT、H1、D1、D2）貼首領的新位置，ST 組（ST、H2、D3、D4）留在起點那一側；先站自己面向首領時的左邊。
        internal static bool NearGroup(int slot) => slot == 0 || slot == 2 || slot == 4 || slot == 5;
        // 沿突進方向（首領落點那側為正）與往左的距離，從攻略站位圖量出，誤差約 1 公尺〔攻略〕。
        private const float WhiteNear = 13.3f, WhiteNearSide = 11.6f, WhiteFar = 1, WhiteFarSide = 14.5f, RedNear = 12, RedFar = 0;
        /// <summary>MT 組在場邊那條行進線外面等的位置〔自訂〕。</summary>
        private const float Outside = 9, OutsideSide = 10.5f;
        /// <summary>紅線衝過之前先讓開多少〔自訂〕。</summary>
        private const float RedSide = 7.5f;

        /// <summary>突進前後站的地方。judged 是線衝過之後、兩個分攤判定時。</summary>
        internal static Vector2 Stand(int start, bool red, bool near, bool judged)
        {
            var from = ArkveldArena.Edge(start);
            var heading = ArkveldArena.HeadingOf(from, ArkveldArena.Center);
            // 面向首領時的左手邊，就是首領的右手邊。
            // 第二次突進衝過時，最後一條行進線還沒打場邊；MT 組先停在線外，衝過再貼首領〔攻略：待衝過再貼〕。
            var along = near ? judged ? red ? RedNear : WhiteNear : Outside : red ? RedFar : WhiteFar;
            var side = red ? judged ? 0 : RedSide : !near ? WhiteFarSide : judged ? WhiteNearSide : OutsideSide;
            return ArkveldArena.Center + ArkveldArena.Toward(heading, along) + ArkveldArena.RightOf(heading, side);
        }

        /// <summary>
        /// 分攤完放黃圈的地方：MT 組站在第一條行進線裡，要先往場內退出去〔攻略：影片裡整組疊著放在第一條線外〕；
        /// 確切退到哪裡是〔自訂〕。
        /// </summary>
        internal static Vector2 Bait(int start, bool red, bool near)
        {
            var from = ArkveldArena.Edge(start);
            var heading = ArkveldArena.HeadingOf(from, ArkveldArena.Center);
            return near ? ArkveldArena.Center + ArkveldArena.Toward(heading, Outside) + ArkveldArena.RightOf(heading, red ? 0 : OutsideSide) : Stand(start, red, false, true);
        }

        /// <summary>整組（突進、行進線、突進）一個小組的路線。</summary>
        internal static Step[] Route(int start, bool redFirst, bool late, bool near)
        {
            var time = Of(late);
            var other = (start + 4) % 8;
            var from = Stand(start, redFirst, near, false);
            var strikes = Charge(start, redFirst, late).Concat(Rattle(other, time.Rattle)).Concat(Charge(other, !redFirst, late, time.Second)).ToList();
            var bait = Bait(start, redFirst, near);
            foreach (var group in new[] { true, false })
                foreach (var cast in PuddleCasts)
                    strikes.Add(Strike.Circle("黃圈", 43942, time.Rattle + cast, time.Rattle + cast + PuddleSeconds, Bait(start, redFirst, group), PuddleRadius + 0.6f));
            var anchors = new[]
            {
                new Anchor(time.Line, from), new Anchor(time.Judge, Stand(start, redFirst, near, true)),
                // 行進線起讀時就要到位；路線會提早 0.95 秒站好，所以時間寫晚一點。
                new Anchor(time.Rattle + RoutePlanner.Settle - 0.08, bait, until: time.Rattle + PuddleCasts[1] + 0.05),
                new Anchor(time.Second + time.Line, Stand(other, !redFirst, near, false)), new Anchor(time.Second + time.Judge, Stand(other, !redFirst, near, true))
            };
            return RoutePlanner.Plan(from, 0.6, strikes, anchors);
        }
    }
}
