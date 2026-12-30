using System.Collections.Generic;

namespace Simulant.Content.M11S.Data
{
    /// <summary>可以單獨練習、也可以當作起點的段落。</summary>
    internal enum M11SSection
    {
        Opening, Stardust, Domination, Ultimate, FireWall, Meteorain, Flatliner, FireWall2, Stampede, Heartbreak
    }

    /// <summary>
    /// 繁中服分支：第三層（霸王）的時間表，單位是秒，以開怪為零點。取自〔FF Logs〕一場 661 秒的擊殺紀錄；
    /// 另外兩場的順序相同，時間相差多半在 1 秒內。
    /// </summary>
    internal static class M11SSchedule
    {
        // 段落的零點放在兩段機制之間的空檔〔自訂〕。
        internal static readonly double[] SectionStarts = { 0, 67, 130.5, 174, 248, 286, 357, 486.4, 529, 586.5 };
        internal const double BattleEnd = 668;

        /// <summary>解說員評論閃避表現的時間〔實戰影片〕，以及從什麼時候開始看〔推論〕。</summary>
        internal static readonly (double Since, double At)[] Remarks = { (135, 165.5), (248, 282), (370, 439), (486.4, 521) };

        internal static double StartOf(M11SSection section) => SectionStarts[(int)section];
        internal static double EndOf(M11SSection section)
            => (int)section + 1 < SectionStarts.Length ? SectionStarts[(int)section + 1] : BattleEnd;

        /// <summary>
        /// 地圖效果 1（場地檔案 sgvf_x6rb_b3772）的背景與天氣。狀態與天氣編號取自〔遊戲資料〕，切換時間由〔實戰影片〕量出：
        /// 霸王大漩渦打完起風暴，舉世無雙的霸王打完直接換成隕石。Play 是帶轉場的動畫，Save 是停住的樣子。
        /// </summary>
        internal static readonly (double At, ushort Play, ushort Save, byte Weather)[] Backgrounds =
        {
            (Charybdistopia + 5.4, 0x2, 0x1, 105), (OneAndOnlyHit + 1.2, 0x20, 0x10, 106)
        };

        /// <summary>這個時間點之前已經換好的背景；從中間開始時直接呈現，不播轉場。</summary>
        internal static (ushort State, byte Weather) BackgroundBefore(double at)
        {
            for (var i = Backgrounds.Length - 1; i >= 0; i--)
                if (Backgrounds[i].At < at)
                    return (Backgrounds[i].Save, Backgrounds[i].Weather);
            return (0, 2);
        }

        /// <summary>首領普攻打到 MT 的時間〔FF Logs〕。</summary>
        internal static readonly double[] Autos =
        {
            1.2, 4.2, 12.3, 15.3, 28.9, 31.9, 64.5, 67.5, 116.3, 124.4, 127.4, 130.4, 168.0, 171.0, 245.2, 248.2, 260.8, 268.8, 271.9, 278.9,
            281.9, 284.9, 352.7, 355.7, 368.0, 371.0, 380.2, 383.2, 386.2, 389.2, 392.3, 395.3, 407.3, 410.3, 413.3, 416.4, 419.4, 422.4, 425.5,
            428.5, 439.5, 449.6, 452.6, 473.8, 476.8, 484.9, 487.9, 499.6, 508.7, 515.8, 518.8, 526.9, 544.9, 548.0, 551.0, 554.0, 557.1, 560.1,
            563.1, 566.1, 584.2, 587.2
        };

        /// <summary>首領回到場中的跳躍 46084。</summary>
        internal static readonly double[] Recenter = { 34.0, 68.6, 131.6, 173.2, 222.8, 286.8, 529.7, 587.4 };

        /// <summary>
        /// 首領釘在場中的時段〔FF Logs：三場〕：第二組兵武後跳回場中起，坦克離 9 到 25 公尺也不追。
        /// 第一次轟擊從讀條到揮擊結束也不走動：三場都停在原地；走路會蓋掉拿著武器的動作〔推論〕。
        /// </summary>
        internal static readonly (double From, double To)[] Rooted = { (16.5, 27), (131.6, double.MaxValue) };

        /// <summary>天頂的主宰（全體攻擊，讀條 5 秒）的判定時間。</summary>
        internal static readonly double[] Crown = { 11.4, 123.4, 481.9, 524.5, 582.1 };

        /// <summary>鑄兵之令：轟擊的起讀時間。斧的雙坦死刑在 8.3 秒後、分散在 9.4 秒後；鐮刀都在 9.5 秒後。</summary>
        internal static readonly double[] RawSteel = { 16.5, 155.7 };
        internal const double AxeTank = 8.3, AxeSpread = 9.4, ScytheHit = 9.5;

        // ── 歷戰之兵武 ──
        internal static readonly double[] TrophyWeapons = { 36.2, 70.7 }, AssaultCast = { 42.9, 87.8 };
        /// <summary>三組武器第一次衝刺的時間；之後每 5.13 秒一把，隊伍機制在 1.85 秒後、範圍在 2.0 秒後。</summary>
        internal static readonly double[] FirstDash = { 49.2, 94.0, 194.1 };
        internal const double DashInterval = 5.13, TeamDelay = 1.85, AreaDelay = 2.0;

        // ── 彗星雨 ──
        internal const double Stardust = 76.8;
        internal static readonly double[] CometiteCast = { 81.9, 108.4 };
        internal const double CometiteStep = 2, CometiteSeconds = 3, CometDelay = 4, CometSeconds = 5;

        // ── 統治 ──
        internal const double DominationCast = 133.9;
        internal static readonly double[] DominationHits = { 142.5, 143.1, 143.7, 144.3, 144.9, 145.5, 146.6 };
        internal const double HurricaneCast = 146.5, HurricaneHit = 151.5, ExplosionCast = 146.8, ExplosionHit = 151.8, ExplosionHit2 = 152.3;

        // ── 極武 ──
        internal const double Charybdistopia = 175.4, UltimateCast = 183.0, ApexCast = 188.8;
        internal const double ImmortalReign = 226.0, GustHit = 228.0, OneAndOnly = 233.1, OneAndOnlyHit = 242.1;

        // ── 火焰流與星軌鏈：第二次的時間是第一次加上這個差 ──
        internal const double SecondFireWall = 238.85;
        internal const double FireWallCast = 249.3;
        internal static readonly double[] FireWallHits = { 254.5, 257.7 }, FireWallBlasts = { 258.3, 261.5 };
        internal const double OrbitalCast = 262.9;
        internal static readonly double[] OrbitalHits = { 277.0, 278.5, 280.0, 281.5 };
        internal const double FireAndFuryCast = 272.6, FireAndFuryHit = 277.5;

        // ── 流星雨 ──
        internal const double MeteorainCast = 289.0;
        internal static readonly double[] KissMark = { 295.1, 305.0, 315.1 }, KissHit = { 303.1, 313.1, 323.2 };
        internal static readonly double[] FireballCast = { 296.6, 306.5, 316.5, 326.5 }, FireballHit = { 301.9, 311.9, 321.9, 331.9 };
        internal static readonly double[] FatalityTether = { 305.5, 315.5, 325.4 }, FatalityHit = { 311.1, 321.1, 331.1 };
        /// <summary>被大火打到的石頭在這麼多秒後爆炸，讀條 3 秒。</summary>
        internal const double StoneBlastDelay = 3.8;
        internal const double TyrannhilationCast = 337.5;
        internal static readonly double[] Shockwave = { 345.7, 347.2, 348.8 };

        // ── 王者隕石 ──
        internal const double FlatlinerCast = 358.0, FlatlinerHit = 363.9, MajesticCast = 373.1;
        internal static readonly double[] MajesticTether = { 379.2, 411.2 }, TowerCast = { 381.3, 413.3, 451.3 }, TowerHit = { 391.2, 423.3, 461.3 };
        internal static readonly double[] BreathMark = { 397.2, 429.3 }, MajesticMeteor = { 399.3, 431.3 }, MajesticHit = { 406.0, 438.2 };
        internal const double MassiveCast = 442.5;
        internal static readonly double[] MassiveHits = { 448.7, 450.1, 451.6, 453.1, 454.5 };
        internal const double AvalancheCast = 455.7, AvalancheThrow = 461.7, AvalancheHit = 471.2;

        // ── 隕石狂奔 ──
        internal const double StampedeCast = 531.9, MammothCast = 538.0, MammothHit = 544.0;
        internal static readonly double[] AtomicHits = { 544.1, 547.1, 550.1, 553.1, 556.1, 559.1 };
        internal static readonly double[] StampedeMeteor = { 544.1, 546.1, 548.1, 550.1, 552.1, 554.1 };
        internal const double ImpactCast = 555.0, ImpactHit = 560.0, StampedeTether = 562.5, StampedeWrath = 569.6, WayCast = 567.0, WayHit = 573.8;

        // ── 碎心踢與狂暴 ──
        internal static readonly double[] KickCast = { 591.1, 610.3, 631.5 }, KickFirst = { 597.3, 616.4, 637.7 };
        internal static readonly int[] KickCount = { 5, 6, 7 };
        internal const double KickInterval = 2.02;
        /// <summary>首領另外的動作，只有演出：重斬擊揮兩刀、統治起手、轟擊、第四次大火後、登天碎地丟出、碎心踢前〔FF Logs：三場都有〕。</summary>
        internal static readonly (double At, uint Action)[] Gestures =
        {
            (142.0, 46110), (335.7, 46139), (461.7, 46156), (589.5, 46172)
        };
        /// <summary>
        /// 首領身上的特效（狀態 3913）〔FF Logs：三場相同〕：1004 是極武第三次起衝刺後的漩渦，1074 是連續踢擊腳下的火柱；3808 是方向無視。
        /// </summary>
        internal static readonly (double At, int Boss, ushort Status, ushort? Param)[] Auras =
        {
            (205.05, 0, 3913, 1004), (206.39, 0, 3913, null), (210.18, 0, 3913, 1004), (211.52, 0, 3913, null),
            (215.31, 0, 3913, 1004), (216.64, 0, 3913, null), (220.44, 0, 3913, 1004), (221.77, 0, 3913, null),
            (345.23, 0, 3913, 1074), (349.59, 0, 3913, null), (596.85, 0, 3913, 1074), (607.28, 0, 3913, null),
            (616.0, 0, 3913, 1074), (628.48, 0, 3913, null), (637.21, 0, 3913, 1074), (651.64, 0, 3913, null), (363.98, 0, 3808, 0),
            (483.37, 0, 3808, null),
            // 狂暴循環每輪多一層增傷〔FF Logs〕。
            (590.85, 0, 2550, 1), (609.97, 0, 2550, 2), (631.15, 0, 2550, 3)
        };
        /// <summary>
        /// 召喚出來的武器要握到揮擊為止，連踢要一直踢到收腳〔遊戲資料：下一招的起手姿勢〕〔實戰影片〕。47 是 mon_sp_b_loop，113 是 mon_sp_c_loop。
        /// </summary>
        internal static readonly Dictionary<uint, (byte State, double After)> Poses = new Dictionary<uint, (byte, double)>
        {
            [46114] = (47, 5.35), [46115] = (47, 5.35), [47035] = (47, 5.35), [46140] = (113, 1.73), [46173] = (113, 1.73)
        };
        internal static readonly HashSet<uint> PoseEnders = new HashSet<uint> { 46090, 46091, 46093, 46094, 46110, 46176, 46175 };
        /// <summary>轟擊起讀後的揮擊：鐮刀兩下、斧一下〔FF Logs〕。</summary>
        internal const double ScytheSwing1 = 8.1, ScytheSwing2 = 8.3, AxeSwing = 8.1;

        internal const double Enrage = 654.7, EnrageHit = 662.9;

        /// <summary>
        /// 臺詞：時間、列、是不是解說員。內容取自〔遊戲資料〕，時間是拿遊戲內的語音檔和〔實戰影片〕的聲音比對出來的。
        /// 第 16 句說兩次；第 28 句在影片裡沒有出現，所以不播。
        /// </summary>
        internal static readonly (double At, uint Row, bool Commentator)[] Dialogue =
        {
            (1.0, 0, true), (7.5, 1, true), (17.5, 2, false), (35.3, 3, false), (61.5, 9, true), (68.9, 7, false), (75.9, 10, false), (117.9, 6, true),
            (126.0, 11, false), (135.7, 5, false), (152.3, 4, true), (174.0, 12, false), (182.8, 13, false), (191.0, 8, true), (214.4, 14, true), (224.8, 15, false),
            (231.2, 17, true), (239.1, 16, false), (288.9, 18, false), (335.8, 21, false), (349.3, 20, true), (362.0, 19, false), (367.5, 22, true), (455.7, 23, false),
            (472.2, 24, true), (479.2, 25, true), (531.1, 26, false), (590.8, 16, false), (599.2, 27, true), (630.2, 29, false)
        };
    }
}
