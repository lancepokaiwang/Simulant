using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：鎖刃躍動（八連跳）。秒數以 43955／43958 起讀為零點〔FF Logs：9 場〕，站位照〔攻略〕的號碼表。
    /// 落點是半徑 6 的圓；落地後往起跳方向的左邊或右邊劈半場。
    /// </summary>
    internal static class ChaseData
    {
        internal const int Jumps = 8;
        internal const double FirstJump = 8.19, Interval = 3.07, CleaveCast = 1.03, CleaveHit = 2.0;
        internal const float LandingRadius = 6, StandDistance = 18;
        /// <summary>
        /// 被跳的人離起跳點太近時當場陣亡。9 場 72 跳裡 7.1、14.4、15.5 公尺的三次傷害都在 170 萬以上，24 公尺以上的都正常〔FF Logs〕；
        /// 界線取第一條連線變色的距離（21 公尺以下是一種、21.4 以上是另一種〔FF Logs〕），15.5～24 公尺之間沒有紀錄〔推論〕。
        /// </summary>
        internal const float SafeDistance = 21.3f;
        internal static double JumpAt(int index) => FirstJump + Interval * index;
        internal static uint Visual(bool clockwise) => clockwise ? 43955u : 43958u;
        internal static uint JumpAction(bool clockwise) => clockwise ? 43956u : 43959u;
        internal static uint CleaveAction(bool clockwise) => clockwise ? 43957u : 43960u;
        internal const double End = 32.4;

        /// <summary>第 index 跳（從 0 開始）落在八方的哪裡：順時針東、南、西、北，逆時針西、南、東、北。</summary>
        internal static int Site(int index, bool clockwise) => clockwise ? new[] { 2, 4, 6, 0 }[index % 4] : new[] { 6, 4, 2, 0 }[index % 4];
        internal static Vector2 Stand(int index, bool clockwise) => ArkveldArena.Edge(Site(index, clockwise), StandDistance);

        /// <summary>從 from 跳到 landing 之後劈的方向。</summary>
        internal static double CleaveHeading(Vector2 from, Vector2 landing, bool clockwise)
            => ArkveldArena.HeadingOf(from, landing) + (clockwise ? Math.PI / 2 : -Math.PI / 2);

        internal static Strike[] Strikes(bool clockwise)
        {
            var strikes = new List<Strike>();
            var from = ArkveldArena.Edge(0);
            for (var i = 0; i < Jumps; i++)
            {
                var landing = Stand(i, clockwise);
                strikes.Add(Strike.Circle("鎖刃躍動", JumpAction(clockwise), JumpAt(i), JumpAt(i), landing, LandingRadius));
                strikes.Add(Strike.Fan("鎖刃躍動的半場", CleaveAction(clockwise), JumpAt(i) + CleaveCast, JumpAt(i) + CleaveHit, landing, CleaveHeading(from, landing, clockwise), 60, 180));
                from = landing;
            }
            return strikes.ToArray();
        }

        // 還沒輪到、或已經跳完的人在中場的位置。
        private static Vector2 Middle(int index, bool clockwise) => ArkveldArena.Edge(Site(index, clockwise), index < 4 ? 3 : 1.2f);

        /// <summary>第 index 號的路線：1～3 號先到外圈，4 號在 A 內側等第 1 劈，5～8 號等第 2～5 劈完補位；被跳到後立刻回中場。</summary>
        internal static Step[] Route(int index, bool clockwise)
        {
            var steps = new List<Step>();
            var stand = Stand(index, clockwise);
            if (index < 3)
                steps.Add(new Step(0.8, JumpAt(0) - 1.5, stand));
            else
            {
                steps.Add(new Step(0.8, JumpAt(0) - 1.5, index == 3 ? ArkveldArena.Edge(0, 9) : Middle(index, clockwise)));
                steps.Add(new Step(JumpAt(index - 3) + CleaveHit + 0.1, JumpAt(index) - 1.0, stand));
            }
            steps.Add(new Step(JumpAt(index) + 0.1, JumpAt(index) + CleaveHit - 0.8, ArkveldArena.Center + (stand - ArkveldArena.Center) * 0.62f));
            steps.Add(new Step(JumpAt(index) + CleaveHit + 0.1, JumpAt(index) + CleaveHit + 2.2, Middle(index, clockwise)));
            return steps.ToArray();
        }
    }
}
