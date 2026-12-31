using System;
using System.Linq;

namespace Simulant.Content.M12S.Data
{
    /// <summary>技能線的種類，也是偽人重播的內容。</summary>
    internal enum LordLine
    {
        /// <summary>沒有線；二運會吃到一發大圈。</summary>
        None,
        /// <summary>連到首領本體：落火飛濺與炎波。</summary>
        Boss,
        /// <summary>扇形（附身）。</summary>
        Fan,
        /// <summary>大圈（魔力爆發）。</summary>
        Burst,
        /// <summary>四人分攤（重猛擊）。</summary>
        Slam
    }

    /// <summary>繁中服分支：第四層本體的隨機結果，開始時抽一次，整個流程共用。</summary>
    internal sealed class LordBranches
    {
        /// <summary>一運：打扇形的兩個分身在南北，否則在東西。</summary>
        internal bool ScourgeOnNorthSouth;
        /// <summary>一運：扇形往南北噴，否則往東西。和分身的位置無關，兩次相同〔cactbot〕。</summary>
        internal bool ScourgeVertical;
        /// <summary>一運：火分身在北（或西），暗分身在對面。</summary>
        internal bool FireFirst;
        /// <summary>一運第二次：內圈的火分身在東／南。</summary>
        internal bool FireEast, FireSouth;
        /// <summary>三次雙重飛踢第一刀之後左轉幾個 90°。</summary>
        internal int[] SobatTurn;
        /// <summary>二運：每個人的偽人在哪個方位，0 起依序是 A、1、B、2、C、3、D、4。</summary>
        internal int[] Double;
        /// <summary>二運：六個分身的線，從正北起順時針。</summary>
        internal LordLine[] Six;
        /// <summary>二運：六條分身的線與首領本體的線（最後一個）一開始連到誰。</summary>
        internal int[] SixHolder;
        internal bool WrathNear;
        /// <summary>三運：第一輪是 β（藍）的人，坦、補各一位與兩位輸出。</summary>
        internal bool[] Beta;
        /// <summary>三運：較近的一對球在東側、是綠與橘（否則藍與紫）。</summary>
        internal bool NearEast, NearGreen;
        /// <summary>三運：每側藍紫、綠橘各一對，兩顆對調位置。順序是西側藍紫、西側綠橘、東側藍紫、東側綠橘。</summary>
        internal bool[] SphereFlip;
        internal bool NetherNear;
        /// <summary>四運：每個人的偽人在哪個方位。</summary>
        internal int[] DreamDouble;
        /// <summary>四運：先出現的偽人在正點，否則在斜點。</summary>
        internal bool CardinalFirst;
        /// <summary>四運：北邊的分身打南北（上下刀），否則是南邊的分身。</summary>
        internal bool NorthCutsVertical;
        /// <summary>四運：正點的四個分身是攤，否則是大圈。</summary>
        internal bool CardinalSlam;
        internal int[] EightHolder;
        /// <summary>四運：塔的排列，true 是「西北土、東北風」。兩個平台相同〔cactbot〕。</summary>
        internal bool StoneNorthWest;
        /// <summary>四運：光點的是坦克與補師，否則是四位輸出。</summary>
        internal bool LightSupport;
        /// <summary>四運：被裂縫吸走的是打南北的分身。</summary>
        internal bool SwallowVertical;
        /// <summary>四運：剩下的扇形分身飛到東平台。</summary>
        internal bool CutterEast;

        internal static LordBranches Roll(Random random)
        {
            int[] Shuffle(int count) => Enumerable.Range(0, count).OrderBy(_ => random.Next()).ToArray();
            bool Coin() => random.Next(2) == 0;
            var beta = new bool[8];
            beta[random.Next(2)] = beta[2 + random.Next(2)] = true;
            foreach (var slot in Shuffle(4).Take(2))
                beta[4 + slot] = true;
            return new LordBranches
            {
                ScourgeOnNorthSouth = Coin(),
                ScourgeVertical = Coin(),
                FireFirst = Coin(),
                FireEast = Coin(),
                FireSouth = Coin(),
                SobatTurn = new[] { random.Next(4), random.Next(4), random.Next(4) },
                Double = Shuffle(8),
                Six = new[] { LordLine.Fan, LordLine.Fan, LordLine.Burst, LordLine.Burst, LordLine.Slam, LordLine.Slam }.OrderBy(_ => random.Next()).ToArray(),
                SixHolder = Shuffle(8).Take(7).ToArray(),
                WrathNear = Coin(),
                Beta = beta,
                NearEast = Coin(),
                NearGreen = Coin(),
                SphereFlip = new[] { Coin(), Coin(), Coin(), Coin() },
                NetherNear = Coin(),
                DreamDouble = Shuffle(8),
                CardinalFirst = Coin(),
                NorthCutsVertical = Coin(),
                CardinalSlam = Coin(),
                EightHolder = Shuffle(8),
                StoneNorthWest = Coin(),
                LightSupport = Coin(),
                SwallowVertical = Coin(),
                CutterEast = Coin()
            };
        }
    }
}
