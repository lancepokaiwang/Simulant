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

        /// <summary>
        /// 前半的首領普攻。目標是當下的仇恨第一位。首領讀條與機制演出期間不普攻，所以間隔不固定。
        /// </summary>
        internal static readonly double[] FrontAutoAttacks =
        {
            0.11, 3.15, 6.19, 19.36, 22.40, 30.44, 33.48, 41.52, 44.56, 52.60, 60.96, 64.00, 87.36, 95.40, 98.44, 126.87, 129.91
        };
    }
}
