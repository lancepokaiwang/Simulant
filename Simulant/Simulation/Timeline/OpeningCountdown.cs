using System;
using System.Diagnostics;

namespace Simulant.Simulation.Timeline
{
    /// <summary>顯示端只讀取當輪排程器。即使畫面較晚出現，也不會重新從頭倒數。</summary>
    internal sealed class OpeningCountdown
    {
        internal const int BoundarySound = 10;
        internal const int TickSound = 12;
        internal static System.Collections.Generic.IEnumerable<int> Ticks(int seconds)
        {
            for (int remaining = Math.Min(seconds, 30) - 1; remaining > 0; --remaining)
                yield return remaining;
        }

        private readonly SimScheduler _clock;
        private readonly int _seconds;
        private readonly double _pullTime;
        private readonly Stopwatch _preview;

        internal OpeningCountdown(SimScheduler clock, int seconds, double pullTime)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _seconds = seconds;
            _pullTime = pullTime;
        }

        // 選單預覽不建立模擬，也不送任何遊戲指令。
        private OpeningCountdown()
        {
            _seconds = 5;
            _pullTime = _seconds;
            _preview = Stopwatch.StartNew();
        }

        internal static OpeningCountdown Preview() => new OpeningCountdown();
        internal bool IsPreview => _preview != null;

        internal Frame? Read()
        {
            if (IsPreview)
                return Sample(_seconds, _pullTime - _preview.Elapsed.TotalSeconds);
            if (!_clock.IsRunning)
                return null;
            return Sample(_seconds, _pullTime - _clock.ElapsedSeconds, _clock.IsPaused);
        }

        internal static Frame? Sample(int seconds, double remaining, bool paused = false)
        {
            if (seconds <= 0 || remaining > seconds || remaining <= -1 || double.IsNaN(remaining))
                return null;
            int number = (int)Math.Ceiling(remaining);
            return new Frame(number, number - remaining, paused);
        }

        internal readonly struct Frame
        {
            internal readonly int Number;
            internal readonly double Age;
            internal readonly bool Paused;

            internal Frame(int number, double age, bool paused)
            {
                Number = number;
                Age = age;
                Paused = paused;
            }
        }
    }
}
