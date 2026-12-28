using System;
using System.Linq;

namespace Simulant.Content.M12S.Data
{
    /// <summary>致命災變的一顆球。</summary>
    internal struct MortalOrb
    {
        internal int Round;
        internal bool West, Purple;
        /// <summary>同一輪同一側有兩顆時的第二顆，打第二近的人。</summary>
        internal bool Second;
    }

    /// <summary>繁中服分支：第四層門神的隨機結果，開始時抽一次，整個流程共用。</summary>
    internal sealed class DoorBranches
    {
        /// <summary>兩次致命災變的八顆球，依判定順序。</summary>
        internal MortalOrb[][] Orbs;

        /// <summary>早期：每個人的觸手方向，0 前、1 右、2 後、3 左，各兩人〔FF Logs〕。</summary>
        internal int[] Tentacle;
        /// <summary>早期：坦克與補師四人是分散組，否則是四位輸出。</summary>
        internal bool EarlySpreadSupport;
        /// <summary>早期：分攤點在另一組的第幾人。</summary>
        internal int EarlyStack;
        internal bool EarlyWestSafe;
        internal int EarlyFlesh;

        /// <summary>中期：坦克與補師四人是 α，否則是四位輸出。</summary>
        internal bool AlphaSupport;
        /// <summary>中期：兩組的順位（1～4），同號的 α 與 β 是一對。</summary>
        internal int[] SupportOrder, DpsOrder;
        internal int TowerType;
        /// <summary>中期：蛇圈一開始的缺口，0 南、1 東、2 北、3 西。每次蛻鱗逆時針轉 90°，也就是加一。</summary>
        internal int StartGap;

        /// <summary>晚期：安全的是正點平台（之後變成十字場地），否則是斜點平台（X 場地）。</summary>
        internal bool CardinalSafe;
        /// <summary>晚期：觸手的方位，0 北、1 東、2 南、3 西；坦補與輸出各自四個方位都有一人〔FF Logs〕。</summary>
        internal int[] SupportSide, DpsSide;

        /// <summary>末期：坦克與補師四人是致死細胞，否則是四位輸出。</summary>
        internal bool RottingSupport;
        internal bool FinalWestSafe;
        internal int FinalFlesh;
        /// <summary>末期：第 i 位坦補連到第幾位輸出。</summary>
        internal int[] FinalPair;

        /// <summary>喋血三輪：坦克與補師四人分散。</summary>
        internal bool[] SlaughterSpreadSupport;
        /// <summary>喋血三輪：隨機的肉塊在東邊，分散組去西北。</summary>
        internal bool[] SlaughterFleshEast;
        /// <summary>喋血三輪：擊退型，否則是蛇頭吐息。</summary>
        internal bool[] SlaughterKnock;
        /// <summary>喋血三輪：先打西邊（擊退型是先從西北推）。</summary>
        internal bool[] SlaughterWestFirst;

        internal static DoorBranches Roll(Random random)
        {
            int[] Shuffle(int count) => Enumerable.Range(0, count).OrderBy(_ => random.Next()).ToArray();
            bool Coin() => random.Next(2) == 0;
            bool[] Coins() => new[] { Coin(), Coin(), Coin() };
            return new DoorBranches
            {
                Orbs = new[] { RollOrbs(random), RollOrbs(random) },
                Tentacle = Shuffle(8).Select(value => value / 2).ToArray(),
                EarlySpreadSupport = Coin(),
                EarlyStack = random.Next(4),
                EarlyWestSafe = Coin(),
                EarlyFlesh = random.Next(2),
                AlphaSupport = Coin(),
                SupportOrder = Shuffle(4).Select(value => value + 1).ToArray(),
                DpsOrder = Shuffle(4).Select(value => value + 1).ToArray(),
                TowerType = random.Next(4),
                StartGap = random.Next(4),
                CardinalSafe = Coin(),
                SupportSide = Shuffle(4),
                DpsSide = Shuffle(4),
                RottingSupport = Coin(),
                FinalWestSafe = Coin(),
                FinalFlesh = random.Next(2),
                FinalPair = Shuffle(4),
                SlaughterSpreadSupport = Coins(),
                SlaughterFleshEast = Coins(),
                SlaughterKnock = Coins(),
                SlaughterWestFirst = Coins()
            };
        }

        // 每輪兩顆、兩側各四顆；多半是東西各一，偶爾有一輪兩顆都在西邊、另一輪都在東邊〔FF Logs〕三場六次有三次。
        // 兩顆紫球一定同側，在該側的第幾顆不固定〔FF Logs〕。
        internal static MortalOrb[] RollOrbs(Random random)
        {
            var west = new[] { 1, 1, 1, 1 };
            if (random.Next(2) == 0)
            {
                var pair = Enumerable.Range(0, 4).OrderBy(_ => random.Next()).Take(2).ToArray();
                west[pair[0]] = 2;
                west[pair[1]] = 0;
            }
            var purpleWest = random.Next(2) == 0;
            var purple = Enumerable.Range(0, 4).OrderBy(_ => random.Next()).Take(2).ToArray();
            var count = new int[2];
            var orbs = new MortalOrb[8];
            for (var round = 0; round < 4; round++)
                for (var i = 0; i < 2; i++)
                {
                    var isWest = i < west[round];
                    var order = count[isWest ? 0 : 1]++;
                    orbs[round * 2 + i] = new MortalOrb
                    {
                        Round = round,
                        West = isWest,
                        Purple = isWest == purpleWest && purple.Contains(order),
                        Second = i == 1 && west[round] != 1
                    };
                }
            return orbs;
        }
    }
}
