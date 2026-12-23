using Simulant.Content.NecronEx.Data;
using Simulant.Content.U7a.Data;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Incoming;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using System;
using System.Collections.Generic;
using System.Linq;
using StatusTable = Simulant.Game.FFCS.Client.Game.StatusManager;

namespace Simulant.Content.NecronEx.Presets
{
    internal abstract partial class NecronPreset
    {
        protected override IReadOnlyList<uint> PartyMaxHp => NecronIncoming.PartyHp;

        [SimOption(IsOptional = true)] public bool IncomingMode { get; set; }

        internal static CheckBoxOption IncomingOption()
            => new CheckBoxOption(nameof(IncomingMode), "首領傷害（實驗性）", false,
                "普攻和機制依實際命中扣血。傷害、護盾量及模擬補師的治療量為估算。個人場地沒有隊友補血。");

        private SimEntityManager _damageOwner;
        private readonly ShieldLedger _barriers = new ShieldLedger();
        private bool _personal, _inRoom;
        private double _landingUntil = double.NegativeInfinity;
        protected void InRoom(bool inside)
        {
            Root._inRoom = inside;
            if (!inside) Root._landingUntil = Scheduler.ElapsedSeconds + 1;
        }
        private bool _warned;
        private readonly Dictionary<int, double> _lastMagic = new Dictionary<int, double>();
        protected void SetPersonalArena(bool active) => Root._personal = active;

        private void StartIncoming()
        {
            if (Embedded) return;
            _host.LogSim("【永恆黑暗血量】" + string.Join("、", Arena.Party.Select((a, i) => $"{Roles[i]} {a.Entity.MaxHp}")));
            if (!IncomingMode) return;
            var slots = Arena.Party.Select((actor, i) => (actor.Id, Slot: i)).ToDictionary(x => x.Id, x => x.Slot);
            _damageOwner = _host.PlayerActions.EncounterEntities ?? Arena.EntityManager;
            _damageOwner.ShieldsAbsorbByAmount = true;
            var ledger = _barriers;
            _damageOwner.StatusApplied = (actor, id, source, breaks) =>
            {
                if (!breaks || actor == null || source == null || !slots.TryGetValue(actor.Id, out int slot)) return;
                var size = FruIncomingData.ShieldSize.TryGetValue(id, out var amount)
                    ? amount / FruIncomingData.MaxHp[slot] : FruIncomingData.Mitigations.ContainsKey(id) ? 0 : .10;
                ledger.Add(actor.Id, id, source.Id, size * actor.MaxHp);
            };
            _host.LogSim("【首領傷害】極 永恆黑暗殲滅戰：依命中結算，傷害與隊友治療量為估算。");
            Scheduler.ScheduleAfter(2.5, HealTick, "模擬補師治療");
        }

        private void StopIncoming()
        {
            if (_damageOwner == null) return;
            _damageOwner.StatusApplied = null;
            _damageOwner.ShieldsAbsorbByAmount = false;
            _damageOwner = null;
            _barriers.Clear();
            _lastMagic.Clear();
        }

        private void HealTick()
        {
            if (_damageOwner == null || _complete || _wipeScheduled) return;
            int healers = 0;
            for (int i = 2; i <= 3; i++)
                if (IsSimulated(i) && IsAlive(i)) healers++;
            if (!_personal && healers > 0)
                for (int i = 0; i < Arena.Party.Count; i++)
                {
                    if (!IsAlive(i)) continue;
                    var actor = Arena.Party[i];
                    var heal = NecronIncoming.Heal(actor.Entity.Hp, actor.Entity.MaxHp, healers, i < 2);
                    if (heal > 0) PlayerActionRules.RestoreHp(actor.Entity, heal);
                }
            Scheduler.ScheduleAfter(2.5, HealTick, "模擬補師治療");
        }

        // Keep visual packet capacity and the actual list of participants distinct.
        protected void Strike(SimActor source, ActionId action, SimActor target, float? heading = null,
            IEnumerable<SimActor> hitTargets = null, int? capacity = null, float animationLock = 0)
        {
            var hits = hitTargets?.ToArray();
            source.ExecuteActionEffect(action, target, heading, hits, capacity, animationLock);
            if (hits != null) IncomingHits(action, hits);
        }

        protected void IncomingHits(ActionId action, IEnumerable<SimActor> hits)
        {
            if (Root._damageOwner == null) return;
            var targets = new HashSet<SimActor>(hits);
            var slots = Enumerable.Range(0, Arena.Party.Count)
                .Where(i => IsAlive(i) && targets.Contains(Arena.Party[i])).ToArray();
            foreach (int slot in slots)
                Root.ApplyIncoming(slot, (uint)action, NecronIncoming.Fraction((uint)action, slot < 2, slots.Length));
        }

        protected void IncomingPersonalHit(int slot, uint id, double fraction = 0)
        {
            if (Root._damageOwner != null)
                Root.ApplyIncoming(slot, id, fraction > 0 ? fraction : NecronIncoming.Fraction(id, slot < 2, 1));
        }

        private HashSet<(ushort Status, uint Source)> Statuses(SimActor actor)
        {
            var result = new HashSet<(ushort, uint)>();
            if (actor == null || !actor.IsActive) return result;
            try
            {
                var table = actor.Entity.Native.StatusManager.ReadStatusTable();
                for (int i = 0; table != null && i + StatusTable.StatusSize <= table.Length; i += StatusTable.StatusSize)
                {
                    var id = StatusTable.ReadStatusId(table, i);
                    if (id != 0) result.Add((id, BitConverter.ToUInt32(table, i + 8)));
                }
            }
            catch (Exception error) { WarnIncoming(error); }
            return result;
        }

        private void WarnIncoming(Exception error)
        {
            if (_warned) return;
            _warned = true;
            _host.LogWarning("【首領傷害】" + error.Message);
        }

        private void ApplyIncoming(int slot, uint id, double fraction)
        {
            if (fraction <= 0 || !IsAlive(slot)) return;
            var actor = Arena.Party[slot];
            var pairs = Statuses(actor);
            var ids = new HashSet<ushort>(pairs.Select(x => x.Status));
            bool physical = NecronIncoming.Physical(id);
            var mitigation = HitMitigationRules.Resolve(physical ? DamageKind.Physical : DamageKind.Magical,
                actor, Arena.Party, ids, pairs, _personal ? Enumerable.Empty<ushort>() : Statuses(Boss).Select(x => x.Status),
                FruIncomingData.Mitigations);
            if (mitigation.Invulnerable) return;
            double raw = actor.Entity.MaxHp * fraction * mitigation.Multiplier;
            bool magic = ids.Contains((ushort)StatusId.魔法受傷加重);
            bool repeated = _lastMagic.TryGetValue(slot, out var previous) && previous > Scheduler.ElapsedSeconds;
            raw *= NecronIncoming.Vulnerability(id, ids.Contains((ushort)StatusId.受傷加重), magic, repeated);
            if (!physical && id != 0 && id != (uint)ActionId.普攻)
            {
                if (id == (uint)ActionId.青藍衝擊_扇形)
                    _lastMagic[slot] = Scheduler.ElapsedSeconds + BlueShockwaveData.VulnerabilityDuration;
                else if (id == (uint)ActionId.恐慌之痕)
                    _lastMagic[slot] = Scheduler.ElapsedSeconds + MassPanicData.DebuffDuration;
                else if (magic)
                    _lastMagic[slot] = Scheduler.ElapsedSeconds + MementoMoriData.SpreadVulnerabilityDuration;
                else _lastMagic.Remove(slot);
            }
            var report = new List<(ushort Status, uint Source, double Absorbed, bool Depleted)>();
            double remaining = _barriers.Absorb(actor.Id, raw, (status, source) => pairs.Contains((status, source)), report);
            foreach (var depleted in report.Where(x => x.Depleted).Select(x => x.Status).Distinct())
            {
                try
                {
                    _damageOwner.BreakShields(actor.Entity, depleted);
                    var player = _host.PlayerActions.Entities;
                    if (player != null && player != _damageOwner) player.BreakShields(actor.Entity, depleted);
                }
                catch (Exception error) { WarnIncoming(error); }
            }
            uint loss = NecronIncoming.Loss(remaining, actor.Entity.Hp, mitigation.HpFloor);
            if (loss == 0) return;
            try { actor.Entity.ActorControl(ActorControlCategory.HotDot, 0, 3u, loss, Boss.Id); }
            catch (Exception error) { WarnIncoming(error); }
            if (slot == Self && id != (uint)ActionId.普攻)
                _host.LogSim($"【首領傷害】{Roles[slot]} 技能 {id:X}，扣血 {loss}，結算前 {actor.Entity.Hp}。");
            if (loss < actor.Entity.Hp) actor.TakeDamage(loss);
            else
            {
                string label = id == 0 ? "出血" : id == 0xAE2B ? "壓潰" : ((ActionId)id).ToString();
                _host.LogSim($"【首領傷害】{Roles[slot]} 受到 {label} 的致命傷害。");
                Kill(new[] { slot }, label);
            }
        }
    }
}
