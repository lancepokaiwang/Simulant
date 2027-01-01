using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation
{
    /// <summary>一轮模拟的场景。通过本轮实体管理器准备小队和访问场地，所有预设读取同一份队员名单。</summary>
    public partial class SimScene
    {
        /// <summary>提供本机场地、小队和实体服务。</summary>
        protected readonly PluginHost _host;
        /// <summary>持有本轮生成及借用的实体并执行会话清理。</summary>
        internal SimEntityManager EntityManager { get; }

        /// <summary>按职能顺序排列的本轮小队，网络队员全部就绪后一次填入。</summary>
        internal List<SimActor> Party => EntityManager.Party;

        /// <summary>锁定当前小队站位，供同一批判定共用。</summary>
        internal PartySnapshot Snapshot() => PartySnapshot.Capture(Party);

        /// <summary>本機角色。一般情況下也是小隊名單裡自己的那一位；示範模式下不在名單裡（繁中服分支新增）。準備小隊後才有值。</summary>
        internal SimActor LocalPlayer { get; private set; }
        /// <summary>示範模式下代替本人站位的替身；不是示範模式時為 null（繁中服分支新增）。</summary>
        internal SimActor StandIn { get; private set; }
        internal const string StandInPrefix = "示範";
        /// <summary>這一輪替身名字開頭實際用的字（示範或重播；繁中服分支新增）。</summary>
        internal string StandInLabel { get; private set; } = StandInPrefix;
        /// <summary>替身名字裡「示範」後面的部分（職能加職業簡稱）。</summary>
        internal string StandInBaseName { get; private set; }
        /// <summary>
        /// 繁中服分支（2026-12-13）：替身頭上的示範標記是在哪一個世界序號標上的；-1 表示沒有標。
        /// 放在場景上，讓串接的子段落（例如時間結晶）清掉自己的標記後也能放回替身的標記。
        /// </summary>
        internal int StandInMarkWorld { get; set; } = -1;

        // 所有演出助手统一使用「木人」的名字，避免空名实体被解析插件忽略。
        private static readonly EntityDef DummyDef = new EntityDef(9020, 541, 100)
        {
            Targetable = false,
            EnemyListVisibility = false
        };

        private SimActor[] _dummies = Array.Empty<SimActor>();
        private int _nextDummy;

        internal SimActor MT => Party[0];
        internal SimActor ST => Party[1];

        internal SimScene(PluginHost host, SimEntityManager entities)
        {
            _host = host;
            EntityManager = entities;
        }

        /// <summary>单人练习借用本机角色作为唯一队员。</summary>
        internal SimActor PrepareSoloParty()
        {
            var player = EntityManager.Attach(_host.EntityProvider.GetMyself());
            LocalPlayer = player;
            Party.Add(player);
            return player;
        }

        /// <summary>统一设置全队假玩家的战斗目标，覆盖之前的单人设置。传 null 清空。</summary>
        internal void SetCombatTarget(SimActor target) => EntityManager.SetCombatTarget(target);

        /// <summary>
        /// 繁中服分支（2026-12-19）新增（絕 亞歷山大殲滅戰 P4 靜止命令：〔攻略〕判定那一刻用技能或普攻也算動）：
        /// 練習者本人在 [from, to]（會話絕對秒數，和排程器、時間軸相同，含端點）之間有沒有出手。
        /// 算出手的有：被接受的技能與一般動作（瞬發、外掛自己結算的、沒有模擬效果的、極限技）、讀條期間（開始到讀完或取消）、普攻命中。
        /// 被退回的請求（例如被定身時）和送出後客戶端從來沒有真的開始讀的讀條不算。
        /// 三種情況：
        /// 一般練習記本機角色的出手。
        /// 示範模式（IsDemo）本人只旁觀，替身就位、開始旁觀之後什麼都不記（連一般動作和普攻也不記）；練習者那一格是替身（模擬隊員），
        /// 要用模擬隊員的規則判定（例如 SimActor.HoldStill 讓它不出手）。
        /// 繁中服分支（2026-12-19）審查第二輪更正：替身就位（AnnounceDemo 設定 PlayerActionsBlocked）之前的準備階段，示範模式仍會記本人的動作，
        /// 所以示範模式下不要用這個 API（見下面的 !IsSimulated(Self) 規則），不能當成「一律傳回 false」。
        /// 重播（IsReplay）時旁觀者本人的動作從頭到尾都不記，改由重播驅動把紀錄裡練習者的出手（重播檔的 LA 行）照當時的時間寫進來，
        /// 所以查到的出手和當時相同（時間誤差在重播排程的精度內；從段落開始時，零點前開始、零點時還沒結束的讀條也會寫回）；
        /// 示範模式的紀錄不取 LA 行，加入這個功能以前的舊紀錄也沒有（當時也沒有這種判定），一律傳回 false。
        /// 因此預設判定練習者那一格時，用 !IsSimulated(Self) 決定用這個 API（一般練習與一般紀錄的重播），IsSimulated(Self) 時用模擬隊員的規則。
        /// 延遲補償：本機角色的判定位置會往回取延遲秒數；要和判定位置對齊時，from、to 都減去 EntityManager.SelfJudgementAdvance
        /// （重播時是紀錄的延遲，和當時相同；不要用替身的 SimActor.JudgementAdvance，重播時替身沒有延遲）。
        /// </summary>
        internal bool LocalPlayerActedBetween(double from, double to) => EntityManager.LocalPlayerActions.ActedBetween(from, to);

        /// <summary>繁中服分支（2026-12-19）新增：和 [from, to] 重疊的本機角色出手紀錄（依開始時間排序），寫日誌用。見 <see cref="LocalPlayerActedBetween"/>。</summary>
        internal LocalPlayerActionRecord[] LocalPlayerActionsBetween(double from, double to) => EntityManager.LocalPlayerActions.Between(from, to);

        /// <summary>只设置该队伍槽位的假玩家目标，传 null 清空。本机角色自行选择目标。</summary>
        internal void SetCombatTarget(int slot, SimActor target) => EntityManager.SetCombatTarget(slot, target);

        /// <summary>取消首领和所有木人的读条及待执行的自动结算，再播放死亡演出并清除攻击目标。</summary>
        internal void DefeatBoss(SimActor boss, uint deathAnimation = 0, bool resetTimeline = false)
        {
            boss.StopCasting();
            foreach (var dummy in _dummies)
                dummy.StopCasting();

            boss.Entity.SetNetworkVitals(0);
            if (resetTimeline)
                boss.ActorControl(ActorControlCategory.ResetActionTimeline);
            boss.ActorControl(ActorControlCategory.DeathAnimation, deathAnimation);
            boss.ActorControl(ActorControlCategory.SetCharacterMode, 2);
            boss.SetTargetable(false);
            SetCombatTarget(null);
        }

        internal void StartEnemyListLettersAt(char letter) => EntityManager.EnemyList?.StartLettersAt(letter);

        internal EventObject SpawnEObj(EventObjectSpawnSpec spec) => EntityManager.SpawnEObj(spec);
        internal EventObject SpawnEObj(ushort index, uint baseId, Vector3 pos, float heading = 0)
            => EntityManager.SpawnEObj(index, baseId, pos, heading);

        internal void RemoveEObj(EventObject entity) => EntityManager.Delete(entity);

        /// <summary>先播放场地物件的退场状态，按实际显示时间回收。</summary>
        internal void RemoveEObj(EventObject entity, byte exitState, double duration, string name)
        {
            entity.SetEventState(exitState);
            EntityManager.Scheduler.ScheduleAfter(duration, () => RemoveEObj(entity), name);
        }

        internal void PlayEObjAnimation(EventObject entity, ushort sharedTimelineState, ushort bitMask)
        {
            const ActorControlCategory category = ActorControlCategory.EObjAnimation;
            entity.ActorControl(category, sharedTimelineState, bitMask);
            EntityManager.CombatLog?.ActorControl(entity.Id, category, sharedTimelineState, bitMask, 0, 0);
        }

        private readonly Dictionary<MarkerType, uint> _markers = new Dictionary<MarkerType, uint>();

        internal void Mark(MarkerType marker, SimActor target) => SetMarker(marker, target.Id);
        internal void ClearMark(MarkerType marker) => SetMarker(marker, SimCombatLog.NoTarget);

        /// <summary>一批头标在请求后约 0.25 秒开始显示，之后每隔 50 毫秒标一人，八人首尾相隔约 0.35 秒。</summary>
        internal void MarkParty(params (SimActor Target, MarkerType Marker)[] marks)
        {
            if (marks.Length == 0)
                return;

            var scheduler = EntityManager.Scheduler;
            var index = 0;
            scheduler.ScheduleAfter(0.25, MarkNext, "小隊頭標");

            void MarkNext()
            {
                var (target, marker) = marks[index++];
                Mark(marker, target);
                // 从实际写入时刻起算，避免调度稍晚时把多枚头标一次补齐。
                if (index < marks.Length)
                    scheduler.ScheduleAfter(0.05, MarkNext, "小隊頭標");
            }
        }

        /// <summary>按给定头标顺序读取客户端的实际队员下标。缺标、重复或标在队外时不采用这组分工。</summary>
        internal int[] ReadPartyMarkers(MarkerType[] markers)
        {
            var targets = GameMarkers.ReadTargetMarkers();
            var slots = new int[markers.Length];
            for (var i = 0; i < markers.Length; i++)
            {
                var id = targets[(int)markers[i]];
                var slot = Party.FindIndex(actor => actor.Id == id);
                if (slot < 0 || Array.IndexOf(slots, slot, 0, i) >= 0)
                    return null;
                slots[i] = slot;
            }
            return slots;
        }

        private void SetMarker(MarkerType marker, uint entityId)
        {
            var source = _host.EntityProvider.GetMyself();
            GameMarkers.Mark(marker, entityId, source?.Id ?? MarkingController.NoTarget);
            if (_markers.TryGetValue(marker, out var previous) && previous != entityId)
                EntityManager.CombatLog?.Mark(false, (int)marker, source, previous, EntityManager.FindLogActor(previous));

            if (entityId == SimCombatLog.NoTarget)
                _markers.Remove(marker);
            else if (previous != entityId)
            {
                _markers[marker] = entityId;
                EntityManager.CombatLog?.Mark(true, (int)marker, source, entityId, EntityManager.FindLogActor(entityId));
            }
        }

        /// <summary>
        /// 按通关顺序记录副本胜利和两次启用投票的命令，不触发游戏内通关演出。
        /// ACT 日志: Director 0x21，子命令依次为 0x40000003、0x40000007、0x40000007。
        /// 客户端不会因此生成聊天日志。
        /// </summary>
        internal void LogDutyComplete()
        {
            EntityManager.LogDirector(DirectorCommand.DutyVictory);
            EntityManager.LogDirector(DirectorCommand.EnableVote);
            EntityManager.LogDirector(DirectorCommand.EnableVote, 1);
        }

        /// <summary>
        /// 按 LogMessage 的 DisplayFlags 显示当前副本的无参数系统提示。
        /// ACT 日志: SystemLogMessage 0x29。
        /// 客户端按提示类型自动生成聊天日志，绝伊甸的时间压缩和魔盒提示均为 ChatLog 00:0839。
        /// </summary>
        internal void SystemLogMessage(uint messageId)
        {
            var directorId = EntityManager.DirectorId;
            PacketDispatcher.HandleSystemLogMessagePacket(directorId, messageId);
            EntityManager.CombatLog?.SystemLogMessage(directorId, messageId);
        }

        /// <summary>繁中服分支新增：這次模擬裡每個場地效果最後停在哪個狀態。首領提早倒下時靠它找出還開著的塔圈與預兆。</summary>
        internal readonly System.Collections.Concurrent.ConcurrentDictionary<uint, ushort> MapEffectStates = new System.Collections.Concurrent.ConcurrentDictionary<uint, ushort>();

        /// <summary>提交当前模拟的场地动画。保存掩码未指定时取播放掩码右移一位，最小为 1。</summary>
        internal void PlayMapEffect(uint slot, ushort playTimelineMask, ushort? saveTimelineMask = null)
        {
            var directorId = EntityManager.DirectorId;
            var saveMask = saveTimelineMask ?? (ushort)Math.Max(1, playTimelineMask >> 1);
            _host.EnvironmentService.PlayMapEffect(directorId, slot, playTimelineMask, saveMask);
            MapEffectStates[slot] = saveMask;

            EntityManager.CombatLog?.MapEffect(directorId, slot, saveMask, playTimelineMask);
        }

        /// <summary>开场生成敌人，网络角色就绪后返回。</summary>
        internal SimActor SpawnEnemy(EntityDef definition, Vector2 position, float heading, bool? targetable = null)
            => EntityManager.PrepareNpc(definition.At(position, heading, targetable: targetable));

        internal void SpawnHelpers(int count)
        {
            _dummies = EntityManager.PrepareNpcs(Enumerable.Range(0, count).Select(_ => DummyDef.At(Vector3.Zero)).ToArray());
            // 繁中服分支（讀條後的停頓）：輔助施法者看不到，讀條條結束照原作者的做法立刻收掉（連同預兆）。
            foreach (var dummy in _dummies)
                dummy.HoldsCastPose = false;
        }

        /// <summary>繁中服分支（模擬重播）：看不到的輔助施法者，記錄軌跡時要排除。</summary>
        internal IEnumerable<SimActor> HiddenCasters => _dummies.Concat(Helpers ?? Array.Empty<SimActor>());

        /// <summary>为当前动作按顺序轮换木人，后续节点执行时重新取用。</summary>
        internal SimActor NextDummy(Vector2 position, float heading = 0)
            => NextDummy(new Vector3(position, 0), heading);

        /// <summary>按给定高度和朝向放置本次演出的木人。</summary>
        internal SimActor NextDummy(Vector3 position, float heading = 0)
        {
            var actor = _dummies[_nextDummy];
            _nextDummy = (_nextDummy + 1) % _dummies.Length;
            actor.ActorSetPos(position, heading);
            return actor;
        }

        /// <summary>调度一次判定。同刻按入队顺序逐项结算并施加效果。</summary>
        internal void Run(SimCheck check) => EntityManager.RunCheck(check);

        /// <summary>沿用本次选人或引导时的站位完成这一次判定。</summary>
        internal void Run(PartySnapshot snapshot, SimCheck check)
        {
            check.LockedSnapshot = snapshot;
            Run(check);
        }

        // 繁中服分支：上游（8437d2e）改成逐個結算並刪掉判定組，繁中版的副本仍用同一份站位一起結算，所以保留。
        internal void Run(PartySnapshot snapshot, params SimCheck[] checks)
            => Run(snapshot, (IEnumerable<SimCheck>)checks);

        internal void Run(IEnumerable<SimCheck> checks) => Run(null, checks);

        internal void Run(PartySnapshot snapshot, IEnumerable<SimCheck> checks)
        {
            var group = checks as IReadOnlyList<SimCheck> ?? checks.ToArray();
            if (group.Count == 0)
                return;

            var check = group.Count == 1 ? group[0] : new CheckGroup(group);
            Run(snapshot ?? check.LockedSnapshot, check);
        }

        private static readonly AutoRole[] DefaultPartyRoles =
        {
            AutoRole.Asc(JobRole.Tank),
            AutoRole.Desc(JobRole.Tank),
            AutoRole.Asc(JobRole.Healer),
            AutoRole.Desc(JobRole.Healer),
            AutoRole.Asc(JobRole.Melee),
            AutoRole.Desc(JobRole.Melee),
            AutoRole.Asc(JobRole.PhysicalRanged),
            AutoRole.Asc(JobRole.MagicalRanged),
        };

        /// <summary>按职能顺序准备网络玩家，全部就绪后一次登记小队。自己只借用。</summary>
        /// <remarks>
        /// 繁中服分支新增 standIn（示範模式）：為 true 時自己的位子改由一位生成的替身站位，本人不在小隊名單裡、不受機制判定。
        /// 遊戲的小隊列表必須包含本人且最多八人，所以列表上仍顯示本人，替身的仇恨顯示在本人那一格。
        /// </remarks>
        /// <param name="standInPrefix">替身名字開頭的字；null 為「示範」（繁中服分支新增，重播用「重播」）。</param>
        /// <param name="practitionerJob">自己那一格的職業；null 為本機角色目前的職業（繁中服分支新增，重播時照紀錄）。</param>
        /// <param name="partyMaxHp">
        /// 每一格生成的隊員（含示範替身）的血量上限；null 為原本的 10000（繁中服分支 2026-12-15 新增，首領傷害模式照紀錄的血量）。
        /// 本人不是生成的，血量照遊戲裡的角色。
        /// </param>
        internal void GeneratePartyMembers(int myPartyIdx, byte level, IReadOnlyList<AutoRole> partyRoles = null, bool standIn = false,
            string standInPrefix = null, Job? practitionerJob = null, IReadOnlyList<uint> partyMaxHp = null)
            => GenerateParty(myPartyIdx, level, null, partyRoles, standIn, standInPrefix, practitionerJob, partyMaxHp);

        /// <summary>
        /// 繁中服分支：<paramref name="onReady"/> 不為 null 時非同步生成（可以在時間軸節點裡呼叫），全部就緒後在排程執行緒繼續；
        /// 為 null 時同步等待，只能在開場準備期間呼叫。
        /// </summary>
        private void GenerateParty(int myPartyIdx, byte level, Action onReady, IReadOnlyList<AutoRole> partyRoles, bool standIn,
            string standInPrefix, Job? practitionerJob, IReadOnlyList<uint> partyMaxHp)
        {
            if (Party.Count != 0)
                throw new InvalidOperationException("本次模擬已準備小隊，不能重複追加隊員；請停止並完成清理後重新開始。");

            partyRoles = partyRoles ?? DefaultPartyRoles;
            if (myPartyIdx < 1 || myPartyIdx > partyRoles.Count)
                throw new ArgumentOutOfRangeException(nameof(myPartyIdx), $"小隊職能序號必須在小隊範圍內（1-{partyRoles.Count}）。");

            // 繁中服分支（2026-12-15）：血量表要和小隊人數一致，副本設定錯誤時在生成隊員前就停下，不要生成到一半才失敗。
            if (partyMaxHp != null && partyMaxHp.Count != partyRoles.Count)
                throw new ArgumentException($"隊員血量表的人數（{partyMaxHp.Count}）和小隊人數（{partyRoles.Count}）不同。", nameof(partyMaxHp));

            var myself = _host.EntityProvider.GetMyself();

            if (myself == null || !myself.IsAlive)
                throw new InvalidOperationException("未找到有效的自身玩家，無法準備模擬小隊。");

            // 繁中服分支（模擬重播）：重播時用紀錄的職業，其餘隊員依職能挑出的職業才會和當時相同。
            var myJob = practitionerJob ?? myself.Job;
            StandInLabel = standInPrefix ?? StandInPrefix;
            var usedJobs = new HashSet<Job>
            {
                myJob
            };

            var partyJobs = new Job[partyRoles.Count];
            for (var slot = 0; slot < partyJobs.Length; slot++)
            {
                var job = slot == myPartyIdx - 1 ? myJob : partyRoles[slot].ChooseJob(usedJobs, slot + 1);
                partyJobs[slot] = job;
                usedJobs.Add(job);
            }

            var partyNames = partyJobs.Select((job, slot) => SimPartyNames.Get(slot + 1, job, partyJobs.Length)).ToArray();
            // 日誌追蹤用職能簡稱標示隊員，需要知道是八人還是四人小隊（繁中服分支新增）。
            Simulant.Core.Logging.SimTrace.SetPartySize(partyJobs.Length);
            _host.LogSim("模擬小隊職業：" + string.Join("、", partyNames.Select((name, slot) => slot == myPartyIdx - 1 ? name + (standIn ? "（" + StandInLabel + "替身）" : "（自己）") : name)));
            var position = myself.Pos3D;
            var heading = myself.Heading;
            var self = myPartyIdx - 1;
            var player = EntityManager.Attach(myself);
            LocalPlayer = player;
            if (!standIn)
            {
                player.TraceLabel = partyNames[self];
                EntityManager.SetTemporaryName(player, partyNames[self]);
            }


            if (partyJobs.Length == 1 && !standIn)
            {
                Party.Add(player);
                onReady?.Invoke();
                return;
            }

            var specs = new NetworkPlayerSpawnSpec[partyJobs.Length];
            for (var i = 0; i < partyJobs.Length; i++)
                if (standIn || i != self)
                    specs[i] = new NetworkPlayerSpawnSpec
                    {
                        Job = partyJobs[i],
                        Level = level,
                        // 示範替身的名字前面加「示範」，方便在八個人裡認出來（頭上的目標標記實測沒有顯示，2026-12-11）。
                        Name = standIn && i == myPartyIdx - 1 ? StandInLabel + partyNames[i] : partyNames[i],
                        AppearanceSource = myself,
                        Pos = position,
                        Heading = heading,
                    };

            // 繁中服分支（2026-12-15）：首領傷害模式的隊員照紀錄的血量上限生成（替身也是生成的，一樣套用）；沒有給血量表時維持原本的 10000。
            if (partyMaxHp != null)
                for (var i = 0; i < specs.Length; i++)
                    if (specs[i] != null)
                        specs[i].MaxHp = partyMaxHp[i];

            if (onReady == null)
            {
                CompleteParty(EntityManager.PrepareNetworkParty(specs, SyncPartyIds));
                return;
            }

            var spawned = new SimActor[specs.Length];
            var remaining = specs.Count(spec => spec != null);
            EntityManager.SpawnNetworkParty(specs, SyncPartyIds, (slot, actor) =>
            {
                spawned[slot] = actor;
                if (--remaining != 0)
                    return;
                CompleteParty(spawned);
                onReady();
            });

            void CompleteParty(SimActor[] members)
            {
                if (!standIn)
                    members[self] = player;
                for (var i = 0; i < members.Length; i++)
                    members[i].TraceLabel = partyNames[i];
                Party.AddRange(members);
                if (standIn)
                {
                    StandIn = members[self];
                    StandInBaseName = partyNames[self];
                    EntityManager.SetPartyListProxy(StandIn, player);
                }

                if (members.Length > 1)
                    EntityManager.ShowParty(_host.PartyService);
            }

            void SyncPartyIds(uint[] ids)
            {
                // 示範或重播時，這一格就是替身自己的編號。
                if (!standIn)
                    ids[self] = myself.Id;
                TriggernometryInterop.WritePartyVariables(ids, partyNames, partyJobs, myPartyIdx);
            }
        }
    }

    /// <summary>分配模拟队员职业时使用的职能。</summary>
    public enum JobRole
    {
        None,
        Tank,
        Healer,
        Melee,
        PhysicalRanged,
        MagicalRanged
    }

    /// <summary>一个队伍位置的职业选择规则，可指定固定职业或按职能顺序选择。</summary>
    public struct AutoRole
    {
        private static readonly Dictionary<JobRole, Job[]> JobsByRole = new Dictionary<JobRole, Job[]>()
        {
            [JobRole.None] = Array.Empty<Job>(),
            [JobRole.Tank] = new[]
            {
                Job.PLD,
                Job.WAR,
                Job.DRK,
                Job.GNB
            },
            [JobRole.Healer] = new[]
            {
                Job.WHM,
                Job.AST,
                Job.SGE,
                Job.SCH
            },
            [JobRole.Melee] = new[]
            {
                Job.MNK,
                Job.DRG,
                Job.NIN,
                Job.SAM,
                Job.RPR,
                Job.VPR
            },
            [JobRole.PhysicalRanged] = new[]
            {
                Job.BRD,
                Job.MCH,
                Job.DNC
            },
            [JobRole.MagicalRanged] = new[]
            {
                Job.BLM,
                Job.SMN,
                Job.RDM,
                Job.PCT
            },
        };

        private JobRole _role;
        private Job? _fixedJob;
        private bool _ascending;

        public static AutoRole Asc(JobRole role)
            => new AutoRole
            {
                _role = role,
                _ascending = true
            };

        public static AutoRole Desc(JobRole role)
            => new AutoRole
            {
                _role = role
            };

        public static AutoRole Fixed(Job job)
            => new AutoRole
            {
                _fixedJob = job
            };

        internal Job ChooseJob(HashSet<Job> usedJobs, int partyIndex)
        {
            if (_fixedJob.HasValue)
                return _fixedJob.Value;

            var jobs = JobsByRole[_role];
            if (jobs.Length == 0)
                throw new InvalidOperationException($"無法為隊員 # {partyIndex} 的職能 {_role} 分配合適的職業。");

            var available = jobs.Where(job => !usedJobs.Contains(job));
            return _ascending
                ? available.DefaultIfEmpty(jobs[0]).First()
                : available.DefaultIfEmpty(jobs[jobs.Length - 1]).Last();
        }
    }
}
