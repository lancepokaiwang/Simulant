// 繁中服分支新增（2026-12-23）：首領傷害——模擬騎士開翅膀（武裝戍衛）的時段。只算資料，不讀遊戲記憶體。
using System;
using System.Collections.Generic;
using System.Linq;
using Simulant.Simulation.Runtime;

namespace Simulant.Simulation.Incoming
{
    /// <summary>一次翅膀（會話絕對秒數）。</summary>
    internal sealed class WingEpisode
    {
        internal double Open, Close;
        /// <summary>隊伍要集合到騎士背後，練習者也要站進範圍才有減傷；false 時只演出。</summary>
        internal bool Gathers;
        /// <summary>延續到下一個階段，中途不收。<see cref="Close"/> 已經是下一個階段收起的時間。</summary>
        internal bool Continues;
    }

    internal static class WingSchedule
    {
        /// <summary>下一個階段的零點後這麼久之內就有減傷，表示翅膀跨階段開著。〔自訂〕</summary>
        private const double CarryOver = 0.5;

        /// <param name="times">這個階段的 1176 時間（階段零點起算）。</param>
        /// <param name="gathers">以翅膀開啟的時間（階段零點起算）決定隊伍要不要集合。</param>
        /// <param name="cut">從階段中途開始時的起點；在那之前已經收起的翅膀略過，還開著的保留。</param>
        /// <param name="nextTimes">會接著打下一個階段時，下一個階段的 1176 時間（它的零點起算）。</param>
        /// <param name="phaseEnd">下一個階段的零點（這個階段的零點起算）。</param>
        internal static IReadOnlyList<WingEpisode> Build(IEnumerable<double> times, double origin, Func<double, bool> gathers,
            double cut = 0, IEnumerable<double> nextTimes = null, double phaseEnd = 0)
        {
            var next = nextTimes == null ? new (double Open, double Close)[0] : WingGather.Episodes(nextTimes);
            var carries = next.Count != 0 && next[0].Open <= CarryOver;
            var episodes = WingGather.Episodes(times, carries, phaseEnd);
            var result = new List<WingEpisode>();
            for (var index = 0; index < episodes.Count; index++)
            {
                var (open, close) = episodes[index];
                var continues = carries && index == episodes.Count - 1 && close == phaseEnd;
                if (continues)
                    close = phaseEnd + next[0].Close;
                if (close > cut)
                    result.Add(new WingEpisode { Open = origin + open, Close = origin + close, Gathers = gathers(open), Continues = continues });
            }

            return result;
        }

        /// <summary>新階段的第一次翅膀 <paramref name="next"/> 是不是上一個階段還開著的 <paramref name="open"/>。</summary>
        internal static bool Joins(WingEpisode open, WingEpisode next)
            => open.Continues && next.Open <= open.Close;
    }
}
