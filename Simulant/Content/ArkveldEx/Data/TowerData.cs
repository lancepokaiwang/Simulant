using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：護龍共振（六座塔、三輪黃圈）與塔留下的結晶。秒數以 43919 起讀為零點。
    /// 塔的位置與時間〔FF Logs：9 場〕，分工〔攻略：站位總結 0:28〕。
    /// </summary>
    internal static class TowerData
    {
        /// <summary>大塔偏南北（攻略的沙色圖）與偏東西（暗色圖）。第二輪固定南北、第三輪固定東西，第一輪隨機〔FF Logs：9 場〕。</summary>
        internal const int NorthSouth = 0, EastWest = 1;

        internal struct Tower
        {
            internal Vector2 Position;
            internal bool Big;
            /// <summary>負責踩的人。</summary>
            internal int Slot;
        }

        private static readonly Tower[][] Sets =
        {
            new[] { Small(90, 92, 6), Small(88, 104, 4), Small(108, 108, 5), Small(110, 98, 7), Large(96, 112, 1), Large(102, 90, 0) },
            new[] { Small(92, 106, 4), Small(96, 88, 6), Small(102, 110, 5), Small(108, 90, 7), Large(88, 96, 0), Large(110, 102, 1) }
        };

        private static Tower Small(float x, float y, int slot) => new Tower { Position = new Vector2(x, y), Slot = slot };
        private static Tower Large(float x, float y, int slot) => new Tower { Position = new Vector2(x, y), Slot = slot, Big = true };

        internal static Tower[] Towers(int pattern) => Sets[pattern];
        internal static float Radius(bool big) => big ? 4 : 2;
        internal static uint Action(bool big) => big ? 43921u : 43920u;
        /// <summary>大塔踩不到兩位坦克以外的人：非坦克受到最大血量 2.3 倍的傷害〔FF Logs〕。</summary>
        internal const uint Missed = 43922;

        internal static readonly double[] PuddleCasts = { 3.02, 5.56, 8.05 };
        internal const double PuddleSeconds = 2.99, Judge = 10.99, MissedAt = 12.10;
        internal const float PuddleRadius = 6;

        // 補師預設不踩，西邊 H1、東邊 H2 待命；兩種塔的位置都相同〔攻略站位圖量出，誤差約 1 公尺〕。
        private static readonly Vector2[] Standby = { new Vector2(83.2f, 95.5f), new Vector2(118, 104.3f) };

        // 第三圈：近戰回中央，遠程往外〔攻略〕。
        private static readonly Vector2[][] Outside =
        {
            new[] { new Vector2(95, 83.5f), new Vector2(113, 88) },
            new[] { new Vector2(87.5f, 87.5f), new Vector2(117, 94) }
        };

        internal static Vector2 Final(int pattern, int slot)
            => slot == 2 || slot == 3 ? Standby[slot - 2] : Sets[pattern].First(tower => tower.Slot == slot).Position;

        /// <summary>踩塔：站在塔裡任何地方都算，黃圈只蓋到一半時可以站另一半。</summary>
        internal static Goal Soak(Tower tower) => new Goal(Judge - 0.35, Judge, tower.Position, Radius(tower.Big) - 0.6f, must: true);

        /// <summary>這個人要踩的塔；補師待命，不踩塔。</summary>
        internal static Goal? Soak(int pattern, int slot) => slot == 2 || slot == 3 ? (Goal?)null : Soak(Sets[pattern].First(tower => tower.Slot == slot));

        /// <summary>坦克以外的人不能站進大塔。</summary>
        internal static IEnumerable<Strike> Avoid(int pattern, int slot)
            => Sets[pattern].Where(tower => tower.Big && slot > 1).Select(tower => Strike.Circle("大塔", Action(true), 0, Judge, tower.Position, Radius(true)));

        /// <summary>因為別人放錯黃圈而改道時，自己的第二圈不要放在大家放第三圈的中央，第三圈不要放在塔上與補師待命的地方。</summary>
        internal static (double At, Vector2 Spot, float Distance)[] Keep(int pattern)
            => Enumerable.Range(0, 8).Select(slot => (PuddleCasts[2], Final(pattern, slot), PuddleRadius + 0.6f))
                .Concat(new[] { (PuddleCasts[1], ArkveldArena.Center, PuddleRadius + 2.8f) }).ToArray();

        /// <summary>
        /// 小塔沒有人時由哪位補師補：西邊 H1、東邊 H2〔攻略〕；那一位也倒下時換另一位〔推論〕。沒有人可以補時傳回 -1。
        /// </summary>
        internal static int Substitute(Vector2 tower, Func<int, bool> free)
        {
            var near = tower.X < ArkveldArena.Center.X ? 2 : 3;
            return free(near) ? near : free(5 - near) ? 5 - near : -1;
        }

        internal static Vector2 Bait(int pattern, int slot, int round)
            => round == 0 ? ArkveldArena.Center : round == 1 ? Within(Final(pattern, slot), 12.6f) : slot >= 6 ? Outside[pattern][slot - 6] : ArkveldArena.Center;

        /// <summary>第一圈到第二圈之間只有 2.5 秒，太遠的地方先走到一半。</summary>
        private static Vector2 Within(Vector2 spot, float distance)
        {
            var offset = spot - ArkveldArena.Center;
            return offset.Length() <= distance ? spot : ArkveldArena.Center + offset * (distance / offset.Length());
        }

        internal static Step[] Route(int pattern, int slot) => new[]
        {
            new Step(0.5, PuddleCasts[0] - 0.4, Bait(pattern, slot, 0)),
            new Step(PuddleCasts[0] + 0.08, PuddleCasts[1] - 0.3, Bait(pattern, slot, 1)),
            new Step(PuddleCasts[1] + 0.08, PuddleCasts[2] - 0.2, Bait(pattern, slot, 2)),
            // 補師去待命的路上會穿過大塔，判定前一定要離開塔，所以期限也在判定前；趕不上時隊員會衝刺。
            // 遠程要等自己塔上的第二圈爆完才能進去。
            new Step(slot >= 6 ? PuddleCasts[1] + PuddleSeconds + 0.1 : PuddleCasts[2] + 0.08, slot == 2 || slot == 3 ? Judge - 0.3 : Judge - 0.6, Final(pattern, slot))
        };
    }

    /// <summary>
    /// 塔留下的結晶。被波狀龍閃的圓或龍閃炮碰到就起讀，0.98 秒後爆炸；爆炸範圍碰到別的結晶也會引爆。
    /// 9 場三輪共 162 顆，159 顆引爆的時間和這個模型相差 0.35 秒以內〔FF Logs〕。
    /// </summary>
    internal static class CrystalData
    {
        internal const float SmallRadius = 6, BigRadius = 12;
        /// <summary>結晶本身的大小：範圍邊緣離它 1 公尺以內就算碰到。</summary>
        internal const float Touch = 1.0f;
        internal const double CircleDelay = 0.62, LaserDelay = 0.18, ChainDelay = 0.18, Boom = 0.98;
        internal const double VisualSeconds = 0.5;
        internal const string Name = "結晶爆炸";
        internal static uint Visual(bool big) => big ? 43925u : 43924u;
        internal static uint Action(bool big) => big ? 44810u : 44809u;

        /// <summary>每顆結晶起讀的時間，沒有被碰到的是無限大。順序和 <see cref="TowerData.Towers"/> 相同。</summary>
        internal static double[] Ignitions(int pattern, IEnumerable<Strike> strikes, double delay = CircleDelay)
        {
            var towers = TowerData.Towers(pattern);
            var start = towers.Select(tower => strikes.Where(strike => strike.Hits(tower.Position, Touch)).Select(strike => strike.At + delay).DefaultIfEmpty(double.PositiveInfinity).Min()).ToArray();
            var done = new bool[towers.Length];
            for (var step = 0; step < towers.Length; step++)
            {
                var next = Enumerable.Range(0, towers.Length).Where(i => !done[i]).OrderBy(i => start[i]).First();
                if (double.IsInfinity(start[next]))
                    break;
                done[next] = true;
                for (var i = 0; i < towers.Length; i++)
                    if (!done[i] && Reaches(towers[next], towers[i].Position))
                        start[i] = Math.Min(start[i], start[next] + Boom + ChainDelay);
            }
            return start;
        }

        internal static bool Reaches(TowerData.Tower from, Vector2 crystal) => Vector2.Distance(from.Position, crystal) <= Radius(from.Big) + Touch;
        internal static float Radius(bool big) => big ? BigRadius : SmallRadius;

        internal static Strike[] Explosions(int pattern, IEnumerable<Strike> strikes, double delay = CircleDelay)
        {
            var towers = TowerData.Towers(pattern);
            return Ignitions(pattern, strikes, delay).Select((at, i) => (at, Tower: towers[i])).Where(item => !double.IsInfinity(item.at))
                .Select(item => Strike.Circle(Name, Action(item.Tower.Big), item.at, item.at + Boom, item.Tower.Position, Radius(item.Tower.Big))).ToArray();
        }
    }
}
