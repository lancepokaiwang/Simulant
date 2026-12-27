using System;
using System.Linq;

namespace Simulant.Content.M9S.Data
{
    /// <summary>前半場可以單獨練習、也可以當作起點的段落。</summary>
    internal enum M9SSection
    {
        Opening, FirstBats, Coffin, MassSlaughter, AetherDrain, SecondBats
    }

    /// <summary>
    /// 繁中服分支：第一層的時間表，單位是秒，以開怪為零點。取自〔FF Logs〕一場擊殺紀錄；
    /// 首領的技能時間固定，只有棺材機被打倒的時間依輸出而定（這裡用該場的 115.7 秒）。
    /// </summary>
    internal static class M9SSchedule
    {
        // 段落的零點，第一段是開怪，其他各段在第一個動作之前留一點時間〔自訂〕。
        internal static readonly double[] SectionStarts = { 0, 25.6, 54.2, 145.5, 178.0, 226.12 };
        internal const double FrontHalfEnd = 277;

        internal static double StartOf(M9SSection section) => SectionStarts[(int)section];
        internal static double EndOf(M9SSection section)
            => (int)section + 1 < SectionStarts.Length ? SectionStarts[(int)section + 1] : FrontHalfEnd;

        // 開場
        internal const double KillerVoice = 5.92, KillerVoiceHit = 10.90;
        internal const double Hardcore1 = 16.06, Hardcore1Hit = 21.05;
        // 第一次蝙蝠踐踏與殘暴之雨
        internal const double VampStomp1 = 26.22;
        internal const double Rain1 = 42.43, Rain1Hit = 47.46;
        internal const double RainInterval = 1.07;
        // 棺材機
        internal const double Screech1 = 55.79, Screech1Hit = 61.67;
        internal static readonly double[] Advance = { 63.94, 81.31, 98.78 };
        internal static readonly double[] AdvanceHit = { 68.93, 86.30, 103.77 };
        internal static readonly double[] BossJump = { 68.44, 85.85, 103.32 };
        internal static readonly double[] HalfMoon = { 71.16, 88.58, 106.04, 116.20 };
        internal const double BossUntargetable = 68.35, CoffinTargetable = 68.62, CoffinDown = 115.70;
        internal const double Screech2 = 133.36, Screech2Hit = 139.25;
        internal const double BossToCenter = 144.55;
        // 半月斬起讀後兩刀的判定
        internal const double HalfMoonFirst = 4.98, HalfMoonSecond = 7.97;
        // 群體殺戮到粉碎脈衝
        internal const double MassSlaughter = 147.71, MassSlaughterHit = 153.69;
        internal const double Finale = 166.49, FinaleHit = 172.64;
        internal const double Pulse1 = 173.53, Pulse2 = 222.10, PulseDelay = 3.98;
        // 乙太流失
        internal const double AetherDrain = 178.65;
        internal const double Hardcore2 = 216.09, Hardcore2Hit = 221.09;
        // 第二次蝙蝠踐踏到貪渴
        internal const double VampStomp2 = 226.26;
        internal const double HalfMoon5 = 242.44;
        internal const double Rain2 = 252.56, Rain2Hit = 257.60;
        internal const double Thirst = 265.72, ThirstHit = 271.78;
        internal const double BossToCenter2 = 275.88;

        /// <summary>普攻的時間。棺材機場地後段到乙太流失之間用的是另一個技能編號。</summary>
        private static readonly double[] Autos =
        {
            3.78, 11.84, 14.86, 23.1, 33.3, 36.33, 39.36, 49.47, 52.5, 63.85, 66.88, 143.39, 156.18, 159.22, 162.25,
            223.14, 233.35, 236.38, 239.41, 259.61, 262.64, 273.74
        };
        private static readonly double[] RangedAutos =
        {
            126.22, 129.25, 132.29, 140.36, 174.55, 177.58, 198.89, 201.92, 204.95, 207.99, 211.01, 214.04
        };

        internal const uint AutoAction = 48039, RangedAutoAction = 47048;

        internal static (double At, uint Action)[] AutosBetween(double from, double to)
            => Autos.Select(at => (at, AutoAction)).Concat(RangedAutos.Select(at => (at, RangedAutoAction)))
                .Where(item => item.Item1 >= from && item.Item1 < to).OrderBy(item => item.Item1).ToArray();

        /// <summary>
        /// 臺詞：副本臺詞表的列號與時間。文字與語音取自國際服客戶端（ContentDirectorBattleTalk 52）；
        /// 表裡沒有時間，也沒有國際服的 ACT 記錄檔可以對，時間是照內容對應技能的〔推論〕。
        /// </summary>
        internal static readonly (double At, uint Row, bool Commentator)[] Dialogue =
        {
            (0.3, 1, true),                       // 重量級的第一戰
            (KillerVoice, 0, false),              // 你會用什麼聲音哭
            (KillerVoiceHit + 0.8, 2, true),      // 挑戰者會不會成為處刑人的獵物
            (VampStomp1, 3, false),               // 來吧，僕人們
            (Screech1, 4, false),                 // 表演時間
            (Screech1Hit + 0.8, 5, true),         // 處刑的凶器登場
            (81.31, 6, false),                    // 變成擂臺上的汙漬
            (103.77 + 0.8, 7, true),              // 挑戰者沒有退路了
            (MassSlaughter, 8, false),            // 好戲現在才開始
            (MassSlaughterHit + 0.8, 9, true),    // 群體殺戮
            (Finale, 10, false),                  // 把你們全部吞掉
            (FinaleHit + 0.8, 11, true)           // 解放乙太
        };

        /// <summary>首領的滿足到這個層數後，硬核與半月斬的範圍變大〔BossMod〕。</summary>
        internal const int LargeSatiety = 8;
        internal const int MaxSatiety = 16;
        /// <summary>群體殺戮讓首領增加的滿足層數〔FF Logs〕。</summary>
        internal const int MassSlaughterSatiety = 4;

        /// <summary>殘暴之雨的次數。紀錄中 0 層 3 次、4 層 4 次；每 4 層加一次是〔BossMod〕的算法。</summary>
        internal static int RainHits(int satiety) => 3 + Math.Max(0, satiety) / 4;
    }
}
