using System;
using System.Numerics;
using System.Threading;

namespace Simulant.Simulation.Runtime
{
    // 上游（bd52f97）改成每招各自的動畫鎖（ActionDef.Lock）。用 ActionDef 的副本兩者取較長的；
    // 絕 光暗未來、絕 亞歷山大、極 永恆黑暗殲滅戰先維持這裡的固定秒數，等依記錄檔逐招核對後再改（使用者決定，2026-12-23）。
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
