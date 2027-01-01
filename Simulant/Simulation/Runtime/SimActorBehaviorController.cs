using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ActionRow = Lumina.Excel.Sheets.Action;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    /// <summary>会话内假玩家共用一个低频更新节点；机制意图优先，技能和走动只修饰表现。</summary>
    internal sealed partial class SimActorBehaviorController : IDisposable
    {
        private sealed class State
        {
            public SimActor Actor;
            /// <summary>目前分配到的戰鬥目標：平常是全隊的共同目標，上游的副本可以逐人指定；null 表示不在戰鬥中。</summary>
            public SimActor Shared;
            public SimJobActions Actions;
            public Vector2 Anchor;
            public bool Initialized, ManualMovement, InCombat;
            public int ActionIndex;
            public uint OwnCast;
            public uint SelectedTarget = 0xE0000000;
            public double NextAction, NextIdle, NextRefresh, NextFacing, SuspendedUntil;
            public MovePlan Move;
            public bool Sprinting;
            public SimScheduledAction SprintEffect;
            /// <summary>這位隊員自己的攻擊目標（繁中服分支新增）；null 時用共同目標。</summary>
            public SimActor Target;
            /// <summary>只換攻擊與面向的目標，站位仍以共同目標計算（繁中服分支 2026-12-25）。</summary>
            public bool KeepPosition;
            /// <summary>
            /// 繁中服分支（2026-12-19）新增：停手時段（見 HoldStill；絕 亞歷山大殲滅戰 P4 靜止命令要隊員完全不動）。
            /// 預設 None，任何時刻都不生效，行為與原本相同。
            /// </summary>
            public BehaviorQuietWindow Quiet = BehaviorQuietWindow.None;
            /// <summary>繁中服分支（2026-12-23）新增：近戰隊員離開近戰範圍的時刻；在範圍內時為正無限大。</summary>
            public double OutsideMeleeSince = double.PositiveInfinity;
            /// <summary>繁中服分支（2026-12-23）新增：近戰範圍內的人從這個時刻起才換到輸出位置（見 UptimeDelay）。</summary>
            public double UptimeFrom;
            /// <summary>繁中服分支（2026-12-23）新增：被中斷清掉的機制站位原本要停到何時（見 UptimeHold）。新的機制走位一來就清掉。</summary>
            public double HeldUntil = UptimeHold.None;
            /// <summary>繁中服分支（2026-12-23）新增：換位的防抖。可變 struct，只能直接在這個欄位上呼叫。</summary>
            public SideDebounce SideWatch;
            /// <summary>繁中服分支（2026-12-23）新增：正在參加騎士開翅膀的集合。</summary>
            public bool Gathered;
            /// <summary>繁中服分支（2026-12-23）新增：開著只演出、不集合的翅膀（見 OpenShownWings）。只能直接在這個欄位上呼叫。</summary>
            public WingHold ShownWings;
        }

        private struct TargetSnapshot
        {
            public bool Active, Targetable;
            public Vector2 Position;
            public float Radius;
        }

        private readonly object _gate = new object();
        private readonly Dictionary<SimActor, State> _states = new Dictionary<SimActor, State>();
        private readonly SimScheduler _scheduler;
        private readonly SimMovementController _movement;
        private readonly Random _random;
        // 机制移动只在收到指令时取样，攻击和闲逛的轮询次数不影响下一次取点。
        private readonly Random _movementRandom;
        private readonly Action _update;
        private readonly Action<SimActor, bool> _sprintEffect;
        private SimScheduledAction _tick;
        // 单人练习没有假玩家，且预设可能在网络队员就绪前先选定全队目标。
        private SimActor _defaultTarget;
        private readonly Dictionary<SimActor, TargetSnapshot> _targets = new Dictionary<SimActor, TargetSnapshot>();
        // 繁中服分支：這三項是「正在處理的那位隊員」的目標，由 UseTarget 設定，只在處理他的期間有效。
        private SimActor _target;
        private Vector2 _targetPosition;
        private float _targetRadius;
        private bool _disposed;
        /// <summary>
        /// 空閒走動可以到的範圍（繁中服分支新增）。有設定時，走動的目的地與途經點都必須通過這個判斷；
        /// 用於會摔落的場地，避免隊員在場地邊緣閒晃時自己走出去。沒有設定時行為與原本相同。
        /// </summary>
        internal Func<Vector2, bool> IdleAreaFilter { get; set; }
        private const double TickSeconds = 0.1;
        private const double SlideSeconds = 0.45;
        private const byte RunSpeed = 60;

        internal SimActorBehaviorController(SimScheduler scheduler, SimMovementController movement,
            Action<SimActor, bool> sprintEffect = null, Random random = null)
        {
            _scheduler = scheduler;
            _movement = movement;
            _update = Tick;
            _sprintEffect = sprintEffect;
            _random = random ?? new Random();
            _movementRandom = new Random(_random.Next());
        }

        internal void Add(SimActor actor, SimActorBehaviorOptions options)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                var copy = options.Copy();
                _states.Add(actor, new State
                {
                    Actor = actor,
                    Shared = _defaultTarget,
                    Actions = SimJobActions.For(actor.Job),
                    NextAction = _scheduler.ElapsedSeconds + _random.NextDouble() * 2.5
                });
                actor.BehaviorOptions = copy;
                actor.BehaviorController = this;
                QueueTick();
            }
        }

        internal void Configure(SimActor actor, SimActorBehaviorOptions options)
        {
            var copy = (options ?? throw new ArgumentNullException(nameof(options))).Copy();

            lock (_gate)
            {
                if (_states.TryGetValue(actor, out var state))
                {
                    // 繁中服分支：CatchUp 由副本決定，模擬中改設定時要保留。
                    copy.CatchUp = actor.BehaviorOptions.CatchUp;
                    actor.BehaviorOptions = copy;
                    state.NextRefresh = 0;

                    if (!copy.AttackTarget)
                        CancelOwnCast(state);

                    QueueTick();
                }
                else
                    throw new InvalidOperationException("只有本會話生成的網路假玩家可以配置擬人行為。");
            }
        }

        internal bool InCombat
        {
            get
            {
                lock (_gate)
                    return _states.Count == 0
                        ? _defaultTarget?.IsActive == true
                        : _states.Values.Any(state => state.Shared?.IsActive == true);
            }
        }

        /// <summary>省略 member 時設定全隊（也蓋掉之前逐人指定的）；指定時只換那一位。繁中版的 SetActorTarget 疊在這上面，不受影響。</summary>
        internal void SetTarget(SimActor target, SimActor member = null)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                if (member == null)
                    _defaultTarget = target;

                var now = _scheduler.ElapsedSeconds;
                foreach (var state in _states.Values)
                {
                    if (state.Shared == target || member != null && member != state.Actor)
                        continue;

                    state.Shared = target;
                    CancelOwnCast(state);
                    CancelMeleeApproach(state, now);
                    state.NextRefresh = 0;
                    // 繁中服分支：平常每 0.5 秒轉向一次；排得更晚的是停手或機制要求的面向，不能提早。
                    if (state.NextFacing <= now + 0.5)
                        state.NextFacing = 0;

                    if (target != null)
                        state.NextAction = _scheduler.ElapsedSeconds + 0.2 + _random.NextDouble() * 1.8;
                    else if (state.Move == null && !state.ManualMovement)
                        _movement.Stop(state.Actor);
                }

                QueueTick();
            }
        }

        internal void Remove(SimActor actor)
        {
            lock (_gate)
            {
                if (!_states.TryGetValue(actor, out var state))
                    return;

                state.SprintEffect?.Cancel();
                _states.Remove(actor);
            }

            _sprintEffect?.Invoke(actor, false);
        }

        /// <summary>显式低层移动接管路线；完成后再以新的站位为中心空闲活动。</summary>
        internal void ManualMove(SimActor actor)
        {
            lock (_gate)
                if (_states.TryGetValue(actor, out var state))
                {
                    SetSprintEffect(state, false);
                    ClearInterruptedMove(state);
                    state.ManualMovement = true;
                    state.NextIdle = _scheduler.ElapsedSeconds + 5;
                    QueueTick();
                }
        }

        internal void ManualAction(SimActor actor)
        {
            lock (_gate)
                if (_states.TryGetValue(actor, out var state))
                {
                    state.OwnCast = 0;
                    state.NextAction = _scheduler.ElapsedSeconds + 2.5;
                }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增（絕 亞歷山大殲滅戰 P4 行動／靜止命令：〔攻略〕靜止命令判定那一刻不能移動、轉身、用技能）：
        /// 讓隊員在 [from, until]（會話絕對秒數）停手，到 until 自動恢復。從呼叫起到 until 不轉向目標、不閒晃、不回近戰，
        /// 呼叫時已經在走的回近戰與閒晃也取消（不然可能一路走進時段）；自動攻擊不開始會碰到時段的技能（讀條秒數加出招動作，見 BehaviorQuietWindow）。
        /// 不打斷已經在讀的條、不換目標、不取消機制走位（MoveForMechanic 等計畫照常走），重播驅動的角色也一樣不出手。
        /// 不受時段限制的有：機制走位要求的突進（MoveForMechanic 的 gapClose，會照常放出突進技並轉身）、
        /// 預設自己呼叫的 Cast／ExecuteAction／ExecuteActionEffect；這些要由預設自己排在時段之外（直接施放前可用 SimActor.HoldStillBlocksAction 檢查）。
        /// 還沒到期時再呼叫一次：重疊或相接的時段合成一段（只會變長），不相連的分開保存，兩段之間照常出手（轉向、閒晃、回近戰仍停到最後一段結束）。
        /// 不是本控制器管理的角色不做事。
        /// </summary>
        internal void HoldStill(SimActor actor, double from, double until)
        {
            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state))
                    return;

                var now = _scheduler.ElapsedSeconds;
                // 繁中服分支（2026-12-19）審查第二輪：已經結束的時段（until 不晚於現在）不做事。原本仍會取消回近戰與閒晃、
                // 多取亂數並把過期的時段存起來（例如預設照時間軸補呼叫已經過去的時段）。
                if (until <= now)
                {
                    if (Simulant.Core.Logging.SimTrace.Enabled)
                        Simulant.Core.Logging.SimTrace.Write(FormattableString.Invariant(
                            $"[停手] {actor.TraceLabel} {from:0.000}～{until:0.000} 已經結束，略過（呼叫於 {now:0.000}）"));
                    return;
                }

                state.Quiet = state.Quiet.Merge(now, from, until);
                // 停手結束後第一次轉向目標的時間隨機錯開 0～0.8 秒〔自訂〕，免得全隊在同一個更新點一起轉身。
                state.NextFacing = Math.Max(state.NextFacing, state.Quiet.Until + _random.NextDouble() * 0.8);

                // 繁中服分支（2026-12-19）：停手期間不再建立回近戰與閒晃的計畫（TickState），呼叫時已經在走的也在這裡取消，
                // 避免近戰離首領很遠時，回近戰的路程一路走進停手時段。機制走位不取消；重播驅動的角色走位由重播決定，不動。
                var plan = state.Move;
                if (!actor.ReplayDriven && plan != null && plan.Follow == null && IsOptional(plan))
                {
                    if (plan.ReturnToMelee)
                        CancelMeleeApproach(state, now);
                    else
                    {
                        _movement.Stop(actor);
                        SetSprintEffect(state, false);
                        state.Move = null;
                        state.NextIdle = Math.Max(state.NextIdle, now + 3);
                    }
                }

                if (Simulant.Core.Logging.SimTrace.Enabled)
                    Simulant.Core.Logging.SimTrace.Write(FormattableString.Invariant(
                        $"[停手] {actor.TraceLabel} {state.Quiet}（呼叫於 {now:0.000}）"));
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增：現在開始一個讀條 castSeconds 秒的動作，會不會碰到這位隊員的停手時段（HoldStill）。
        /// 給不經過本控制器、由預設直接施放的隊員技能（例如首領傷害模式的隊友減傷）自行略過用。不是本控制器管理的角色傳回 false。
        /// </summary>
        internal bool QuietBlocksAction(SimActor actor, double castSeconds)
        {
            lock (_gate)
                return !_disposed && _states.TryGetValue(actor, out var state) &&
                    state.Quiet.BlocksAction(_scheduler.ElapsedSeconds, castSeconds);
        }

        /// <summary>强制移动、回返或眩晕期间交出控制，避免自动走位把原生动作覆盖。</summary>
        internal void Suspend(SimActor actor, double seconds)
        {
            lock (_gate)
            {
                if (!_states.TryGetValue(actor, out var state))
                    return;

                CancelOwnCast(state);
                _movement.Stop(actor);
                SetSprintEffect(state, false);
                ClearInterruptedMove(state);
                state.ManualMovement = true;
                state.SuspendedUntil = Math.Max(state.SuspendedUntil, _scheduler.ElapsedSeconds + seconds);
                state.NextIdle = state.SuspendedUntil + 5;
                state.NextAction = Math.Max(state.NextAction, state.SuspendedUntil);
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-23）新增：清掉被中斷的走位，但記住機制站位原本要停到何時。否則定身、擊退一結束，
        /// 隊員就會在判定之前走去輸出站位（P1 罪壤斷被連線的人）。
        /// </summary>
        private static void ClearInterruptedMove(State state)
        {
            var plan = state.Move;
            state.HeldUntil = UptimeHold.AfterInterrupt(state.HeldUntil, plan == null || IsOptional(plan) ? (double?)null : plan.HoldUntil);
            state.Move = null;
        }

        private void Tick()
        {
            lock (_gate)
            {
                _tick = null;

                if (_disposed)
                    return;

                var now = _scheduler.ElapsedSeconds;
                foreach (var boss in _bossStates)
                    UpdateBossFollow(boss.Key, boss.Value, now);
                UpdateGathers(now);

                // 每轮只读取一次同一目标的原生状态和位置。
                _targets.Clear();
                foreach (var state in _states.Values)
                {
                    var inCombat = ReadTarget(state.Shared).Active;
                    // 繁中服分支新增（2026-12-12）：隊員有自己的攻擊目標時，這一輪改用它（還在場上才算），否則用分配到的目標。
                    var own = state.Target != null && state.Target.IsActive ? state.Target : null;
                    var target = UseTarget(own == null || !inCombat || state.KeepPosition ? state.Shared : own);
                    TickState(state, now, inCombat, inCombat && target.Targetable);
                }

                QueueTick();
            }
        }

        private void TickState(State state, double now, bool inCombat, bool targetable)
        {
            var actor = state.Actor;

            if (!actor.IsActive)
                return;

            // 繁中服分支（模擬重播）：重播驅動的角色只保留攻擊動作；走位、閒晃、轉向、突進都由重播決定。
            if (actor.ReplayDriven)
            {
                if (actor.Entity.Hp == 0)
                {
                    StopAttacking(state);
                    return;
                }

                WithAttackTarget(state, () =>
                {
                    var attackable = AttackTargetable(targetable);
                    RefreshCombat(state, now, inCombat, attackable);
                    // 繁中服分支（2026-12-23）：騎士開著翅膀時不出手。
                    if (inCombat && attackable && actor.BehaviorOptions.AttackTarget && !WingsOpen(actor, now))
                        UpdateAction(state, now);
                    else
                        StopAttacking(state);
                });
                return;
            }

            if (actor.MovementLocked)
            {
                if (state.Move != null)
                    state.Move.Running = false;

                // 繁中服分支（2026-12-23）：定身期間沒有持續記錄離開範圍的時間，解除後重新計算。
                state.OutsideMeleeSince = double.PositiveInfinity;
                return;
            }

            if (!CanResumeMovement(state, now))
                return;

            if (!state.Initialized)
            {
                state.Anchor = actor.Pos;
                state.Initialized = true;
                state.NextIdle = now + 3 + _random.NextDouble() * 3;
            }

            if (actor.Entity.Hp == 0)
            {
                StopAttacking(state);
                _movement.Stop(actor);
                SetSprintEffect(state, false);
                return;
            }

            if (!targetable || !state.Actor.BehaviorOptions.AttackTarget)
                CancelMeleeApproach(state, now);

            UpdateMovement(state, now);
            WithAttackTarget(state, () => RefreshCombat(state, now, inCombat, AttackTargetable(targetable)));

            // 繁中服分支（2026-12-23）：騎士開翅膀的集合優先於下面的輸出站位、回近戰與閒晃；轉場沒有戰鬥目標時也要集合，所以放在返回之前。
            // 開著翅膀的騎士不移動、不轉向、不出手。
            var gathered = UpdateGather(state, now);
            if (!inCombat || WingsOpen(actor, now))
            {
                StopAttacking(state);
                return;
            }

            // 繁中服分支（2026-12-19）：停手時段（HoldStill，絕 亞歷山大殲滅戰 P4 靜止命令）內不回近戰、不轉向目標、不閒晃；
            // 出手由 UpdateAction 自己判斷，機制走位（UpdateMovement）照常。沒有呼叫 HoldStill 時 quiet 一定是 false，行為與原本相同。
            var quiet = state.Quiet.InEffect(now);
            // 繁中服分支（2026-12-23）：由輸出站位或翅膀集合管理時不回近戰、不閒晃。
            var managed = gathered;

            if (targetable && state.Actor.BehaviorOptions.AttackTarget)
            {
                if (!quiet && !gathered)
                {
                    managed = UpdateUptime(state, now);
                    if (!managed)
                        UpdateMeleeReturn(state, now);
                }

                if (!quiet && now >= state.NextFacing && !actor.IsMoving)
                {
                    WithAttackTarget(state, () => FaceTarget(actor));
                    state.NextFacing = now + 0.5;
                }

                WithAttackTarget(state, () =>
                {
                    if (AttackTargetable(true))
                        UpdateAction(state, now);
                });
            }
            else
                StopAttacking(state);

            if (!quiet && !managed)
                UpdateIdle(state, now, targetable);
        }

        /// <summary>
        /// 繁中服分支新增（2026-12-25）：只換攻擊目標（KeepPosition）的隊員，在面向與出手時暫時換成自己的目標；其他人直接執行。
        /// </summary>
        private void WithAttackTarget(State state, Action action)
        {
            if (!state.KeepPosition || state.Target == null || !state.Target.IsActive || state.Shared?.IsActive != true)
            {
                action();
                return;
            }

            var shared = _target;
            var sharedPosition = _targetPosition;
            var sharedRadius = _targetRadius;
            try
            {
                _target = state.Target;
                _targetPosition = _target.Pos;
                _targetRadius = _target.Entity.HitboxRadius;
                action();
            }
            finally
            {
                _target = shared;
                _targetPosition = sharedPosition;
                _targetRadius = sharedRadius;
            }
        }

        /// <summary>把正在處理的目標換成這一個，傳回它這一輪的狀態。</summary>
        private TargetSnapshot UseTarget(SimActor target)
        {
            var snapshot = ReadTarget(target);
            _target = target;
            _targetPosition = snapshot.Position;
            _targetRadius = snapshot.Radius;
            return snapshot;
        }

        private TargetSnapshot ReadTarget(SimActor target)
        {
            if (target == null)
                return default;

            if (!_targets.TryGetValue(target, out var snapshot))
            {
                snapshot.Active = target.IsActive;
                snapshot.Targetable = snapshot.Active && target.Entity.IsTargetable && target.Entity.Hp != 0;
                // 繁中服分支：不可選中時也讀位置，轉場的走位仍以首領為準。
                if (snapshot.Active)
                {
                    snapshot.Position = target.Pos;
                    snapshot.Radius = target.Entity.HitboxRadius;
                }
                _targets.Add(target, snapshot);
            }
            return snapshot;
        }

        /// <summary>共同目標可以打，而且現在的攻擊目標也可以打。</summary>
        private bool AttackTargetable(bool shared)
            => shared && _target != null && _target.Entity.IsTargetable && _target.Entity.Hp != 0;

        /// <summary>
        /// 繁中服分支新增（2026-12-12）：指定某位隊員自己的攻擊目標，取代共同目標；傳 null 改回共同目標。
        /// 只在有共同目標（入戰）時生效；自己的目標離場後自動改回共同目標。
        /// </summary>
        internal void SetActorTarget(SimActor actor, SimActor target, bool keepPosition = false)
        {
            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state) || ReferenceEquals(state.Target, target))
                    return;
                state.Target = target;
                state.KeepPosition = keepPosition && target != null;
                CancelOwnCast(state);
                state.NextRefresh = 0;
                state.NextAction = _scheduler.ElapsedSeconds + 0.2 + _random.NextDouble() * 0.8;
                QueueTick();
            }
        }

        // 击退按实际到达落点恢复；原生插值尚未结束时不覆盖轨迹，也不额外追加固定等待。
        private bool CanResumeMovement(State state, double now)
            => now >= state.SuspendedUntil && !_movement.IsKnockingBack(state.Actor);

        private void RefreshCombat(State state, double now, bool inCombat, bool targetable)
        {
            // 原生调用只在入战、目标或拔刀状态需要改变时发送，不重复刷相同的收包操作。
            var selected = inCombat && targetable && state.Actor.BehaviorOptions.AttackTarget ? _target.Id : 0xE0000000u;

            if (state.SelectedTarget != selected)
            {
                state.Actor.Entity.SetNetworkTarget(selected == 0xE0000000 ? null : _target.Entity);
                state.SelectedTarget = selected;
            }

            if (state.InCombat != inCombat)
            {
                state.Actor.Entity.ActorControl(ActorControlCategory.SetBattle, inCombat ? 1u : 0u);
                state.InCombat = inCombat;
            }

            if (now < state.NextRefresh)
                return;

            state.NextRefresh = now + 1;

            if (inCombat && !state.Actor.Entity.IsWeaponDrawn)
                // Sapphire Chara::setStance：Active=1，第二参数固定为 1。
                state.Actor.Entity.ActorControl(ActorControlCategory.ToggleWeapon, 1, 1);
        }

        private void UpdateAction(State state, double now)
        {
            var actor = state.Actor;
            var actions = state.Actions;

            if (actions == null)
                return;

            var distance = Distance(actor.Pos, _targetPosition) - _targetRadius;

            // 繁中服分支（2026-12-23）：近戰距離要再扣掉自己的體型圓；離開範圍的時間要在提早返回之前持續記錄，
            // 否則讀條、等下一次出手期間的時間會漏算。
            if (actions.Melee)
            {
                distance -= actor.Entity.HitboxRadius;
                if (distance <= 3)
                    state.OutsideMeleeSince = double.PositiveInfinity;
                else if (double.IsPositiveInfinity(state.OutsideMeleeSince))
                    state.OutsideMeleeSince = now;
            }

            if (now < state.NextAction || actor.Entity.CastingActionId != 0 || actor.HasPendingAction)
                return;

            var moving = actor.IsMoving || MustRun(state, now);
            var step = actions.Loop[state.ActionIndex % actions.Loop.Length];
            // 繁中服分支（2026-12-23）：少甩遠程攻擊。剛離開、很快要回去或正在跑回去時什麼都不放（不更新 NextAction，回到範圍內立刻出手）。
            if (actions.Melee && distance > 3 && !MayUseDistant(state, now))
                return;

            var skill = actions.Caster && moving ? actions.MovingAction :
                actions.Melee && distance > 3 ? actions.DistantAction : step;

            if (skill.Id == 0 || !GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(skill.Id, out var action))
                return;

            var range = action.Range >= 0 ? action.Range : actions.Melee ? 3 : 25;

            if (distance > range)
                return;

            var castTime = skill.CastTimeOverride ?? SimActor.CastDuration(action.Cast100ms);

            if (castTime > 0 && (moving || !CanWait(state, now, castTime + 0.3)))
            {
                if (!actions.Caster)
                    return;

                skill = actions.MovingAction;

                if (!GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(skill.Id, out action) || (action.Cast100ms / 10f) != 0)
                    return;

                castTime = 0;
            }

            // 繁中服分支（2026-12-19）：停手時段（HoldStill，絕 亞歷山大殲滅戰 P4 靜止命令）快到或正在進行時，不開始會碰到時段的技能
            // （放在讀條秒數定案之後，包含移動中改用瞬發技能的情況；重播驅動的角色也走這裡）。已經在讀的條不打斷。
            if (state.Quiet.TryGetBlockingSegment(now, castTime, out var quietFrom, out var quietUntil))
            {
                // 時段快開始或正在進行（連瞬發也放不出來）時，把下一次出手排到這段結束之後，再隨機錯開 0～0.8 秒〔自訂〕，
                // 免得全隊在時段結束後的同一個更新點一起出手（轉向在 HoldStill 另外錯開）。時段開始前還能放瞬發的那一小段不往後延。
                if (now >= quietFrom - BehaviorQuietWindow.ActionTailSeconds)
                    state.NextAction = Math.Max(state.NextAction, quietUntil + _random.NextDouble() * 0.8);
                return;
            }

            if (castTime > 0)
            {
                actor.Cast(skill, target: _target);
                state.OwnCast = skill.Id;
            }
            else
                actor.Execute(skill, target: _target);

            state.NextAction = now + Math.Max(2.5, castTime) + _random.NextDouble() * 0.12;

            if (skill.Id == step.Id)
                state.ActionIndex = (state.ActionIndex + 1) % actions.Loop.Length;
        }

        /// <summary>
        /// 繁中服分支（2026-12-23）新增：這次更新不攻擊（陣亡、脫戰、目標不可選中、關閉攻擊）。離開近戰範圍的時間沒辦法持續記錄，
        /// 歸零，恢復攻擊後重新計算。
        /// </summary>
        private void StopAttacking(State state)
        {
            state.OutsideMeleeSince = double.PositiveInfinity;
            CancelOwnCast(state);
        }

        /// <summary>繁中服分支（2026-12-23）新增：依目前走位判斷範圍外的近戰隊員能不能用遠程攻擊。</summary>
        private bool MayUseDistant(State state, double now)
        {
            // 重播驅動的角色走位由重播決定，沒有走位計畫可看，只看離開範圍多久。
            if (state.Actor.ReplayDriven)
                return PositionalActions.UseDistant(now, state.OutsideMeleeSince, double.PositiveInfinity, false);

            var plan = state.Move;
            // 翅膀集合中的人會留在集合點，直到翅膀結束。
            if (state.Gathered && (plan == null || plan.Gather) && GatherFor(state.Actor) is WingGathering gather)
                return PositionalActions.UseDistant(now, state.OutsideMeleeSince, PositionalActions.StayOutsideUntil(now, gather.Until,
                    Distance(plan?.Destination ?? state.Actor.Pos, _targetPosition) - _targetRadius - state.Actor.Entity.HitboxRadius), false);

            var returning = plan != null && (plan.ReturnToMelee || plan.StageFirst && plan.Point == 0);
            // 沒有走位計畫，或目的地就在近戰範圍內，代表馬上要回到範圍。
            var gap = plan == null ? 0 : Distance(plan.Destination, _targetPosition) - _targetRadius - state.Actor.Entity.HitboxRadius;
            return PositionalActions.UseDistant(now, state.OutsideMeleeSince,
                PositionalActions.StayOutsideUntil(now, plan?.HoldUntil, gap), returning);
        }

        private void UpdateIdle(State state, double now, bool targetable)
        {
            // 繁中服分支（2026-12-23）：被中斷的機制站位還沒到停留結束時不閒晃。平常 NextIdle 一定比 UptimeFrom 晚，不受影響。
            if (state.Actor.BehaviorOptions.UptimePositioning && now < state.UptimeFrom)
                return;

            if (state.Move != null || state.ManualMovement || state.Actor.IsMoving || now < state.NextIdle || state.Actor.BehaviorOptions.IdleRadius <= 0)
                return;

            if (state.Actor.RemainingCastTime > 0 || state.Actor.Entity.CastingActionId != 0)
                return;

            state.NextIdle = now + 4 + _random.NextDouble() * 4;
            var heading = π / 2 - _random.NextDouble() * π2;
            var radius = state.Actor.BehaviorOptions.IdleRadius * (0.3 + _random.NextDouble() * 0.7);
            var position = state.Anchor + Polar(radius, heading);

            // 以原站位为锚，不累计漂移；已经在近战范围内时也不因闲逛丢失攻击距离。
            if (targetable && state.Actor.BehaviorOptions.AttackTarget && state.Actions?.Melee == true &&
                Distance(state.Anchor, _targetPosition) <= _targetRadius + 3 &&
                Distance(position, _targetPosition) > _targetRadius + 2.8)
                return;

            // 繁中服分支（2026-12-23）：不閒晃到首領近處的正面，否則馬上又要移開。
            if (targetable && state.Actor.BehaviorOptions.AttackTarget && state.Actor.BehaviorOptions.UptimePositioning &&
                UptimeGeometry.CrowdsFront(position, _targetPosition, _target.Heading, _targetRadius))
                return;

            var plan = new MovePlan
            {
                Destination = position,
                HoldUntil = now,
                // 繁中服分支（2026-12-19）：標記為閒晃，HoldStill 呼叫時可以取消（絕 亞歷山大殲滅戰 P4 靜止命令）。
                Idle = true
            };
            // 繁中服分支新增：目的地在可走動的範圍之外時，這一次不走動。
            var filter = IdleAreaFilter;
            if (filter != null && !filter(position))
                return;

            plan.Points.AddRange(CreateRoute(state.Actor.Pos, position, state.Actor.BehaviorOptions.RouteAngleDegrees, _random));

            // 空闲路线也使用角度绕路，但整条折线必须留在原站位的圆形范围内。
            if (plan.Points.Exists(point => Distance(point, state.Anchor) > state.Actor.BehaviorOptions.IdleRadius)
                || filter != null && plan.Points.Exists(point => !filter(point)))
            {
                plan.Points.Clear();
                plan.Points.Add(position);
            }

            plan.Arrival = now + TravelTime(state.Actor.Pos, plan);
            plan.Latest = plan.Arrival + 1;
            state.Move = plan;
        }

        /// <summary>
        /// 繁中服分支新增：機制要求的面向。這段時間內不轉回首領也不出手，不影響原本的走位與停留；
        /// 直接轉向的話，0.5 秒內就會被「面向目標」蓋掉（M12S 的觸手扇形與出血投射）。
        /// </summary>
        internal void FaceForMechanic(SimActor actor, float heading, double seconds)
        {
            lock (_gate)
            {
                if (_disposed || !_states.TryGetValue(actor, out var state) || !actor.IsActive)
                    return;
                var until = _scheduler.ElapsedSeconds + seconds;
                state.NextFacing = Math.Max(state.NextFacing, until);
                state.NextAction = Math.Max(state.NextAction, until);
                CancelOwnCast(state);
                if (!actor.IsMoving)
                    actor.ActorMove(actor.Pos3D, heading, RunSpeed);
            }
        }

        private void FaceTarget(SimActor actor)
        {
            if (actor.IsMoving)
                return;

            FaceDirection(actor, _targetPosition - actor.Pos, RunSpeed);
        }

        private static void FaceDirection(SimActor actor, Vector2 direction, byte speed)
        {
            if (direction.LengthSquared() < 0.01f)
                return;

            var heading = (float)direction.Heading();
            if (AngleBetween(actor.Heading, heading) > 0.05)
                actor.ActorMove(actor.Pos3D, heading, speed);
        }

        private void CancelOwnCast(State state)
        {
            if (state.OwnCast == 0)
                return;

            state.Actor.StopTargetedCast();
            state.OwnCast = 0;
        }

        private void QueueTick(bool immediate = false)
        {
            if (_disposed)
                return;

            if (_tick != null)
            {
                // 紧急意图提前唤醒同一个共享更新节点，不额外等待最多 0.1 秒的行为轮询。
                if (!immediate || _tick.Seconds <= _scheduler.ElapsedSeconds || !_tick.Cancel())
                    return;

                _tick = null;
            }

            // 繁中服分支（2026-12-23）：轉場沒有戰鬥目標時也要持續更新翅膀集合，隊員才會跟上騎士、集合才會準時結束。
            if (_bossStates.Count != 0 || _gathers.Count != 0 ||
                _states.Values.Any(state => state.Shared != null || state.Move != null || state.ManualMovement || state.InCombat ||
                    state.SelectedTarget != 0xE0000000))
                _tick = _scheduler.ScheduleAfter(immediate ? 0 : TickSeconds, _update, "更新模擬戰鬥與走位");
        }

        public void Dispose()
        {
            State[] states;

            lock (_gate)
            {
                _disposed = true;
                _tick?.Cancel();
                _tick = null;
                // 角色的读条和原生移动由原有控制器收尾，避免重复清理或打断失败现场的特效。
                states = new List<State>(_states.Values).ToArray();

                foreach (var state in states)
                    state.SprintEffect?.Cancel();

                _states.Clear();
                _bossStates.Clear();
                _gathers.Clear();
                _target = null;
                _defaultTarget = null;
                _targets.Clear();
            }

            foreach (var state in states)
                _sprintEffect?.Invoke(state.Actor, false);
        }
    }
}
