using Simulant.Core;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Threading;

namespace Simulant.UI
{
    public partial class SimulantUI
    {
        private OpeningCountdown _countdown;
        private CountdownOverlay _countdownOverlay;
        private IntPtr _replayGameWindow;

        // 排程執行緒只交付當輪時鐘。視窗由 ACT 原有的介面計時器建立、重畫和釋放。
        internal void ShowOpeningCountdown(OpeningCountdown countdown)
            => Interlocked.Exchange(ref _countdown, countdown);

        private void PreviewCountdown()
        {
            var current = Volatile.Read(ref _countdown);
            if (current == null || current.IsPreview)
                Interlocked.CompareExchange(ref _countdown, OpeningCountdown.Preview(), current);
        }

        private void UpdateCountdown()
        {
            var countdown = Volatile.Read(ref _countdown);
            try
            {
                if (!_host.Disposed && presetControl.ReplayLoading)
                {
                    var client = WindowFocus.ReplayClient(_host.GameProcessId, ref _replayGameWindow);
                    if (client.Width < 160 || client.Height < 120)
                        _countdownOverlay?.Hide();
                    else
                    {
                        if (_countdownOverlay == null)
                            _countdownOverlay = new CountdownOverlay();
                        _countdownOverlay.ShowLoading(client);
                    }
                    return;
                }
                if (countdown == null)
                {
                    if (_countdownOverlay != null)
                        DisposeCountdownOverlay();
                    return;
                }
                var frame = countdown.Read();
                if (frame.HasValue && !_host.Disposed)
                {
                    var target = WindowFocus.ForegroundClient(_host.GameProcessId, countdown.IsPreview);
                    if (target.Width < 160 || target.Height < 120)
                        _countdownOverlay?.Hide();
                    else
                    {
                        bool first = _countdownOverlay == null;
                        if (first)
                            _countdownOverlay = new CountdownOverlay();
                        _countdownOverlay.ShowFrame(target, frame.Value);
                        if (first)
                            _host.FileLog?.Write(LogType.Verbose, $"[本機開場倒數] {(countdown.IsPreview ? "預覽" : "模擬")}，首次顯示剩餘 {frame.Value.Number} 秒。");
                    }
                    return;
                }
            }
            catch (Exception error)
            {
                _host.LogWarning("開場倒數顯示失敗，保留聊天提示：" + error.Message);
            }

            // 停止和重試可能恰好在這一拍之間發生，不能清掉新的一輪。
            Interlocked.CompareExchange(ref _countdown, null, countdown);
            DisposeCountdownOverlay();
        }

        private void DisposeCountdownOverlay()
        {
            var overlay = _countdownOverlay;
            _countdownOverlay = null;
            overlay?.Dispose();
        }

        private void CloseCountdown()
        {
            Interlocked.Exchange(ref _countdown, null);
            DisposeCountdownOverlay();
        }
    }
}
