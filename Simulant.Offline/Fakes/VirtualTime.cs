using System;

// 建置時把 SimScheduler 的 Stopwatch 與 Monitor 換成這兩個類別（見 csproj 的 PatchSources）：
// 排程器一等待，虛擬時間就直接跳到下一個節點，整場十分鐘幾秒內跑完。
namespace Simulant.Simulation.Timeline
{
    internal static class VirtualTime
    {
        internal static double Seconds;
    }

    internal sealed class VirtualClock
    {
        private double _from, _total;
        private bool _running;
        internal void Start()
        {
            if (!_running)
                _from = VirtualTime.Seconds;
            _running = true;
        }
        internal void Stop()
        {
            if (_running)
                _total += VirtualTime.Seconds - _from;
            _running = false;
        }
        /// <summary>每讀一次就過 1 微秒，和真的時鐘一樣不會停；否則差一點點才到期的節點會在同一刻無限重排。FromSeconds 會捨入到毫秒，所以用刻度算。</summary>
        internal TimeSpan Elapsed
        {
            get
            {
                VirtualTime.Seconds += 1e-6;
                return TimeSpan.FromTicks((long)((_total + (_running ? VirtualTime.Seconds - _from : 0)) * TimeSpan.TicksPerSecond));
            }
        }
    }

    internal static class VirtualMonitor
    {
        internal static void Pulse(object gate) => System.Threading.Monitor.Pulse(gate);
        internal static void PulseAll(object gate) => System.Threading.Monitor.PulseAll(gate);
        internal static bool Wait(object gate) => System.Threading.Monitor.Wait(gate, 5);
        internal static bool Wait(object gate, int milliseconds)
        {
            VirtualTime.Seconds += milliseconds / 1000.0;
            return false;
        }
    }
}
