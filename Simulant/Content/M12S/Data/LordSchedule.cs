namespace Simulant.Content.M12S.Data
{
    /// <summary>可以單獨練習、也可以當作起點的段落。</summary>
    internal enum LordSection
    {
        Replication, Staging, Mutation, Memory, Towers, Finale
    }

    /// <summary>
    /// 繁中服分支：第四層本體（林德布魯姆）的時間表，單位是秒，以開怪為零點。取自〔FF Logs〕一場 552 秒的擊殺紀錄；
    /// 另外兩場的順序相同，時間相差在 0.6 秒內。
    /// </summary>
    internal static class LordSchedule
    {
        // 段落的零點放在兩段機制之間的空檔〔自訂〕。
        internal static readonly double[] SectionStarts = { 0, 84, 180.2, 258, 390, 474.5 };
        internal const double BattleEnd = 558;

        internal static double StartOf(LordSection section) => SectionStarts[(int)section];

        internal static double EndOf(LordSection section)
            => (int)section + 1 < SectionStarts.Length ? SectionStarts[(int)section + 1] : BattleEnd;

        /// <summary>普攻的時間，打第一仇恨〔FF Logs〕。</summary>
        internal static readonly double[] Autos =
        {
            4.0, 7.0, 10.0, 18.1, 21.1, 24.2, 30.2, 33.2, 36.3, 39.3, 47.4, 50.4, 53.4, 56.5, 59.5, 62.5, 80.9, 83.9, 86.9, 93.0, 96.0, 99.0, 102.1,
            108.1, 111.1, 114.2, 117.2, 120.2, 129.0, 132.0, 135.0, 143.1, 146.1, 163.1, 166.2, 169.2, 172.2, 175.3, 178.3, 181.3, 193.7, 196.7, 199.8,
            207.7, 210.8, 213.8, 219.9, 222.9, 231.0, 239.0, 257.1, 260.1, 263.1, 271.2, 277.3, 280.3, 283.3, 286.4, 293.4, 299.4, 302.5, 305.5, 312.5,
            318.6, 321.6, 324.7, 327.7, 330.7, 337.8, 345.8, 351.9, 357.9, 365.0, 368.0, 371.0, 374.1, 377.1, 380.1, 383.2, 386.2, 389.2, 396.3, 399.3,
            402.3, 405.4, 408.4, 411.4, 414.4, 420.5, 423.5, 426.6, 433.6, 439.7, 446.7, 449.7, 456.8, 459.8, 462.8, 465.9, 473.9, 491.1, 494.1, 502.2,
            505.2, 508.2, 516.3, 519.3, 522.3, 525.4, 533.4, 536.5, 539.5, 542.5
        };

        /// <summary>首領釘在原地的時段〔FF Logs：三場〕：模仿細胞起讀到陰怒判定（接線時坦克走到外圈，首領也沒有跟過去），以及回場中準備境中奇夢之後。
        /// 陰怒之後會追坦克：攻略要近戰組把首領往 B、再往北帶〔攻略：MMW〕，紀錄也看到坦克離 8.6 公尺時首領跟上去〔FF Logs〕。</summary>
        internal static readonly (double From, double To)[] Rooted = { (89.1, 161.4), (262.2, double.MaxValue) };

        /// <summary>方向無視（3808）的時段〔FF Logs：三場相同〕。</summary>
        internal static readonly (double At, int Boss, ushort Status, ushort? Param)[] Auras =
        {
            (348.4, 0, 3808, 0), (366.0, 0, 3808, null), (396.57, 0, 3808, 0), (432.52, 0, 3808, null), (447.86, 0, 3808, 0), (455.35, 0, 3808, null)
        };

        /// <summary>境中奇焰與境中奇夢（全體攻擊）的起讀時間，5 秒後判定。</summary>
        internal static readonly double[] Aflame = { 11.1, 232.3 }, Dream = { 265.3, 467.6 };
        internal const double RaidDelay = 4.96;

        // ── 雙重飛踢 ──
        internal static readonly double[] Sobat = { 65.3, 241.5, 475.8 };
        internal const double SobatFirst = 5.6, SobatSecond = 10.1, SobatFinisher = 12.7;

        // ── 一運 ──
        internal const double CloneCast = 25.7, ClonesAppear = 31.9, SplitStart = 47.45, FirstCast = 37.1, FirstFire = 40.3, FirstScourge = 41.1, FirstDark = 41.4,
            FirstKick = 41.1, FirstKickHit = 46.1, SplitCasters = 54.4, SplitFans = 55.4, SecondCast = 58.5, SecondFire = 61.7, SecondScourge = 62.5, SecondDark = 62.8;

        // ── 二運 ──
        internal const double StagingCast = 89.1, DoublesLock = 100.0, SixCast = 103.3, SixAppear = 109.5, LinesAppear = 114.7, LinesLock = 122.7,
            FirefallCast = 122.8, Firefall = 128.7, Waves = 129.3, Burst = 130.8, Slam = 136.3, FanSnapshot = 137.6, FanHit = 138.1, SecondKick = 136.7, SecondKickHit = 141.7,
            ReenactCast = 148.9, WrathCast = 155.1, Spite = 161.4, BossReturn = 179.3,
            ReenactWind = 4.9;
        /// <summary>偽人每 1.5 秒出現一對〔cactbot〕。</summary>
        internal const double DoublesAppear = 93.4, DoublesInterval = 1.5;
        /// <summary>重播四組的時間，下面是各種技能相對的判定時間〔FF Logs〕。</summary>
        internal static readonly double[] Replay = { 160.0, 164.0, 168.1, 172.1 };
        internal const double ReplayBurst = 1.25, ReplaySlam = 1.5, ReplayWaves = 1.5, ReplayFan = 1.9;

        // ── 三運 ──
        internal const double MutateCast = 181.5, MutateFirst = 186.2, SphereCast = 187.6, HolesAppear = 192.25, Holes = 194.0, Spheres = 194.5, SphereLive = 201.4, SphereMove = 202.1,
            MutateSwap = 203.2, MutateSecond = 205.2, WakeCast = 214.9, HoleFirst = 219.7, HoleSecond = 224.8, HolesVanish = 229.6, NetherCast = 224.1, NetherHit = 230.4, MutateEnd = 233.2;
        /// <summary>被撞的球晚 3 秒才開始移動；球的速度由吸收時間與距離反推〔FF Logs〕〔推論〕。</summary>
        internal const double SphereDelay = 3, SphereSpeed = 2.07;

        // ── 四運前半 ──
        internal const double DreamStaging = 273.5, DreamDoubles = 277.8, DreamDoublesGap = 2.0, DreamDoublesLock = 281.9, DreamDoublesEnd = 285.0, CuttersCast = 294.8, CuttersAppear = 301.0,
            CuttersPose = 306.3, CuttersPoseEnd = 311.2, EightCast = 313.4, EightAppear = 319.6, EightGap = 1.0, EightLines = 327.8, EightLock = 335.8,
            CutKick = 340.3, CutFans = 340.5, MeteorCast = 339.4, MeteorHit = 344.4, DownfallCast = 347.6, MeteorsAppear = 351.9, ArcanumCast = 353.7, Arcanum = 358.0;
        /// <summary>心象投影的起讀時間，4 秒讀完、再約 1.25 秒切換場地；存刀預兆和它同時起讀，拿來和〔實戰影片〕對時，三次都是 5.2～5.4 秒。</summary>
        internal static readonly double[] Vision = { 287.6, 306.3, 331.9, 360.8, 391.3, 427.3, 442.6, 450.1 };
        internal const double VisionCast = 4, VisionSwitch = 5.25;
        /// <summary>兩個平台出現的時間〔BossMod〕換算。</summary>
        internal const double PlatformsFirst = 348.5;
        /// <summary>隕石出現（MeteorsAppear）、開始降到低處、最後開始砸下來的時間〔實戰影片〕；砸落的動畫 2.5 秒，約 1.9 秒時落地。</summary>
        internal const double MeteorsLower = 357.7, MeteorsLand = TowerHit - 1.9;
        internal static bool TowersVisible(double at)
            => (at >= MeteorsAppear && at < Vision[3] + VisionSwitch)
                || (at >= Vision[4] + VisionSwitch + 0.05 && at < TowerHit);

        internal static bool PlatformsVisible(double at)
            => (at >= PlatformsFirst && at < Vision[3] + VisionSwitch)
                || (at >= Vision[4] + VisionSwitch && at < Vision[5] + VisionSwitch)
                || (at >= Vision[6] + VisionSwitch && at < Vision[7] + VisionSwitch);
        /// <summary>四拍攤圈的時間；攤在 0 秒、圈在 1.3 秒判定。</summary>
        internal static readonly double[] Beats = { 371.3, 376.3, 381.3, 386.3 };
        internal const double BeatBurst = 1.3;

        // ── 四運後半 ──
        internal const double TowerHit = 399.7, TowerEffect = 400.3, StoneHit = 405.3, DoomDeadline = 408.8, Portent = 410.3, CurtainCast = 415.7, TearFirst = 420.0, Swallow = 421.9, TearFirstShut = 424.1, CuttersFly = 425.0,
            CutterPose = 427.3, DreamReenact = 434.4, PlatformKick = 451.0, PlatformFans = 451.2, TearSecond = 458.2, TearOpens = 460.5, TearSecondShut = 462.5, LastCutCast = 462.6, LastCut = 466.8;
        internal static readonly double[] DreamReplay = { 439.5, 460.5 };
        internal const double HotSeconds = 5, DoomSeconds = 8;

        // ── 終盤 ──
        internal const double FinaleCast = 497.1, FinaleAppear = 505.1, HellFour = 510.5, SplitEight = 519.2, HellEight = 526.8, SplitSixteen = 537.0, Enrage = 544.6, EnrageHit = 554.6, Killed = 552.0, HellDelay = 4.96;

        /// <summary>
        /// 臺詞全部是解說員說的。內容取自〔遊戲資料〕，時間是拿遊戲內的語音檔和〔實戰影片〕的聲音比對出來的。
        /// 第 23、34 句在影片裡沒有出現，所以不播。
        /// </summary>
        internal static readonly (double At, uint Row)[] Dialogue =
        {
            (0.5, 21), (49.8, 22), (95.3, 24), (105.0, 25), (166.3, 26), (187.8, 28), (196.4, 29), (275.3, 30), (295.6, 31), (350.7, 27),
            (368.6, 36), (421.7, 35), (442.7, 37), (518.6, 32), (534.8, 33)
        };
    }
}
