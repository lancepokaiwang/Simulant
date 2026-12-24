// 繁中服分支新增（2026-12-23，使用者要求）：首領傷害——模擬騎士開翅膀（武裝戍衛）。
// 紀錄裡每一次都有隊員在機制站位上，所以只演出、不集合，減傷照紀錄給（見 Data/TeaWings）。
using Simulant.Content.U5a.Data;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Simulant.Simulation.Runtime;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U5a.Presets
{
    internal abstract partial class TeaPreset
    {
        /// <summary>配置裡的騎士都是 ST。〔FF Logs〕</summary>
        private const int PaladinSlot = 1;

        private static IEnumerable<PlannedStatus> WingStatuses(IncomingPhase phase)
            => TeaIncomingChoice.PlaybackPlan(phase).Statuses.Where(planned => planned.Status == WingGather.AllyStatus && planned.Buster == 0);

        /// <summary>排這一段的翅膀。ST 是練習者本人（非示範）或職業不符的替身時不替他開，和減傷計畫的規則相同。</summary>
        private void BeginWings(IncomingState state, TeaIncomingSegment segment, IncomingPhase data)
        {
            if (state.Wings == null)
                return;

            // 全程的限制器減檔會接著打 P2，配置 B 的翅膀從結尾開到 P2 開頭〔FF Logs〕。
            var nextData = Embedded && segment == TeaIncomingSegment.P1B
                ? TeaIncomingChoice.SegmentData(state.Lineup, TeaIncomingSegment.P2) : null;
            var planned = WingStatuses(data).Where(item => !SkipPlannedStatus(data, item)
                && IncomingPlan.Regular(new[] { ToPlanItem(item) }, state.PracticeSlot, state.Demo, state.StandInJobMatches).Any());
            var episodes = WingSchedule.Build(planned.Select(item => item.At), state.Zero, at => TeaWings.WingNeedsPosition(segment, at),
                state.Cut, nextData == null ? null : WingStatuses(nextData).Select(item => item.At),
                nextData == null ? 0 : TeaSchedule.P2 - TeaP1Data.LimitCutAt);
            state.Wings.Begin(episodes, Scene.Party[PaladinSlot], () => PhaseBoss(state), null);
        }
    }
}
