namespace Simulant.Simulation.Runtime
{
    // 繁中服分支（2026-12-23）：誰拿一仇時首領會跟著走。只算資料，不讀遊戲記憶體。
    internal static class DragRules
    {
        /// <summary>小隊前兩個位子（MT、ST）。坦克都倒下、一仇換成其他模擬隊員時不拖動。</summary>
        internal const int TankSeats = 2;

        internal static bool IsTankSeat(int slot) => slot >= 0 && slot < TankSeats;

        /// <summary>
        /// 首領是否跟著這位一仇走：練習者本人（非示範模式）一律可以；MT、ST 位子只有在模擬坦克也能拖動的空檔可以。
        /// </summary>
        /// <param name="slot">一仇在小隊裡的位子，不在小隊裡時為 -1。</param>
        /// <param name="self">練習者的位子。</param>
        /// <param name="demo">示範模式：練習者的位子由替身坐，照模擬隊員處理。</param>
        /// <param name="npcWindow">現在是模擬坦克也能拖動的空檔。</param>
        /// <param name="uptime">這一場套用空檔站位；改版前錄的重播為 false，照舊不拖動。</param>
        internal static bool MayPull(int slot, int self, bool demo, bool npcWindow, bool uptime)
            => slot >= 0 && !demo && slot == self || npcWindow && uptime && IsTankSeat(slot);
    }
}
