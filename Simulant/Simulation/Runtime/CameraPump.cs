using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Simulant.Simulation.Runtime
{
    /// <summary>遊戲畫面的幀數（每畫一幀加一）；讀不到時回傳 false。</summary>
    internal interface IFrameCounter
    {
        bool TryRead(out uint frame);
    }

    /// <summary>
    /// 決定這一刻要不要寫鏡頭（繁中服分支，2026-12-15，P4→P5 鏡頭演出）：遊戲每畫一幀寫一次，
    /// 幀數讀不到或超過 <see cref="StallSeconds"/> 沒變（遊戲卡住、外掛的每幀掛鉤沒在跑）時，改成每 <see cref="FallbackSeconds"/> 寫一次。
    /// </summary>
    internal sealed class FramePacer
    {
        /// <summary>幀數多久沒變就改用固定間隔。〔自訂：10 fps 以下才算停住〕</summary>
        internal const double StallSeconds = 0.1;

        /// <summary>沒有幀數可跟時的寫入間隔。〔自訂〕</summary>
        internal const double FallbackSeconds = 1.0 / 120;

        private uint? _frame;
        private double _frameChangedAt = double.NegativeInfinity;
        private double _tickedAt = double.NegativeInfinity;

        /// <param name="frame">目前的幀數；讀不到時是 null。</param>
        /// <param name="now">目前時間（秒）。</param>
        internal bool ShouldTick(uint? frame, double now)
        {
            if (frame.HasValue && frame != _frame)
            {
                _frame = frame;
                _frameChangedAt = now;
                _tickedAt = now;
                FollowingFrames = true;
                return true;
            }

            if (now - _frameChangedAt < StallSeconds || now - _tickedAt < FallbackSeconds - 1e-9)
                return false;
            _tickedAt = now;
            FollowingFrames = false;
            return true;
        }

        /// <summary>最近一次是不是因為畫面換幀才寫（否則是固定間隔）。</summary>
        internal bool FollowingFrames { get; private set; }
    }

    /// <summary>
    /// 在自己的背景執行緒上跟著畫面反覆執行 tick（繁中服分支，2026-12-15，P4→P5 鏡頭演出）：
    /// 使用者回報鏡頭演出「幀率很低」，原因是排程器的輪詢實際約 47 毫秒才一次（Windows 計時器的精度約 15.6 毫秒）。
    /// tick 回傳 false 時結束；tick 擲出例外時結束並回報（不能讓背景執行緒的例外讓 ACT 當掉）。
    /// 執行期間把 Windows 計時器精度調成 1 毫秒（timeBeginPeriod），結束時還原。
    /// </summary>
    internal sealed class CameraPump
    {
        private readonly IFrameCounter _frames;
        private readonly Func<bool> _tick;
        private readonly Action<Exception> _failed;
        private readonly FramePacer _pacer = new FramePacer();
        private Thread _thread;
        private volatile bool _stopping;
        private volatile bool _running;

        internal CameraPump(IFrameCounter frames, Func<bool> tick, Action<Exception> failed = null)
        {
            _frames = frames ?? throw new ArgumentNullException(nameof(frames));
            _tick = tick ?? throw new ArgumentNullException(nameof(tick));
            _failed = failed;
        }

        internal bool Running => _running;

        /// <summary>最近一次寫入是不是跟著遊戲畫面（否則是固定間隔）。只在 tick 裡讀。</summary>
        internal bool FollowingFrames => _pacer.FollowingFrames;

        internal void Start()
        {
            if (_thread != null)
                throw new InvalidOperationException("鏡頭演出的執行緒已經啟動過。");
            _running = true;
            _thread = new Thread(Run) { IsBackground = true, Name = "Simulant camera" };
            _thread.Start();
        }

        /// <summary>要求結束並等它結束（最多 1 秒）；從 tick 裡呼叫時只要求結束。可以重複呼叫。</summary>
        internal void Stop()
        {
            _stopping = true;
            if (_thread != null && Thread.CurrentThread != _thread)
                Join(1000);
        }

        internal bool Join(int milliseconds) => _thread == null || _thread.Join(milliseconds);

        private void Run()
        {
            var precise = false;
            try
            {
                precise = TimeBeginPeriod(1) == 0;
                var clock = Stopwatch.StartNew();
                while (!_stopping)
                {
                    uint? frame = null;
                    if (_frames.TryRead(out var value))
                        frame = value;
                    if (_pacer.ShouldTick(frame, clock.Elapsed.TotalSeconds))
                    {
                        if (_stopping || !_tick())
                            break;
                        continue;
                    }

                    Thread.Sleep(1);
                }
            }
            catch (Exception error)
            {
                try
                {
                    _failed?.Invoke(error);
                }
                catch (Exception)
                {
                    // 回報失敗也不能讓背景執行緒擲出例外。
                }
            }
            finally
            {
                if (precise)
                    TimeEndPeriod(1);
                _running = false;
            }
        }

        private static uint TimeBeginPeriod(uint milliseconds)
        {
            try
            {
                return timeBeginPeriod(milliseconds);
            }
            catch (Exception)
            {
                return 1;
            }
        }

        private static void TimeEndPeriod(uint milliseconds)
        {
            try
            {
                timeEndPeriod(milliseconds);
            }
            catch (Exception)
            {
                // 還原失敗不影響之後的執行。
            }
        }

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint milliseconds);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint milliseconds);
    }
}
