using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Mechanics;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7a.Abilities
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1「連鎖爆印」的引爆（繁中服分支新增）。樂園絕技與踩塔共用這一份。
    /// 第一個圈在身上帶有連鎖爆印、而且還活著的人身上；第二個圈在離他最近、還活著的人身上。
    /// 持有者已陣亡時不會引爆。
    /// </summary>
    internal static class BurnMark
    {
        internal static void Detonate(U7aPreset fight)
        {
            var party = fight.Scene.Party;
            var snapshot = PartySnapshot.Capture(party);
            // 爆印跟著身上帶有連鎖爆印、而且還活著的人；持有者已陣亡時不會引爆。
            var first = fight.FindAliveWithStatus(StatusId.连锁爆印);
            if (first < 0)
                return;

            party[first].RemoveStatus(StatusId.连锁爆印);
            var targets = new List<int> { first };
            // 第二個圈在離持有者最近、還活著的人身上。
            var nearest = snapshot.Nearest(snapshot.Get(first).Position, 1, party[first]);
            if (nearest.Count != 0)
                targets.Add(nearest[0].Slot);
            fight.Scene.Run(targets.Select(slot =>
            {
                var mark = fight.Spread("連鎖爆印", slot, ActionId.爆印, protectCrystal: false);
                mark.LockedSnapshot = snapshot;
                return (SimMechanic)mark;
            }));
        }
    }
}
