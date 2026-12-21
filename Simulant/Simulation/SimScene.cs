using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Simulation
{
    /// <summary>一轮模拟的场景。通过本轮实体管理器准备小队和访问场地，所有预设读取同一份队员名单。</summary>
    public class SimScene
    {
        /// <summary>提供本机场地、小队和实体服务。</summary>
        protected readonly PluginHost _host;
        /// <summary>持有本轮生成及借用的实体并执行会话清理。</summary>
        internal SimEntityManager EntityManager { get; }

        /// <summary>按职能顺序排列的本轮小队，网络队员全部就绪后一次填入。</summary>
        internal List<SimActor> Party => EntityManager.Party;

        internal SimActor[] Helpers { get; private set; } = Array.Empty<SimActor>();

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

        internal SimActor MT => EntityManager.GetPartyMember(1);
        internal SimActor ST => EntityManager.GetPartyMember(2);
        internal SimActor H1 => EntityManager.GetPartyMember(3);
        internal SimActor H2 => EntityManager.GetPartyMember(4);
        internal SimActor D1 => EntityManager.GetPartyMember(5);
        internal SimActor D2 => EntityManager.GetPartyMember(6);
        internal SimActor D3 => EntityManager.GetPartyMember(7);
        internal SimActor D4 => EntityManager.GetPartyMember(8);

        internal SimScene(PluginHost host, SimEntityManager entities)
        {
            _host = host;
            EntityManager = entities;
        }

        /// <summary>单人练习借用本机角色作为唯一队员。</summary>
        internal SimActor PrepareSoloParty(bool enterCombatOnHostileAction = false)
        {
            var player = EntityManager.Attach(_host.EntityProvider.GetMyself());
            LocalPlayer = player;
            Party.Add(player);
            EntityManager.EnterCombatOnHostileAction = enterCombatOnHostileAction;
            return player;
        }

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

        internal void LogDirector(uint command, uint arg0 = 0)
            => EntityManager.CombatLog?.Director(_host.ZoneService.ContentDirectorId, command, arg0, 0, 0, 0);

        /// <summary>提交当前模拟的场地动画。保存掩码未指定时取播放掩码右移一位，最小为 1。</summary>
        internal void PlayMapEffect(uint slot, ushort playTimelineMask, ushort? saveTimelineMask = null)
        {
            var directorId = _host.ZoneService.ContentDirectorId;
            var saveMask = saveTimelineMask ?? (ushort)Math.Max(1, playTimelineMask >> 1);
            _host.EnvironmentService.PlayMapEffect(directorId, slot, playTimelineMask, saveMask);

            EntityManager.CombatLog?.MapEffect(directorId, slot, saveMask, playTimelineMask);
        }

        /// <summary>为模拟中已有的 NPC 喊话事件生成 10A 行，使用 BNpcName 和 NpcYell 的编号。</summary>
        internal void LogNpcYell(uint actor, ushort npcName, ushort npcYell)
            => EntityManager.CombatLog?.NpcYell(actor, npcName, npcYell);

        /// <summary>为模拟中已有的 BattleTalk2 演出生成 10B 行，保留原包文本编号、时长和参数。</summary>
        internal void LogBattleTalk(uint actor, ushort npcName, ushort text, uint milliseconds,
            uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0)
            => EntityManager.CombatLog?.BattleTalk(actor, _host.ZoneService.ContentDirectorId, npcName, text, milliseconds, a1, a2, a3, a4);

        /// <summary>
        /// 繁中服分支新增（2026-12-19）：用 UIModule.ShowBattleTalk 顯示副本對話框，並寫一行 267（BattleTalk2）記錄。
        /// 名字取 BNpcName 的 Singular，文字取 InstanceContentTextData 的列，都保留遊戲原本的 SeString 位元組（含換行碼）。
        /// 給副本控制器沒有對話表的副本用（例如絕 亞歷山大殲滅戰）；只有文字，沒有語音。顯示失敗只記警告，不中斷模擬。
        /// </summary>
        internal void ShowBattleTalk(uint textRow, uint nameId, SimActor speaker = null, float seconds = 4,
            byte style = 0, uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0)
        {
            try
            {
                var data = GameDataService.Instance;
                var text = data.GetSheet<Lumina.Excel.Sheets.InstanceContentTextData>().GetRow(textRow).Text.Data.ToArray();
                var name = data.GetSheet<Lumina.Excel.Sheets.BNpcName>().GetRow(nameId).Singular.Data.ToArray();
                Framework.Instance.UIModule.Ptr.As<UIModuleInterface>()
                    .ShowBattleTalk(RemoteInput.FromBytes(WithTerminator(name)), RemoteInput.FromBytes(WithTerminator(text)), seconds, style);
            }
            catch (Exception ex)
            {
                _host.LogWarning($"對話框顯示失敗（文字 {textRow}、名字 {nameId}）：{ex.Message}");
            }

            var actor = speaker != null && speaker.IsActive ? speaker.Id : SimCombatLog.NoTarget;
            LogBattleTalk(actor, (ushort)nameId, (ushort)textRow, (uint)Math.Round(seconds * 1000), a1, a2, a3, a4);
        }

        private static byte[] WithTerminator(byte[] bytes)
        {
            var result = new byte[bytes.Length + 1];
            Buffer.BlockCopy(bytes, 0, result, 0, bytes.Length);
            return result;
        }

        /// <summary>按副本提供的基础数据布置敌人，就绪后可直接在角色上设置开场行为。</summary>
        internal void SpawnEnemy(uint baseId, uint nameId, byte level, Vector3 position, float heading,
            Action<SimActor> onReady, uint? maxHp = null, bool targetable = true)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                Level = level,
                Pos = position,
                Heading = heading,
                Targetable = targetable
            };
            if (maxHp.HasValue)
                spec.MaxHealthPoints = maxHp.Value;
            EntityManager.SpawnNetworkBNpc(spec, onReady);
        }

        /// <summary>生成承载技能演出的不可选中假人，就绪后交给调用者。</summary>
        internal void Dummy(Vector3 pos, float heading, Action<SimActor> onReady, uint nameId = 0)
        {
            // 不可见模型仍承载技能特效；就绪时只关闭选中能力，不关闭游戏绘制。
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 9020,
                BNpcNameId = nameId,
                Level = 100,
                Pos = pos,
                Heading = heading,
                Targetable = false,
                EnemyListVisibility = false,
            }, onReady);
        }

        /// <summary>将就绪的技能假人填入对应槽位，每个假人到位后通知一次。</summary>
        internal void SpawnHelpers(int count, Vector3 position, Action onHelperReady, uint nameId = 0)
        {
            var helpers = new SimActor[count];
            Helpers = helpers;
            for (var i = 0; i < helpers.Length; i++)
            {
                var index = i;
                Dummy(position, 0, actor =>
                {
                    helpers[index] = actor;
                    // 繁中服分支（2026-12-15，讀條後的停頓）：輔助施法者看不到，讀條條結束照原作者的做法立刻收掉（連同預兆）。
                    actor.HoldsCastPose = false;
                    onHelperReady();
                }, nameId);
            }
        }

        /// <summary>辅助施法者的瞬时演出需要同步位置和朝向，使用原生瞬移以免等待移动插值。</summary>
        internal SimActor PlaceHelper(int index, Vector2 position, float heading = 0)
        {
            var actor = Helpers[index];
            actor.ActorSetPos(new Vector3(position, 0), heading);
            return actor;
        }

        internal void Run(SimMechanic mechanic) => EntityManager.RunMechanic(mechanic);

        internal void Run(IEnumerable<SimMechanic> mechanics)
        {
            var group = mechanics as IReadOnlyList<SimMechanic> ?? mechanics.ToArray();
            if (group.Count != 0)
                Run(group.Count == 1 ? group[0] : new MechanicGroup(group));
        }

        /// <summary>每个实体完成准备后调用一次返回的回调，最后一个就绪时执行后续步骤。</summary>
        internal static Action WhenAllActorsReady(int remaining, Action onAllReady)
            => () =>
            {
                if (--remaining == 0)
                    onAllReady();
            };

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

        private bool _preparingParty;

        /// <summary>按职能顺序准备网络玩家，全部就绪后在调度线程继续；自己只借用，不重复生成。</summary>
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
        internal void GeneratePartyMembers(int myPartyIdx, Action onReady, IReadOnlyList<AutoRole> partyRoles = null, bool standIn = false,
            string standInPrefix = null, Job? practitionerJob = null, IReadOnlyList<uint> partyMaxHp = null)
        {
            SimTimeline.ValidateAction(onReady, nameof(onReady));

            if (_preparingParty || Party.Count != 0)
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
            var members = new SimActor[partyJobs.Length];
            LocalPlayer = EntityManager.Attach(myself);
            if (!standIn)
            {
                members[myPartyIdx - 1] = LocalPlayer;
                members[myPartyIdx - 1].TraceLabel = partyNames[myPartyIdx - 1];
                EntityManager.SetTemporaryName(members[myPartyIdx - 1], partyNames[myPartyIdx - 1]);
            }
            _preparingParty = true;

            void CompleteParty()
            {
                Party.AddRange(members);
                if (standIn)
                {
                    StandIn = members[myPartyIdx - 1];
                    StandInBaseName = partyNames[myPartyIdx - 1];
                    EntityManager.SetPartyListProxy(StandIn, LocalPlayer);
                }

                if (members.Length > 1)
                    EntityManager.ShowParty(_host.PartyService);

                _preparingParty = false;
                onReady();
            }

            if (members.Length == 1 && !standIn)
            {
                CompleteParty();
                return;
            }

            var actorReady = WhenAllActorsReady(standIn ? members.Length : members.Length - 1, CompleteParty);
            var specs = new NetworkPlayerSpawnSpec[partyJobs.Length];
            for (var i = 0; i < partyJobs.Length; i++)
                if (standIn || i != myPartyIdx - 1)
                    specs[i] = new NetworkPlayerSpawnSpec
                    {
                        Job = partyJobs[i],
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
                        specs[i].MaxHealthPoints = partyMaxHp[i];

            EntityManager.SpawnNetworkParty(specs, ids =>
            {
                if (!standIn)
                    ids[myPartyIdx - 1] = myself.Id;
                TriggernometryPartyVariables.Write(ids, partyNames, partyJobs, myPartyIdx, _host.LogWarning);
            }, (slot, player) =>
            {
                members[slot] = player;
                player.TraceLabel = partyNames[slot];
                actorReady();
            });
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
