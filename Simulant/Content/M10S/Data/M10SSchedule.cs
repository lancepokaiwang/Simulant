using System;
using System.Collections.Generic;

namespace Simulant.Content.M10S.Data
{
    /// <summary>可以單獨練習、也可以當作起點的段落。</summary>
    internal enum M10SSection
    {
        RedHot, DeepBlue, Spectacular, InsaneAir, Snaking, WateryGrave, SplitArena, XtremeAir, Enrage
    }

    /// <summary>
    /// 繁中服分支：第二層的時間表，單位是秒，以開怪為零點。取自〔FF Logs〕一場 600 秒的擊殺紀錄；
    /// 另外三場的讀條順序相同，時間相差多半在 1 秒內。判定時間用 calculateddamage，不是扣血的時間。
    /// </summary>
    internal static class M10SSchedule
    {
        // 段落的零點，第一段是開怪，其他各段放在前一段最後一次全體攻擊之後、下一段第一個動作之前〔自訂〕。
        internal static readonly double[] SectionStarts = { 0, 86, 148, 177, 234, 325, 404, 457, 531 };
        internal const double BattleEnd = 605;

        /// <summary>解說員評論閃避表現的時間〔實戰影片〕，以及從什麼時候開始看〔推論〕。</summary>
        internal static readonly (double Since, double At)[] Remarks = { (186, 222), (339, 349.3), (404, 450.3) };

        internal static double StartOf(M10SSection section) => SectionStarts[(int)section];
        internal static double EndOf(M10SSection section)
            => (int)section + 1 < SectionStarts.Length ? SectionStarts[(int)section + 1] : BattleEnd;

        /// <summary>
        /// 兄弟同心的施放時間：兩隻首領的血量都變成兩隻的平均。〔FF Logs〕四場、每場六次都吻合。
        /// 兩次之間各自扣血，沒有看到血量差的懲罰。
        /// </summary>
        internal static readonly double[] BrotherlyLove = { 179.4, 238.7, 328.3, 407.3, 463.0, 534.9 };

        /// <summary>兩隻首領可不可以選中的變化。</summary>
        internal static readonly (double At, bool Red, bool Targetable)[] Targetability =
        {
            (89.16, true, false), (91.12, false, true), (106.55, false, false), (117.74, false, true),
            (152.68, true, true), (162.56, true, false), (162.56, false, false), (178.03, true, true), (178.03, false, true),
            (293.49, false, false), (304.68, false, true), (339.69, true, false), (339.69, false, false),
            (392.77, true, true), (392.77, false, true), (438.04, false, false), (449.22, false, true)
        };

        /// <summary>這個時間首領能不能選中。開怪時只有火紅可以。</summary>
        internal static bool TargetableAt(bool red, double at)
        {
            var result = red;
            foreach (var change in Targetability)
                if (change.At <= at && change.Red == red)
                    result = change.Targetable;
            return result;
        }

        /// <summary>方向無視（3808）的時段〔FF Logs：四場相同〕。0 是火紅，1 是深藍。</summary>
        internal static readonly (double At, int Boss, ushort Status, ushort? Param)[] Auras =
        {
            (20.94, 0, 3808, 0), (44.5, 0, 3808, null), (186.63, 0, 3808, 0), (221.97, 0, 3808, null), (186.63, 1, 3808, 0),
            (221.97, 1, 3808, null), (251.02, 1, 3808, 0), (265.69, 1, 3808, null), (409.35, 0, 3808, 0), (456.53, 0, 3808, null),
            (475.33, 0, 3808, 0), (520.56, 0, 3808, null), (475.33, 1, 3808, 0), (520.56, 1, 3808, null),
            // 兄弟情（4972）從各自上場後掛到結束；深藍在 271.1 秒多一個外觀狀態，參數 1077，下一招前收掉。
            (3.8, 0, 4972, 0), (93.8, 1, 4972, 0), (271.1, 1, 2056, 1077), (276.55, 1, 2056, null)
        };
        /// <summary>踩在衝浪板上的待機姿勢（mon_sp_b_loop）。</summary>
        internal const byte BoardPose = 47;
        /// <summary>
        /// 在衝浪板上出的招，播完要停在板子上，直到收板（46460、46461）或下一個大動作〔遊戲資料：下一招的起手姿勢〕。
        /// 前五行有自己的動作；最後兩行的讀條只有演出用的空動作，讀完立刻維持。
        /// </summary>
        internal static readonly Dictionary<uint, (byte State, double After)> Poses = new Dictionary<uint, (byte, double)>
        {
            [46523] = (BoardPose, 1.73), [46524] = (BoardPose, 1.73), [46525] = (BoardPose, 1.73), [46526] = (BoardPose, 1.73), [46527] = (BoardPose, 1.73),
            [46545] = (BoardPose, 1.73), [46546] = (BoardPose, 1.73), [47389] = (BoardPose, 1.73), [46563] = (BoardPose, 1.4),
            [46575] = (BoardPose, 2.23), [46576] = (BoardPose, 2.3), [46579] = (BoardPose, 2.23), [46580] = (BoardPose, 1.73),
            [46583] = (BoardPose, 2.23), [46584] = (BoardPose, 2.23),
            [46522] = (BoardPose, 0.05), [46548] = (BoardPose, 0.05), [46532] = (BoardPose, 0.05), [46533] = (BoardPose, 0.05), [46534] = (BoardPose, 0.05), [46535] = (BoardPose, 0.05),
            [46536] = (BoardPose, 0.05), [47257] = (BoardPose, 0.05), [47258] = (BoardPose, 0.05), [46568] = (BoardPose, 0.05), [46569] = (BoardPose, 0.05)
        };
        internal static readonly HashSet<uint> PoseEnders = new HashSet<uint> { 46460, 46461, 46528, 46530, 46537, 46486, 46541, 46557, 46560 };

        /// <summary>火紅的普攻時間，到深藍上場之前。</summary>
        internal static readonly double[] RedAutos = { 3.79, 6.82, 9.85, 17.91, 44.50, 47.53, 54.88, 57.91, 69.59, 72.62, 75.65, 83.72 };

        /// <summary>
        /// 臺詞是 ContentDirectorBattleTalk 第 53 列，編號與說話的人取自國際服客戶端；時間是拿客戶端的語音檔
        /// 和〔實戰影片〕的聲音比對出來的，有幾句會說兩次。第 16 句遊戲本身沒有語音，和第 17 句放在一起是〔推論〕；第 29 句比對的吻合度偏低。
        /// </summary>
        internal static readonly (double At, uint Row, bool Commentator)[] Dialogue =
        {
            (0.38, 0, true), (9.47, 1, false), (16.15, 2, true), (22.85, 3, false), (42.67, 4, true), (64.27, 5, true),
            (78.37, 6, false), (84.65, 7, false), (90.70, 8, true), (99.18, 9, false), (104.68, 10, true), (135.85, 28, false),
            (146.50, 12, false), (152.37, 13, true), (158.70, 14, false), (164.05, 15, false), (170.48, 16, false), (170.52, 17, false),
            (178.78, 18, true), (186.57, 19, false), (191.32, 22, false), (197.32, 23, true), (252.87, 20, false), (270.07, 29, false),
            (284.47, 26, false), (288.97, 28, false), (308.32, 21, true), (329.95, 25, false), (339.25, 11, false), (367.60, 24, false),
            (390.80, 27, false), (414.33, 9, false), (420.67, 3, false), (479.92, 22, false), (541.80, 31, false), (546.40, 30, false),
            (553.58, 32, false), (574.13, 28, false)
        };

        /// <summary>
        /// 場地底圖（場地檔案的 main_bg，索引 0x00）與天氣，兩者一起換〔實戰影片〕〔遊戲資料〕：
        /// 開場紅色，深藍上場變藍色，極限炫技時整片變成海面，合體落地後是兩色各半。
        /// </summary>
        internal static readonly (double At, byte Weather, ushort Play, ushort Save)[] Stages =
        {
            (0, 105, 0x2, 0x1), (89.65, 106, 0x20, 0x10), (162.5, 107, 0x80, 0x40), (175.05, 108, 0x200, 0x100)
        };

        /// <summary>這個時間的底圖與天氣。</summary>
        internal static (double At, byte Weather, ushort Play, ushort Save) StageAt(double at)
        {
            var result = Stages[0];
            foreach (var stage in Stages)
                if (stage.At <= at)
                    result = stage;
            return result;
        }

        /// <summary>深藍單獨時的普攻時間。</summary>
        internal static readonly double[] BlueAutos = { 89.96, 93.0, 99.06, 102.09, 118.76, 126.83, 129.85, 137.79, 145.85 };

        /// <summary>兩隻都上場之後的普攻時間（一場的紀錄）。</summary>
        internal static readonly double[] LateRedAutos =
        {
            182.62, 185.65, 221.97, 225.0, 233.06, 236.09, 248.0, 259.85, 262.88, 270.95, 273.98, 301.47, 308.82, 311.85, 314.87, 322.94, 325.97,
            330.38, 333.41, 336.44, 403.11, 406.13, 409.35, 417.42, 454.61, 457.64, 472.3, 520.56, 523.59, 532.67, 537.0, 540.02, 550.45, 559.85,
            562.88, 570.95, 579.01, 582.04, 585.07, 588.09
        };
        internal static readonly double[] LateBlueAutos =
        {
            148.88, 179.23, 182.26, 185.29, 221.97, 225.0, 233.06, 236.09, 248.0, 251.02, 259.1, 265.15, 268.19, 279.37, 282.4, 285.43, 288.45,
            306.73, 309.76, 322.76, 325.79, 330.38, 403.11, 406.13, 409.35, 416.44, 419.46, 422.49, 457.33, 460.36, 472.3, 520.56, 523.59,
            531.65, 534.68, 537.71, 547.82, 550.85, 560.83, 563.86, 571.93, 579.99, 583.02, 586.04
        };

        // 火紅單獨
        internal const double JumpToEdge = 21.02;
        internal const double HotImpact = 9.90, HotImpactHit = 14.88;
        internal const double FlameOrder = 23.3, FlameOrderInterval = 2; // 第 1～4 順位的減益依序出現
        internal const double FlameFloater = 23.34;
        internal static readonly double[] FlameHit = { 30.69, 33.90, 37.24, 40.40 };
        internal static readonly double[] Inferno = { 48.60, 253.52, 276.11, 421.02 };
        internal static readonly double[] InfernoHit = { 53.59, 258.51, 281.11, 426.01, 547.11 };
        internal static readonly double[] Cutback = { 58.05, 303.52 };
        internal static readonly double[] CutbackHit = { 63.22, 308.69 };
        internal static readonly double[] Pyrotation = { 64.47, 550.89 };
        internal static readonly double[][] PyrotationHits = { new[] { 69.63, 71.64, 73.65 }, new[] { 556.06, 558.07, 560.07 } };
        // 全體攻擊（鬥志昂揚）。兩隻都在場時兩隻一起放。
        internal static readonly double[] DiversDare = { 77.88, 139.39, 225.13, 317.10, 396.06, 449.45, 564.30, 573.49 };
        internal static readonly double[] DiversDareHit = { 82.88, 144.38, 230.12, 322.10, 401.06, 454.43, 528.71, 569.30, 578.47 };
        // 深藍單獨與之後的乘浪
        internal static readonly double[] SickSwell = { 94.38, 260.65, 409.48 };
        internal static readonly double[] TakeOff = { 102.58, 289.52, 434.08 };
        internal static readonly double[] WaveCast = { 108.64, 295.59, 440.13 };
        internal static readonly double[] WaveHit = { 115.60, 302.58, 447.13 };
        internal static readonly double[] SplashOrSlab = { 118.23, 280.88, 305.17, 449.71 };
        internal static readonly double[] Spin = { 120.86, 253.43, 425.88 };
        internal static readonly double[] SpinHit = { 126.47, 259.09, 431.49, 544.79 };
        internal static readonly double[] DeepImpact = { 131.99, 309.80, 551.02 };
        internal static readonly double[] DeepImpactHit = { 137.29, 314.96, 556.15 };
        // 極限炫技
        internal const double Spectacular = 157.89, SpectacularCast = 162.12, SpectacularHit = 169.52;
        internal static readonly double[] SpectacularPulses = { 170.59, 171.61, 172.41, 172.95, 173.48, 173.88, 174.28 };
        // 狂浪騰空
        internal static readonly double[] InsaneAir = { 189.48, 198.84, 206.20, 213.55 };
        internal static readonly double[] InsaneAirHit = { 198.39, 205.75, 213.10, 220.46 };
        // 火蛇／水蛇奪浪
        internal const double Snaking = 240.91, SnakingHit = 245.90;
        internal const double HotImpact2 = 264.98, HotImpact2Hit = 269.97;
        internal const double DeepVarial = 271.04, DeepVarialHit = 277.84;
        internal static readonly double[] FlameJumpHit = { 291.2, 293.3, 295.4, 297.5 }; // 騰火踏浪四跳
        internal const double HotAerial = 284.80;
        // 水牢
        internal const double DeepAerial = 330.47, DeepAerialHit = 336.44;
        internal static readonly double[] XtremeWave = { 342.62, 351.18, 359.69, 368.34, 376.94, 385.50 };
        internal static readonly double[] XtremeWaveHit = { 347.80, 356.40, 364.95, 373.55, 382.11, 390.72 };
        internal static readonly double[] ScathingSteam = { 349.58, 358.18, 366.73, 375.33, 383.89, 392.50 };
        // 場地分割
        internal const double FlameFloater2 = 411.71;
        internal const double FreakyPyrotation = 433.99, FreakyPyrotationHit = 439.16;
        // 狂浪騰空 2
        internal const double XtremeSnaking = 465.21, XtremeSnakingHit = 470.21;
        internal static readonly double[] XtremeAir = { 478.14, 488.48, 498.82, 509.15 };
        internal static readonly double[] XtremeAirHit = { 488.03, 498.37, 508.71, 519.05 };
        internal static readonly double[] BailoutHit = { 489.55, 500.02, 510.23, 520.56 };
        // 最後的讀條。四場都在讀完之前擊殺，讀完全滅是〔推論〕。
        internal const double OverTheFalls = 591.17;
    }
}
