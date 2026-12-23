using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Abilities
{
    internal sealed class 碎灵一击
    {
        internal const string Name = "碎靈一擊分散";
        private const double LockLead = 0.934;
        internal readonly ActionArea Area = ActionArea.FromAction(ActionId.碎灵一击_结算);
        internal readonly PartyMemberSnapshot Target;
        private readonly Scene _scene;
        private readonly PartySnapshot _snapshot;

        internal 碎灵一击(Scene scene, int self, Random random)
        {
            _scene = scene;
            var crystal = scene.Crystal;
            _snapshot = Simulant.SimReplay.ReplayPlayback.CaptureLock(Name, scene.Party, LockLead);
            var positions = Enumerable.Range(0, scene.Party.Count).Select(slot => _snapshot.Get(slot).Position).ToArray();
            Target = _snapshot.Get(SelectTarget(positions, self, Area, crystal?.Pos, crystal?.HitboxRadius ?? 0, random));
        }

        internal static int SelectTarget(Vector2[] positions, int self, ActionArea area,
            Vector2? crystal, float crystalRadius, Random random)
        {
            if (crystal.HasValue && area.IntersectsCircle(crystal.Value, crystalRadius, positions[self]))
                return self;

            var nearby = Enumerable.Range(0, positions.Length)
                .Where(slot => slot != self && area.Contains(positions[self], positions[slot], 0)).ToArray();
            return nearby.Length != 0 ? nearby[random.Next(nearby.Length)] : random.Next(positions.Length);
        }

        internal Action<MechanicResult> KnockbackFrom(Vector2 center)
            => result => SimKnockback.Resolve(_scene.EntityManager.Scheduler, result.HitActors,
                KnockbackEffect.Radial(center, 40, 0.8f), exclude: Target.Actor);

        internal void Resolve(AreaMechanic mechanic)
        {
            // 跳跃演出后 0.934 秒结算伤害和击退，沿用锁定目标时的站位。
            mechanic.LockedSnapshot = _snapshot;
            mechanic.ResolveAfter = LockLead;
            _scene.Run(mechanic);
        }
    }
}
