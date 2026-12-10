namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕伊甸 P1 完整流程的時間表（繁中服分支新增）。單位為秒，以開怪為零點。
    /// 資料集中在這裡並標註來源，預設本身只負責演出；修改數值時請同步更新 Simulant.Tests 的對照測試。
    /// <para>來源代號：</para>
    /// <para>〔FFLogs〕公開記錄 RrMJFhDNnHYkVfL1 第 3 場的事件時間（讀條開始），精確到毫秒。</para>
    /// <para>〔cactbot〕futures_rewritten.txt 的時間軸。</para>
    /// <para>〔截圖〕使用者提供的減傷時間軸截圖，精度 1 秒。</para>
    /// <para>〔原作者〕沿用原作者 P1-3 罪壤斷預設的數值。</para>
    /// </summary>
    internal static class P1Schedule
    {
        /// <summary>暴風破＋連鎖爆印銘刻開始讀條。〔FFLogs〕</summary>
        internal const double OpeningCastAt = 7.18;
        /// <summary>樂園絕技開始讀條。〔FFLogs〕</summary>
        internal const double UtopianSkyAt = 31.11;
        /// <summary>暴風破（分身）開始讀條，之後接光輪召喚。〔FFLogs〕</summary>
        internal const double ImageCyclonicAt = 48.9;
        /// <summary>本體重新出現。〔FFLogs〕</summary>
        internal const double BossReturnsAt = 80.27;
        /// <summary>第一次光焰圓光開始讀條。〔FFLogs〕</summary>
        internal const double FirstGloryAt = 81.52;
        /// <summary>罪壤斷開始讀條。〔FFLogs〕</summary>
        internal const double FallOfFaithAt = 93.05;
        /// <summary>第二次光焰圓光開始讀條。〔FFLogs〕</summary>
        internal const double SecondGloryAt = 117.06;
        /// <summary>最後一次連鎖爆印銘刻開始讀條，之後接踩塔。〔FFLogs〕</summary>
        internal const double LastTankbusterAt = 125.57;
        /// <summary>狂暴開始讀條。〔cactbot〕；〔截圖〕標示 2:35（155 秒），兩者不一致，尚未確認。</summary>
        internal const double EnrageAt = 150.5;

        /// <summary>光焰圓光的讀條秒數。〔FFLogs〕</summary>
        internal const float GloryCast = 5;
        /// <summary>狂暴的讀條秒數。〔cactbot〕（150.5 開始、160.2 結算）</summary>
        internal const float EnrageCast = 9.7f;

        /// <summary>
        /// 首領普攻的時間。前八次為〔FFLogs〕；最後兩次那場記錄已打完 P1，改依〔截圖〕，精度 1 秒。
        /// 罪壤斷前後的三次由罪壤斷預設自己安排（〔原作者〕），不在這張表裡。
        /// </summary>
        internal static readonly double[] AutoAttacks = { 0.05, 3.08, 6.11, 26.65, 29.68, 81.43, 124.01, 132.17, 146.3, 149.3 };

        /// <summary>「擊殺時間」選項的預設值：狂暴讀條約一半時擊殺（使用者指定）。</summary>
        internal const int DefaultKillTime = 155;
    }
}
