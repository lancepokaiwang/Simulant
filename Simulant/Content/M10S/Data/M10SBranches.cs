using System;

namespace Simulant.Content.M10S.Data
{
    /// <summary>驚濤駭浪推進的方向。</summary>
    internal enum WaveDirection { East, West, South, North }

    /// <summary>
    /// 繁中服分支：第二層每一輪隨機決定的部分。〔FF Logs〕四場看到的組合都抽得到；
    /// 四場沒有同時出現的組合（例如第一次的浪在中間那一道）標在各自的註解。
    /// </summary>
    internal sealed class M10SBranches
    {
        /// <summary>乘浪之後是分散（true）或分攤：118、281、305 秒三次隨機；450 秒四場都是分攤。</summary>
        internal readonly bool[] Spread = new bool[4];
        /// <summary>旋水是雙重（true）或反向：126、259、431、545 秒四次都隨機。</summary>
        internal readonly bool[] DoubleDip = new bool[4];
        internal readonly WaveDirection[] Waves = new WaveDirection[3];
        /// <summary>三次乘浪那一道的中心離場地中線多遠。</summary>
        internal readonly int[] Lanes = new int[3];
        /// <summary>火蛇／水蛇點離首領最近（true）或最遠的四人。四場裡三場最近、一場最遠。</summary>
        internal bool SnakingNearest;
        /// <summary>第二次火蛇／水蛇時兩組互換顏色。四場裡一場換、三場不換。</summary>
        internal bool SnakingSwapped;
        /// <summary>火蛇／水蛇那一段，深藍引旋水時在西側偏北（true）或偏南。四場裡一場北、三場南，和浪的方向無關。</summary>
        internal bool SpinNorth;

        /// <summary>
        /// 每次乘浪會出現的那一道。第一次四場只看到兩側，第二次只看到西側與中間，第三次三道都看到。
        /// 沒看到的不代表不會出現，先照看到的抽，標為〔推論〕。
        /// </summary>
        internal static readonly int[][] ObservedLanes = { new[] { -15, 15 }, new[] { -15, 0 }, new[] { -15, 0, 15 } };

        /// <summary>兩次狂浪騰空的內容。</summary>
        internal InsaneAirData.Pattern InsaneAir1, InsaneAir2;

        /// <summary>兩次狂浪騰空的滑板軌跡用哪一種曲線。場地檔案每種折返各有兩條，選法是〔推論〕：隨機。</summary>
        internal readonly bool[] OtherTrack = new bool[2];

        internal static M10SBranches Roll(Random random)
        {
            var result = new M10SBranches();
            for (var i = 0; i < 4; i++)
            {
                result.Spread[i] = i < 3 && random.Next(2) == 0;
                result.DoubleDip[i] = random.Next(2) == 0;
            }
            for (var i = 0; i < 3; i++)
            {
                // 推進的方向：前兩次往南或往北，場地分割時往東或往西〔FF Logs〕（由隊員被推動的方向確認）。
                var forward = random.Next(2) == 0;
                result.Waves[i] = i < 2 ? (forward ? WaveDirection.South : WaveDirection.North) : forward ? WaveDirection.East : WaveDirection.West;
                result.Lanes[i] = ObservedLanes[i][random.Next(ObservedLanes[i].Length)];
            }
            result.SnakingNearest = random.Next(2) == 0;
            result.SnakingSwapped = random.Next(2) == 0;
            result.SpinNorth = random.Next(2) == 0;
            result.InsaneAir1 = InsaneAirData.First[random.Next(InsaneAirData.First.Length)];
            result.InsaneAir2 = InsaneAirData.Second[random.Next(InsaneAirData.Second.Length)];
            for (var i = 0; i < 2; i++)
                result.OtherTrack[i] = random.Next(2) == 0;
            return result;
        }
    }
}
