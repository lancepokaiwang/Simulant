using System;

namespace Simulant.Content.U7a.Data
{
    /// <summary>「P1～P5 全程」從哪個階段開始（繁中服分支，2026-12-17，使用者要求）。預設值必須是 P1：舊的重播檔沒有這個選項。</summary>
    internal enum FruStartPhase
    {
        P1 = 0,
        P2,
        P3,
        P4,
        P5
    }

    /// <summary>「P1～P5 全程」起始階段與開場倒數的純邏輯（繁中服分支，2026-12-17）。</summary>
    internal static class FullRunStart
    {
        /// <summary>
        /// 從 P2～P5 開始時，零點前至少留幾秒讓首領與機制實體生成好〔自訂〕，和 P1 完整的開場相同。
        /// 外掛日誌：全程換階段時在零點前 1.5 秒開始生成，P2～P5 都趕得上；P5 另外要 2.2 秒的開場擊倒。
        /// </summary>
        private const double MinimumLeadIn = 4;

        public static int PhaseIndex(FruStartPhase start) => (int)start - 1;

        public static double LeadIn(int countdown) => Math.Max(MinimumLeadIn, countdown);


    }
}
