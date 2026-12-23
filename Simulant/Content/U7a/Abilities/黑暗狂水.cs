using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Abilities
{
    internal static class 黑暗狂水
    {
        internal static AreaCheck CreateStack(SimScene scene, string name, int target, IEnumerable<int> expected)
        {
            scene.Party[target].RemoveStatus(StatusId.延迟咏唱黑暗狂水);
            return new AreaCheck(name, ActionArea.FromAction(ActionId.黑暗狂水_分摊), centerSlot: target)
            {
                RequiredPlayers = 4,
                Rule = members => AreaCheck.CheckPartyAssignment(members, expected)
            };
        }
    }
}
