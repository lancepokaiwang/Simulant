using System;

namespace Simulant.Core.Latency
{
    /// <summary>
    /// 實際採用的判定延遲（繁中服分支新增，2026-12-17）：「模擬判定延遲」當底值，加上量到的網路來回時間，上限 1 秒。
    /// 〔推論〕伺服器判定首領技能時，用的是練習者約一個來回時間以前的位置，所以把來回時間加上去。
    /// </summary>
    internal static class LatencyMath
    {
        internal const double MaxSeconds = 1;
        private const int MinRoundTripMs = 1;
        private const int MaxRoundTripMs = 1000;

        /// <param name="baseSeconds">模擬判定延遲。0 表示完全關閉，不加網路延遲。</param>
        /// <param name="auto">是否自動加上網路延遲。</param>
        /// <param name="roundTripMs">量到的網路來回時間；沒有或不合理時只用底值。</param>
        internal static double Effective(double baseSeconds, bool auto, int? roundTripMs)
        {
            var roundTrip = Normalize(roundTripMs);
            if (baseSeconds <= 0 || !auto || roundTrip == null)
                return baseSeconds;

            return Math.Min(MaxSeconds, baseSeconds + roundTrip.Value / 1000.0);
        }

        /// <summary>1～1000 毫秒以外的值視為沒有量到。</summary>
        internal static int? Normalize(int? roundTripMs) =>
            roundTripMs >= MinRoundTripMs && roundTripMs <= MaxRoundTripMs ? roundTripMs : null;
    }
}
