using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.Abilities
{
    internal static class 死亡刻印
    {
        /// <summary>分摊人数不足时，给每名实际参与者增加一层死亡刻印并刷新时长。</summary>
        internal static void ApplyIfUnderfilled(CheckResult result, int required, SimActor source)
        {
            // 同一次判定只處理一次：原作者在演出回呼裡呼叫，失誤致死的統一處理在回報失誤時也會呼叫（繁中服分支新增）。
            if (result.UnderfillPenaltyApplied || result.Participants.Count >= required)
                return;

            result.UnderfillPenaltyApplied = true;

            foreach (var member in result.Participants)
            {
                var actor = member.Actor;
                if (actor == null || !actor.IsActive || actor.Entity.Hp == 0)
                    continue;

                var stacks = actor.AdjustStatusStacks(StatusId.死亡刻印, 1, Data.FruFailureRules.PenaltySeconds, source ?? actor);
                // 繁中服分支新增（依使用者說明）：分攤人數不足只附加刻印，不附加傷害降低；
                // 已經有刻印的人再吃一次會陣亡，實際處理（紀錄、全滅判定）交給預設。
                if (FailurePenalty.MarkIsFatal(stacks) && Presets.U7aPreset.DeathOnFailure)
                    result.PenaltyDeaths.Add(member.Slot);
            }
        }
    }
}
