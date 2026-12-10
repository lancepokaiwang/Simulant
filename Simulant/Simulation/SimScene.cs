using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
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
        internal void PrepareSoloParty() => Party.Add(EntityManager.Attach(_host.EntityProvider.GetMyself()));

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
        internal void SpawnHelpers(SimActor[] helpers, Vector3 position, Action onHelperReady, uint nameId = 0)
        {
            for (var i = 0; i < helpers.Length; i++)
            {
                var index = i;
                Dummy(position, 0, actor =>
                {
                    helpers[index] = actor;
                    onHelperReady();
                }, nameId);
            }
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
        internal void GeneratePartyMembers(int myPartyIdx, Action onReady, IReadOnlyList<AutoRole> partyRoles = null)
        {
            SimTimeline.ValidateAction(onReady, nameof(onReady));

            if (_preparingParty || Party.Count != 0)
                throw new InvalidOperationException("本次模擬已準備小隊，不能重複追加隊員；請停止並完成清理後重新開始。");

            partyRoles = partyRoles ?? DefaultPartyRoles;
            if (myPartyIdx < 1 || myPartyIdx > partyRoles.Count)
                throw new ArgumentOutOfRangeException(nameof(myPartyIdx), $"小隊職能序號必須在小隊範圍內（1-{partyRoles.Count}）。");

            var myself = _host.EntityProvider.GetMyself();

            if (myself == null || !myself.IsAlive)
                throw new InvalidOperationException("未找到有效的自身玩家，無法準備模擬小隊。");

            var myJob = myself.Job;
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
            _host.LogSim("模擬小隊職業：" + string.Join("、", partyNames.Select((name, slot) => slot == myPartyIdx - 1 ? name + "（自己）" : name)));
            var position = myself.Pos3D;
            var heading = myself.Heading;
            var members = new SimActor[partyJobs.Length];
            members[myPartyIdx - 1] = EntityManager.Attach(myself);
            members[myPartyIdx - 1].TraceLabel = partyNames[myPartyIdx - 1];
            EntityManager.SetTemporaryName(members[myPartyIdx - 1], partyNames[myPartyIdx - 1]);
            _preparingParty = true;

            void CompleteParty()
            {
                Party.AddRange(members);

                if (members.Length > 1)
                    EntityManager.ShowParty(_host.PartyService);

                _preparingParty = false;
                onReady();
            }

            if (members.Length == 1)
            {
                CompleteParty();
                return;
            }

            var actorReady = WhenAllActorsReady(members.Length - 1, CompleteParty);
            var specs = new NetworkPlayerSpawnSpec[partyJobs.Length];
            for (var i = 0; i < partyJobs.Length; i++)
                if (i != myPartyIdx - 1)
                    specs[i] = new NetworkPlayerSpawnSpec
                    {
                        Job = partyJobs[i],
                        Name = partyNames[i],
                        AppearanceSource = myself,
                        Pos = position,
                        Heading = heading,
                    };

            EntityManager.SpawnNetworkParty(specs, ids =>
            {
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
