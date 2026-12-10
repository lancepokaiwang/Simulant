using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.Abilities
{
    internal static class 死亡刻印
    {
        /// <summary>分摊人数不足时，给每名实际参与者增加一层死亡刻印并刷新时长。</summary>
        internal static void ApplyIfUnderfilled(MechanicResult result, int required, SimActor source)
        {
            if (result.Participants.Count >= required)
                return;

            foreach (var member in result.Participants)
            {
                var actor = member.Actor;
                if (actor == null || !actor.IsActive || actor.Entity.HP == 0)
                    continue;

                var stacks = actor.AdjustStatusStacks(StatusId.死亡刻印, 1, 600, source);
                // 繁中服移植新增（依使用者說明）：人數不足的分攤同時附加傷害降低；已經有刻印的人再吃一次會立刻陣亡。
                actor.SetStatus(StatusId.伤害降低, 180, 0xA6, source);
                if (stacks >= 2 && Presets.U7aPreset.DeathOnFailure)
                    actor.TakeDamage(actor.Entity.HP);
            }
        }
    }
}
