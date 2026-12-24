namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P3 完整流程的時間表（繁中服分支新增，2026-12-14）。單位為秒，零點是「融合」：
    /// 地獄審判開始讀條往前 14.35 秒（和 P3Full 的時間相同）。資料集中在這裡並標註來源，預設本身只負責演出；
    /// 修改數值時請同步更新 Simulant.Tests 的對照測試。
    /// </summary>
    internal static class P3Schedule
    {
        /// <summary>
        /// 暗之巫女可以被拉動（跟隨一仇）的空檔，(開始, 結束)。〔FF Logs〕9 場公開紀錄裡暗之巫女的座標（變動超過 0.3 公尺）：
        /// 瞬移到場中（約 21.9～22.1）、碎靈一擊的跳躍與返回（約 127.4～130.9）、至黑之舞的跳躍（約 146.6～148.0）是固定機制；
        /// 被拉動的只有這三段，場數依序是 3、7、2 場（第一段 3 場都在 2 公尺內）。每段取有移動的各場裡最早的開始與最晚的結束。
        /// 其他時間 9 場都沒有被拉動，所以只面向一仇（TurnToTank）。〔推論〕首領一招接一招沒有多餘的空檔，所以清單只收紀錄裡真的移動過的時段。
        /// </summary>
        internal static readonly (double Start, double End)[] MovableWindows = { (100.97, 102.56), (152.23, 153.95), (161.53, 162.68) };

        /// <summary>
        /// 這個空檔是否連模擬坦克拿一仇時也拖動首領（繁中服分支，2026-12-23，使用者決定照紀錄拖動）。
        /// 〔FF Logs〕9 場的首領座標：
        /// 152.23～153.95 有 8 場移動，從離場中約 10 米處往場中 0.9～5.3 米（153.59 脈衝星震波開始讀條就停）；
        /// 161.53～162.68 有 2 場，繼續往場中 2.6～4.0 米（162.11 記憶終結開始讀條就停）。
        /// 100.97～102.56 有 3 場，但首領就在場中附近 2 米內，沒有明確的目的地，不拖〔自訂〕。
        /// 這裡的場數和 MovableWindows 註解的 3、7、2 場算法不同：同樣是移動超過 0.3 公尺才算，但這裡是 2026-12-23 用每段前後的首領座標重算，第二段因此是 8 場。
        /// </summary>
        internal static bool NpcPulls(double windowStart) => windowStart == 152.23 || windowStart == 161.53;

        /// <summary>
        /// 161.53 的空檔前，空閒的一仇坦克先走到場中另一側的時間：啟示最後的集合站位（P3-2 的 49.1 秒）一結束就出發，
        /// <see cref="LastDragArriveBy"/> 前就位〔自訂〕，空檔一開始首領就跟著走。
        /// </summary>
        internal const double LastDragMoveAt = ApocalypseAt + 49.1;
        internal const double LastDragArriveBy = 161.4;

        /// <summary>
        /// 啟示（P3-2）的零點：黑暗狂水開始讀條。〔FF Logs〕9 場中位數（範圍 109.46～109.81）。
        /// 原本 109.46 取自一場紀錄，P3-2 段內的讀條、跳躍因此比 9 場中位數早 0.15～0.29 秒；
        /// P3-2 段內的時間以黑暗狂水開始讀條為 0 對照 9 場都在 0.2 秒內，所以只移起點、不改 P3-2。
        /// </summary>
        internal const double ApocalypseAt = 109.63;

        /// <summary>
        /// 暗之巫女的普攻（0x9D48），P3 完整自己排的部分（時間壓縮·絕之後、啟示之前，以及啟示之後）。〔FF Logs〕9 場中位數，9 場都有。
        /// 啟示段內的三次在 <see cref="ApocalypseAutoAttacks"/>，由 P3-2 自己排（單獨練習也有）。
        /// </summary>
        internal static readonly double[] AutoAttacks = { 83.81, 91.88, 99.94, 102.97, 108.02, 160.37 };

        /// <summary>
        /// 啟示（P3-2）段內的普攻，以黑暗狂水開始讀條為 0。〔FF Logs〕9 場中位數（以黑暗狂水開始讀條逐場對齊），9 場都有。
        /// </summary>
        internal static readonly double[] ApocalypseAutoAttacks = { 6.47, 13.52, 42.69 };
    }
}
