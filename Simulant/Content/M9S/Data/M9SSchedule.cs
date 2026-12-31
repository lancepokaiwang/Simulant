using System;
using System.Linq;

namespace Simulant.Content.M9S.Data
{
    /// <summary>可以單獨練習、也可以當作起點的段落，前六段是前半場。</summary>
    internal enum M9SSection
    {
        Opening, FirstBats, Coffin, MassSlaughter, AetherDrain, SecondBats,
        Flails, SecondSlaughter, HellInACell, UndeadDeathmatch, Enrage
    }

    /// <summary>
    /// 繁中服分支：第一層的時間表，單位是秒，以開怪為零點。取自〔FF Logs〕一場擊殺紀錄；
    /// 首領的技能時間固定，只有棺材機、連枷、鐵釘與籠子被打倒的時間依輸出而定（這裡用該場的時間）。
    /// 那一場在 501 秒擊殺，之後的時間取自另外兩場打到 600 秒以上的紀錄；三場在 500 秒前的時間相差不到 0.2 秒。
    /// </summary>
    internal static class M9SSchedule
    {
        // 段落的零點，第一段是開怪，其他各段在第一個動作之前留一點時間〔自訂〕。
        internal static readonly double[] SectionStarts = { 0, 25.6, 54.2, 145.5, 178.0, 226.12, 277, 364.6, 396.3, 449.3, 494.0 };
        internal const double FrontHalfEnd = 277;
        internal const double BattleEnd = 608;

        internal static double StartOf(M9SSection section) => SectionStarts[(int)section];
        internal static double EndOf(M9SSection section)
            => (int)section + 1 < SectionStarts.Length ? SectionStarts[(int)section + 1] : BattleEnd;

        /// <summary>前面各段正常打完之後，這一段開始時的場地。</summary>
        internal static M9SArenaShape ShapeAt(M9SSection section)
            => section == M9SSection.AetherDrain || section == M9SSection.SecondBats || section >= M9SSection.HellInACell
                ? M9SArenaShape.Circle : M9SArenaShape.Square;

        /// <summary>前面各段都沒有失誤時，這一段開始時首領的滿足層數：兩次群體殺戮各加 4 層，貪渴不會清掉〔FF Logs〕。</summary>
        internal static int SatietyAt(M9SSection section)
            => section > M9SSection.SecondSlaughter ? MassSlaughterSatiety * 2 : section > M9SSection.MassSlaughter ? MassSlaughterSatiety : 0;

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
        /// <summary>首領跳回場中的時間（45874）〔FF Logs：三場〕。</summary>
        internal static readonly double[] Recenter = { 52.6, BossToCenter, 163.3, BossToCenter2, BossToCenter3, 381.5, BossToCenter4, BossToCenter5 };
        /// <summary>
        /// 首領釘在原地的時段〔FF Logs〕：普攻換成遠距離的 47048，第一仇恨離 9 到 19 公尺也不追。
        /// 起點取前一次跳回場中，血腥抓撓那一段（545.3～561）是〔推論〕。
        /// </summary>
        internal static readonly (double From, double To)[] Rooted =
        {
            (BossUntargetable, 140.4), (163.3, Hardcore2Hit), (BossToCenter2, Screech4Hit), (381.5, Rain3Hit), (BossToCenter4, 561), (BossToCenter5, double.MaxValue)
        };
        /// <summary>
        /// 首領身上的光環（狀態 2056，參數決定樣子）與方向無視（3808）〔FF Logs：三場相同〕。
        /// 光環隨吸到的乙太換成更強的樣子；放大招時會先收起來，再換一種或加回去。
        /// </summary>
        internal static readonly (double At, int Boss, ushort Status, ushort? Param)[] Auras =
        {
            (3.21, 0, 2056, 1046), (20.0, 0, 2056, null), (21.03, 0, 2056, 1045), (76.13, 0, 2056, null), (77.65, 0, 2056, 1045),
            (79.16, 0, 2056, null), (80.18, 0, 2056, 1045), (93.63, 0, 2056, null), (95.14, 0, 2056, 1045), (96.65, 0, 2056, null),
            (97.67, 0, 2056, 1045), (111.1, 0, 2056, null), (112.62, 0, 2056, 1045), (114.13, 0, 2056, null),
            (115.16, 0, 2056, 1045), (121.26, 0, 2056, null), (122.77, 0, 2056, 1045), (124.28, 0, 2056, null),
            (125.31, 0, 2056, 1045), (154.89, 0, 2056, 1050), (172.62, 0, 2056, null), (174.45, 0, 2056, 1047),
            (179.3, 0, 2056, null), (198.33, 0, 2056, 1047), (220.25, 0, 2056, null), (221.28, 0, 2056, 1047),
            (247.56, 0, 2056, null), (249.07, 0, 2056, 1047), (250.59, 0, 2056, null), (251.61, 0, 2056, 1047),
            (373.0, 0, 2056, 1051), (390.72, 0, 2056, null), (392.55, 0, 2056, 1048), (404.53, 0, 2056, null),
            (417.53, 0, 2056, 1048), (426.93, 0, 2056, null), (439.96, 0, 2056, 1048), (459.44, 0, 2056, null),
            (472.61, 0, 2056, 1048), (477.76, 0, 2056, null), (490.94, 0, 2056, 1048), (529.02, 0, 2056, null),
            (530.54, 0, 2056, 1048), (532.06, 0, 2056, null), (533.08, 0, 2056, 1048), (538.11, 0, 2056, null),
            (539.13, 0, 2056, 1048), (548.97, 0, 2056, null), (562.15, 0, 2056, 1048), (584.6, 0, 2056, 1053),
            (601.49, 0, 2056, null), (70.48, 0, 3808, 0), (140.61, 0, 3808, null), (286.27, 0, 3808, 0), (358.71, 0, 3808, null)
        };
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
        // 連枷、鐵釘與小電鋸
        internal const double Screech3 = 279.05, Screech3Hit = 284.93;
        internal static readonly double[] TowerCast = { 290.19, 308.33, 326.46 };
        internal static readonly double[] TowerHit = { 297.15, 315.32, 333.46 };
        internal static readonly double[] KillerVoices = { 301.20, 319.33 };
        internal const double KillerVoiceDelay = 4.99;
        internal const double Screech4 = 351.50, Screech4Hit = 357.40;
        internal const double BossToCenter3 = 362.70;
        // 第二次群體殺戮與終曲
        internal const double MassSlaughter2 = 365.87, MassSlaughter2Hit = 371.84;
        internal const double Finale2 = 384.68, Finale2Hit = 390.83;
        internal const double Pulse3 = 391.72;
        // 籠中地獄
        internal static readonly double[] CellCast = { 396.85, 419.25 };
        internal static readonly double[] CellHit = { 401.84, 424.25 };
        internal static readonly double[][] SonicCast = { new[] { 403.97, 411.10 }, new[] { 426.38, 433.56 } };
        internal const double SonicDelay = 5.75;
        internal static readonly double[] CellPulses = { 440.41, 444.42 };
        // 不死者死鬥與血腥抓撓
        internal const double Deathmatch = 449.72, DeathmatchHit = 454.71;
        internal static readonly double[] Scratch = { 458.86, 477.22 };
        internal static readonly double[] BatBurst = { 474.41, 492.78 };
        // 最後一輪到狂暴
        internal const double Rain3 = 494.60, Rain3Hit = 499.63;
        internal const double VampStomp3 = 507.82;
        internal const double HalfMoon6 = 524.01;
        internal const double Hardcore3 = 534.14, Hardcore3Hit = 539.11;
        internal const double Pulse4 = 540.18, BossToCenter4 = 545.31;
        internal const double Scratch3 = 548.47;
        internal const double Thirst2 = 565.89, Thirst2Hit = 571.97, BossToCenter5 = 576.93;
        internal const double MassSlaughter3 = 580.09, MassSlaughter3Hit = 586.08;
        // 沒有讀完狂暴的紀錄：讀條 10 秒，傷害晚 1.1 秒是〔cactbot〕。
        internal const double Enrage = 594.71, EnrageHit = 605.8;

        /// <summary>普攻的時間。棺材機場地後段到乙太流失之間用的是另一個技能編號。</summary>
        private static readonly double[] Autos =
        {
            3.78, 11.84, 14.86, 23.1, 33.3, 36.33, 39.36, 49.47, 52.5, 63.85, 66.88, 143.39, 156.18, 159.22, 162.25,
            223.14, 233.35, 236.38, 239.41, 259.61, 262.64, 273.74,
            358.78, 361.81, 374.34, 377.38, 380.40, 501.65, 504.67, 507.69, 515.92, 518.94, 521.97, 541.20, 544.24, 562.76, 573.93
        };
        private static readonly double[] RangedAutos =
        {
            126.22, 129.25, 132.29, 140.36, 174.55, 177.58, 198.89, 201.92, 204.95, 207.99, 211.01, 214.04,
            286.09, 289.12, 292.16, 295.19, 298.22, 306.29, 309.31, 312.34, 315.37, 318.40, 326.46, 329.49, 332.52, 335.55,
            338.58, 341.61, 344.64, 347.67, 350.70, 392.75, 395.78, 441.13, 444.15, 447.18, 456.77, 473.12, 476.15, 491.49, 588.54, 591.58
        };

        internal const uint AutoAction = 48039, RangedAutoAction = 47048;

        internal static (double At, uint Action)[] AutosBetween(double from, double to)
            => Autos.Select(at => (at, AutoAction)).Concat(RangedAutos.Select(at => (at, RangedAutoAction)))
                .Where(item => item.Item1 >= from && item.Item1 < to).OrderBy(item => item.Item1).ToArray();

        /// <summary>
        /// 臺詞：副本臺詞表的列號與時間。文字與語音取自國際服客戶端（ContentDirectorBattleTalk 52）；
        /// 時間由〔實戰影片〕的對話框逐句量出（誤差約 0.3 秒），再對到相應的技能。
        /// 第 21 列影片裡沒有打到，照前兩次群體殺戮的間隔〔推論〕。
        /// </summary>
        internal static readonly (double At, uint Row, bool Commentator)[] Dialogue =
        {
            (0.9, 0, false),                      // 你會用什麼聲音哭
            (6.9, 1, true),                       // 重量級的第一戰
            (13.0, 2, true),                      // 挑戰者會不會成為處刑人的獵物
            (VampStomp1, 3, false),               // 來吧，僕人們
            (33.9, 23, true),                     // 吸走挑戰者的乙太
            (Screech1, 4, false),                 // 表演時間
            (63.9, 5, true),                      // 處刑的凶器登場
            (87.3, 6, false),                     // 變成擂臺上的汙漬
            (104.8, 7, true),                     // 挑戰者沒有退路了
            (MassSlaughter - 1.0, 8, false),      // 好戲現在才開始
            (MassSlaughterHit + 2.6, 9, true),    // 群體殺戮
            (Finale, 10, false),                  // 把你們全部吞掉
            (FinaleHit + 0.9, 11, true),          // 解放乙太
            (Screech3, 12, false),                // 還真頑強
            (Screech3Hit + 1.3, 13, true),        // 殺戮秀再次上演
            (298.2, 14, true),                    // 凶器降下
            (MassSlaughter2 - 1.0, 15, false),    // 需要更多乙太
            (MassSlaughter2Hit + 2.6, 16, true),  // 又是群體殺戮
            (Finale2, 17, false),                 // 徹底折磨
            (Finale2Hit + 0.9, 18, true),         // 釋放大量乙太
            (Deathmatch, 19, false),              // 絕不讓你逃
            (477.4, 24, false),                   // 給我跪下
            (Hardcore3 + 1.5, 22, false),         // 道歉也不原諒
            (Thirst2 + 0.8, 20, false),           // 還不夠
            (MassSlaughter3Hit + 2.6, 21, true)   // 第三次群體殺戮
        };

        /// <summary>解說員臨場評論的時間，看從 Since 起有沒有人失誤〔實戰影片：同一場的兩次〕。</summary>
        internal static readonly (double Since, double At)[] Remarks = { (AetherDrain, 221.9), (BossToCenter4, 556.9) };

        /// <summary>首領的滿足到這個層數後，硬核與半月斬的範圍變大〔BossMod〕。</summary>
        internal const int LargeSatiety = 8;
        internal const int MaxSatiety = 16;
        /// <summary>
        /// 首領的傷害倍率：滿足每一層多 1%〔FF Logs：三場 815 下，同一招打同一人比較，每層 0.97% ± 0.05%〕，
        /// 過度滿足多 17%〔FF Logs：兩場只有 4 下普攻，1.12～1.20 倍〕。
        /// </summary>
        internal static double SatietyDamage(int stacks, bool over) => over ? 1.17 : 1 + 0.01 * stacks;
        /// <summary>群體殺戮讓首領增加的滿足層數〔FF Logs〕。</summary>
        internal const int MassSlaughterSatiety = 4;

        /// <summary>殘暴之雨的次數。紀錄中 0 層 3 次、4 層 4 次；每 4 層加一次是〔BossMod〕的算法。</summary>
        internal static int RainHits(int satiety) => 3 + Math.Max(0, satiety) / 4;
    }
}
