namespace Simulant.Content.U7a.Data
{
    /// <summary>連鎖爆印銘刻的處理方式（繁中服分支，使用者要求 2026-12-14）：換 T 或被點名的坦克自己吃。</summary>
    internal enum PowderMarkHandling
    {
        TankSwap,
        Solo
    }

    /// <summary>連鎖爆印銘刻處理方式的純邏輯（繁中服分支，模擬重播）。</summary>
    internal static class PowderMarkData
    {
        /// <summary>
        /// 舊版（tc.6）的「讀條中換 T」勾選轉成處理方式：勾選是換 T，沒勾是不換（Solo）。
        /// 舊重播檔的「不換 T」不能變成換 T，三個舊屬性（P10、P15、全程）共用這個對應。
        /// </summary>
        internal static PowderMarkHandling FromLegacyTankSwap(bool tankSwap)
            => tankSwap ? PowderMarkHandling.TankSwap : PowderMarkHandling.Solo;
    }
}
