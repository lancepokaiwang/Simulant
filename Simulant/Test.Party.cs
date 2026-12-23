using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Group;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant
{
    internal partial class Test
    {
        private const ushort PartyTestRegen = 158;
        private const ushort PartyTestWeakness = 43;

        private void BeginPartyTest(EntityBehaviorRun run)
        {
            EnsureEntityTestReady();
            var source = _host.EntityProvider.GetMyself();

            if (source == null || !source.IsAlive)
                throw new InvalidOperationException("未找到有效的自身玩家，無法準備測試小隊。");

            var origin = source.Pos3D;
            var heading = source.Heading;
            var forward = UnitVector(heading);
            var right = forward.RotateDir(-1, 4);
            var members = new SimActor[8];
            members[0] = run.Entities.Attach(source);
            var jobs = new[]
            {
                Job.PLD,
                Job.WHM,
                Job.SCH,
                Job.MNK,
                Job.DRG,
                Job.BRD,
                Job.BLM
            };
            var names = new[]
            {
                "小隊測試騎士",
                "小隊測試白魔",
                "小隊測試學者",
                "小隊測試武僧",
                "小隊測試龍騎",
                "小隊測試詩人",
                "小隊測試黑魔"
            };
            SimActor boss = null;
            var readyCount = 0;
            Action ready = () =>
            {
                if (++readyCount != 8)
                    return;

                run.Entities.Party.AddRange(members);
                run.Entities.ShowParty(_host.PartyService);
                WaitForPartyTestRoster(run, members, boss, run.Scheduler.ElapsedSeconds + 5);
            };

            for (var i = 0; i < jobs.Length; i++)
            {
                var index = i + 1;
                var position = new Vector2(origin.X, origin.Y) + forward * 5 + right * ((i - 3) * 3);

                run.Entities.SpawnNetworkPlayer(new NetworkPlayerSpawnSpec
                {
                    Job = jobs[i],
                    Name = names[i],
                    AppearanceSource = source,
                    Pos = new Vector3(position, origin.Z),
                    Heading = heading,
                    MaxHp = 10000,
                    Hp = 10000
                }, actor =>
                {
                    members[index] = actor;
                    run.Actors.Add(actor);
                    CheckNetworkEntityTables(run, actor);
                    ready();
                });
            }

            run.Entities.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 4909,
                BNpcNameId = 3765,
                Level = 90,
                Pos = new Vector3(new Vector2(origin.X, origin.Y) + forward * 12, origin.Z),
                Heading = heading
            }, actor =>
            {
                boss = actor;
                run.Actors.Add(actor);
                CheckNetworkEntityTables(run, actor);
                ready();
            });
        }

        private void WaitForPartyTestRoster(EntityBehaviorRun run, SimActor[] members, SimActor boss, double deadline)
        {
            run.Scheduler.ScheduleAfter(0.1, () =>
            {
                var group = GroupManager.Instance().ThrowIfNull().MainGroup;
                var matches = group.MemberCount.Get() == members.Length;

                for (var i = 0; matches && i < members.Length; i++)
                    matches = group.GetPartyMember(i).EntityId.Get() == members[i].Id;

                if (matches)
                {
                    CheckEntityTest(run, true, "原生小隊包含八人，實體編號與指定順序一致");
                    BeginPartyTestObservation(run, members, boss);
                }
                else if (run.Scheduler.ElapsedSeconds >= deadline)
                    throw new TimeoutException("原生小隊名單未在五秒內更新為本次測試的八名成員。");
                else
                    WaitForPartyTestRoster(run, members, boss, deadline);
            }, "等待原生小隊名單更新");
        }

        private void BeginPartyTestObservation(EntityBehaviorRun run, SimActor[] members, SimActor boss)
        {
            // 只操作本次生成的两名玩家；索引 0 是借用的自身，不修改其血量或状态。
            var first = members[1];
            var second = members[2];
            boss.Entity.ActorControl(ActorControlCategory.SetBattle, 1);
            SetPartyTestBossTarget(boss, first);
            run.Entities.SetPartyEnmity(boss, 5, 100, 90, 70, 60, 50, 40, 30);
            LogEntityTest(run, $"八人小隊已就緒，從現在開始觀察三十秒。請選中前方 NPC（{boss.Id:X8}）檢視仇恨：測試騎士最高、測試白魔其次；自身會臨時進入戰鬥，結束時恢復原狀態，不修改自身血量和狀態效果。");

            run.Scheduler.ScheduleAfter(5, () =>
            {
                first.Entity.SetNetworkVitals(2500);
                second.Entity.SetNetworkVitals(5000);
                first.SetStatus(PartyTestRegen, 30, source: first);
                second.SetStatus(PartyTestWeakness, 30, source: second);
                LogEntityTest(run, "第一階段：測試騎士降至 25% 血並獲得“再生”，測試白魔降至 50% 血並獲得“衰弱”。請觀察小隊血條和狀態圖示。");
                CheckPartyTestVitals(run, first, second, 2500, 5000, PartyTestRegen, PartyTestWeakness,
                    "首次血量和狀態已寫入模擬玩家");
            }, "小隊測試降低血量並新增狀態");

            run.Scheduler.ScheduleAfter(15, () =>
            {
                first.Entity.SetNetworkVitals(7500);
                second.Entity.SetNetworkVitals(2000);
                first.RemoveStatus(PartyTestRegen);
                second.RemoveStatus(PartyTestWeakness);
                second.SetStatus(PartyTestRegen, 30, source: second);
                SetPartyTestBossTarget(boss, second);
                run.Entities.SetPartyEnmity(boss, 10, 40, 100, 90, 80, 70, 60, 50);
                LogEntityTest(run, "第二階段：測試騎士改為 75% 血且移除狀態，測試白魔改為 20% 血並換成“再生”；測試白魔的仇恨變為 100，測試騎士變為 40。");
                CheckPartyTestVitals(run, first, second, 7500, 2000, 0, PartyTestRegen,
                    "第二次血量和狀態已寫入模擬玩家");
            }, "小隊測試更新血量狀態和仇恨");

            run.Scheduler.ScheduleAfter(23, () =>
            {
                first.Entity.SetNetworkVitals(first.Entity.MaxHp);
                second.Entity.SetNetworkVitals(second.Entity.MaxHp);
                second.RemoveStatus(PartyTestRegen);
                LogEntityTest(run, "第三階段：兩名測試玩家恢復滿血，本次新增的狀態已移除；三十秒時恢復原小隊並回收測試角色。");
                CheckPartyTestVitals(run, first, second, 10000, 10000, 0, 0,
                    "模擬玩家已恢復滿血並移除測試狀態");
            }, "小隊測試恢復模擬玩家狀態");

            run.Scheduler.ScheduleAfter(30, () => StopEntityBehaviorTest(run, "小佇列表測試正常完成"),
                "恢復原小隊並結束小佇列表測試");
        }

        private static void SetPartyTestBossTarget(SimActor boss, SimActor target)
            => PacketDispatcher.HandleActorControl(boss.Id, ActorControlCategory.SetTarget, 0, 0, 0, 0, 0, 0, 0, 0, target.Id, 0);

        private void CheckPartyTestVitals(EntityBehaviorRun run, SimActor first, SimActor second,
            uint firstHp, uint secondHp, ushort firstStatus, ushort secondStatus, string description)
        {
            CheckEntityTest(run, first.Entity.Hp == firstHp && second.Entity.Hp == secondHp &&
                PartyTestStatusMatches(first.Entity.Native.StatusManager, firstStatus) &&
                PartyTestStatusMatches(second.Entity.Native.StatusManager, secondStatus), description);
            var group = GroupManager.Instance().MainGroup;
            var a = group.GetPartyMember(1);
            var b = group.GetPartyMember(2);
            CheckEntityTest(run, a.EntityId.Get() == first.Id && b.EntityId.Get() == second.Id &&
                a.CurrentHP.Get() == firstHp && b.CurrentHP.Get() == secondHp,
                $"原生小隊血量已同步（騎士 {a.CurrentHP.Get()}，白魔 {b.CurrentHP.Get()}）");
            LogEntityTest(run, "角色和原生小隊的血量均已核對，請再確認小隊介面的血條、狀態和仇恨顯示。");
        }

        private static bool PartyTestStatusMatches(StatusManager statuses, ushort expectedStatus)
        {
            var bytes = statuses.Ptr.ReadBytes(PartyMember.StatusCount * 0x10, 0x8);
            var found = expectedStatus == 0;

            for (var i = 0; i < PartyMember.StatusCount; i++)
            {
                var statusId = BitConverter.ToUInt16(bytes, i * 0x10);

                if (statusId == expectedStatus)
                    found = true;

                if ((statusId == PartyTestRegen || statusId == PartyTestWeakness) && statusId != expectedStatus)
                    return false;
            }

            return found;
        }
    }
}
