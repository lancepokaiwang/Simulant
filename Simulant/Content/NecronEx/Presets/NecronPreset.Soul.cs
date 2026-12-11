using Simulant.Content.NecronEx.Data;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.NecronEx.Presets
{
    // 青藍之魂、青藍連魂共用的部分：儲存的四種技能（鋼鐵、月環、兩翼、辣尾）與二重／四重的扇形分攤。
    internal abstract partial class NecronPreset
    {
        // ── 輪盤上存放技能的格子 ──
        private SimActor[] _wheel = Array.Empty<SimActor>();
        private readonly bool[] _wheelShown = new bool[4];

        /// <summary>取得輪盤的四個格子（串接時整個流程共用）。</summary>
        protected void AcquireWheel(Action ready)
            => AcquireShared("輪盤的格子", 4, Scene.WheelSlotBaseId, Scene.NecronNameId, actors =>
            {
                _wheel = actors;
                ready();
            });

        /// <summary>
        /// 依「下一個要放的是第 nextSlot 格」排好還在輪盤上的格子：下一個要放的在最下面。
        /// </summary>
        protected void ArrangeWheel(int nextSlot)
        {
            for (var slot = 0; slot < _wheel.Length; slot++)
                if (_wheelShown[slot])
                    _wheel[slot].ActorSetPos(SoulChainData.WheelPosition(SoulChainData.WheelPositionOf(slot, nextSlot)), 0);
        }

        /// <summary>第 slot 格存入技能：格子出現在輪盤上並與首領連線（實戰中顯示羅馬數字）。</summary>
        protected void StoreWheelSlot(int slot, int nextSlot = 0)
        {
            if (slot >= _wheel.Length)
                return;
            _wheelShown[slot] = true;
            _wheel[slot].ActorSetPos(SoulChainData.WheelPosition(SoulChainData.WheelPositionOf(slot, nextSlot)), 0);
            _wheel[slot].TetherTo(Boss, SoulChainData.SlotTether(slot));
        }

        /// <summary>第 slot 格的技能放出去了：連線消失，格子收回場外。</summary>
        protected void ClearWheelSlot(int slot)
        {
            if (slot >= _wheel.Length || !_wheelShown[slot])
                return;
            _wheelShown[slot] = false;
            if (!_wheel[slot].IsActive)
                return;
            _wheel[slot].CancelTether();
            _wheel[slot].ActorSetPos(new Vector3(ParkedPosition, 0), 0);
        }

        protected void ClearWheel()
        {
            for (var slot = 0; slot < _wheel.Length; slot++)
                ClearWheelSlot(slot);
        }

        /// <summary>首領身上顯示儲存技能的標記。</summary>
        protected void ShowSoulMarker(SoulKind kind)
            => Boss.ActorControl(ActorControlCategory.TargetIcon, SoulReapingData.Marker(kind), Boss.Id);

        private static ActionId StoredAction(SoulKind kind)
        {
            switch (kind)
            {
                case SoulKind.Circle: return ActionId.青藍波動_鋼鐵;
                case SoulKind.Donut: return ActionId.青藍波動_月環;
                case SoulKind.Wings: return ActionId.青藍波動_兩翼;
                default: return ActionId.青藍波動_辣尾;
            }
        }

        private static ActionId StoredBossAction(SoulKind kind)
        {
            switch (kind)
            {
                case SoulKind.Circle: return ActionId.青藍波動_鋼鐵動作;
                case SoulKind.Donut: return ActionId.青藍波動_月環動作;
                case SoulKind.Wings: return ActionId.青藍波動_兩翼動作;
                default: return ActionId.青藍波動_辣尾動作;
            }
        }

        /// <summary>儲存的技能開始讀條（讀條列顯示 0.7 秒），首領同時做出釋放的動作。會用到 firstHelper 起的兩個輔助施法者。</summary>
        protected void CastStoredSoul(SoulKind kind, int firstHelper)
        {
            Boss.ExecuteActionEffect(StoredBossAction(kind), Boss, null, null, 1, 0.6f);
            var action = StoredAction(kind);
            if (kind == SoulKind.Wings)
            {
                CastFromHelper(firstHelper, action, ColdGripData.WestWing, 0, SoulReapingData.StoredCastShown);
                CastFromHelper(firstHelper + 1, action, ColdGripData.EastWing, 0, SoulReapingData.StoredCastShown);
            }
            else
                CastFromHelper(firstHelper, action, SoulReapingData.TailOrigin, 0, SoulReapingData.StoredCastShown);
        }

        /// <summary>儲存的技能結算。被打到會附加受傷加重。</summary>
        protected void ResolveStoredSoul(SoulKind kind, int firstHelper)
        {
            var action = StoredAction(kind);
            var strip = ActionArea.Rectangle(SoulReapingData.StripLength, SoulReapingData.StripWidth);
            switch (kind)
            {
                case SoulKind.Wings:
                    Run(new SimMechanic[]
                    {
                        Avoid("儲存的兩翼（西）", action, ColdGripData.WestWing, firstHelper, strip, severity: MechanicFailureSeverity.Warning),
                        Avoid("儲存的兩翼（東）", action, ColdGripData.EastWing, firstHelper + 1, strip, severity: MechanicFailureSeverity.Warning)
                    });
                    break;
                case SoulKind.Tail:
                    Run(Avoid("儲存的辣尾", action, SoulReapingData.TailOrigin, firstHelper, strip, severity: MechanicFailureSeverity.Warning));
                    break;
                case SoulKind.Circle:
                    Run(Avoid("儲存的鋼鐵", action, SoulReapingData.TailOrigin, firstHelper, ActionArea.Circle(SoulReapingData.CircleRadius),
                        severity: MechanicFailureSeverity.Warning));
                    break;
                default:
                    Run(Avoid("儲存的月環", action, SoulReapingData.TailOrigin, firstHelper,
                        ActionArea.Donut(SoulReapingData.DonutInnerRadius, SoulReapingData.DonutOuterRadius), severity: MechanicFailureSeverity.Warning));
                    break;
            }
        }

        /// <summary>
        /// 二重／四重的扇形分攤結算：每個扇形從首領位置發出，瞄準該組一名還活著的人。會用到 firstHelper 起的四個輔助施法者。
        /// 分攤人數不足會附加受傷加重；同時被兩個以上的扇形掃到視為陣亡。
        /// </summary>
        protected void ResolveBlightWaves(bool four, int firstHelper)
        {
            var snapshot = PartySnapshot.Capture(Arena.Party);
            var origin = SoulReapingData.TailOrigin;
            var cone = ActionArea.Cone(SoulReapingData.ConeRange, SoulReapingData.ConeAngle);
            var action = four ? ActionId.衝擊波_四重 : ActionId.衝擊波_二重;
            var groups = SoulReapingData.Groups(four);
            var hits = new int[Arena.Party.Count];
            var waves = new List<SimMechanic>();
            for (var i = 0; i < groups.Length; i++)
            {
                var index = i;
                var members = groups[index];
                // 每個扇形瞄準該組一名還活著的人（記錄檔中被瞄準的人每次不同）；整組陣亡就沒有這個扇形。
                var alive = members.Where(slot => !snapshot.IsDead(slot)).ToArray();
                if (alive.Length == 0)
                    continue;

                var target = alive[Random.Next(alive.Length)];
                var heading = (float)origin.HeadingTo(snapshot.Get(target).Position);
                foreach (var member in snapshot.InArea(cone, origin, heading))
                    if (!PartySnapshot.IsDead(member))
                        hits[member.Slot]++;

                var name = four ? $"四重的扇形（{string.Join("＋", members.Select(slot => Roles[slot]))}）" : $"二重的扇形（{Roles[members[0]]} 組）";
                waves.Add(new AreaMechanic(name, cone, origin)
                {
                    LockedSnapshot = snapshot,
                    Heading = heading,
                    MinPlayers = members.Length,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result =>
                    {
                        // 扇形由站在首領位置的輔助施法者朝被瞄準的人放出，技能的目標是施法者自己，方向由面向決定。
                        // 記錄檔中這個技能不是以玩家為目標；以玩家為目標時特效會反過來，看起來像玩家打向首領（使用者回報）。
                        var helper = Helper(firstHelper + index, origin, heading);
                        helper.ExecuteActionEffect(action, helper, heading, result.HitActors, 8, 0.6f);
                        foreach (var member in result.Participants)
                            if (IsAlive(member.Slot))
                                member.Actor.SetStatus(StatusId.魔法受傷加重, SoulReapingData.VulnerabilityDuration, 0, Boss);
                    },
                    Failed = result => Report(result.DescribeFailure(name, members)
                        .WithAttribution(members.Contains(Self) != result.Participants.Any(member => member.Slot == Self)
                            ? new[] { Self } : Array.Empty<int>(), "可能是自身沒有站進自己那一組的扇形"), result)
                });
            }
            Run(waves);

            // 每個扇形都附帶短暫的魔法受傷加重，同時被兩個以上掃到視為陣亡。〔推論〕
            var doubled = Enumerable.Range(0, hits.Length).Where(slot => hits[slot] >= 2).ToArray();
            if (doubled.Length != 0)
            {
                Report(MechanicError.Rule("分攤扇形", doubled, "同時被兩個以上的扇形掃到。").WithAttribution(doubled));
                Kill(doubled, "分攤扇形");
            }
        }
    }
}
