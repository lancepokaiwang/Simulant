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
    /// <para>〔九場〕2026-12-12 用九場 FF Logs 公開通關紀錄（含日服）校正：以樂園絕技開始讀條（31.11）對齊，取九場的中位數。
    /// 九場之間相差多在 0.3 秒內。改動的是開場讀條、第二次光焰圓光、最後一次連鎖爆印銘刻、狂暴讀條與普攻；其餘和九場相差 0.02 秒內，沒有改。</para>
    /// </summary>
    internal static class P1Schedule
    {
        /// <summary>暴風破＋連鎖爆印銘刻開始讀條。〔九場〕（原本 7.18〔FFLogs〕）</summary>
        internal const double OpeningCastAt = 7.43;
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
        internal const double SecondGloryAt = 116.96;
        /// <summary>最後一次連鎖爆印銘刻開始讀條，之後接踩塔。〔FFLogs〕</summary>
        internal const double LastTankbusterAt = 125.48;
        /// <summary>狂暴開始讀條。〔九場〕其中五場拖到狂暴，都在樂園絕技後 119.95～120.13 秒開始讀（原本 150.5〔cactbot〕，截圖標示 2:35）。</summary>
        internal const double EnrageAt = 151.12;

        /// <summary>光焰圓光的讀條秒數。〔FFLogs〕</summary>
        internal const float GloryCast = 5;
        /// <summary>狂暴的讀條秒數。〔cactbot〕（150.5 開始、160.2 結算）</summary>
        internal const float EnrageCast = 9.7f;

        /// <summary>
        /// 首領普攻的時間。〔九場〕的中位數（最後兩次只有拖到狂暴的五場有）。原本前八次為〔FFLogs〕、最後兩次依〔截圖〕。
        /// 罪壤斷前後的三次由罪壤斷預設自己安排（〔原作者〕），不在這張表裡。
        /// </summary>
        internal static readonly double[] AutoAttacks = { 0.29, 3.32, 6.36, 26.85, 29.87, 81.42, 123.92, 132.87, 146.02, 149.04 };

        /// <summary>
        /// 首領「跳回場中」的時間（兩次）。從 P1完整 搬來（繁中服分支：讓空檔清單與跳回時間放在同一處，測試能核對）。〔FF Logs〕
        /// </summary>
        internal static readonly double[] ReturnToCenterAt = { 28.45, 132.95 };

        /// <summary>
        /// 首領可以被拉動（跟隨一仇）的空檔，(開始, 結束)，單位秒。繁中服分支：原本整場持續跟隨一仇，
        /// 但 〔FF Logs〕9 場公開紀錄裡，首領只在三種時候離開場中：開怪拉怪（0～7.43，由 P1完整 原本的 MoveAndFace 處理，不在這張清單）、
        /// 約 27 秒普攻後到跳回場中（3 場）、約 146 秒普攻後到狂暴讀條（3 場）；其他時間 9 場都沒離開場中（0.3 公尺內）。
        /// 空檔從該次普攻開始、到下一個動作（跳回場中／狂暴讀條）為止。
        /// 〔推論〕首領一招接一招沒有多餘的空檔，所以清單只收紀錄裡真的移動過的時段。
        /// </summary>
        internal static readonly (double Start, double End)[] MovableWindows = { (26.85, 28.45), (146.02, 151.12) };

        /// <summary>「擊殺時間」選項的預設值：日野打法建議狂暴讀到約 2/3 時擊殺（使用者說明，2026-12-12；原本是讀到一半的 155）。</summary>
        internal const int DefaultKillTime = 158;
    }
}
