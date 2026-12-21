using Simulant.Core;
using Simulant.Simulation.Incoming;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Runtime
{
    // 繁中服分支：堅守看實際來源，干預只採用這一次施放時保存的強化條件。
    internal static class HitMitigationRules
    {
        internal static MitigationResult Resolve(DamageKind kind, SimActor actor, IEnumerable<SimActor> party,
            HashSet<ushort> ids, HashSet<(ushort Status, uint Source)> pairs, IEnumerable<ushort> boss,
            IReadOnlyDictionary<ushort, MitigationEntry> table)
        {
            bool? fromSelf = null, enhanced = null;
            if (ids.Contains(2675))
            {
                var source = IncomingMath.UniqueSource(pairs, 2675);
                if (source.HasValue && party.Any(member => member != null && member.Id == source.Value))
                    fromSelf = source.Value == actor.Id;
            }
            if (ids.Contains(1174))
            {
                var source = IncomingMath.UniqueSource(pairs, 1174);
                if (source.HasValue)
                    enhanced = IncomingMath.EnhancedIntervention(
                        PluginHost.Instance?.PlayerActions.Entities?.ActiveStatusValue(actor, 1174, source.Value));
            }
            return IncomingMath.Mitigate(kind, ids, boss, table, fromSelf, enhanced);
        }
    }
}
