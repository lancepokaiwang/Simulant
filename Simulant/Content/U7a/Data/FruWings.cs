// 繁中服分支新增（2026-12-23）：絕 光暗未來殲滅戰首領傷害，騎士開翅膀（武裝戍衛）時隊伍有沒有空集合。
// 時間本身在 FruIncomingData（產生的檔案，不手動修改）的 1176 狀態。
namespace Simulant.Content.U7a.Data
{
    internal static class FruWings
    {
        /// <summary>
        /// 這個時間（階段零點起算）的翅膀，隊伍要不要集合、練習者要不要站進範圍才有減傷。
        /// P2 81.79 秒是光之暴走，每個人都在自己的機制站位上，只演出、照紀錄給減傷。〔推論：依模擬的站位〕
        /// P2 257.88 秒（永久冰晶打破後，延續到 P3 開頭）與 P5 214.20 秒沒有機制站位。
        /// </summary>
        internal static bool WingNeedsPosition(int phase, double at)
            => phase == 2 && at > 200 || phase == 3 || phase == 5;
    }
}
