using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Simulation.Checks
{
    /// <summary>某次判定中的角色位置。Slot 保留候选列表的原始下标，直接指定受击者时保留其小队槽位。</summary>
    public readonly struct PartyMemberSnapshot
    {
        public SimActor Actor { get; }
        public Vector2 Position { get; }
        public int Slot { get; }

        public PartyMemberSnapshot(SimActor actor, Vector2 position, int slot)
        {
            if (slot < 0)
                throw new ArgumentOutOfRangeException(nameof(slot), "候選下標不能為負數。");

            ValidatePosition(position);
            Actor = actor;
            Position = position;
            Slot = slot;
        }

        internal static void ValidatePosition(Vector2 position)
        {
            if (float.IsNaN(position.X) || float.IsInfinity(position.X) || float.IsNaN(position.Y) || float.IsInfinity(position.Y))
                throw new ArgumentOutOfRangeException(nameof(position), "判定座標必須為有限數。");
        }
    }

    /// <summary>一次读取、重复查询的实际站位；查询期间不会再次访问实体。</summary>
    public sealed class PartySnapshot
    {
        public static PartySnapshot Empty { get; } = new PartySnapshot(Array.Empty<PartyMemberSnapshot>());
        public IReadOnlyList<PartyMemberSnapshot> Members { get; }

        /// <summary>可直接传入纯坐标用于离线测试；此时成员的 Actor 可以为空。</summary>
        public PartySnapshot(IEnumerable<PartyMemberSnapshot> members)
        {
            if (members == null)
                throw new ArgumentNullException(nameof(members));

            var values = members.ToArray();

            if (values.Select(member => member.Slot).Distinct().Count() != values.Length)
                throw new ArgumentException("站位快照不能包含重複的候選下標。", nameof(members));

            Members = Array.AsReadOnly(values);
        }

        // 候選下標可能是過濾後的位置，錄影軌跡一律用原始隊伍下標。
        internal static int PartySlot(IReadOnlyList<SimActor> party, SimActor actor)
        {
            if (actor != null && party != null)
                for (int i = 0; i < party.Count; i++)
                    if (ReferenceEquals(party[i], actor))
                        return i;
            return -1;
        }

        public static PartySnapshot Capture(IEnumerable<SimActor> candidates)
            => Capture(candidates, null);

        /// <summary>指定受击名单时按传入顺序取点，保留小队槽位，队外实体的编号排在小队之后。</summary>
        internal static PartySnapshot Capture(IEnumerable<SimActor> candidates, List<SimActor> party)
        {
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));

            var actors = candidates.ToArray();
            var members = new List<PartyMemberSnapshot>(actors.Length);

            for (var i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];

                if (actor == null || !actor.IsActive)
                    continue;

                try
                {
                    var slot = party?.IndexOf(actor) ?? i;
                    members.Add(new PartyMemberSnapshot(actor, actor.JudgementPosition, slot < 0 ? party.Count + i : slot));
                }
                catch (InvalidOperationException) when (!actor.IsActive)
                {
                }
            }

            return new PartySnapshot(members);
        }

        public IReadOnlyList<PartyMemberSnapshot> InArea(ActionArea area, Vector2 center, float heading = 0, SimActor exclude = null)
        {
            area.Contains(center, center, heading);
            // 已陣亡的隊員不會被任何範圍判定命中（繁中服分支新增）。
            return Array.AsReadOnly(Members.Where(member => !IsExcluded(member, exclude) && !IsDead(member)
                && area.Contains(member.Position, center, heading)).ToArray());
        }

        public bool AnyInArea(ActionArea area, Vector2 center, float heading = 0, SimActor exclude = null)
        {
            area.Contains(center, center, heading);
            return Members.Any(member => !IsExcluded(member, exclude) && !IsDead(member) && area.Contains(member.Position, center, heading));
        }

        internal Vector2 PositionOf(SimActor actor)
        {
            foreach (var member in Members)
                if (member.Actor == actor)
                    return member.Position;
            return actor.JudgementPosition;
        }

        public PartyMemberSnapshot Get(int slot)
        {
            foreach (var member in Members)
                if (member.Slot == slot)
                    return member;

            throw new InvalidOperationException($"站位快照中沒有候選下標為 {slot} 的有效角色。");
        }

        /// <summary>隊員是否已陣亡（仍在場但血量為零）。離線測試用的純座標成員視為存活（繁中服分支新增）。</summary>
        internal static bool IsDead(PartyMemberSnapshot member)
            => member.Actor != null && member.Actor.IsActive && member.Actor.Entity.Hp == 0;

        /// <summary>指定下標的隊員是否已陣亡；不在快照內的下標回傳 false。</summary>
        public bool IsDead(int slot)
        {
            foreach (var member in Members)
                if (member.Slot == slot)
                    return IsDead(member);

            return false;
        }

        public PartyMemberSnapshot? Nearest(Vector2 center, SimActor exclude = null)
        {
            var nearest = Nearest(center, 1, exclude);
            return nearest.Count == 0 ? (PartyMemberSnapshot?)null : nearest[0];
        }

        public IReadOnlyList<PartyMemberSnapshot> Nearest(Vector2 center, int count, SimActor exclude = null)
        {
            PartyMemberSnapshot.ValidatePosition(center);

            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count), "最近成員數量不能為負數。");

            // 引導類機制只會選還活著的人（繁中服分支新增）。
            return Array.AsReadOnly(Members.Where(member => !IsExcluded(member, exclude) && !IsDead(member))
                .OrderBy(member => Vector2.DistanceSquared(member.Position, center)).ThenBy(member => member.Slot).Take(count).ToArray());
        }

        private static bool IsExcluded(PartyMemberSnapshot member, SimActor exclude)
            => exclude != null && member.Actor != null && member.Actor.Entity.Identity == exclude.Entity.Identity;
    }
}
