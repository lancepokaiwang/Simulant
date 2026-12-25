using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 繁中服分支（重播播放速度）：把模擬時間的讀條秒數換算成客戶端要用的真實秒數。
    /// 播放速度只改排程器的時鐘；讀條條由客戶端逐幀照真實時間推進，不換算的話 2 倍速會讀到一半就結算。
    /// </summary>
    internal static class ReplayCastTime
    {
        private const float MinimumSeconds = 0.1f;

        /// <summary>
        /// 讀條包要填的秒數。客戶端會自己加上技能表的追加讀條，那一段無法縮放，所以從包內的秒數扣回來，讓總長正確。
        /// 追加讀條比本體長時扣不完，取最小值；讀條仍由排程準時收掉。
        /// </summary>
        internal static float PacketSeconds(float duration, float extra, double rate)
        {
            if (rate == 1 || duration <= 0)
                return duration;
            return Math.Max(MinimumSeconds, (float)((duration + extra) / rate - extra));
        }

        /// <summary>切換速度時讀條條的已讀秒數與總長（真實秒數，含追加讀條）。remaining 是離本體讀完的模擬秒數，追加讀條期間為負。</summary>
        internal static (float Current, float Total) Progress(float duration, float extra, double remaining, double rate)
            => ((float)(Math.Max(0, duration - remaining) / rate), (float)((duration + extra) / rate));
    }
}
