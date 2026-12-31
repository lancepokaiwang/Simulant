using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：三發龍閃炮。秒數以 43936 起讀為零點〔FF Logs：9 場〕，範圍〔BossMod〕。首領在北邊。
    /// 每一炮先朝被點名的人打一道，之後 8 道追著他轉，每道最多轉 11.55 度：27 次裡 25 次和這個規則相符，
    /// 另外 2 次被點名的人座標停住不動，光束改追別人〔FF Logs〕。
    /// </summary>
    internal static class WealData
    {
        internal const int Shots = 3, Repeats = 8;
        internal static readonly double[] Marks = { -0.09, 9.44, 18.93 }, Casts = { 8.02, 17.55, 27.04 };
        internal const double FirstSeconds = 1.96, RepeatDelay = 0.98, RepeatInterval = 0.715, AimLag = 0.6;
        internal const double Turn = 11.55 * Math.PI / 180;
        internal const float Length = 60, Width = 6;
        internal const string Name = "龍閃炮";
        /// <summary>首領擺出與收起開炮姿勢，相對於每一炮第一道判定。</summary>
        internal const double PoseBefore = 1.24, PoseAfter = 5.63;
        internal const double StackCast = 17.01, StackHit = 24.99, SpreadCast = 31.54, SpreadHit = 39.51, End = 40.5;
        internal const float StackRadius = 6, SpreadRadius = 6;

        internal static double FirstHit(int shot) => Casts[shot] + FirstSeconds;
        /// <summary>第 index 道（0 是第一道）判定的時間。</summary>
        internal static double HitAt(int shot, int index) => index == 0 ? FirstHit(shot) : FirstHit(shot) + RepeatDelay + (index - 1) * RepeatInterval;

        internal static Vector2 Boss => ArkveldArena.Edge(0);
        internal static double NextHeading(double heading, Vector2 boss, Vector2 target)
        {
            var turn = ArkveldArena.Turn(heading, ArkveldArena.HeadingOf(boss, target));
            return heading + Math.Max(-Turn, Math.Min(Turn, turn));
        }

        // 面向首領（朝北）時的左右：左是西、右是東〔攻略站位圖量出，誤差約 1 公尺〕；Around 是繞開光束時經過的點〔自訂〕。
        // 第一發要走近一點的 Near：光束掃到 (102, 90) 的大結晶後，它在起讀後約 13.55 秒爆炸（半徑 12 公尺），繞遠路會來不及。
        private static readonly Vector2 Right = new Vector2(109.1f, 84.2f), Left = new Vector2(90.4f, 84), Far = new Vector2(115.8f, 90.5f), Around = new Vector2(98, 100), Near = new Vector2(99, 93);
        // 最後八散〔攻略站位圖量出，誤差約 1 公尺〕：MT 靠首領、ST 在其後、D1 D2 分左右、H1 H2 再後，D3 D4 往左側空間。照槽位順序。
        private static readonly Vector2[] Spreads =
        {
            new Vector2(99, 81.5f), new Vector2(99.4f, 88.9f), new Vector2(89.5f, 92.6f), new Vector2(109.4f, 90.8f),
            new Vector2(91, 84), new Vector2(106.8f, 83.3f), new Vector2(82.2f, 98.6f), new Vector2(92, 102.3f)
        };

        internal static Vector2 Stack(int slot) => SiegeData.NearGroup(slot) ? Right : Far;
        internal static Vector2 Spread(int slot) => Spreads[slot];

        internal static Step[] Route(int slot, int firstTarget)
        {
            var steps = new List<Step> { new Step(0.8, Casts[0] - 1, slot == firstTarget ? Right : Left) };
            if (slot == firstTarget)
                Cross(0, Casts[0] + 4.5, Left, Near);
            Cross(1, StackHit - 1.2, Stack(slot), Around);
            // 第三炮：等線定住、分攤也判定完，全員回左邊；炮掃完再散開。
            Cross(2, Casts[2] + 6.5, Left, Around);
            steps.Add(new Step(HitAt(2, Repeats) + 0.1, SpreadHit - 0.95, Spread(slot)));
            return steps.ToArray();

            // 先往首領的反方向繞出光束，再到對面；直接橫越會沿著光束跑。
            void Cross(int shot, double arrive, Vector2 goal, Vector2 via)
            {
                var leave = Casts[shot] + 0.12;
                var turn = leave + Vector2.Distance(steps[steps.Count - 1].Spot, via) / RoutePlanner.Speed;
                steps.Add(new Step(leave, turn, via));
                steps.Add(new Step(turn, arrive, goal));
            }
        }

        /// <summary>照路線走的話，每一道打向哪裡。</summary>
        internal static Strike[] Strikes(int[] targets, Func<int, double, Vector2> position)
        {
            var strikes = new List<Strike>();
            for (var shot = 0; shot < Shots; shot++)
            {
                var heading = ArkveldArena.HeadingOf(Boss, position(targets[shot], Casts[shot]));
                for (var index = 0; index <= Repeats; index++)
                {
                    var at = HitAt(shot, index);
                    if (index > 0)
                        heading = NextHeading(heading, Boss, position(targets[shot], at - AimLag));
                    strikes.Add(Strike.Rect(Name, index == 0 ? 43937u : 43938u, index == 0 ? Casts[shot] : at - 0.49, at, Boss, heading, Length, Width));
                }
            }
            return strikes.ToArray();
        }
    }
}
