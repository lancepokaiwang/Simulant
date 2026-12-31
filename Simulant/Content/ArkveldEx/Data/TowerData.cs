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

        // 三圈的順序〔攻略 9:19 的圖〕：近戰內、外、內，遠程（含補師）內、外、邊緣。第二圈放在自己的塔旁邊的空隙，不壓在塔上。
        // 南北型的 MT、D1、ST、D3 從圖上量出，誤差約 1 公尺；其他人照同樣的規則換算〔推論〕。照槽位順序。
        private static readonly Vector2[][] Gaps =
        {
            new[] { new Vector2(96, 92.5f), new Vector2(93.5f, 106.5f), new Vector2(96, 92.5f), new Vector2(113, 103.5f), new Vector2(93.5f, 106.5f), new Vector2(101.8f, 107.5f), new Vector2(96, 92.5f), new Vector2(109, 91.5f) },
            new[] { new Vector2(93.5f, 93.5f), new Vector2(107.5f, 96), new Vector2(86.8f, 102.3f), new Vector2(108.5f, 109), new Vector2(96, 111.8f), new Vector2(108.5f, 109), new Vector2(102, 91), new Vector2(107.5f, 96) }
        };

        // 遠程的第三圈：H1、H2、D3、D4。
        private static readonly Vector2[][] Outside =
        {
            new[] { new Vector2(91.5f, 84), new Vector2(117.5f, 95.5f), new Vector2(91.5f, 84), new Vector2(117.5f, 95.5f) },
            new[] { new Vector2(84.5f, 109), new Vector2(114.8f, 110.3f), new Vector2(102.5f, 83), new Vector2(117, 94) }
        };

        /// <summary>遠程：補師與 D3、D4。</summary>
        internal static bool Ranged(int slot) => slot == 2 || slot == 3 || slot >= 6;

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
            => round == 0 || round == 2 && !Ranged(slot) ? ArkveldArena.Center : round == 1 ? Gaps[pattern][slot] : Outside[pattern][slot < 4 ? slot - 2 : slot - 4];

        /// <summary>近戰從中央往自己的塔走，第二圈爆炸時會不會還在別人的圈旁邊。</summary>
        private static bool PassesGap(int pattern, int slot)
        {
            var way = Vector2.Normalize(Final(pattern, slot) - ArkveldArena.Center);
            return Gaps[pattern].Any(gap => new[] { 1f, 2, 3, 4 }.Any(walked => Vector2.Distance(ArkveldArena.Center + way * walked, gap) < PuddleRadius + 0.7f));
        }

        internal static Step[] Route(int pattern, int slot)
        {
            bool healer = slot == 2 || slot == 3, wait = !Ranged(slot) && PassesGap(pattern, slot);
            var far = Vector2.Distance(Gaps[pattern][slot], ArkveldArena.Center) > 11;
            var secondGone = PuddleCasts[1] + PuddleSeconds + 0.1;
            return new[]
            {
                new Step(0.5, PuddleCasts[0] - 0.4, Bait(pattern, slot, 0)),
                new Step(PuddleCasts[0] + 0.08, PuddleCasts[1] - 0.3, Bait(pattern, slot, 1)),
                // 近戰要等中央的第一圈爆完再回去；第二圈離中央遠、走過去要更久的人可以先出發。
                new Step(PuddleCasts[1] + (Ranged(slot) || far ? 0.08 : 0.55), PuddleCasts[2] - 0.2, Bait(pattern, slot, 2)),
                // 塔旁邊有第二圈的人，要等它爆完才走。補師去待命的路上會穿過大塔，判定前一定要離開塔，所以期限也在判定前；趕不上時隊員會衝刺。
                new Step(Ranged(slot) || wait ? secondGone : PuddleCasts[2] + 0.08, Judge - (healer ? 0.3 : wait ? 0.35 : 0.6), Final(pattern, slot))
            };
        }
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
