using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using CharacterModes = Simulant.Game.FFCS.Client.Game.Character.CharacterModes;
using GeneralStatusId = Simulant.Simulation.Runtime.PlayerActions.GeneralActions.StatusId;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation.Runtime
{
    /// <summary>参与一次模拟的角色。释放时停止其行为，原生实体的回收由资源所有者负责。</summary>
    public sealed partial class SimActor : IDisposable
    {
        private readonly SimMovementController _movement;
        private int _detached;
        internal SimEntityManager Manager { get; }
        internal EntityIdentity? PetOwner { get; set; }
        internal SimActorBehaviorController BehaviorController { get; set; }
        internal SimActorBehaviorOptions BehaviorOptions { get; set; }
        internal SimActorBehaviorController BossBehaviorController { get; set; }

        private readonly BossRecovery _recovery = new BossRecovery();
        internal bool RecoveringFromAction(double now)
            => _recovery.Active(now) || _cast?.Action.LockDuringCast == true;

        private void RecoverAfterAction()
        {
            if (BossBehaviorController != null && !ReplayDriven)
                _recovery.Start(Manager.Scheduler.ElapsedSeconds);
        }

        /// <summary>繁中服分支：任何一種出招演出前都要做的收尾（收詠唱姿勢、開始出招後的停頓）。</summary>
        internal void BeforeActionEffect()
        {
            ReleaseHeldCastPose();
            RecoverAfterAction();
        }

        internal void RecoverAtCenter(Vector2 destination)
        {
            if (BossBehaviorController != null && BossRecovery.AtCenter(destination))
                RecoverAfterAction();
        }

        internal bool MovementLocked { get; set; }
        /// <summary>
        /// 由重播驅動（繁中服分支新增，模擬重播）：這個角色只照紀錄移動，其他移動來源（機制走位、閒晃、突進、擊退、
        /// 直接設定位置與面向、移動類的 ActorControl、回返）一律略過；攻擊等不影響位置的動作照常。
        /// 重播驅動自己直接呼叫 Entity.ActorMove／ActorSetPos，不經過這些入口。
        /// </summary>
        internal volatile bool ReplayDriven;

        internal SimActor(Character entity, SimEntityManager manager, SimMovementController movement)
        {
            Entity = entity ?? throw new ArgumentNullException(nameof(entity));
            Manager = manager ?? throw new ArgumentNullException(nameof(manager));
            _movement = movement ?? throw new ArgumentNullException(nameof(movement));
        }

        public Character Entity { get; }
        public bool IsActive => Volatile.Read(ref _detached) == 0 && Entity.IsAlive;
        /// <summary>是否有本会话管理的本地或网络移动；不反映直接调用 Entity.ActorMove 后的状态。</summary>
        public bool IsMoving => _movement.IsMoving(this);
        public bool IsKnockbackImmune => IsActive && Entity.IsKnockbackImmune;
        public bool IsInvulnerable => IsActive && Entity.IsInvulnerable;
        public uint Id => Entity.Id;

        /// <summary>日誌追蹤用的標示（模擬隊員為職能加職業簡稱）；未指定時用實體編號（繁中服分支新增）。</summary>
        internal string TraceLabel
        {
            get => _traceLabel ?? Id.ToString("X8");
            set => _traceLabel = value;
        }

        private string _traceLabel;

        /// <summary>生成這個角色時用的 BNpcBase／BNpcName 編號；不是由 SpawnNetworkBNpc 生成的角色為 0（繁中服分支新增，重播檔用來辨認敵人）。</summary>
        internal uint BNpcBaseId { get; set; }
        internal uint BNpcNameId { get; set; }
        public IntPtr Address => Entity.Address;

        /// <summary>按定义的延迟和持续时间施加状态。省略 param 时使用定义的 ExtraParam，省略来源表示无来源。</summary>
        public void SetStatus(StatusDef status, ushort? param = null, SimActor source = null)
            => status.Apply(Manager.Scheduler, () => Manager.SetStatus(this, status, param, source));

        /// <summary>生效时原位刷新同编号、同来源的状态。找不到同来源时，替换首条同编号状态或直接新增。</summary>
        public void RefreshStatus(StatusDef status, ushort? param = null, SimActor source = null)
            => status.Apply(Manager.Scheduler, () => RefreshStatusNow(status, param, source));

        internal void RefreshStatusNow(StatusDef status, ushort? param, SimActor source)
        {
            if (!Entity.TryGetStatus(status.Id, out _, source?.Id ?? SimCombatLog.NoTarget))
                RemoveStatus(status.Id);
            Manager.SetStatus(this, status, param, source);
        }

        /// <summary>检查当前模拟会话施加且仍然生效的状态。</summary>
        public bool HasStatus(StatusDef status)
            => Manager.TryGetOwnedStatus(this, status.Id, out _, out _);

        /// <summary>读取本次模拟施加的状态层数，状态消失时为零。</summary>
        public ushort StatusStacks(StatusDef status)
            => Manager.TryGetOwnedStatus(this, status.Id, out var stacks, out _) ? stacks : (ushort)0;

        public void RemoveStatus(StatusDef status, SimActor source = null) => RemoveStatus(status.Id, source);

        /// <summary>增减层数并按定义刷新持续时间。</summary>
        public int AdjustStatusStacks(StatusDef status, int delta, SimActor source = null)
            => Manager.AdjustStatusStacks(this, status, delta, status.Seconds, source);

        /// <inheritdoc cref="SetStatus(ushort, float, ushort, SimActor)"/>
        public void SetStatus<TStatusEnum>(TStatusEnum statusId, float seconds, ushort param = 0, SimActor source = null)
            where TStatusEnum : struct, Enum
            => SetStatus(Convert.ToUInt16(statusId), seconds, param, source);

        /// <summary>
        /// 施加或刷新本会话的状态。同编号、同来源时，覆盖已有状态的时长和参数。
        /// 同编号状态需要同时存在并独立计时时，通过 <paramref name="source"/> 分别指定各自的施加者。
        /// 省略来源时写入 E0000000，自身施加时显式传入自身。<paramref name="seconds"/> 为 0 时常驻。
        /// 对层数型状态，<paramref name="param"/> 是写入后的层数。
        /// </summary>
        public void SetStatus(ushort statusId, float seconds, ushort param = 0, SimActor source = null)
            => Manager.SetStatus(this, new StatusDef(statusId).Duration(seconds), param, source);

        /// <inheritdoc cref="AdjustStatusStacks(ushort, int, float?, SimActor)"/>
        public int AdjustStatusStacks<TStatusEnum>(TStatusEnum statusId, int delta, float? seconds = null, SimActor source = null)
            where TStatusEnum : struct, Enum
            => AdjustStatusStacks(Convert.ToUInt16(statusId), delta, seconds, source);

        /// <summary>
        /// 按 <paramref name="delta"/> 增减单份机制状态的层数，返回新层数。
        /// 首次加层会施加状态，减至零时移除。传入时长会刷新计时。
        /// 省略时长或来源时沿用已有状态的值。首次施加时默认常驻且无来源。
        /// </summary>
        public int AdjustStatusStacks(ushort statusId, int delta, float? seconds = null, SimActor source = null)
            => Manager.AdjustStatusStacks(this, new StatusDef(statusId), delta, seconds, source);

        /// <inheritdoc cref="RemoveStatus(ushort, SimActor)"/>
        public void RemoveStatus<TStatusEnum>(TStatusEnum statusId, SimActor source = null) where TStatusEnum : struct, Enum
            => RemoveStatus(Convert.ToUInt16(statusId), source);

        /// <summary>
        /// 移除一条状态。省略来源时，按客户端状态表的顺序移除首条同编号状态。
        /// 同编号状态并存时，通过 <paramref name="source"/> 指定要移除的状态的施加者。
        /// </summary>
        public void RemoveStatus(ushort statusId, SimActor source = null)
            => Manager.RemoveStatus(Entity, statusId, source?.Id);

        /// <summary>扣除已经判定的伤害，返回实际损失的生命值。</summary>
        public uint TakeDamage(uint damage)
        {
            EnsureActive();
            var hp = Entity.Hp;
            var lost = Math.Min(damage, hp);
            if (lost == 0)
                return 0;

            SetHp(hp - lost);
            if (lost == hp)
            {
                StopCasting();
                StopMoving();
                ActorControl(ActorControlCategory.DeathAnimation);
                // 繁中服分支新增：同時切到死亡模式。只播放死亡動作時，本機角色之後仍可移動。
                ActorControl(ActorControlCategory.SetCharacterMode, (uint)CharacterModes.Dead);
            }

            return lost;
        }

        /// <summary>为已接受复活的模拟角色恢复血蓝并播放原生复活动画。</summary>
        public bool Revive(uint hp, ushort? mp = null)
        {
            EnsureActive();
            if (Entity.Hp != 0 || hp == 0)
                return false;

            Entity.SetNetworkVitals(hp, mp);
            // 繁中服分支新增：離開 TakeDamage 設定的死亡模式。
            ActorControl(ActorControlCategory.SetCharacterMode, (uint)CharacterModes.Normal);
            ActorControl(ActorControlCategory.RaiseAnimation);
            RemoveStatus(GeneralStatusId.复活);

            var playerActions = PluginHost.Instance?.PlayerActions.Entities;
            if (!ReferenceEquals(playerActions, Manager))
                playerActions?.ReconcileCancelledStatus(Entity, (ushort)GeneralStatusId.复活, null);
            return true;
        }

        internal void SetHp(uint hp)
        {
            // 繁中服分支（模擬重播）：已經對到紀錄的敵人，血量由重播照紀錄設定。
            if (Simulant.SimReplay.ReplayPlayback.Current?.ControlsHp(this) == true)
                return;

            var previous = Entity.Hp;
            Entity.SetNetworkVitals(hp);
            if (hp >= previous)
                return;

            var lostHp = previous - hp;
            Manager?.NotifyDamage(Entity, lostHp);
            var playerActions = PluginHost.Instance?.PlayerActions.Entities;
            if (!ReferenceEquals(playerActions, Manager))
                playerActions?.NotifyDamage(Entity, lostHp);
        }

        /// <summary>设置此敌人是否显示在敌对列表。</summary>
        public void SetEnemyListVisibility(bool visible) => Manager.SetEnemyListVisibility(this, visible);

        /// <summary>回收本会话生成的角色；借用的实体保留。</summary>
        public void Despawn() => Manager.Delete(this);

        internal const double FadeSeconds = 1;

        /// <summary>
        /// 繁中服分支（使用者要求，物件不要瞬間消失）：delaySeconds 秒後開始花 1 秒淡出，看不見之後才回收。
        /// 指令和原作者在龍眼、歐米茄拳頭用的相同。只給不再使用的角色；已經有退場動作或自己會淡出的不要用。
        /// </summary>
        internal void FadeAndDespawn(double delaySeconds = 0)
        {
            if (delaySeconds > 0)
            {
                Manager.Scheduler.ScheduleAfter(delaySeconds, () => FadeAndDespawn(), "開始淡出");
                return;
            }
            if (!IsActive)
                return;
            StopMoving();
            SetTargetable(false);
            SetEnemyListVisibility(false);
            FadeOut();
            Manager.Scheduler.ScheduleAfter(FadeSeconds + 0.1, () =>
            {
                if (IsActive)
                    Despawn();
            }, "淡出後回收");
        }

        /// <summary>繁中服分支：花 1 秒淡出，角色保留但不會再顯示。</summary>
        internal void FadeOut()
            => ActorControl(ActorControlCategory.ActorVisualControl, Id, 1, 0, (uint)(FadeSeconds * 100));

        /// <summary>
        /// 繁中服分支新增：把淡出過的角色還原成不透明，約需 1 秒。淡出後透明度會一直停在 0，重新顯示也看不見；
        /// ActorVisualControl 沒有還原的效果，要用 ActorFadeIn〔2026-12-30 遊戲內量測〕。
        /// </summary>
        internal void FadeIn() => ActorControl(ActorControlCategory.ActorFadeIn);

        /// <summary>从当前实际时刻起延迟回收。</summary>
        public void Despawn(double delaySeconds, string name = null)
            => Manager.Scheduler.ScheduleAfter(delaySeconds, Despawn, name);

        /// <summary>设置全队对此角色的仇恨值，并将该角色设为战斗目标。</summary>
        internal void SetPartyEnmity(params int[] enmity) => Manager.SetPartyEnmity(this, enmity);

        internal void SetPartyEnmity(bool alsoSetCombatTarget, params int[] enmity)
            => Manager.SetPartyEnmity(this, alsoSetCombatTarget, enmity);

        /// <summary>按此角色的仇恨顺序取得存活队员。</summary>
        internal SimActor[] GetPartyEnmityOrder() => Manager.GetPartyEnmityOrder(this);

        internal void Provoke(SimActor target) => Manager.UsePartyEnmityAction(this, provoke: true, target: target);
        internal void Shirk(SimActor target) => Manager.UsePartyEnmityAction(this, provoke: false, target: target);

        /// <inheritdoc cref="SimEntityManager.UseInvulnerability(SimActor)"/>
        public bool UseInvulnerability() => Manager.UseInvulnerability(this);

        /// <inheritdoc cref="SimEntityManager.UseKnockbackImmunity(SimActor, bool?)"/>
        public void UseKnockbackImmunity(bool? surecast = null) => Manager.UseKnockbackImmunity(this, surecast);

        // 按会话秒数记录，技能结算可以早于首次设置仇恨。
        internal double EnmitySuspendedUntil { get; set; }

        /// <summary>控制首领是否转向或追击一仇，默认关闭。当前目标始终按仇恨同步。</summary>
        public EnmityFollowMode FollowTopEnmity
        {
            get => BossBehaviorController?.GetEnmityFollowMode(this) ?? EnmityFollowMode.Disabled;
            set
            {
                EnsureActive();
                if (BossBehaviorController == null)
                    throw new InvalidOperationException("只有本會話生成的網路戰鬥 NPC 可以跟隨一仇。");

                BossBehaviorController.SetEnmityFollowMode(this, value);
            }
        }

        /// <summary>
        /// 繁中服分支：設為 MoveAndFace，並限定只有 <paramref name="mayPull"/> 回傳 true 的一仇才會被追
        /// （其他人拿著時只轉向）。之後再設 <see cref="FollowTopEnmity"/> 會清掉篩選。
        /// </summary>
        internal void FollowTopEnmityPulledOnlyBy(Func<SimActor, bool> mayPull)
        {
            FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            BossBehaviorController.SetEnmityPullFilter(this, mayPull);
        }

        /// <summary>繁中服分支：目前的拉動篩選（沒有時為 null）。暫時改成 Disabled 再還原的呼叫端要連同篩選一起還原。</summary>
        internal Func<SimActor, bool> EnmityPullFilter => BossBehaviorController?.GetEnmityPullFilter(this);

        private PositionHistory _judgementHistory;
        private SimScheduledAction _judgementSample;
        private SimScheduler _judgementClock;
        internal double JudgementAdvance { get; private set; }

        /// <summary>
        /// 繁中服分支（模擬重播，2026-12-23）：重播驅動提供的紀錄位置，沒有時回傳 null。畫面上的角色要平滑追上紀錄，會落後約 0.2 秒，
        /// 拿來判定最遠、最近或範圍邊緣時會選到和當時不同的人（使用者回報：龍詩的最遠死刑在重播改打 ST、擊碎水晶）。
        /// </summary>
        internal Func<Vector3?> ReplayJudgement;
        private Vector3? RecordedJudgement => ReplayDriven ? ReplayJudgement?.Invoke() : null;

        /// <summary>判定专用坐标；仅自身使用历史位置，移动和演出仍读取 Pos。</summary>
        public Vector2 JudgementPosition => RecordedJudgement is Vector3 recorded ? new Vector2(recorded.X, recorded.Y) : _judgementHistory?.At(_judgementClock.ElapsedSeconds - JudgementAdvance) ?? Pos;
        public Vector3 JudgementPosition3D => RecordedJudgement ?? _judgementHistory?.PositionAt(_judgementClock.ElapsedSeconds - JudgementAdvance) ?? Pos3D;
        public bool JudgementInvulnerable => _judgementHistory?.InvulnerabilityAt(_judgementClock.ElapsedSeconds - JudgementAdvance) ?? IsInvulnerable;
        public float JudgementHeading => _judgementHistory?.HeadingAt(_judgementClock.ElapsedSeconds - JudgementAdvance) ?? Heading;

        internal void StartJudgementSampling(SimScheduler scheduler, double advance)
        {
            _judgementClock = scheduler;
            JudgementAdvance = advance;
            _judgementHistory = new PositionHistory();
            SampleJudgementPosition();
        }

        private void SampleJudgementPosition()
        {
            if (!IsActive)
                return;

            // 状态表一次读取，不在高频采样中调用原生 HasStatus 函数。
            var position = Entity.Pos3D;
            _judgementHistory.Add(_judgementClock.ElapsedSeconds, position, Entity.ReadInvulnerability(), Entity.Heading);
            _judgementSample = _judgementClock.ScheduleAfter(0.02, SampleJudgementPosition, "記錄自身判定位置");
        }

        public Vector2 Pos
        {
            get
            {
                EnsureActive();
                return _stowed is Placement stowed ? new Vector2(stowed.Position.X, stowed.Position.Y) : Entity.Pos;
            }

            set
            {
                EnsureActive();
                // 繁中服分支（模擬重播）：重播驅動的角色只照紀錄移動。
                if (ReplayDriven)
                    return;
                RecoverAtCenter(value);
                if (_stowed is Placement stowed)
                    _stowed = new Placement(new Vector3(value, stowed.Position.Z), stowed.Heading);
                else
                    Entity.Pos = value;
            }
        }

        public Vector3 Pos3D
        {
            get
            {
                EnsureActive();
                return _stowed?.Position ?? Entity.Pos3D;
            }

            set
            {
                EnsureActive();
                if (ReplayDriven)
                    return;
                RecoverAtCenter(new Vector2(value.X, value.Y));
                if (_stowed is Placement stowed)
                    _stowed = new Placement(value, stowed.Heading);
                else
                    Entity.Pos3D = value;
            }
        }

        /// <summary>直接读取或初始化朝向；网络角色在机制中转向应使用 FaceNetwork，由客户端更新模型。</summary>
        public float Heading
        {
            get
            {
                EnsureActive();
                return _stowed?.Heading ?? Entity.Heading;
            }

            set
            {
                EnsureActive();
                if (ReplayDriven)
                    return;
                if (_stowed is Placement stowed)
                    _stowed = new Placement(stowed.Position, value);
                else
                    Entity.Heading = value;
            }
        }

        public Job Job
        {
            get
            {
                EnsureActive();
                return Entity.Job;
            }

            set
            {
                EnsureActive();
                Entity.Job = value;
            }
        }

        public void ConfigureBehavior(SimActorBehaviorOptions options)
        {
            EnsureActive();

            if (BehaviorController == null)
                throw new InvalidOperationException("該角色不是本會話生成的網路假玩家。");

            BehaviorController.Configure(this, options);
        }

        /// <summary>
        /// 按会话绝对秒数指定到达时限或（最早，最晚）区间。允许延迟时，队员在可达区间内独立随机。
        /// holdUntil 指定保持站位的结束时刻，省略时保持至最晚到达时刻。
        /// northHeading 是本机制相对北的场地朝向；接收指令时固定下来，不随其他机制改变。
        /// 紧急移动立即直达，不绕路、贪刀或等待读条；Vector2 可直接作为零容差点位传入。
        /// straight 禁止绕路，近战仍可在直线上停留输出。
        /// 目标时间仅用于规划和冲刺，赶不上时继续移动；机制是否成功由实际参与情况判定。
        /// gapClose 允许 T 和近战先突进当前 Boss，再前往安全范围；会等待击退等强制移动结束。
        /// </summary>
        public void MoveForMechanic(SimPosition destination, ArrivalWindow arriveBy, double? holdUntil = null,
            bool urgent = false, double northHeading = π, bool gapClose = false, bool straight = false)
            => MoveForMechanic(destination, arriveBy, holdUntil, urgent, northHeading, gapClose, null, straight);

        /// <summary>依次经过指定的绝对坐标。默认立即出发，非紧急时按整条路线安排出发时间，赶路仍保留途经点。</summary>
        public void MoveForMechanic(SimPosition destination, IReadOnlyList<Vector2> waypoints, ArrivalWindow arriveBy,
            double? holdUntil = null, double northHeading = π, bool urgent = true)
            => MoveForMechanic(destination, arriveBy, holdUntil, urgent, northHeading, false, waypoints, false);

        private void MoveForMechanic(SimPosition destination, ArrivalWindow arriveBy, double? holdUntil, bool urgent,
            double northHeading, bool gapClose, IReadOnlyList<Vector2> waypoints, bool straight)
        {
            EnsureActive();

            if (BehaviorController == null)
                throw new InvalidOperationException("機制走位只支援本會話生成的網路假玩家。");

            BehaviorController.MoveForMechanic(this, destination, arriveBy, holdUntil ?? arriveBy.Latest, urgent, northHeading, gapClose,
                waypoints: waypoints, straight: straight);
        }

        /// <summary>等当前首领可选中后执行职业突进，并保持在实际落点直到指定会话时刻。</summary>
        internal void GapCloseForMechanic(double holdUntil)
        {
            EnsureActive();

            if (BehaviorController == null)
                throw new InvalidOperationException("機制突進只支援本會話生成的網路假玩家。");

            BehaviorController.MoveForMechanic(this, Pos, holdUntil, holdUntil, urgent: true,
                northHeading: π, gapClose: true, gapCloseOnly: true);
        }

        /// <summary>
        /// 持续追随动态站位范围，until 为会话绝对秒数；范围内的随机偏移只选一次。
        /// 立即移动，来不及时最多使用 1.3 倍速；不因目标临时改变而抛出到位超时，交由机制判定。
        /// 新移动指令、强制移动或停止会取消跟随。
        /// </summary>
        public void FollowForMechanic(Func<SimPosition> destination, double until, double northHeading = π)
        {
            EnsureActive();

            if (BehaviorController == null)
                throw new InvalidOperationException("機制跟隨只支援本會話生成的網路假玩家。");

            BehaviorController.FollowForMechanic(this, destination, until, northHeading);
        }

        /// <summary>暂停自动攻击和移动，让原生击退、眩晕等强制动作完整执行。</summary>
        public void SuspendBehavior(double seconds)
        {
            EnsureActive();

            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds), "行為暫停時間必須為非負有限數。");

            BehaviorController?.Suspend(this, seconds);
            BossBehaviorController?.SuspendBoss(this, seconds);
            StopCasting();
            _movement.Stop(this);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增（絕 亞歷山大殲滅戰 P4 行動／靜止命令：〔攻略〕靜止命令判定那一刻不能移動、轉身、用技能或普攻）：
        /// 讓模擬隊員在 [from, until]（會話絕對秒數，和排程器、MoveForMechanic 的時間相同）停手，到 until 自動恢復，
        /// 從中途開始、重播跳轉、首領提早被打倒都不需要另外恢復。
        /// 從呼叫起到 until 不轉向目標、不閒晃、不回近戰（呼叫時已經在走的回近戰與閒晃也取消），自動攻擊也不開始會碰到 [from, until] 的技能；
        /// 不打斷已經在讀的條、不換目標，已經交代的機制走位照常走（要隊員站著不動，走位本身要在 from 之前走完）。
        /// 呼叫時已經在讀的條不會被擋，所以請提早呼叫，例如在 from 之前約 4 秒：模擬隊員最長的讀條是 1.7 秒（技能表 2.0 秒減 0.3），
        /// 讀完、出招動作也做完之後還在 from 之前。
        /// 不受停手時段限制的有：機制走位要求的突進（MoveForMechanic 的 gapClose）、預設自己呼叫的 Cast／ExecuteAction／ExecuteActionEffect，
        /// 這些要由預設自己排在時段之外（直接施放前可用 <see cref="HoldStillBlocksAction"/> 檢查）。
        /// 還沒到期時再呼叫一次：重疊或相接的時段合成一段，不相連的分開保存，兩段之間照常出手（轉向、閒晃、回近戰仍停到最後一段結束）。
        /// 繁中服分支（2026-12-19）審查第二輪：until 不晚於現在（時段已經結束）時不做事。
        /// 和 <see cref="SuspendBehavior"/> 不同：不停止移動、不清掉機制走位計畫。
        /// 本機角色、首領等不是模擬隊員的角色，以及已經不在模擬裡的角色不做事。
        /// </summary>
        public void HoldStill(double from, double until)
        {
            if (!BehaviorQuietWindow.IsValid(from, until))
                throw new ArgumentOutOfRangeException(nameof(until), "停手時段的開始與結束必須為有限數，且結束不能早於開始。");

            if (!IsActive)
                return;

            BehaviorController?.HoldStill(this, from, until);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增：現在開始一個讀條 <paramref name="castSeconds"/> 秒（瞬發為 0）的動作，
        /// 會不會碰到 <see cref="HoldStill"/> 的停手時段。預設直接替隊員施放技能（不經過自動攻擊，例如首領傷害模式的隊友減傷）時，
        /// 用這個略過停手時段內的施放。沒有停手時段、不是模擬隊員或已經不在模擬裡時傳回 false。
        /// </summary>
        internal bool HoldStillBlocksAction(double castSeconds = 0)
            => IsActive && BehaviorController?.QuietBlocksAction(this, castSeconds) == true;

        internal void ApplyKnockback(float heading, Vector2? center, float distance, float duration,
            Vector2? networkDestination = null)
        {
            EnsureActive();
            _movement.Knockback(this, heading, distance, duration, center, networkDestination);
        }

        /// <summary>
        /// 在 ACT 的 X/Y 平面内移动，速度单位为世界单位每秒，并保持当前高度。
        /// 可指定模型适用的移动动画；正常到达后在调度线程执行同步回调，停止或换目标时取消旧回调。
        /// 调度线程已经领取的回调可以执行完毕。
        /// </summary>
        public void MoveTo(Vector2 target, float speed = 6, bool faceMovement = true,
            ushort? animationId = null, Action onArrived = null)
        {
            BehaviorController?.ManualMove(this);
            // 繁中服分支（讀條後的停頓）：移動前先收掉保持中的詠唱姿勢（見 CastPoseHold）。
            ReleaseHeldCastPose();
            if (MoveStowed(target, onArrived))
                return;
            _movement.MoveTo(this, target, speed, faceMovement, animationId, onArrived);
        }

        /// <summary>
        /// 控制网络角色表中的角色向 ACT 的 X/Y 目标移动，沿用当前高度；原生客户端管理移动动画。
        /// 首包在调度线程发送，随后每 100 毫秒按经过时间发送沿途位置并检查实际到达，30 秒未到达则报告超时。
        /// speedParam 是每秒距离乘以 10 后的包内速度参数，默认 30；替换或停止会取消旧的同步到达回调。
        /// </summary>
        public void MoveNetworkTo(Vector2 target, byte speedParam = 30, Action onArrived = null)
        {
            BehaviorController?.ManualMove(this);
            ReleaseHeldCastPose(); // 繁中服分支（讀條後的停頓）
            if (MoveStowed(target, onArrived))
                return;
            _movement.MoveNetworkTo(this, target, speedParam, onArrived);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：持續追一個會動的目標（例如絕 亞歷山大殲滅戰 P3 的電漿球追人）。
        /// 和 <see cref="MoveNetworkTo"/> 不同，移動中再呼叫只更新目標、沿最後送出的位置繼續走，不會停下重送首包；
        /// 每 0.2 秒呼叫 MoveNetworkTo 會一直重新起步，客戶端看起來幾乎不動、最後瞬移到終點。
        /// </summary>
        internal void FollowNetworkTo(Vector2 target, byte speedParam)
        {
            BehaviorController?.ManualMove(this);
            ReleaseHeldCastPose();
            if (MoveStowed(target, null))
                return;
            _movement.FollowNetworkTo(this, target, speedParam);
        }

        /// <summary>停止本会话的移动，再通过 ActorMove 在当前位置转向，同时更新模型与目标圈。</summary>
        public void FaceNetwork(float heading)
        {
            EnsureActive();
            // 繁中服分支（模擬重播）：面向也照紀錄。
            if (ReplayDriven)
                return;

            if (float.IsNaN(heading) || float.IsInfinity(heading))
                throw new ArgumentOutOfRangeException(nameof(heading), "朝向必須為有限數。");

            var slot = Entity.Identity.Slot;

            if (slot < 2 || slot >= 200 || (slot & 1) != 0)
                throw new InvalidOperationException("網路轉向只支援網路角色，不能用於自身玩家或本地備用實體。");

            StopMoving();
            ActorMove(Pos3D, heading);
        }

        /// <summary>停止本会话的本地或网络移动；不会接管直接调用 Entity.ActorMove 产生的移动。</summary>
        public void StopMoving()
        {
            BehaviorController?.ManualMove(this);
            _movement.Stop(this);
        }

        public void SetReadyToDraw()
        {
            if (IsActive)
                Entity.SetReadyToDraw();
        }

        public void EnableDraw()
        {
            StayHidden = false;
            var stowed = _stowed;
            _stowed = null;
            if (!IsActive)
                return;
            // 先放回該在的位置再顯示，不會看到從場外過來。
            if (stowed is Placement place)
                Entity.ActorSetPos(place.Position, place.Heading);
            Entity.EnableDraw();
        }

        /// <summary>
        /// 繁中服分支新增：停在場外先把模型顯示出來，之後 <see cref="EnableDraw"/> 放回場內時模型已經就緒，
        /// 出現的動畫可以同時播，不會先露出站著的樣子。
        /// </summary>
        internal void Preload()
        {
            StayHidden = false;
            if (IsActive)
                Entity.EnableDraw();
        }

        private readonly struct Placement
        {
            internal readonly Vector3 Position;
            internal readonly float Heading;

            internal Placement(Vector3 position, float heading)
            {
                Position = position;
                Heading = heading;
            }
        }

        // 隱藏期間應該在的位置；null 表示沒有隱藏。
        private Placement? _stowed;

        /// <summary>繁中服分支新增：隱藏的實體停放的位置。</summary>
        internal static readonly Vector3 StowedAt = new Vector3(100, -200, 0);

        /// <summary>隱藏期間的移動只更新記住的位置，不把模型帶回場內。</summary>
        private bool MoveStowed(Vector2 target, Action onArrived)
        {
            if (!(_stowed is Placement stowed))
                return false;
            _stowed = new Placement(new Vector3(target, stowed.Position.Z), stowed.Heading);
            onArrived?.Invoke();
            return true;
        }

        /// <summary>繁中服分支新增：應該保持隱藏，直到下一次 <see cref="EnableDraw"/>。</summary>
        internal bool StayHidden { get; private set; }
        /// <summary>繁中服分支新增：隱藏中，而且模型停在場外。</summary>
        internal bool Stowed => StayHidden && _stowed != null;

        /// <summary>
        /// 繁中服分支新增：隱藏並記下來。客戶端載入完模型會自己顯示，蓋掉剛生成時的隱藏，所以要再檢查（<see cref="KeepHidden"/>）。
        /// 留在場內的模型會一直被客戶端重新顯示，和 <see cref="KeepHidden"/> 拉扯而閃爍；停在場外的只會重顯一次〔2026-12-29 遊戲日誌〕。
        /// 所以同時移到場外，<see cref="EnableDraw"/> 再放回來。隱藏期間讀到的位置仍是原本的位置。
        /// </summary>
        internal void Conceal()
        {
            StayHidden = true;
            _hiddenOnceLoaded = false;
            if (!IsActive)
                return;
            Entity.DisableDraw();
            if (_stowed != null)
                return;
            _movement.Stop(this);
            _stowed = new Placement(Entity.Pos3D, Entity.Heading);
            Entity.ActorSetPos(StowedAt, Entity.Heading);
        }

        /// <summary>繁中服分支新增：模型已經載入。</summary>
        internal bool ModelLoaded => IsActive && !Entity.Native.DrawObject.IsNull();

        /// <summary>繁中服分支新增：模型已經載入、沒有要隱藏，卻完全透明。淡出過的實體沒有還原透明度就會這樣。</summary>
        internal bool UnexpectedlyTransparent => !StayHidden && _stowed == null && ModelLoaded && Entity.Native.Alpha.Get() <= 0.01f;

        private bool _hiddenOnceLoaded;

        /// <summary>
        /// 繁中服分支新增：應該隱藏卻顯示出來時再隱藏一次。0x800 是 DisableDraw 設的位元（絕 亞歷山大的日誌）。
        /// 客戶端每一幀都會把這個位元清掉〔2026-12-30 遊戲內量測〕，反覆重送會讓每個分身每秒多 10 次排隊等畫面幀的呼叫；
        /// 已經停到場外的只在模型載入後隱藏一次。
        /// </summary>
        internal bool KeepHidden()
        {
            if (!StayHidden || (_stowed != null && _hiddenOnceLoaded) || !IsActive || Entity.Native.DrawObject.IsNull())
                return false;
            _hiddenOnceLoaded = true;
            if (((ulong)Entity.Native.RenderFlags.Get() & 0x800) != 0)
                return false;
            Entity.DisableDraw();
            return true;
        }

        public void Redraw()
        {
            if (IsActive)
                Entity.Redraw();
        }

        /// <summary>解除关联并停止本会话的读条、本地及网络移动；保留实体及直接 ActorMove 产生的移动。</summary>
        internal void Detach()
        {
            _judgementSample?.Cancel();
            BehaviorController?.Remove(this);
            BossBehaviorController?.RemoveBoss(this);

            if (Interlocked.Exchange(ref _detached, 1) != 0)
            {
                // 首次解除关联时原生停止可能失败，仍允许重试本次移动的清理。
                _movement.Stop(this);
                return;
            }

            // 读条收尾失败时也要停止移动。
            try
            {
                StopCasting();
            }
            finally
            {
                _movement.Stop(this);
            }
        }

        /// <summary>解除关联并停止本会话的行为；不回收实体，也不接管直接调用 Entity.ActorMove 产生的移动。</summary>
        public void Dispose() => Detach();

        private void EnsureActive()
        {
            if (!IsActive)
                throw new InvalidOperationException("該角色已不再參與本次模擬。");
        }
    }
}
