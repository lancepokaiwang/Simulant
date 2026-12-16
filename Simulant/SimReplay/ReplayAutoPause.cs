namespace Simulant.SimReplay
{
    /// <summary>
    /// 重播到目標點自動暫停（繁中服分支新增，重播跳轉）：對上紀錄之後，第一次播到 pauseAt 時觸發一次。
    /// 使用者自己暫停再繼續、或已經觸發過，都不會再觸發。
    /// </summary>
    internal sealed class ReplayAutoPause
    {
        private readonly double? _pauseAt;
        private bool _fired;

        internal ReplayAutoPause(double? pauseAt) => _pauseAt = pauseAt;

        internal bool ShouldFire(bool aligned, double recordedNow)
        {
            if (_fired || !_pauseAt.HasValue || !aligned || recordedNow < _pauseAt.Value)
                return false;
            _fired = true;
            return true;
        }
    }
}
