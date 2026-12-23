namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰整場戰鬥的時間表（繁中服分支新增）。時間單位為秒，以開怪為零點，
    /// 取自使用者提供的 ACT 記錄檔（2026-12-10）中打完的那一場；各機制的時間是首領開始讀條的時間。
    /// </summary>
    internal static class NecronSchedule
    {
        // ── 前半（開場到大十字之前）──
        internal const double BlueShockwave1 = 7.26;
        internal const double FearOfDeath1 = 23.47;
        internal const double ColdGrip1 = 33.61;
        internal const double MementoMori1 = 46.79;
        internal const double SoulReaping1 = 65.11;
        /// <summary>第二次青藍之魂：儲存的技能一定與第一次相反（攻略），要到 Blight2 才放出來。</summary>
        internal const double SoulReaping2 = 80.30;
        internal const double FearOfDeath2 = 87.44;
        internal const double EndsEmbrace1 = 98.58;
        internal const double BlueShockwave2 = 106.72;
        /// <summary>放出第二次青藍之魂的二重波／四重波。記錄檔的四場都是二重波。</summary>
        internal const double Blight2 = 118.92;
        /// <summary>大十字開始讀條。</summary>
        internal const double GrandCross = 133.04;

        // ── 中段 ──
        internal const double Neutron1 = 177.29;
        /// <summary>
        /// 永世黑暗開始讀條（9.7 秒）。〔記錄檔〕小怪全部倒下後首領先恢復成可以選中（239.67），接著讀條；
        /// 249.72 讀完，首領自己放出技能的演出（AE24，沒有傷害）；256.05 首領變成不能選中，256.14 全體傷害（AE25，由另一個實體打出），
        /// 接著實戰把每個人送到個人場地；309.49 首領恢復成可以選中。
        /// </summary>
        internal const double EternalDarkness = 239.76;
        internal const double EternalDarknessEffect = 249.72;
        internal const double EternalDarknessUntargetable = 256.05;
        internal const double EternalDarknessDamage = 256.14;
        internal const double BossTargetableAgain = 309.49;
        /// <summary>
        /// 首領重新出現。〔記錄檔〕永世黑暗放完後首領會消失（264.39 模型狀態變成隱藏；玩家被送走後它從畫面上移除），
        /// 回到場地時：307.17 模型狀態恢復、307.43 播放動作時間軸 0x11D1（ActorControl 0x197），309.49 恢復成可以選中。
        /// 模擬器裡首領在永世黑暗的演出結束後一樣會消失（2026-12-11 使用者實測），所以要照這個順序讓它回來。
        /// </summary>
        internal const double BossVisibleAgain = 307.17;
        internal const double BossReappears = 307.43;
        internal const uint BossReappearTimeline = 0x11D1;
        /// <summary>
        /// 個人場地階段選擇略過時的範圍。從首領完全消失之後，到第一次黑暗巨腕之前。
        /// 縮短時只留下 PersonalArenaPause 秒的空檔（首領大約消失 8 秒後重新出現）。
        /// </summary>
        // 2026-12-11 使用者實測：原本從 257 秒就開始略過，首領消失前「粒子特效越來越濃」的演出（到 264.39 秒才完全消失）被切掉，
        // 變成突然消失、大約一秒後又出現。改成等首領完全消失後才略過，並把消失的時間拉長到約 8 秒。
        internal const double PersonalArenaFrom = 265.5;
        internal const double PersonalArenaTo = 311;
        internal const double PersonalArenaPause = 11;

        // 7 場 ACT 紀錄。永世黑暗起讀後約 30 秒，八人各自得到 50 秒死亡宣告。
        // 參考場全員提前離開。練習時不縮短倒數，留到 319.86 秒，讓後半完整順延。
        internal const double PersonalArenaStart = EternalDarkness + 30.10;
        internal const int PersonalArenaDuration = 50;
        internal const double PersonalArenaExtension = 13;
        internal const uint PersonalTankHp = 485814;
        internal const double PersonalInterruptAt = 5.25;
        internal const double PersonalBusterAt = 12.30;
        internal const double PersonalBusterInterval = 7.15;
        internal const double PersonalBleedAt = 6;
        internal const double PersonalSlowAt = 13;

        // 延長的個人房間期間不可讓輸出表的時間倒退。
        internal static double RecordedTime(double at, double from, double skip)
            => at < from ? at : System.Math.Max(from, at + skip);

        internal static int PersonalHandCount(int slot) => slot < 4 ? 1 : 2;

        internal static bool PersonalCanExit(int defeated, int slot, int gates, double elapsed)
            => defeated == PersonalHandCount(slot) && gates == 3 && elapsed < PersonalArenaDuration;
        /// <summary>〔記錄檔〕首領的模型在這時變成隱藏（永世黑暗讀完後 14.67 秒）。</summary>
        internal const double BossHidden = 264.39;

        // ── 後半（永世黑暗的個人場地結束之後）──
        /// <summary>第一次黑暗巨腕（兩隻），接著在安全的那一排放引導之翼的觸手，再躲暗黑死腕。</summary>
        internal const double Grasp1 = 315.17;
        internal const double EndsEmbrace2 = 324.29;
        internal const double ColdGrip2 = 330.41;
        /// <summary>第一次青藍連魂（接靈魂輪轉與青藍浪潮）。</summary>
        internal const double SoulChain1 = 344.58;
        /// <summary>第一次青藍環波（五個月環），期間有第二次黑暗巨腕（一隻）與單獨的青藍之魂。</summary>
        internal const double RingWave1 = 393.49;
        internal const double Grasp2 = 403.14;
        internal const double SoulReaping3 = 414.75;
        /// <summary>放出第三次青藍之魂的二重波／四重波，緊接在第五個月環之後。記錄檔的兩場都是二重波。</summary>
        internal const double Blight3 = 427.93;
        /// <summary>群體恐慌（十座塔），同時有死亡警告（這次不接黑暗一擊）與青藍衝擊。</summary>
        internal const double MassPanic1 = 442.05;
        internal const double MementoMori2 = 448.18;
        internal const double BlueShockwave3 = 457.83;
        // 以下是「機制復讀」，只有打完的那一場有記錄。
        internal const double ColdGrip3 = 470.04;
        internal const double SoulChain2 = 483.22;
        internal const double FearOfDeath3 = 527.07;
        /// <summary>第二次青藍環波（四個月環），期間有兩次黑暗巨腕：先兩隻、再一隻。</summary>
        internal const double RingWave2 = 539.22;
        internal const double Grasp3 = 546.38;
        internal const double Grasp4 = 555.99;
        internal const double MementoMori3 = 570.60;
        internal const double ColdGrip4 = 584.86;
        /// <summary>第二次大十字開始讀條；那一場在 610 秒左右打完。</summary>
        internal const double GrandCross2 = 597.06;
        /// <summary>〔記錄檔〕那一場在第二次大十字進行到一半時把首領打倒（場地破壞後約 5 秒）。之後的內容記錄檔沒有。</summary>
        internal const double LoggedKill = 610.42;
        // ── 第二次大十字之後 ──
        // 〔記錄檔 2026-12-11 最後一場〕打到狂暴開始讀條：大十字 592.47 → 中子環 636.72（+44.25，和第一次相同）→
        //   中子環讀完 643.68 → 場地恢復 646.22 → 全體傷害 646.31 → 狂暴（永世黑暗 AE45，讀條列 9.7 秒）655.91（中子環讀條後 19.19 秒）。
        //   那一場在狂暴讀到 2.9 秒時把首領打倒，所以沒有狂暴結算的記錄。第二次大十字各段的時間和第一次完全相同（誤差 0.02 秒以內）。
        // 〔cactbot 時間軸（OverlayPlugin/cactbot，提交 36b206c）〕狂暴在中子環讀完後 22.3 秒結算，換算是開始讀條後 10.07 秒。
        // 首領在這一段的普攻（見 AutoAttacks）和第一次大十字的間隔相同。
        /// <summary>第二次大十字之後的中子環開始讀條。</summary>
        internal const double Neutron2 = GrandCross2 + 44.25;
        /// <summary>狂暴開始讀條。</summary>
        internal const double Enrage = Neutron2 + 19.19;
        internal const float EnrageCastShown = 9.7f;
        /// <summary>狂暴的永世黑暗結算（cactbot 的時間）。</summary>
        internal const double EnrageEffect = Neutron2 + 6.96 + 22.3;
        /// <summary>串接流程結束的時間：狂暴結算之後。</summary>
        internal const double EndingEndsAt = EnrageEffect + 3;

        /// <summary>
        /// 整場的首領普攻（2026-12-10 打完的那一場；那一場在 610 秒結束，之後的取自 2026-12-11 最後一場）。目標是當下的仇恨第一位。194.40 到 330.32 之間是小怪與個人場地階段，首領不普攻。
        /// </summary>
        internal static readonly double[] AutoAttacks =
        {
            0.11, 3.15, 6.19, 19.36, 22.40, 30.44, 33.48, 41.52, 44.56, 52.60, 60.96, 64.00, 87.36, 95.40, 98.44, 126.87, 129.91,
            144.08, 147.12, 150.16, 156.19, 159.23, 162.27, 167.28, 170.32, 173.36, 176.40, 188.33, 191.36, 194.40,
            330.32, 338.37, 341.41, 344.45, 388.35, 391.39, 398.44, 401.48, 409.53, 412.56, 421.81, 424.85, 435.88, 438.92,
            469.95, 478.00, 481.03, 526.98, 535.03, 538.06, 545.13, 553.17, 561.22, 564.25, 567.29, 570.33, 578.38, 590.45, 593.49, 596.52, 608.09,
            // 以下是 2026-12-11 最後一場的時間，換算到這一場的第二次大十字（597.06）之後；間隔和第一次大十字相同。
            611.13, 614.17, 620.21, 623.25, 626.29, 631.29, 634.33, 637.37, 640.41, 652.33, 655.37, 658.40
        };

        /// <summary>
        /// 前半的首領普攻。目標是當下的仇恨第一位。首領讀條與機制演出期間不普攻，所以間隔不固定。
        /// </summary>
        internal static readonly double[] FrontAutoAttacks =
        {
            0.11, 3.15, 6.19, 19.36, 22.40, 30.44, 33.48, 41.52, 44.56, 52.60, 60.96, 64.00, 87.36, 95.40, 98.44, 126.87, 129.91
        };
    }
}
