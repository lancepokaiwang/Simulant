using System;
using System.Linq;

namespace Simulant.Content.M11S.Data
{
    internal enum WeaponKind { Axe, Scythe, Sword }

    /// <summary>繁中服分支：第三層的隨機結果，開始時抽一次，整個流程共用。</summary>
    internal sealed class M11SBranches
    {
        /// <summary>第一次鑄兵之令是不是斧。第二次一定相反〔cactbot〕〔攻略〕，三場〔FF Logs〕相符。</summary>
        internal bool FirstAxe;
        /// <summary>第一次彗星是不是分散。第二次一定相反〔cactbot〕〔攻略〕，三場〔FF Logs〕相符。</summary>
        internal bool FirstSpread;
        /// <summary>三組武器依衝刺順序的種類：兵武 1、兵武 2 各三把，極武六把（前三把與後三把各是一組）。</summary>
        internal WeaponKind[][] Weapons;
        /// <summary>三組武器依衝刺順序的位置。</summary>
        internal System.Numerics.Vector2[][] Positions;
        /// <summary>統治：落單的那道劍痕在哪一側，0 北、1 東、2 南、3 西。</summary>
        internal int LoneSlash;
        /// <summary>霸王颶風點名輸出，否則點名坦克與補師。</summary>
        internal bool HurricaneOnDps;
        /// <summary>兩次星軌鏈依爆炸順序的橫線（y）與豎線（x），值是 0～3，代表 85、95、105、115。三場六次都沒有重複，第二輪的交點都在內側四格〔FF Logs〕〔攻略〕。</summary>
        internal int[][] Rows, Columns;
        /// <summary>三輪奪命鏈的兩個魔法陣，0 北、1 東、2 南、3 西。</summary>
        internal int[][] Magnets;
        /// <summary>兩輪王者隕石的連線來源是不是型 1（西 85／115、東 95／105）。</summary>
        internal bool[] SourceOuterWest;
        /// <summary>第一輪直線打在西側平台的西半（同時打東側平台的西半）。第二輪一定相反〔cactbot〕，三場相符。</summary>
        internal bool RainWestFirst;
        /// <summary>登天碎地毀掉西側平台；安全角在北邊。</summary>
        internal bool DestroyWest, SafeNorth;
        /// <summary>遮天隕石落在東北與西南，否則西北與東南。</summary>
        internal bool MammothNorthEast;
        /// <summary>四座塔是不是單人塔，依東北、東南、西南、西北。</summary>
        internal bool[] SingleTower;
        internal bool FourWay;
        /// <summary>每座塔連到哪個魔法陣（0 北、1 東、2 南、3 西）。三場都不同，看不出規則〔FF Logs〕。</summary>
        internal int[] StretchMagnet;

        internal static M11SBranches Roll(Random random)
        {
            WeaponKind[] Set() => new[] { WeaponKind.Axe, WeaponKind.Scythe, WeaponKind.Sword }.OrderBy(_ => random.Next()).ToArray();
            int[] Shuffle() => new[] { 0, 1, 2, 3 }.OrderBy(_ => random.Next()).ToArray();
            // 第二個元素（第二輪）只會是 1 或 2。
            int[] Lines()
            {
                var lines = Shuffle();
                var inner = lines[0] == 1 || lines[0] == 2 ? 3 - lines[0] : 1 + random.Next(2);
                var at = Array.IndexOf(lines, inner);
                (lines[1], lines[at]) = (lines[at], lines[1]);
                return lines;
            }
            bool Coin() => random.Next(2) == 0;
            var singles = Shuffle().Take(2).ToArray();
            return new M11SBranches
            {
                FirstAxe = Coin(),
                FirstSpread = Coin(),
                Weapons = new[] { Set(), Set(), Set().Concat(Set()).ToArray() },
                // 第一組三場都從西南開始；第二組的起點與三角形朝向各場不同〔FF Logs〕。
                Positions = new[] { WeaponData.Triangle(0, false), WeaponData.Triangle(random.Next(3), Coin()), WeaponData.Ultimate },
                LoneSlash = random.Next(4),
                HurricaneOnDps = Coin(),
                Rows = new[] { Lines(), Lines() },
                Columns = new[] { Lines(), Lines() },
                Magnets = new[] { Shuffle().Take(2).ToArray(), Shuffle().Take(2).ToArray(), Shuffle().Take(2).ToArray() },
                SourceOuterWest = new[] { Coin(), Coin() },
                RainWestFirst = Coin(),
                DestroyWest = Coin(),
                SafeNorth = Coin(),
                MammothNorthEast = Coin(),
                SingleTower = Enumerable.Range(0, 4).Select(index => singles.Contains(index)).ToArray(),
                FourWay = Coin(),
                StretchMagnet = Shuffle()
            };
        }
    }
}
