namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕伊甸 P2 完整流程的時間表（繁中服分支新增）。單位為秒；各值的零點在各自的註解寫明。
    /// 來源：〔FF Logs〕9 場公開通關紀錄的事件時間（取中位數）。修改數值時請同步更新 Simulant.Tests 的對照測試。
    /// </summary>
    internal static class P2Schedule
    {
        /// <summary>
        /// 光之失控開始讀條的時間，零點是 P2 場地切換。〔FF Logs〕9 場中位數。
        /// 2026-12-14 使用者決定由 127.92（單一場次的值）改為 9 場中位數。
        /// </summary>
        internal const double LightRampantAt = 127.82;

        /// <summary>四劍斬開始讀條後第一次普攻的秒數。〔FF Logs〕9 場 12.15～12.22。</summary>
        internal const double FirstAutoAfterSlap = 12.2;

        /// <summary>
        /// 絕對零度開始讀條前幾秒的兩次普攻（由早到晚）。〔FF Logs〕9 場 −6.35～−6.31、−3.31～−3.29。
        /// </summary>
        internal static readonly double[] AutosBeforeAbsoluteZero = { 6.33, 3.30 };

        /// <summary>絕對零度開始讀條前幾秒的原地跳躍。〔FF Logs〕9 場 −2.96～−2.93，位置不變。</summary>
        internal const double InPlaceJumpBeforeAbsoluteZero = 2.94;

        /// <summary>
        /// 神聖射線開始讀條距離鑽石星塵起點的秒數（P21钻石星尘.AddRay 的 52.409 秒），MT 在這時挑釁拿回冰巫女。
        /// 〔FF Logs〕5 場在 P2 +77.8～82.9 秒挑釁拿回；取讀條開始是〔自訂〕。
        /// </summary>
        internal const double TakeBackAfterDiamondDust = 52.409;

        /// <summary>
        /// 絕對零度讀完時冰巫女剩餘血量的上限（百分比）：沒有低於這個值就全滅（繁中服分支，2026-12-16）。
        /// 〔使用者說明〕讀條結束時血量沒有少於 20% 就團滅；〔cactbot〕時間軸把絕對零度標成「(enrage)」；
        /// 〔FF Logs〕9 場通關紀錄在絕對零度開始讀條時冰巫女都剩 10.5～15.6%。
        /// </summary>
        internal const double AbsoluteZeroHpLimit = 20;

        /// <summary>絕對零度讀完時剩 percent% 血量是否全滅：沒有低於 <see cref="AbsoluteZeroHpLimit"/> 就全滅。</summary>
        internal static bool AbsoluteZeroWipes(double percent) => percent >= AbsoluteZeroHpLimit;
    }
}
