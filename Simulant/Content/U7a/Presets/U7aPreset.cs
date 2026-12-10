using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Entities;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>绝伊甸练习共用的小队、场景和判定演出；机制各自定义选项、解法与时间轴。</summary>
    internal abstract class U7aPreset : SimPresetBase
    {
        public sealed override int TerritoryId => 1238;
        public sealed override int Level => 100;
        public override WaymarkLayout Waymarks => Scene.Waymarks;

        protected const StatusId DamageDown = StatusId.伤害降低;
        protected const ushort SpiritTakerKnockbackRow = 173;
        protected static Vector2 Center => Scene.Center;
        // 钻石星尘开场、光之失控灰九开场和后段强放逐共用的正八方，按 MT、ST、H1、H2、D1、D2、D3、D4 排列。
        protected static readonly IReadOnlyList<int> P2SpreadDir8 = new[] { 0, 6, 2, 4, 3, 5, 1, 7 };
        internal readonly SimActor[] Helpers;
        internal override SimScene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        internal Scene Eden => (Scene)CurrentScene;
        protected SimActor Boss { get; private set; }
        protected SimActor Shiva => Eden.Shiva;
        protected SimActor Wyrm => Eden.Wyrm;
        protected 未来的碎片 Crystal => Eden.Crystal;
        internal double Origin;
        internal double Now => Scheduler.ElapsedSeconds - Origin;
        internal int Self => Solo ? 0 : (int)PlayerSlot - 1;
        internal virtual bool Solo => false;
        protected virtual bool IsP4 => false;
        protected uint HelperNameId { get; }
        protected virtual double OpeningAdvance => 0;
        protected virtual double OpeningLeadIn => 0;
        private readonly HashSet<int> _marked = new HashSet<int>();
        private readonly HashSet<MarkerType> _partyMarks = new HashSet<MarkerType>();
        private int _partyMarksWorld;
        private bool _failedSelf;
        private bool _complete;

        [SimOption(Optional = true)]
        public Role8 PlayerSlot { get; set; } = Role8.MT;

        protected U7aPreset(int helperCount = 11, uint helperNameId = 0)
        {
            HelperNameId = helperNameId;
            Helpers = new SimActor[helperCount];
        }

        // ── 作為「完整流程」的子段落執行（繁中服移植新增）──
        /// <summary>為 true 時本預設由另一個預設串接執行，不自行結束本輪。</summary>
        internal bool Embedded { get; private set; }

        internal void Embed(U7aPreset parent)
        {
            AdoptRuntime(parent);
            Embedded = true;
            _root = parent._root ?? parent;
            PlayerSlot = parent.PlayerSlot;
            PrepareExercise();
        }

        internal void EmbedActors(U7aPreset parent, Action ready)
        {
            Boss = parent.Boss;
            Array.Copy(parent.Helpers, Helpers, Math.Min(Helpers.Length, parent.Helpers.Length));
            PrepareAdditionalActors(ready);
        }

        internal SimPosition EmbedInitialPosition(int slot) => InitialPartyPosition(slot);

        /// <summary>把子段落排進父時間軸：offset 為子段落零點相對父零點的秒數，preludeLead 為開場前置動作提前的秒數。</summary>
        internal void EmbedInto(SimTimeline timeline, U7aPreset parent, double offset, double preludeLead)
        {
            Origin = parent.Origin + offset;
            // 前置動作本身用 BeforeOpening 排程；起點早於父時間軸零點時直接排入。
            if (offset - preludeLead < 0)
                SchedulePrelude();
            else
                timeline.At(offset - preludeLead, SchedulePrelude, Name + "：前置動作");
            timeline.At(offset, BuildExercise());
        }

        internal void EmbedStop() => OnStop();

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            PrepareExercise();
            timeline.At(0, () =>
            {
                if (Solo)
                {
                    CurrentScene.PrepareSoloParty();
                    PrepareScene();
                }
                else
                    Eden.GeneratePartyMembers((int)PlayerSlot, PrepareScene);
            }, "準備模擬小隊和場景");
        }

        protected virtual void PrepareExercise()
        {
        }

        protected abstract SimTimeline BuildExercise();
        protected virtual SimPosition InitialPartyPosition(int slot) => Spot(Center, 5);
        protected virtual void PrepareAdditionalActors(Action ready) => ready();
        protected virtual void SchedulePrelude()
        {
        }

        private void PrepareScene()
        {
            for (var slot = 0; !Solo && slot < Eden.Party.Count; slot++)
            {
                Eden.Party[slot].Pos = InitialPartyPosition(slot).Sample(Random);
                Eden.Party[slot].Heading = πf;
            }

            var actorReady = SimScene.WhenAllActorsReady(Helpers.Length + 1, () =>
                PrepareAdditionalActors(() => Scheduler.ScheduleAfter(2, BeginExercise, "場景就緒後開始機制")));
            PrepareBosses(actor =>
            {
                Boss = actor;
                actorReady();
            });
            Eden.SpawnHelpers(Helpers, new Vector3(Center, 0), actorReady, HelperNameId);
        }

        /// <summary>准备本段开场的首领。所需实体全部就绪后，将主首领交给 ready。</summary>
        protected abstract void PrepareBosses(Action<SimActor> ready);

        private void BeginExercise()
        {
            var start = Scheduler.ElapsedSeconds;
            Origin = start + OpeningLeadIn - OpeningAdvance;
            Eden.EntityManager.SetCombatTarget(IsP4 ? Shiva : Boss);
            if (IsP4)
                Map(0x2E, 2);
            if (!Solo)
                CheckArena();
            SchedulePrelude();
            Scheduler.PlayAt(BuildExercise(), Origin, notBefore: start);
        }

        protected static SimPosition Spot(Vector2 position, float radius = 0.8f) => SimPosition.Ellipse(position, radius);

        internal void Move(int slot, SimPosition position, double arrive, double hold, bool urgent = false, bool gapClose = false)
        {
            if (slot != Self && IsAlive(slot))
                Eden.Party[slot].MoveForMechanic(position, Origin + arrive, Origin + hold, urgent, gapClose: gapClose);
        }

        // ── 陣亡隊員的處理（繁中服分支新增，依使用者說明：首領的機制不會對已陣亡的人使用）──

        /// <summary>隊員是否還活著（在場且血量不為零）。</summary>
        protected internal bool IsAlive(int slot)
            => slot >= 0 && slot < Eden.Party.Count && Eden.Party[slot].IsActive && Eden.Party[slot].Entity.HP != 0;

        /// <summary>目前還活著的隊員，用於全體攻擊的命中名單。</summary>
        protected IEnumerable<SimActor> AliveParty => Eden.Party.Where(actor => actor.IsActive && actor.Entity.HP != 0);

        /// <summary>
        /// 點名在開場就隨機決定好；輪到這個機制時原定目標若已陣亡，從還活著、符合條件的人裡隨機改選一位。
        /// 沒有人可選時回傳 -1，呼叫端應取消這個點名。
        /// </summary>
        protected internal int RetargetIfDead(int slot, Func<int, bool> eligible = null)
        {
            if (IsAlive(slot))
                return slot;

            var candidates = Enumerable.Range(0, Eden.Party.Count)
                .Where(candidate => IsAlive(candidate) && (eligible == null || eligible(candidate))).ToArray();
            var chosen = candidates.Length == 0 ? -1 : candidates[Random.Next(candidates.Length)];
            _host.LogSim(chosen < 0
                ? $"原定點名的 {Roles[slot]} 已陣亡，沒有其他人可以改選，取消這個點名。"
                : $"原定點名的 {Roles[slot]} 已陣亡，改為點名 {Roles[chosen]}。");
            return chosen;
        }

        /// <summary>找出身上帶有指定狀態、而且還活著的隊員；沒有時回傳 -1。陣亡者身上的狀態視為已消失。</summary>
        protected internal int FindAliveWithStatus(StatusId status)
        {
            for (var slot = 0; slot < Eden.Party.Count; slot++)
                if (IsAlive(slot) && Eden.Party[slot].Entity.HasStatus(status))
                    return slot;

            return -1;
        }

        internal void MoveAll(Func<int, SimPosition> destination, double arrive, double hold, bool urgent = false, bool gapClose = false)
        {
            for (var slot = 0; slot < 8; slot++)
                Move(slot, destination(slot), arrive, hold, urgent, gapClose);
        }

        protected void Status(int slot, StatusId status, float seconds, ushort param = 0)
        {
            // 已陣亡的人不會被附加機制狀態。
            if (IsAlive(slot))
                Eden.Party[slot].SetStatus(status, seconds, param, Boss);
        }

        protected void ClearStatus(int slot, StatusId status) => Eden.Party[slot].RemoveStatus(status);

        protected void Icon(int slot, uint icon)
        {
            // 已陣亡的人不會被點名。
            if (IsAlive(slot))
                Eden.Party[slot].ActorControl(ActorControlCategory.TargetIcon, icon, Eden.Party[slot].Id);
        }

        protected void ApplyDelayedDarkWater(int slot, float duration, float markerDuration)
        {
            Status(slot, StatusId.延迟咏唱黑暗狂水, duration);
            // 无名状态的循环特效在最终分摊头标出现前显示延迟水。
            Status(slot, StatusId.黑暗狂水_头标, markerDuration);
        }

        protected void ShowDarkWaterStackMarker(int slot)
        {
            ClearStatus(slot, StatusId.黑暗狂水_头标);
            Icon(slot, 184);
        }

        protected void MarkPartyMember(int slot, MarkerType markType)
        {
            // 写入前登记标记，调用失败后仍可在停止时清除。
            if (_partyMarks.Count == 0)
                _partyMarksWorld = _host.WorldGeneration;
            _partyMarks.Add(markType);
            Eden.EntityManager.Mark(markType, Eden.Party[slot].Id);
        }

        protected void ClearPartyMarks()
        {
            if (_partyMarksWorld != _host.WorldGeneration)
            {
                _partyMarks.Clear();
                return;
            }

            var failures = new List<Exception>();
            foreach (var markType in _partyMarks.ToArray())
                try
                {
                    Eden.EntityManager.Mark(markType, SimCombatLog.NoTarget);
                    _partyMarks.Remove(markType);
                }
                catch (Exception ex)
                {
                    failures.Add(ex);
                }
            if (failures.Count != 0)
                throw new AggregateException("清除小隊頭標失敗。", failures);
        }

        internal SimActor Helper(int index, Vector2 position, float heading = 0)
        {
            var actor = Helpers[index];
            // 辅助施法者只承载瞬时特效；原生瞬移同步位置和显示朝向，不能等插值移动后再播放。
            actor.ActorSetPos(new Vector3(position, 0), heading);
            return actor;
        }

        protected internal void PointEffect(int helper, ActionId action, Vector2 position, float heading = 0,
            IEnumerable<SimActor> hitTargets = null)
        {
            var actor = Helper(helper, position, heading);
            actor.ExecuteActionEffect(action, actor, heading, hitTargets);
        }

        protected void TargetEffect(ActionId action, int target, IEnumerable<SimActor> hitTargets = null)
        {
            if (IsAlive(target))
                Helper(target, Eden.Party[target].Pos).ExecuteActionEffect(action, Eden.Party[target], hitTargets: hitTargets);
        }

        internal void GroundEffect(int helper, ActionId action, Vector2 position, IEnumerable<SimActor> hit = null, float duration = 2.1f)
            => Helper(helper, position).ExecuteActionEffectAt(action, new Vector3(position, -0.0153f), 0, duration, hit, 8);

        internal void Run(SimMechanic mechanic) => Eden.EntityManager.RunMechanic(mechanic);

        internal void Run(IEnumerable<SimMechanic> mechanics)
        {
            var group = mechanics as IReadOnlyList<SimMechanic> ?? mechanics.ToArray();
            if (group.Count != 0)
                Run(group.Count == 1 ? group[0] : new MechanicGroup(group));
        }

        protected internal AreaMechanic Avoid(string name, ActionId action, Vector2 center, int? helper = null, ActionArea? area = null, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => new AreaMechanic(name, area ?? ActionArea.FromAction(action), center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result =>
                {
                    if (helper.HasValue)
                        PointEffect(helper.Value, action, center, heading, result.HitActors);
                    else
                        Eden.Dummy(new Vector3(center, 0), heading,
                            actor => actor.ExecuteActionEffectAt(action, new Vector3(center, 0), heading, hitTargets: result.HitActors));
                },
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(p => p.Slot))
                    .WithAttribution(result.Participants.Select(p => p.Slot)), result)
            };

        protected AreaMechanic DarkWaterStack(string name, int target, IEnumerable<int> expected)
            => WithStackEffects(黑暗狂水.CreateStack(Eden.EntityManager, name, target, expected),
                ActionId.黑暗狂水_分摊, target, expected);

        protected internal AreaMechanic Stack(string name, int target, int minimum, IEnumerable<int> expected, ActionId action)
            => WithStackEffects(new AreaMechanic(name, ActionArea.FromAction(action), centerSlot: target)
            {
                MinPlayers = minimum
            }, action, target, expected);

        private AreaMechanic WithStackEffects(AreaMechanic stack, ActionId action, int target, IEnumerable<int> expected)
        {
            stack.FailureSeverity = MechanicFailureSeverity.Warning;
            stack.Visual = result =>
            {
                TargetEffect(action, target, result.HitActors);
                // 其他分攤在啟用失誤致死時由 Report 統一附加刻印。
                if (action == ActionId.黑暗狂水_分摊 || action == ActionId.黑暗神圣)
                    死亡刻印.ApplyIfUnderfilled(result, stack.RequiredPlayers ?? stack.MinPlayers.Value, Boss);
            };
            stack.Failed = result => Report(result.DescribeFailure(stack.Name, expected, target)
                .WithAttribution(Responsible(result, expected, target), target == Self ? "可能是自身站歪了" : null), result);
            return ProtectCrystal(stack, target);
        }

        protected internal AreaMechanic Spread(string name, int target, ActionId action = ActionId.暗炎喷发_结算, bool protectCrystal = true, ActionArea? area = null)
        {
            var mechanic = new AreaMechanic(name, area ?? ActionArea.FromAction(action), centerSlot: target)
            {
                MaxPlayers = 1,
                Visual = result => TargetEffect(action, target, result.HitActors),
                Failed = result => Report(result.DescribeFailure(name, new[] { target }, target)
                    .WithAttribution(Responsible(result, new[] { target }, target), "可能是自身站歪了"), result)
            };
            return protectCrystal ? ProtectCrystal(mechanic, target) : mechanic;
        }

        private int[] Responsible(MechanicResult result, IEnumerable<int> expected, int target)
            => target == Self || expected.Contains(Self) != result.Participants.Any(p => p.Slot == Self)
                ? new[] { Self } : Array.Empty<int>();

        protected AreaMechanic ProtectCrystal(AreaMechanic mechanic, int target)
            => Crystal?.Protect(mechanic, target, Self, Report) ?? mechanic;

        protected static bool FacingGaze(SimActor actor, Vector2 position, Vector2 source)
            => ActionArea.Cone(100, 90).Contains(source, position, actor.JudgementHeading);

        protected static Vector2 JumpLanding(SimActor actor, Vector2 target)
        {
            actor.Pos.MoveTowards(target, actor.Entity.HitboxRadius, out var landing);
            return landing;
        }

        protected void ResolveSpiritTaker(SimActor source)
        {
            var hit = new 碎灵一击(Eden.EntityManager, Self, Crystal, Random);
            var target = hit.Target;
            var landing = JumpLanding(source, target.Position);
            var heading = (float)source.Pos.HeadingTo(target.Position);
            var mechanic = Spread(碎灵一击.Name, target.Slot, ActionId.碎灵一击_结算, protectCrystal: false, area: hit.Area);
            mechanic.Started = _ =>
            {
                source.ActorMove(source.Entity.Pos3D, heading, 0);
                source.ExecuteActionEffect(ActionId.碎灵一击_结算, target.Actor, heading);
                Scheduler.ScheduleRelativeToNode(0.716, () =>
                {
                    if (source.IsActive)
                        source.ActorMove(new Vector3(landing, 0), heading, 0);
                }, "碎靈一擊落點同步", finishOnMechanicFailure: true);
            };
            mechanic.Visual = hit.KnockbackFrom(target.Position);
            hit.Resolve(ProtectCrystal(mechanic, target.Slot));
        }

        private void CheckArena()
        {
            if (_complete)
                return;
            var outside = Enumerable.Range(0, Eden.Party.Count).Where(i => Vector2.DistanceSquared(Eden.Party[i].JudgementPosition, Center) > 400).ToArray();
            if (DeathOnFailure)
            {
                // 碰到場外電網的人陣亡，模擬繼續；已陣亡的不重複處理。
                var alive = outside.Where(slot => Eden.Party[slot].IsActive && Eden.Party[slot].Entity.HP != 0).ToArray();
                foreach (var slot in alive)
                    Report(MechanicError.Boundary("電網", slot));
                Kill(alive);
            }
            else
            {
                foreach (var slot in outside)
                    Report(MechanicError.Boundary("電網", slot));
                if (outside.Length != 0)
                    throw new SimMechanicFailedException("電網", "有人觸碰了場外電網。", alreadyReported: true);
            }
            Scheduler.ScheduleAfter(0.1, CheckArena, "電網檢查");
        }

        internal void Map(uint index, ushort playTimelineMask, ushort? saveTimelineMask = null)
            => Eden.PlayMapEffect(index, playTimelineMask, saveTimelineMask);

        // 本機角色若仍倒地，由 SimSession 在每輪結束時統一恢復。
        protected override void OnStop() => ClearPartyMarks();

        protected void MarkOffender(int slot)
        {
            _failedSelf |= slot == Self;
            if (_marked.Add(slot))
                VfxManager.ShowLockOn(Eden.Party[slot].Address, "m0489trg_b0c");
        }

        internal void Report(MechanicError error, MechanicResult result = null)
        {
            foreach (var slot in error.Offenders)
                MarkOffender(slot);
            var message = FormattableString.Invariant($"[{_preset.Name}] {Now:0.000} 秒：") + error.Format(Self, s => Roles[s]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            if (result != null)
                result.FailureReported = true;
            if (DeathOnFailure && result != null && !result.Success)
                ApplyFailurePenalty(error, result);
        }

        /// <summary>
        /// 失誤的懲罰（繁中服分支新增，規則依使用者說明）：
        /// 致命失誤——吃到的人與造成失誤的人陣亡；
        /// 分攤類（要求兩人以上）人數不足——參與者附加死亡刻印（繁中服客戶端顯示為破滅刻印），第二層陣亡，不附加傷害降低；
        /// 分攤類人數足夠但名單不符——只提示，不處罰；
        /// 單體類的非致命失誤——吃到的人附加傷害降低。
        /// </summary>
        private void ApplyFailurePenalty(MechanicError error, MechanicResult result)
        {
            // 規則本身在 Simulation/Mechanics/FailurePenalty.cs（有單元測試），這裡只負責執行。
            switch (FailurePenalty.Decide(result.Success, result.Skipped, result.FailureSeverity == MechanicFailureSeverity.Fatal,
                result.MinimumPlayers, result.Participants.Count))
            {
                case PenaltyKind.Death:
                    Kill(result.Participants.Select(member => member.Slot).Concat(error.Offenders).Distinct());
                    result.ContinueAfterFatal = true;
                    break;
                case PenaltyKind.MortalityMark:
                    死亡刻印.ApplyIfUnderfilled(result, result.MinimumPlayers.Value, Boss);
                    break;
                case PenaltyKind.DamageDown:
                    if (Boss != null)
                        ApplyDamageDown(result.Participants.Select(member => member.Slot)
                            .Where(slot => Eden.Party[slot].IsActive && Eden.Party[slot].Entity.HP != 0), Boss);
                    break;
            }

            // 刻印疊到第二層的人（包含原作者在演出回呼裡附加的）在這裡統一陣亡。
            if (result.PenaltyDeaths.Count != 0)
                Kill(result.PenaltyDeaths.ToArray());
        }

        /// <summary>
        /// 致命失誤時讓吃到傷害或造成失誤的人陣亡，模擬繼續進行；全員陣亡才結束（繁中服移植新增，依使用者要求）。
        /// 設為 false 時恢復原作者的行為：致命失誤直接中斷模擬並保留現場。
        /// </summary>
        internal static bool DeathOnFailure => PluginHost.Instance?.Configuration.DeathOnFailure ?? true;
        private bool _wipeScheduled;
        // 串接執行時各段共用最外層的全滅旗標，全滅只結束一次。
        private U7aPreset _root;

        private void Kill(IEnumerable<int> slots)
        {
            foreach (var slot in slots)
            {
                if (slot < 0 || slot >= Eden.Party.Count)
                    continue;
                var actor = Eden.Party[slot];
                if (!actor.IsActive || actor.Entity.HP == 0)
                    continue;
                actor.TakeDamage(actor.Entity.HP);
                var notice = $"{Roles[slot]} 陣亡。" + (slot == Self ? "（你已陣亡，模擬會繼續進行，可按「停止模擬」結束。）" : string.Empty);
                _host.LogSim(notice);
                if (slot == Self)
                    GameChat.SendEcho("【你已陣亡】模擬會繼續進行，可按「停止模擬」結束或重新開始。", playSound: true);
            }

            var root = _root ?? this;
            if (root._wipeScheduled || Eden.Party.Any(actor => actor.IsActive && actor.Entity.HP != 0))
                return;
            root._wipeScheduled = true;
            Scheduler.ScheduleAfter(1.5, () => throw new SimMechanicFailedException("全滅", "全員陣亡。"), "全員陣亡，結束模擬");
        }

        protected void Complete()
        {
            if (Embedded)
                return;

            _complete = true;
            if (!_failedSelf)
                VfxManager.ShowLockOn(Eden.Party[Self].Address, "m0489trg_a0c");
            _host.LogSim("本輪機制已結束，可停止或重新開始模擬。");
            NotifyExerciseCompleted();
        }

        protected void SpawnMechanicActor(uint id, uint name, ushort model, uint layout, Vector2 position, float heading,
            Action<SimActor> ready, bool visibleInEnemyList = false)
            => Eden.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = id,
                BNpcNameId = name,
                ModelCharaId = model,
                LayoutId = layout,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100,
                Targetable = false,
                EnemyListVisibility = visibleInEnemyList
            }, ready);

        internal static void CastFrom(SimActor actor, ActionId action, float duration, float? heading = null, Vector2? ground = null)
            => actor.Cast(action, target: ground.HasValue ? null : actor, castTime: duration, omenHeading: heading,
                omenPosition: ground.HasValue ? new Vector3(ground.Value, 0) : (Vector3?)null, executeOnFinish: false);

        protected static void Play(SimActor actor, uint timeline) => actor.ActorControl(ActorControlCategory.PlayActionTimeline, timeline);
        internal static void Voice(SimActor actor, uint voice) => actor.ActorControl(ActorControlCategory.PlayVoiceLine, voice);
        /// <summary>設定開場仇恨，並讓首領平常面向仇恨第一位（繁中服移植新增，依使用者說明；需要固定方向的機制自行暫時鎖定）。</summary>
        protected void FaceTopEnmity(SimActor boss)
        {
            Eden.SetTankTarget(boss);
            boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        protected void BeforeOpening(double relativeTime, Action action, string name)
            => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, Origin + relativeTime), action, name);

        internal void RefreshStatus(MechanicResult result, StatusId id, float duration, SimActor source, double delay = 0)
        {
            void Apply()
            {
                foreach (var member in result.Participants)
                    RefreshStatus(member.Slot, id, duration, source);
            }

            if (delay > 0)
                Scheduler.ScheduleRelativeToNode(delay, Apply, "結算機制狀態", finishOnMechanicFailure: true);
            else
                Apply();
        }

        internal void RefreshStatus(int slot, StatusId id, float duration, SimActor source, ushort param = 0)
        {
            if (!IsAlive(slot))
                return;

            ClearStatus(slot, id);
            Eden.Party[slot].SetStatus(id, duration, param, source);
        }

        protected void ApplyDamageDown(IEnumerable<int> hit, SimActor source)
        {
            foreach (var slot in hit)
                RefreshStatus(slot, DamageDown, 180, source, 0xA6);
        }

        protected void AttackTopEnmity(ActionId action)
        {
            var target = Eden.EntityManager.GetPartyEnmityOrder(Boss).FirstOrDefault();
            if (target != null)
                Boss.ExecuteActionEffect(action, target, null, null, 1, 0.1f);
        }

        internal AreaMechanic HitArea(string name, ActionArea area, Vector2 position, float heading, Action<MechanicResult> visual,
            int[] expected, MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
            => new AreaMechanic(name, area, position)
            {
                Heading = heading,
                RequiredPlayers = expected.Length,
                FailureSeverity = severity,
                Check = players => AreaMechanic.CheckPartyAssignment(players, expected),
                Visual = visual,
                Failed = result => Report(result.DescribeFailure(name, expected)
                    .WithAttribution(expected.Except(result.Participants.Select(p => p.Slot))
                        .Concat(result.Participants.Select(p => p.Slot).Except(expected))), result)
            };

    }
}
