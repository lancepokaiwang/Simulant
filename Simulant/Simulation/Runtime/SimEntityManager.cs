using Advanced_Combat_Tracker;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Core.Party;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation.Runtime
{
    /// <summary>本会话的参与者及创建记录。Attach 只借用，只有 Spawn 才取得回收责任。</summary>
    public sealed partial class SimEntityManager
    {
        private readonly EntitySpawner _spawner;
        private readonly Action<Exception> _onCleanupError;
        private readonly object _gate = new object();
        private readonly Dictionary<EntityIdentity, SimActor> _actors = new Dictionary<EntityIdentity, SimActor>();
        private readonly HashSet<EntityBase> _owned = new HashSet<EntityBase>();
        private SimScheduler _scheduler;
        private SimMovementController _movement;
        private SimActorBehaviorController _behaviors;
        internal Random BehaviorRandom { get; set; }
        public double SelfJudgementAdvance { get; set; }
        public SimActorBehaviorOptions PlayerBehavior { get; set; } = new SimActorBehaviorOptions();

        private bool _acceptingEntities;
        private bool _mechanicUpdatesEnabled;
        private volatile bool _castsEnabled;
        internal bool CastsEnabled => _castsEnabled;
        /// <summary>
        /// 繁中服分支（2026-12-15，讀條後的停頓）：讀條條結束後保持詠唱姿勢，到該角色的下一個動作（出招、移動、播放動作等）才收掉。
        /// 預設關閉（原作者的行為）；目前只有絕 光暗未來殲滅戰的 Scene 打開。見 CastPoseHold。
        /// </summary>
        internal bool HoldCastPoseUntilEffect { get; set; }
        /// <summary>
        /// 繁中服分支：有追加讀條的招式，出招後的動作常比讀條條長（例如霸王拿出武器的動作長 6 秒，武器在第 3.5 秒才到手上〔遊戲資料〕）。
        /// 開啟後讀條條走完不再清除動作，讓它播到完或接下一招；讀條條由客戶端自己收掉。預設關閉（原作者的行為），只有登天鬥打開。
        /// </summary>
        internal bool KeepEffectAfterExtraCast { get; set; }
        internal bool InCombat => _behaviors.InCombat;
        internal Action StartAfterCountdown { get; set; }
        private bool _isClearing;
        private SimPartyService _partyService;
        private Character _combatPlayerToRestore;
        private List<SimActor> _enemiesAwaitingCombat;
        private SimScheduledAction _partyEnmityPoll;
        private SimScheduledAction _enemyListPoll;
        private readonly List<EnemyListEntry> _enemyEntries = new List<EnemyListEntry>();
        private readonly Dictionary<SimActor, Dictionary<SimActor, float>> _partyEnmity = new Dictionary<SimActor, Dictionary<SimActor, float>>();
        private static readonly int[] DefaultPartyEnmity = { 100, 50, 10, 10, 15, 15, 15, 15 };
        internal SimEnemyList EnemyList { get; set; }

        private sealed class EnemyListEntry
        {
            internal SimActor Actor;
            internal byte Enmity = 100;
            internal bool? Visible;
        }

        internal SimCombatLog CombatLog { get; set; }
        internal uint DirectorId { get; set; }

        /// <summary>
        /// 记录当前副本的控制命令，不触发游戏内演出。
        /// ACT 日志: Director 0x21，子命令由 command 指定。
        /// 客户端不会因此生成聊天日志。
        /// </summary>
        internal void LogDirector(DirectorCommand command, uint arg0 = 0)
            => CombatLog?.Director(DirectorId, (uint)command, arg0, 0, 0, 0);

        /// <summary>
        /// 按当前副本的文本行号显示战斗对白框，时长单位为毫秒。场外角色只指定名称编号，实体编号为 0。
        /// ACT 日志: BattleTalk2 0x10B。
        /// 客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        internal void BattleTalk(uint nameId, ushort textId, uint milliseconds, byte style = 0, uint actorId = 0)
        {
            const byte nameType = 2;
            var directorId = DirectorId;
            PacketDispatcher.HandleBattleTalkPacket(directorId, actorId, nameType, nameId, textId, milliseconds, style, 0);
            CombatLog?.BattleTalk(actorId, directorId, nameId, textId, milliseconds, 0, nameType | (uint)style << 8, 0, 0);
        }

        internal Character FindLogActor(uint id) => FindActor(id)?.Entity;

        internal List<SimActor> Party { get; } = new List<SimActor>();

        // 清理期间或仍持有资源时为真；Clear 返回后可用来判断是否需要重试。
        internal bool HasPendingCleanup
        {
            get
            {
                lock (_gate)
                    return _isClearing || _movementLockPlayer != null || _limitBreakPlayer != null || _owned.Count != 0 || _playerPet.HasValue || _networkSpawns.Count != 0 || _groundEffects.Count != 0 || _statuses.Count != 0 || _checks.Count != 0 || _names.Count != 0 || Tethers.Count != 0 ||
                        _spawner.HasPendingCreationCleanup || _movement?.HasPendingCleanup == true ||
                        _partyService?.IsOwnedBy(this) == true || _combatPlayerToRestore != null || EnemyList?.HasPendingCleanup == true;
            }
        }

        internal SimScheduler Scheduler
        {
            get => _scheduler;
            set
            {
                if (value == null)
                    throw new ArgumentNullException(nameof(value));

                lock (_gate)
                {
                    if (_isClearing)
                        throw new InvalidOperationException("正在清理本次模擬，不能更換排程器。");

                    if (ReferenceEquals(_scheduler, value))
                        return;

                    if (_spawner.HasPendingCreationCleanup)
                        throw new InvalidOperationException("宿主仍有未交付的失敗建立，請先重試清理後開始模擬。");

                    if (_movement?.HasPendingCleanup == true)
                        throw new InvalidOperationException("上次模擬的移動尚未停止，請先重試清理後開始模擬。");

                    if (_partyService?.IsOwnedBy(this) == true)
                        throw new InvalidOperationException("上次模擬的小佇列表尚未恢復，請先重試清理。");

                    if (_combatPlayerToRestore != null)
                        throw new InvalidOperationException("上次模擬的戰鬥狀態尚未恢復，請先重試清理。");

                    if (EnemyList?.HasPendingCleanup == true)
                        throw new InvalidOperationException("上次模擬的敵對列表尚未恢復，請先重試清理。");

                    if (_statuses.Count != 0 || _movementLockPlayer != null)
                        throw new InvalidOperationException("上次模擬的點名狀態尚未清理，請先重試停止。");

                    if (_names.Count != 0)
                        throw new InvalidOperationException("上次模擬的玩家名字尚未恢復，請先重試停止。");

                    if (_checks.Count != 0)
                        throw new InvalidOperationException("上次模擬的判定尚未清理，請先重試停止。");

                    if (_actors.Count != 0 || _owned.Count != 0 || _networkSpawns.Count != 0 || _groundEffects.Count != 0)
                        throw new InvalidOperationException("更換排程器前必須清理本次模擬。");

                    _movement?.Dispose();
                    _behaviors?.Dispose();
                    _scheduler = value;
                    _networkGeneration++;
                    _movement = new SimMovementController(value);
                    _behaviors = new SimActorBehaviorController(value, _movement, SetSprintEffect, BehaviorRandom);
                    _idleAreaFilter = null;
                    _hazards = null;
                    _listStandIn = null;
                    _listSelf = null;
                    MirrorStandInDebuffs = false;
                    PlayerActionsBlocked = false;
                    PlayerDamageResolver = null;
                    PlayerDamageApplied = null;
                    PlayerOutputScale = null;
                    // 繁中服分支（2026-12-16）：暴擊、直擊的掛鉤同樣每場清除。
                    PlayerDamageRoll = null;
                    // 繁中服分支（2026-12-15）：首領傷害的四個掛鉤和 PlayerDamageResolver 一樣，每場模擬開始時清除，由需要的副本自行設定。
                    ShieldsAbsorbByAmount = false;
                    StatusApplied = null;
                    PlayerHealResolver = null;
                    PeriodicHealResolver = null;
                    ActionResolved = null;
                    ActionResolving = null;
                    // 繁中服分支（2026-12-19）：本機角色的出手紀錄每場重新開始（時間以這一場的排程器為準）。
                    LocalPlayerActions.Clear();
                    _castsEnabled = true;
                    _mechanicUpdatesEnabled = true;
                    _acceptingEntities = true;
                }
            }
        }

        private Func<System.Numerics.Vector2, bool> _idleAreaFilter;

        /// <summary>
        /// 決定練習者本人的技能對某個目標造成多少傷害（繁中服分支新增）。參數為施放者、技能編號、目標；傳回 null 表示維持原本固定的數值。
        /// 沒有設定時行為與原本相同。每場模擬開始時會清除，由需要的副本自行設定。
        /// </summary>
        internal Func<Character, uint, Character, uint?> PlayerDamageResolver { get; set; }

        /// <summary>
        /// 繁中服分支（2026-12-30）：PlayerDamageResolver 沒有給數值時，練習者打這個目標的傷害要乘上多少（傷害降低、打不動的目標）；0 顯示為無效。
        /// 沒有設定時不變。每場模擬開始時會清除。
        /// </summary>
        internal Func<Character, double> PlayerOutputScale { get; set; }

        /// <summary>
        /// 繁中服分支（2026-12-16，依輸出扣血照自己的屬性）：PlayerDamageResolver 給了數值之後，由副本決定這一下有沒有暴擊、直擊並調整數值。
        /// 參數為施放者、技能編號、目標、PlayerDamageResolver 的數值、傷害效果原本的 Param0（技能本身保證暴擊、直擊時，職業程式已經標了 0x20、0x40）；
        /// 傳回新的數值與 Param0（0x20 暴擊、0x40 直擊，畫面照它顯示）。沒有設定時不變。每場模擬開始時會清除。
        /// </summary>
        internal Func<Character, uint, Character, uint, byte, (uint Amount, byte Flags)> PlayerDamageRoll { get; set; }

        /// <summary>
        /// 練習者本人的傷害結算時的通知（繁中服分支新增）：施放者、技能編號、目標、傷害。只有 PlayerDamageResolver 給了數值的命中才會通知。
        /// 模擬器原本不會扣敵人的血，由接到通知的副本自行處理。
        /// </summary>
        internal Action<Character, uint, Character, uint> PlayerDamageApplied { get; set; }

        /// <summary>
        /// 繁中服分支（2026-12-15）：為 true 時，隊員受傷不再把身上所有護盾整個打破，改由副本照護盾量自行吸收與移除（首領傷害模式用）。
        /// 預設 false，行為與原本相同。只讀副本那一邊的管理器的值；每場模擬開始時清除。
        /// </summary>
        internal bool ShieldsAbsorbByAmount { get; set; }

        /// <summary>
        /// 繁中服分支（2026-12-15）：狀態加上後的通知：目標、狀態編號、來源、是否為受傷就會打破的護盾。首領傷害模式用來登記護盾量。
        /// 兩個管理器加上的狀態都會通知副本那一邊的這個掛鉤，可能在任一邊的排程執行緒上執行。
        /// 通知常常在「加上狀態的那個管理器」的鎖內執行（練習者技能的狀態經 ApplyActionStatus、疊層增減經 AdjustStatusStacks／TryConsumeOwnedStatusStack，
        /// 都是在 lock(_gate) 內呼叫 ApplyStatus）。訂閱者的規則：
        /// <list type="bullet">
        /// <item>只能更新自己的資料，不能在通知裡呼叫任何 SimEntityManager 的方法。</item>
        /// <item>持有自己的鎖（例如護盾帳本的鎖）時，不能呼叫任何 SimEntityManager 的方法；要呼叫 BreakShields，必須先放開自己的鎖。
        /// 否則一邊持有帳本的鎖去等管理器的鎖、另一邊持有管理器的鎖在通知裡等帳本的鎖，會互相等待（死結）。</item>
        /// <item>已經存在的狀態再加上一次（刷新、AdjustStatusStacks、TryConsumeOwnedStatusStack 改疊層）也會再通知一次；
        /// 每次通知都重新登記的話，護盾量會被重設。</item>
        /// </list>
        /// 沒有設定時不影響原本的流程；每場模擬開始時清除。
        /// </summary>
        internal Action<Character, ushort, Character, bool> StatusApplied { get; set; }

        /// <summary>
        /// 繁中服分支（2026-12-15）：決定練習者本人的直接治療（效果類型 0x04）回復多少。參數為施放者、技能編號、實際受治療者、原本的量；
        /// 傳回 null 表示維持原本的量。沒有設定時行為與原本相同；每場模擬開始時清除。
        /// </summary>
        internal Func<Character, uint, Character, uint, uint?> PlayerHealResolver { get; set; }

        /// <summary>
        /// 繁中服分支（2026-12-15）：決定練習者本人的持續回復每一跳回復多少。參數為施放者、目標、狀態編號、原本的量；
        /// 傳回 null 表示維持原本的量。沒有設定時行為與原本相同；每場模擬開始時清除。
        /// </summary>
        internal Func<Character, Character, ushort, uint, uint?> PeriodicHealResolver { get; set; }

        /// <summary>
        /// 繁中服分支：用 ActionDef 出的招結算完時通知（施放者、技能編號、打到的人）。預設 null，每場模擬開始時清除。
        /// </summary>
        internal Action<SimActor, uint, SimActor[]> ActionResolved { get; set; }

        /// <summary>
        /// 繁中服分支：用 ActionDef 出的招播出之前通知（施放者、技能、判定的方向），讓副本先恢復首領的待機姿勢、把施放者轉到判定的方向。預設 null，每場模擬開始時清除。
        /// </summary>
        internal Action<SimActor, ActionDef, float> ActionResolving { get; set; }

        /// <summary>
        /// 模擬隊員空閒走動可以到的範圍（繁中服分支新增）。每場模擬開始時會清除，由需要的場地自行設定。
        /// </summary>
        internal Func<System.Numerics.Vector2, bool> IdleAreaFilter
        {
            get => _idleAreaFilter;
            set
            {
                _idleAreaFilter = value;
                if (_behaviors != null)
                    _behaviors.IdleAreaFilter = value;
            }
        }

        private SafeRoute _hazards;

        /// <summary>繁中服分支（2026-12-28）新增：地上的危險區，模擬隊員走路時會繞開。每場模擬開始時清除，由需要的副本設定。</summary>
        internal SafeRoute Hazards
        {
            get => _hazards;
            set
            {
                _hazards = value;
                if (_behaviors != null)
                    _behaviors.Hazards = value;
            }
        }

        internal void HazardsChanged() => _behaviors?.HazardsChanged();

        /// <summary>繁中服分支（2026-12-31）新增：見 <see cref="SimActorBehaviorController.UptimePaused"/>。只在目前這一輪有效。</summary>
        internal bool UptimePaused
        {
            get => _behaviors?.UptimePaused == true;
            set
            {
                if (_behaviors != null)
                    _behaviors.UptimePaused = value;
            }
        }

        /// <summary>繁中服分支（2026-12-23）新增：見 <see cref="SimActorBehaviorController.PracticePlayer"/>。設定 Scheduler 之後才能設定，每場模擬開始時清除。</summary>
        internal Func<(bool Melee, System.Numerics.Vector2 Pos)?> PracticePlayer
        {
            set => _behaviors.PracticePlayer = value;
        }

        /// <summary>
        /// 繁中服分支（2026-12-23）新增：見 <see cref="SimActorBehaviorController.BeginGather"/>。改版前錄的重播沒有這個行為，不做事。
        /// 不取得本管理器的鎖；呼叫端不要在別的管理器的鎖內呼叫。
        /// </summary>
        internal void BeginGather(object owner, Func<(System.Numerics.Vector2 Pos, double Heading)?> paladin, SimActor paladinActor, double until, double? openAt = null)
        {
            if (PlayerBehavior.UptimePositioning)
                _behaviors?.BeginGather(owner, paladin, paladinActor, until, openAt);
        }

        /// <summary>繁中服分支（2026-12-23）新增：見 <see cref="SimActorBehaviorController.EndGather"/>。</summary>
        internal void EndGather(object owner) => _behaviors?.EndGather(owner);

        /// <summary>繁中服分支（2026-12-23）新增：見 <see cref="SimActorBehaviorController.IsGathering"/>。</summary>
        internal bool IsGathering(object owner) => _behaviors?.IsGathering(owner) == true;

        /// <summary>繁中服分支（2026-12-23）新增：見 <see cref="SimActorBehaviorController.OpenShownWings"/>。</summary>
        internal void OpenShownWings(SimActor actor, object owner) => _behaviors?.OpenShownWings(actor, owner);

        /// <summary>繁中服分支（2026-12-23）新增：見 <see cref="SimActorBehaviorController.CloseShownWings"/>。</summary>
        internal void CloseShownWings(SimActor actor, object owner) => _behaviors?.CloseShownWings(actor, owner);

        public SimEntityManager(EntitySpawner spawner, Action<Exception> onCleanupError = null)
        {
            _spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));
            _onCleanupError = onCleanupError;
        }

        /// <summary>為 true 時退回練習者本人的所有技能請求（繁中服分支新增，示範模式用）。每場模擬開始時清除。</summary>
        internal volatile bool PlayerActionsBlocked;

        /// <summary>
        /// 繁中服分支（2026-12-19）新增（絕 亞歷山大殲滅戰 P4 靜止命令：〔攻略〕判定那一刻用技能或普攻也算動）：本機角色最近的出手紀錄。
        /// 只有副本那一邊的管理器（SimActionService.EncounterEntities）會被寫入，時間是這個管理器的排程器的會話絕對秒數；
        /// 每場模擬開始（設定 Scheduler）時清除。預設透過 SimScene.LocalPlayerActedBetween 查詢。
        /// </summary>
        internal LocalPlayerActionLog LocalPlayerActions { get; } = new LocalPlayerActionLog();

        // 繁中服分支新增（示範模式）：遊戲的小隊列表必須包含本人，替身在列表與仇恨顯示上由本人那一格代表。
        private SimActor _listStandIn;
        private SimActor _listSelf;
        /// <summary>繁中服分支：替身身上的減益是否同步顯示在本人那一格（登天鬥四層開啟）。每場模擬開始時清除。</summary>
        internal bool MirrorStandInDebuffs;

        internal void SetPartyListProxy(SimActor standIn, SimActor self)
        {
            lock (_gate)
            {
                _listStandIn = standIn;
                _listSelf = self;
            }
        }

        /// <summary>送給遊戲小隊列表的名單：示範模式下把替身換成本人，其餘情況就是 Party。</summary>
        private IReadOnlyList<SimActor> PartyForList()
            => _listStandIn == null ? (IReadOnlyList<SimActor>)Party : Party.Select(actor => actor == _listStandIn ? _listSelf : actor).ToArray();

        internal void ShowParty(SimPartyService service)
        {
            if (service == null)
                throw new ArgumentNullException(nameof(service));

            lock (_gate)
            {
                EnsureAcceptingEntities();

                if (_partyService != null && !ReferenceEquals(_partyService, service) && _partyService.IsOwnedBy(this))
                    throw new InvalidOperationException("本會話已借用另一個小佇列表，必須先恢復。");

                _partyService = service;
                service.Show(this, PartyForList());
                CombatLog?.Party(Party);
            }
        }

        internal void SetPartyEnmity(SimActor target, params int[] enmity)
            => SetPartyEnmity(target, true, enmity);

        /// <summary>目前由本輪模擬管理的所有角色（小隊、輔助施法者、首領與機制實體）。繁中服分支新增，供整場串接在換階段時清場。</summary>
        internal SimActor[] SnapshotActors()
        {
            lock (_gate)
                return _actors.Values.ToArray();
        }

        internal void SetSecondaryBossEnmity(SimActor target)
        {
            lock (_gate)
            {
                if (Party.Count < 2)
                    throw new InvalidOperationException("設定第二名 Boss 的仇恨前需要準備模擬小隊。");

                var percentages = DefaultPartyEnmity.Take(Party.Count).ToArray();
                // 双 Boss 的第二张表由 ST 担任一仇。
                percentages[0] = DefaultPartyEnmity[1];
                percentages[1] = DefaultPartyEnmity[0];
                SetPartyEnmity(target, false, percentages);
            }
        }

        internal void SetPartyEnmity(SimActor target, bool alsoSetCombatTarget, params int[] enmity)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            lock (_gate)
            {
                EnsureAcceptingEntities();

                var partyShown = _partyService?.IsOwnedBy(this) == true;
                var solo = Party.Count == 1 && Party[0]?.IsActive == true && Party[0].Entity.Identity.Slot == 0;
                if (!target.IsActive || (!partyShown && !solo))
                    throw new InvalidOperationException("請先準備模擬小隊或單人練習者，並指定有效目標。");

                if (enmity?.Length != Party.Count || enmity.Any(value => value < 0 || value > 100))
                    throw new ArgumentException("仇恨值需與小隊一一對應，範圍為 0-100。", nameof(enmity));

                RegisterPartyEnmity(target, enmity);
                if (alsoSetCombatTarget)
                    SetCombatTarget(target);
            }
        }

        private void RegisterPartyEnmity(SimActor target, int[] percentages)
        {
            var scores = Party.Select((actor, index) => new { Actor = actor, Score = (float)percentages[index] })
                .ToDictionary(entry => entry.Actor, entry => entry.Score);
            PublishPartyEnmity(target, scores, percentages);
        }

        private void PublishPartyEnmity(SimActor target, Dictionary<SimActor, float> scores, int[] percentages)
        {
            var partyShown = _partyService?.IsOwnedBy(this) == true;
            if (partyShown)
                _partyService.SetEnmity(this, target.Id, PartyForList(), percentages);

            var entry = _enemyEntries.Find(item => item.Actor == target);
            var self = Party.FindIndex(actor => actor.Entity.Identity.Slot == 0);
            if (entry != null && self >= 0)
                entry.Enmity = (byte)percentages[self];
            _partyEnmity[target] = scores;
            _behaviors.SetBossEnmity(target, OrderedPartyEnmity(scores).ToArray());
            if (partyShown)
                SchedulePartyEnmity();
        }

        private IEnumerable<SimActor> OrderedPartyEnmity(Dictionary<SimActor, float> scores)
            => Party.Where(actor => actor.IsActive && scores.TryGetValue(actor, out var value) && value > 0)
                .OrderByDescending(actor => scores[actor]);

        internal SimActor[] GetPartyEnmityOrder(SimActor target)
        {
            lock (_gate)
                return _partyEnmity.TryGetValue(target, out var scores)
                    ? OrderedPartyEnmity(scores).Where(actor => actor.Entity.Hp != 0).ToArray()
                    : Array.Empty<SimActor>();
        }

        /// <summary>
        /// 繁中服分支新增（2026-12-14）：這個首領是否已經有仇恨表（含 <see cref="SetCombatTarget"/> 自動登記的預設表）。
        /// 供 U7a 同一首領期間「仇恨接續」判斷，不要在已有表時又重設。
        /// </summary>
        internal bool HasPartyEnmity(SimActor target)
        {
            if (target == null)
                return false;
            lock (_gate)
                return _partyEnmity.ContainsKey(target);
        }

        /// <summary>设置假玩家的共同战斗目标；只允许本会话拥有的网络战斗 NPC，空值表示离开战斗。</summary>
        public void SetCombatTarget(SimActor target) => SetCombatTarget(null, target);

        internal void SetCombatTarget(int? slot, SimActor target)
        {
            lock (_gate)
            {
                EnsureAcceptingEntities();

                var member = slot.HasValue ? Party[slot.Value] : null;
                if (slot.HasValue && member.BehaviorController == null)
                    return;

                if (target != null && (!target.IsActive || !_owned.Contains(target.Entity) ||
                    target.Entity.ObjectKind != Simulant.Game.FFCS.Client.Game.Object.ObjectKind.BattleNpc ||
                    target.Entity.Identity.Slot < 2 || target.Entity.Identity.Slot >= 200 || (target.Entity.Identity.Slot & 1) != 0))
                    throw new ArgumentException("戰鬥目標必須是本會話擁有的有效網路戰鬥 NPC。", nameof(target));

                if (target != null && Party.Count > 1 && _partyService?.IsOwnedBy(this) == true && !_partyEnmity.ContainsKey(target))
                    RegisterPartyEnmity(target, DefaultPartyEnmity.Take(Party.Count).ToArray());
                // 繁中服分支（2026-12-13）：診斷用。使用者回報開打前假隊友就先打首領；假隊員只打可選中的目標，
                // 記下設定當時目標能不能選中，之後再發生時可以從日誌對到是哪一步。
                var who = slot.HasValue ? $"位子 {slot.Value} 的假隊員" : "假隊員的共同";
                Simulant.Core.PluginHost.Instance?.LogVerbose(target == null
                    ? $"[戰鬥目標] 清除{who}攻擊目標。"
                    : $"[戰鬥目標] {who}攻擊目標設為 {target.Id:X8}（目前{(target.Entity.IsTargetable ? "可以" : "不可")}選中）。");
                _behaviors.SetTarget(target, member);
                if (_behaviors.InCombat)
                    QueueLimitBreakCharge();
                else
                    StopLimitBreakCharge();
            }
        }

        /// <summary>
        /// 繁中服分支新增（2026-12-12）：指定某位假隊員自己的攻擊目標（例如各組打自己那一區的小怪），null 改回共同目標。
        /// 條件同共同戰鬥目標；只在已有共同目標（入戰）時生效。
        /// keepPosition 為 true 時只換攻擊與面向的目標，站位仍以共同目標計算（2026-12-25，絕 亞歷山大殲滅戰 P2 轉火）。
        /// </summary>
        internal void SetActorTarget(SimActor actor, SimActor target, bool keepPosition = false)
        {
            lock (_gate)
            {
                EnsureAcceptingEntities();
                if (target != null && (!target.IsActive || !_owned.Contains(target.Entity) ||
                    target.Entity.ObjectKind != Simulant.Game.FFCS.Client.Game.Object.ObjectKind.BattleNpc ||
                    target.Entity.Identity.Slot < 2 || target.Entity.Identity.Slot >= 200 || (target.Entity.Identity.Slot & 1) != 0))
                    throw new ArgumentException("攻擊目標必須是本會話擁有的有效網路戰鬥 NPC。", nameof(target));
                if (target != null && Party.Count > 1 && _partyService?.IsOwnedBy(this) == true && !_partyEnmity.ContainsKey(target))
                    RegisterPartyEnmity(target, DefaultPartyEnmity.Take(Party.Count).ToArray());
                _behaviors.SetActorTarget(actor, target, keepPosition);
            }
        }

        /// <summary>结束自动攻击和首领追仇，保留场上的实体与已排定的演出。</summary>
        internal void EndCombat()
        {
            StopMechanicUpdates();
            SetCombatTarget(null);
            _behaviors.StopEnmityFollow();
            // 繁中服分支（2026-12-23）：戰鬥結束，不再為翅膀集合。
            _behaviors.EndAllGathers();
        }

        /// <summary>手动开怪时，开场敌人等倒计时归零后再进战并按原有规则加入敌对列表。</summary>
        internal void DeferEnemyCombat() => _enemiesAwaitingCombat = new List<SimActor>();

        /// <summary>繁中服分支：本輪有開場倒數，等開怪的節點才進戰。</summary>
        internal bool CombatWaitsForPull { get; set; }

        /// <param name="startEncounter">繁中服分支：是否開始 ACT 的戰鬥紀錄；重播時為 false。</param>
        internal void EnterCombat(Character player, bool startEncounter = true)
        {
            // 繁中服分支：串接的流程可能有多個入口，同一輪只進戰一次。
            if (_combatPlayerToRestore != null)
                return;

            _combatPlayerToRestore = player;
            player.ActorControl(ActorControlCategory.SetBattle, 1);
            if (_enemiesAwaitingCombat != null)
            {
                foreach (var enemy in _enemiesAwaitingCombat)
                    enemy.ActorControl(ActorControlCategory.SetBattle, 1);
                _enemiesAwaitingCombat = null;
            }

            // OverlayPlugin 分别读取 ACT 与游戏的战斗状态，状态变化时自行写入 0x104。
            if (!startEncounter)
                return;
            _encounterStarted = true;
            ActGlobals.oFormActMain.SetEncounter(DateTime.Now, ActGlobals.charName, ActGlobals.charName);
        }

        private bool _encounterStarted;

        /// <summary>脱战失败时保留恢复责任，允许收尾演出继续，清场时再重试。</summary>
        internal bool TryRestoreCombat()
        {
            if (_combatPlayerToRestore == null)
                return true;

            return TryCleanup(() =>
            {
                if (_combatPlayerToRestore.IsAlive)
                    _combatPlayerToRestore.ActorControl(ActorControlCategory.SetBattle, 0);
                if (_encounterStarted)
                    ActGlobals.oFormActMain.EndCombat(false);
                _encounterStarted = false;
                _combatPlayerToRestore = null;
            });
        }

        private void SchedulePartyEnmity()
        {
            if (_partyEnmityPoll != null)
                return;

            _partyEnmityPoll = _scheduler.ScheduleAfter(0.25, RefreshPartyEnmity, "檢查模擬目標的仇恨顯示");
        }

        private void RefreshPartyEnmity()
        {
            lock (_gate)
            {
                _partyEnmityPoll = null;
                if (!_acceptingEntities || _isClearing || _partyService?.IsOwnedBy(this) != true)
                    return;

                _partyService.RefreshEnmity(this);
                SchedulePartyEnmity();
            }
        }

        /// <summary>设置本会话生成的敌人是否入列。目标可选中状态仍由原生实体控制。</summary>
        public void SetEnemyListVisibility(SimActor actor, bool visible)
        {
            lock (_gate)
            {
                EnsureAcceptingEntities();
                var entry = _enemyEntries.Find(item => item.Actor == actor);
                if (entry != null)
                    entry.Visible = visible;
            }
        }

        private void RegisterEnemy(SimActor actor, bool? visible = null)
        {
            if (EnemyList == null)
                return;

            _enemyEntries.Add(new EnemyListEntry { Actor = actor, Visible = visible });
            ScheduleEnemyList();
        }

        private void ScheduleEnemyList()
        {
            if (_enemyListPoll != null || (_enemyEntries.Count == 0 && !EnemyList.HasPendingCleanup))
                return;

            _enemyListPoll = _scheduler.ScheduleAfter(0.25, RefreshEnemyList, "同步模擬敵對列表");
        }

        private void RefreshEnemyList()
        {
            lock (_gate)
            {
                _enemyListPoll = null;
                if (!_acceptingEntities || _isClearing)
                    return;

                var self = _actors.Values.FirstOrDefault(actor => actor.Entity.Identity.Slot == 0 && actor.IsActive);
                if (self != null)
                {
                    var enemies = new List<(uint EntityId, byte Enmity)>();
                    foreach (var entry in _enemyEntries)
                    {
                        var actor = entry.Actor;
                        if (_enemiesAwaitingCombat != null || !actor.IsActive || actor.Entity.Hp == 0)
                            continue;

                        // 原生 HUD 独立判断可选中状态与行的亮度。辅助施法者的读条也不会使其入列。
                        if (entry.Visible == false || (entry.Visible == null && !actor.Entity.IsTargetable))
                            continue;

                        entry.Visible = true;
                        enemies.Add((actor.Id, entry.Enmity));
                    }

                    EnemyList.Refresh(self.Id, enemies);
                }

                ScheduleEnemyList();
            }
        }

        public SimActor SpawnPlayer(Job job)
        {
            lock (_gate)
            {
                EnsureAcceptingEntities();
                return Own(_spawner.SpawnPlayer(job));
            }
        }

        public SimActor SpawnBNpc(uint baseId, uint nameId = 0, byte level = 0)
            => SpawnBNpc(new CharacterSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                Level = level
            });

        public SimActor SpawnBNpc(CharacterSpawnSpec spec)
        {
            lock (_gate)
            {
                EnsureAcceptingEntities();
                var actor = Own(_spawner.SpawnBNpc(spec));
                actor.BNpcNameId = spec.BNpcNameId;
                RegisterEnemy(actor);
                return actor;
            }
        }

        private SimActor Own(Character entity)
        {
            lock (_gate)
            {
                _owned.Add(entity);
                var actor = Attach(entity);
                var slot = entity.Identity.Slot;

                if (slot >= 2 && slot < 200 && (slot & 1) == 0)
                {
                    if (entity.ObjectKind == Simulant.Game.FFCS.Client.Game.Object.ObjectKind.Pc)
                        _behaviors.Add(actor, PlayerBehavior);
                    else if (entity.ObjectKind == Simulant.Game.FFCS.Client.Game.Object.ObjectKind.BattleNpc)
                        actor.BossBehaviorController = _behaviors;
                }

                return actor;
            }
        }

        public EventObject SpawnEObj(ushort index, uint baseId, Vector3 pos, float heading = 0)
            => SpawnEObj(new EventObjectSpawnSpec
            {
                Index = checked((byte)index),
                BaseId = baseId,
                Pos = pos,
                Heading = heading
            });

        public EventObject SpawnEObj(EventObjectSpawnSpec spec)
        {
            lock (_gate)
            {
                EnsureAcceptingEntities();
                var entity = _spawner.SpawnEObj(spec, DirectorId);
                _owned.Add(entity);
                return entity;
            }
        }

        /// <summary>按实体编号查找当前会话仍有效的角色，包括小队外的角色。</summary>
        internal SimActor FindActor(uint id)
        {
            lock (_gate)
                return _actors.Values.FirstOrDefault(actor => actor.Id == id && actor.IsActive);
        }

        internal SimActor FindActor(Character entity)
        {
            lock (_gate)
                return _actors.TryGetValue(entity.Identity, out var actor) ? actor : null;
        }

        public SimActor Attach(Character entity)
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            if (!entity.IsAlive)
                throw new InvalidOperationException("不能關聯已經失效的實體。");

            lock (_gate)
            {
                EnsureAcceptingEntities();

                if (_actors.TryGetValue(entity.Identity, out var actor) && actor.IsActive)
                    return actor;

                actor = new SimActor(entity, this, _movement)
                {
                    CombatLog = CombatLog,
                    FindLogActor = FindLogActor
                };
                _actors[entity.Identity] = actor;
                if (entity.Identity.Slot == 0 && SelfJudgementAdvance > 0)
                    actor.StartJudgementSampling(_scheduler, SelfJudgementAdvance);
                return actor;
            }
        }

        // 整场停止后，待执行或重试的清理回调仍可能用到实体。失败缓冲期间按原时间轴退场。
        private bool CheckBlocksEntityRelease => !_acceptingEntities && !_isClearing && _checks.Any(check => check.HasCleanup);

        public void Detach(SimActor actor)
        {
            if (actor == null)
                return;

            lock (_gate)
            {
                if (!_actors.TryGetValue(actor.Entity.Identity, out var current) || !ReferenceEquals(current, actor))
                    return;

                if (CheckBlocksEntityRelease)
                    throw new InvalidOperationException("仍有判定尚未清理，不能提前解除角色關聯，請重試停止模擬。");

                foreach (var line in Tethers.Where(line => line.Source == actor || line.Target == actor).ToArray())
                    line.Cancel();
                ClearStatuses(actor.Entity);
                RestoreNames(actor.Entity);
                _partyService?.RemoveMember(this, actor.Id);

                try
                {
                    actor.Dispose();
                }
                finally
                {
                    _actors.Remove(actor.Entity.Identity);
                    _enemyEntries.RemoveAll(entry => entry.Actor == actor);
                    _enemiesAwaitingCombat?.Remove(actor);
                    _partyEnmity.Remove(actor);
                    foreach (var scores in _partyEnmity.Values)
                        scores.Remove(actor);
                    if (Party.Remove(actor) && _partyService?.IsOwnedBy(this) == true)
                        CombatLog?.Party(Party);
                }
            }
        }

        public void Delete(SimActor actor)
        {
            if (actor == null)
                return;

            Delete(actor.Entity);
        }

        public void Delete(EntityBase entity)
        {
            if (entity == null)
                return;

            lock (_gate)
            {
                // 延迟回收可能发生在 Clear 之后；不再拥有就不接触原生对象。
                if (!_owned.Contains(entity))
                    return;

                if (CheckBlocksEntityRelease)
                    throw new InvalidOperationException("仍有判定尚未清理，不能提前回收實體，請重試停止模擬。");

                ClearPlayerPet(entity.Identity);
                ClearStatuses(entity);
                RestoreNames(entity);
                // 列表移除失败时保留实体，避免界面仍引用已回收的队员。
                _partyService?.RemoveMember(this, entity.Id);

                try
                {
                    if (_actors.TryGetValue(entity.Identity, out var actor))
                        Detach(actor);
                }
                finally
                {
                    _spawner.Delete(entity);
                    _owned.Remove(entity);
                }
            }
        }

        public void Clear()
        {
            SimActor[] actors;
            EntityBase[] owned;
            PendingNetworkSpawn[] networkSpawns;
            SimMovementController movement;

            lock (_gate)
            {
                // 回调或日志可能重入清理；由正在执行的这一轮继续持有回收责任。
                if (_isClearing)
                    return;

                if (_checks.Any(check => check.IsCleaning))
                    throw new InvalidOperationException("不能在判定清理回撥中再次清理整個會話；請在回撥返回後停止。");

                networkSpawns = _networkSpawns.ToArray();
                actors = _actors.Values.ToArray();
                owned = _owned.ToArray();
                movement = _movement;
                _isClearing = true;
                _acceptingEntities = false;
                StartAfterCountdown = null;
                CombatWaitsForPull = false;
                _enemiesAwaitingCombat = null;
                _castsEnabled = false;
                StopMechanicUpdates();
                _partyEnmityPoll?.Cancel();
                _partyEnmityPoll = null;
                _enemyListPoll?.Cancel();
                _enemyListPoll = null;
                _networkGeneration++;
                _networkPoll?.Cancel();
                _networkPoll = null;

                foreach (var pending in networkSpawns)
                {
                    pending.OnReady = null;

                    // 已就绪实体的回收责任已经转入 _owned。
                    if (pending.Actor != null)
                        _networkSpawns.Remove(pending);
                }
            }

            try
            {
                TryCleanup(ClearMovementLocks);
                var limitBreakCleared = TryCleanup(ClearLimitBreakGauge);
                var groundEffectsCleared = ClearGroundEffects();
                var playerPetCleared = TryCleanup(() => ClearPlayerPet());
                if (!limitBreakCleared || !groundEffectsCleared || !playerPetCleared)
                    return;
                _behaviors?.Dispose();

                foreach (var pending in networkSpawns)
                    if (pending.Actor == null && TryCleanup(() => _spawner.CancelNetworkCharacter(pending.Request)))
                        lock (_gate)
                            _networkSpawns.Remove(pending);

                // 判定清理时仍可能读取小队和角色，失败时保留整批资源供下一次停止重试。
                if (!TryCleanup(ClearChecks))
                {
                    foreach (var actor in actors)
                    {
                        TryCleanup(actor.StopCasting);
                        TryCleanup(actor.StopMoving);
                    }

                    return;
                }

                foreach (var line in Tethers.ToArray())
                    TryCleanup(line.Cancel);
                if (Tethers.Count != 0)
                    return;

                lock (_gate)
                {
                    _actors.Clear();
                    Party.Clear();
                    _enemyEntries.Clear();
                    _partyEnmity.Clear();
                }

                // 先停止所有参与者的行为，再回收本会话生成的实体。借用玩家只解除关联。
                foreach (var actor in actors)
                    TryCleanup(actor.Dispose);

                TryCleanup(() => ClearStatuses());
                TryCleanup(() => RestoreNames());
                var partyRestored = _partyService == null || TryCleanup(() => _partyService.Restore(this));
                var combatRestored = TryRestoreCombat();
                var enemyListRestored = EnemyList == null || TryCleanup(EnemyList.Restore);

                if (partyRestored && combatRestored && enemyListRestored)
                    foreach (var entity in owned)
                    {
                        lock (_gate)
                            if (HasStatusDependency(entity) || _names.Any(name => name.Actor.Identity == entity.Identity))
                                continue;

                        if (TryCleanup(() => _spawner.Delete(entity)))
                            lock (_gate)
                                _owned.Remove(entity);
                    }

                if (movement != null)
                    TryCleanup(movement.Dispose);

                // 仅接管共享生成器中从未交付的失败分配，不触及其他会话已拥有的实体。
                TryCleanup(_spawner.RetryFailedCreations);
            }
            finally
            {
                lock (_gate)
                    _isClearing = false;
            }
        }

        private bool TryCleanup(Action cleanup)
        {
            try
            {
                cleanup();
                return true;
            }
            catch (Exception ex)
            {
                try
                {
                    _onCleanupError?.Invoke(ex);
                }
                catch
                { /* 日志失败也不能中断其余资源的清理。 */
                }

                return false;
            }
        }

        private void EnsureAcceptingEntities()
        {
            if (!_acceptingEntities)
                throw new InvalidOperationException("尚未開始模擬，或模擬已停止。");
        }
    }
}
