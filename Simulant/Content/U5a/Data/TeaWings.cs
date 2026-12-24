// 繁中服分支新增（2026-12-23）：絕 亞歷山大殲滅戰首領傷害，騎士開翅膀（武裝戍衛）時隊伍有沒有空集合。
// 時間本身在 TeaIncomingData（產生的檔案，不手動修改）的 1176 狀態；只有配置 B、D 的 ST 是騎士。
namespace Simulant.Content.U5a.Data
{
    internal static class TeaWings
    {
        /// <summary>
        /// 這個時間的翅膀，隊伍要不要集合、練習者要不要站進範圍才有減傷。每一段都有隊員在走或停在機制站位上，
        /// 所以都只演出，減傷照紀錄給（逐段的理由見 docs/開發說明/10-絕 亞歷山大殲滅戰.md〈騎士開翅膀〉）。
        /// 新增配置或機制改動後有空檔時，在這裡放行那一段。
        /// </summary>
        internal static bool WingNeedsPosition(TeaIncomingSegment segment, double at) => false;
    }
}
