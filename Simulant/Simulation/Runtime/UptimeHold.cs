using System;

namespace Simulant.Simulation.Runtime
{
    // 繁中服分支（2026-12-23）：機制站位被強制中斷（定身、暈眩、擊退、預設直接下的移動）時，原本要停留到何時仍然有效。只算時間，不讀遊戲記憶體。
    internal static class UptimeHold
    {
        /// <summary>沒有還在生效的停留。機制下了新的走位時設回這個值，改由新的走位決定。</summary>
        internal const double None = double.NegativeInfinity;

        /// <summary>
        /// 走位計畫被中斷清掉後要記住的停留結束時間。被清掉的是機制走位就記它的；
        /// 沒有計畫，或只是可取消的走位（回近戰、閒晃等）時，保留之前記住的，連續中斷才不會忘記。
        /// </summary>
        internal static double AfterInterrupt(double remembered, double? clearedMechanicHold) => clearedMechanicHold ?? remembered;

        /// <summary>中斷結束後，從什麼時候起可以換到輸出站位：和正常停留結束一樣再等 <paramref name="delay"/> 秒。</summary>
        internal static double RepositionFrom(double now, double remembered, double delay) => Math.Max(now, remembered) + delay;
    }
}
