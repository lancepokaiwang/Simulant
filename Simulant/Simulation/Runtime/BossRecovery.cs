using System;
using System.Numerics;
using System.Threading;

namespace Simulant.Simulation.Runtime
{
    // 只延後一仇轉身和追擊，保留時間軸的強制移動、指定朝向及下一招。
    internal sealed class BossRecovery
    {
        internal const double Seconds = 0.6;
        private double _until = double.NegativeInfinity;

        internal bool Active(double now) => now < Volatile.Read(ref _until);

        internal void Start(double now)
        {
            var end = now + Seconds;
            double previous;
            do
            {
                previous = Volatile.Read(ref _until);
                if (previous >= end) return;
            } while (Interlocked.CompareExchange(ref _until, end, previous) != previous);
        }

        internal static bool AtCenter(Vector2 position)
            => Vector2.DistanceSquared(position, new Vector2(100, 100)) <= 0.25f;
    }
}
