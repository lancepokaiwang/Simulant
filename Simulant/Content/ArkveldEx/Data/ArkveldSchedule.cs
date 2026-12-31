using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>可以單獨練習、也可以當作起點的段落，前四段是前半場（到護龍亂擊為止）。</summary>
    internal enum ArkveldSection
    {
        Opening, Siege, Rush, CenterWave, Chase, Weal, Cross, LateRush, SideWave, LateSiege, Final
    }

    /// <summary>
    /// 繁中服分支：極 護鎖刃龍狩獵戰的時間表，單位是秒，以開怪為零點。取自〔FF Logs〕9 場公開戰報（5 場擊殺、4 場打到狂暴）的中位數，
    /// 首領的時間軸固定，同一招在各場之間的差距越後面越大：三次迴旋鎖刃（109、427、627 秒）分別相差 0.5、0.8、1.0 秒。
    /// </summary>
    internal static class ArkveldSchedule
    {
        // 段落的零點，第一段是開怪，其他各段在第一個動作前 0.2 秒左右〔自訂〕。
        internal static readonly double[] SectionStarts = { 0, 22.4, 82.9, 158.9, 229.9, 287.9, 363.9, 400.7, 475.2, 543.5, 601.0 };
        internal const double FrontHalfEnd = 229.9;
        internal const double BattleEnd = 706;

        internal static double StartOf(ArkveldSection section) => SectionStarts[(int)section];
        internal static double EndOf(ArkveldSection section)
            => (int)section + 1 < SectionStarts.Length ? SectionStarts[(int)section + 1] : BattleEnd;
        /// <summary>護龍亂擊之後：全員有護龍威壓、天空變色、雙敲與迴旋等招式變快。</summary>
        internal static bool IsLate(ArkveldSection section) => section >= ArkveldSection.Chase;

        // ── 各招起讀的時間 ──
        internal static readonly double[] Roars = { 0.89, 68.33, 144.33, 232.76, 274.32, 355.32, 386.19, 460.66, 586.50, 660.89, 677.80 };
        /// <summary>護龍亂擊後的第一次咆哮用另一個編號。</summary>
        internal const double FirstLateRoar = 232.76;
        internal const double RoarHit = 4.98;
        /// <summary>雙敲，順序和 <see cref="ArkveldRolls.Blows"/> 相同。</summary>
        internal static readonly double[] Blows = { 9.65, 55.41, 131.42, 374.31, 448.76, 525.60, 574.61, 649.00 };
        internal const double Siege = 25.87, LateSiege = 547.06;
        internal static readonly double[] Rushes = { 85.46, 403.26, 603.61 };
        internal static readonly double[] Spins = { 103.21, 421.69, 621.89 };
        internal static readonly double[] Tails = { 113.38, 430.86, 631.09 };
        internal static readonly double[] Charges = { 120.22, 436.60, 513.39, 636.86 };
        internal static readonly double[] Towers = { 163.99, 292.94, 480.39 };
        internal const double CenterWave = 177.15, SideWave = 493.56;
        internal const double Fury = 211.49, FuryReposition = 224.5;
        internal const double Chase = 241.48, Weal = 308.41, Cross = 366.44;
        internal const double LastWave = 686.54, Enrage = 690.66;

        // 護龍亂擊（與狂暴）起讀後的判定。
        internal const double FuryVisual = 4.99, FuryFirst = 6.99, FurySecond = 7.79, FuryThird = 10.15, EnrageThird = 10.2;
        /// <summary>護龍威壓附加的時間，相對於護龍亂擊起讀。</summary>
        internal const double PressureDelay = 10.9;

        /// <summary>首領跳到場邊（45175，數字是八方的哪裡）或回到場中（43827，−1）。八方隨機的另外由段落決定。</summary>
        internal static readonly (double At, int Site)[] Leaps =
        {
            (22.58, 4), (83.14, 0), (159.10, -1), (230.41, 0), (288.12, -1), (306.05, 0), (400.95, 0), (475.44, -1), (676.41, -1)
        };
        internal const double CrossLeap = 364.12, LateSiegeLeap = 543.77, FinalLeap = 601.28;

        /// <summary>
        /// 首領身上只有外觀的狀態〔FF Logs〕：2193 是護龍之力，參數決定樣子；開炮時換成 2056。
        /// </summary>
        internal static readonly (double At, int Boss, ushort Status, ushort? Param)[] Auras = BuildAuras();

        private static (double, int, ushort, ushort?)[] BuildAuras()
        {
            var steady = new (double, int, ushort, ushort?)[] { (178.70, 0, 2193, 956), (226.10, 0, 2193, null), (238.45, 0, 2193, 968) };
            var shots = Enumerable.Range(0, WealData.Shots).SelectMany(shot =>
            {
                double on = Weal + WealData.FirstHit(shot) - 0.03, off = on + 6.88;
                return new (double, int, ushort, ushort?)[] { (on, 0, 2193, null), (on, 0, 2056, 930), (off, 0, 2056, null), (off, 0, 2193, 968) };
            });
            return steady.Concat(shots).ToArray();
        }

        internal const uint AutoAction = 43342;
        private static readonly double[] Autos =
        {
            77.0, 80.0, 152.8, 155.9, 158.8, 230.2, 282.8, 285.9, 349.3, 352.3, 355.3, 363.3, 395.0, 398.0, 469.4, 472.4,
            502.0, 505.05, 508.1, 511.1, 541.6, 595.2, 598.2, 669.5, 672.5, 675.5
        };
        internal static double[] AutosBetween(double from, double to) => Autos.Where(at => at >= from && at < to).ToArray();

        internal static bool Contains(ArkveldSection section, double at) => at >= StartOf(section) && at < EndOf(section);
    }

    /// <summary>整場共用的隨機結果，有些由前面的段落決定。</summary>
    internal sealed class ArkveldRolls
    {
        private readonly Random _random;
        internal ArkveldRolls(Random random) => _random = random;

        private readonly bool?[] _blows = new bool?[8];
        /// <summary>
        /// 第 index 次雙敲是不是先打左側。第 2 次和第 1 次相反、第 3 次獨立；護龍亂擊後第 2 次和第 1 次相反、第 3 次和第 1 次相同、
        /// 第 4 次相反、第 5 次獨立〔FF Logs：9 場都符合〕。前面的段落沒有執行時重新抽。
        /// </summary>
        internal bool Blow(int index, int choice)
        {
            bool rolled;
            if ((index == 1 || index == 4) && _blows[index - 1] is bool before)
                rolled = !before;
            else if ((index == 5 || index == 6) && _blows[3] is bool first)
                rolled = index == 5 ? first : !first;
            else if (index == 5 && _blows[4] is bool second)
                rolled = !second;
            else if (index == 6 && _blows[5] is bool third)
                rolled = !third;
            else if (index == 6 && _blows[4] is bool same)
                rolled = same;
            // 護龍亂擊後的第一次，9 場裡 8 場先打左側〔FF Logs〕。
            else if (index == 3)
                rolled = choice > 0 ? choice == 1 : _random.Next(9) < 8;
            else
                rolled = choice > 0 ? choice == 1 : _random.Next(2) == 0;
            _blows[index] = rolled;
            return rolled;
        }

        /// <summary>最後一次兩色突進的起點，八方隨機；最後的三連突進從正對面開始〔FF Logs：9 場〕。</summary>
        internal int? LateSiegeStart { get; set; }
        internal bool? DiagonalCross { get; set; }
    }
}
