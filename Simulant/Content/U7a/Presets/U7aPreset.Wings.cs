// 繁中服分支新增（2026-12-23，使用者要求）：首領傷害——模擬騎士開翅膀（武裝戍衛）時隊伍集合，練習者要站進範圍才有減傷。
// 時段、演出與範圍判定在 Simulation/Incoming/WingSchedule、WingPlayback；哪一次要集合在 Data/FruWings。
using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Simulation.Incoming;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    internal abstract partial class U7aPreset
    {
        /// <summary>參考那一場的騎士是 ST。〔FF Logs〕</summary>
        private const int PaladinSlot = 1;

        /// <summary>P3 開頭那次翅膀收起的時間（P3 零點起算）。</summary>
        protected static double P3WingsClose => WingGather.Episodes(WingTimes(FruIncomingData.Phase(3)))[0].Close;

        private static IEnumerable<double> WingTimes(IncomingPhase phase)
            => phase.Statuses.Where(planned => planned.Status == WingGather.AllyStatus && planned.Buster == 0).Select(planned => planned.At);

        /// <summary>排這個階段的翅膀。ST 是練習者本人（非示範）或職業不符的替身時不替他開，和減傷計畫的規則相同。</summary>
        private void BeginWings(IncomingState state, IncomingPhase data)
        {
            if (state.Wings == null)
                return;

            var number = data.Number;
            // 全程的 P2 會接著打 P3，翅膀從 P2 結尾開到 P3 開頭〔FF Logs〕。
            var next = Embedded && number == 2 ? WingTimes(FruIncomingData.Phase(3)) : null;
            var planned = data.Statuses.Where(item => item.Status == WingGather.AllyStatus && !SkipPlannedStatus(data, item)
                && IncomingPlan.Regular(new[] { ToPlanItem(item) }, state.PracticeSlot, state.Demo, state.StandInJobMatches).Any());
            var episodes = WingSchedule.Build(planned.Select(item => item.At), Origin, at => FruWings.WingNeedsPosition(number, at),
                SeekCut, next, next == null ? 0 : EmbedNextPhaseAt);
            state.Wings.Begin(episodes, Scene.Party[PaladinSlot], () => PhaseBoss(state), episode => WingsGathering(state, episode));
        }

        private void WingsGathering(IncomingState state, WingEpisode episode)
        {
            // P2 結尾的站位原本保持到換階段，之後沒有機制要用，現在就放開，隊員才能去集合。
            if (episode.Continues)
                ReleaseStations();
            if (!state.Demo && !state.Replay)
                DamageMessage("【首領傷害】ST 要開武裝戍衛了，站到他背後才有減傷。", true);
        }

        private void ReleaseStations()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                if (IsAlive(slot))
                    Move(slot, Scene.Party[slot].Pos, Now, Now, urgent: true);
        }

        /// <summary>
        /// 全程 P2→P3：隊伍要不要留在騎士背後，不先走到 P3 的起始站位。練習者自己坐 ST、玩騎士時由他開翅膀，一樣把隊員留給他集合。
        /// </summary>
        protected bool WingsCarryIntoP3()
        {
            var state = Incoming;
            if (state?.Wings == null)
                return false;
            if (state.Demo || state.PracticeSlot != PaladinSlot)
                return state.Wings.CarriesOver;
            if (state.PracticeJob != FruDamageData.SlotJob[PaladinSlot] || !IsAlive(PaladinSlot))
                return false;
            ReleaseStations();
            return true;
        }

        /// <summary>練習者沒站進翅膀範圍，拿不到這次減傷。模擬隊員照紀錄給。每一次翅膀只提示一次。</summary>
        private bool MissedWings(IncomingState state, PlannedStatus planned, int slot)
        {
            if (state.Wings == null || !WingSchedule.DeniesMitigation(state.Demo, slot, state.PracticeSlot,
                    FruWings.WingNeedsPosition(state.Phase, planned.At),
                    () => state.Wings.Covers(Scene.Party[slot], Scene.Party[planned.Source])))
                return false;
            if (state.Wings.FirstMiss())
                _host.LogSim("【首領傷害】沒站進武裝戍衛的範圍，沒有拿到減傷。");
            return true;
        }
    }
}
