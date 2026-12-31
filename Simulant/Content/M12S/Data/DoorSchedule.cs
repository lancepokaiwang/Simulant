namespace Simulant.Content.M12S.Data
{
    /// <summary>可以單獨練習、也可以當作起點的段落。</summary>
    internal enum DoorSection
    {
        Opening, Early, Middle, Late, Final, Ravenous, Slaughter
    }

    /// <summary>
    /// 繁中服分支：第四層門神（林德布魯姆）的時間表，單位是秒，以開怪為零點。取自〔FF Logs〕一場 437 秒的擊殺紀錄；
    /// 另外兩場的順序相同，時間相差在 0.3 秒內。
    /// </summary>
    internal static class DoorSchedule
    {
        // 段落的零點放在兩段機制之間的空檔〔自訂〕。
        internal static readonly double[] SectionStarts = { 0, 62.5, 112, 195, 243, 296, 333 };
        internal const double BattleEnd = 443;

        internal static double StartOf(DoorSection section) => SectionStarts[(int)section];

        internal static double EndOf(DoorSection section)
            => (int)section + 1 < SectionStarts.Length ? SectionStarts[(int)section + 1] : BattleEnd;

        /// <summary>普攻的時間，每次同時打第一與第二仇恨〔FF Logs〕。</summary>
        internal static readonly double[] Autos =
        {
            3.9, 6.9, 9.9, 18, 21, 24, 56.4, 59.5, 111.3, 114.3, 117.3, 123.4, 126.5, 129.5, 132.5, 183.4, 199.8, 202.8, 244.6, 247.6, 331.5, 334.6,
            424.5, 427.5
        };
        /// <summary>補天之手（全體攻擊）的起讀時間，4.95 秒後判定。</summary>
        internal static readonly double[] Fixer = { 11.0, 103.2, 236.6 };
        internal const double FixerDelay = 4.95;

        // ── 致命災變 ──
        internal static readonly double[] MortalPrepare = { 26.2, 301.4 }, MortalCast = { 29.3, 304.5 }, MortalHit = { 41.4, 316.5 }, MortalEnd = { 53.4, 328.5 };
        internal const double MortalInterval = 3;
        /// <summary>球在打出來的這麼多秒前出現〔xivstrat〕。</summary>
        internal const double OrbLead = 10.7;

        // ── 細胞附身・早期 ──
        internal const double EarlyCast = 67.7, EarlyStatus = 71.8, FeralCast = 78.0, FeralHit = 88.6, EarlyBurst = 88.9, EarlyFlesh = 97.6, SplitBuster = 98.1;
        internal static readonly double[] EarlyPuddles = { 76.9, 78.9, 81.0, 83.0 };
        internal const double PuddleCast = 3;
        /// <summary>肉塊在爆炸的這麼多秒前出現〔BossMod〕。</summary>
        internal const double FleshLead = 6.7;

        // ── 細胞附身・中期 ──
        internal const double MiddleCast = 117.5, MiddleStatus = 121.6, CoilCast = 132.7, CoilPull = 136.8, Constrictor = 176.4;
        internal static readonly double[] MiddlePuddles = { 126.7, 128.7, 130.7, 132.7 };
        internal static readonly double[] Slough = { 141.7, 146.6, 151.6, 156.6, 161.5, 166.5, 171.5 };
        internal static readonly double[] SloughHits = { 0.45, 1.0 };
        internal static readonly double[] MiddleTether = { 147.6, 152.6, 157.6, 162.6 }, FieldTower = { 153.4, 158.4, 163.5, 168.4 };
        /// <summary>拉斷後多久，β 的位置出現的塔判定；讀條 3 秒。</summary>
        internal const double TetherTowerDelay = 4.1;
        internal const double MiddleSplatter = 183.6;

        // ── 細胞附身・晚期 ──
        internal const double LateCast = 203.9, LateStatus = 208.0, LateSnakes = 210.1, QuakeCast = 216.2, QuakeHit = 217.2, LateBind = 218.0, LateBurst = 219.7,
            LateTower = 219.9, PlatformsRestored = 221.7, HeadsAppear = 222.4, SplitScourge = 229.8, VenomousScourge = 232.3;

        // ── 手臂 ──
        internal const byte HumanArms = 0xC, DragonArms = 0x3, NoArms = 0;
        /// <summary>
        /// 首領的手臂：1、2 是龍頭，4、8 是人形的手。換手臂的動作（47579、46190、47556、46283、47555、46284）時間取自〔FF Logs〕，
        /// 哪幾隻手與第幾格出現取自動作檔的 C202〔遊戲資料〕，並和〔實戰影片〕對過。拆掉手臂的動作在第 70 格藏起來，播完之前要關掉，否則會再冒出來。
        /// </summary>
        internal static readonly (double At, int Boss, byte Parts)[] Arms =
        {
            (-60, 0, HumanArms), (62.9, 0, 0x9), (90.7, 0, HumanArms), (189.6, 0, NoArms), (190.9, 0, DragonArms), (270.5, 0, 0x6), (291.2, 0, NoArms), (292.5, 0, HumanArms)
        };
        internal const double DragonArmsGrow = 190.76, HumanArmsGrow = 292.35, FirstDragonArm = 61.69;

        // ── 細胞附身・末期 ──
        internal const double FinalCast = 250.7, FinalStatus = 254.6, FinalFeralCast = 257.9, FinalFeralHit = 268.5, FinalBurst = 268.9, FinalTether = 273.6,
            FinalFlesh = 281.5, FinalSplatter = 285.2;
        internal static readonly double[] FinalPuddles = { 254.7, 256.7, 258.7, 260.7, 262.7 };
        /// <summary>連線超過這麼多秒沒拉斷就開始受罰〔cactbot〕。</summary>
        internal const double TetherLimit = 6;

        // ── 喋血 ──
        internal static readonly double[] Slaughter = { 337.7, 366.7, 395.6 };
        internal const double SlaughterRaid = 5.5, SlaughterHands = 7.1, SlaughterMark = 9.1, SlaughterSpread = 14.2, SlaughterFlesh = 14.6, FirstHand = 20.6, SecondHand = 25.2;
        internal const double Enrage = 429.0, EnrageHit = 439.0, Killed = 437.0;

        /// <summary>
        /// 臺詞全部是解說員說的。內容取自〔遊戲資料〕，時間是拿遊戲內的語音檔和〔實戰影片〕的聲音比對出來的。
        /// 第 3、5、15 句在影片裡沒有出現，所以不播；第 16 句以後在門神倒下後的過場裡說（DoorTransition）。
        /// </summary>
        internal static readonly (double At, uint Row)[] Dialogue =
        {
            (0.7, 0), (65.4, 1), (72.8, 8), (82.8, 2), (143.0, 4), (213.4, 6), (220.2, 7), (268.8, 14), (300.3, 9), (353.5, 12),
            (382.5, 10), (411.5, 11), (430.2, 13)
        };
    }
}
