using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;

namespace Simulant
{
    internal partial class Test
    {
        private void BeginNetworkPlayerTest(EntityBehaviorRun run)
        {
            EnsureEntityTestReady();
            var source = _host.EntityProvider.GetMyself();

            if (source == null || !source.IsAlive)
                throw new InvalidOperationException("未找到有效的自身玩家，無法複製外觀。");

            var origin = source.Pos3D;
            var heading = source.Heading;
            var forward = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
            var right = new Vector2(-forward.Y, forward.X);
            var jobs = new[]
            {
                Job.PLD,
                Job.WHM,
                Job.PCT
            };
            var names = new[]
            {
                "模擬騎士",
                "模擬白魔",
                "模擬畫家"
            };
            var actors = new SimActor[jobs.Length];
            var readyCount = 0;

            for (var i = 0; i < jobs.Length; i++)
            {
                var index = i;
                var start = new Vector2(origin.X, origin.Y) + forward * 5 + right * ((i - 1) * 5);
                var spec = new NetworkPlayerSpawnSpec
                {
                    Job = jobs[i],
                    Name = names[i],
                    Pos = new Vector3(start, origin.Z),
                    Heading = heading,
                    AppearanceSource = source
                };

                run.Entities.SpawnNetworkPlayer(spec, actor =>
                {
                    actors[index] = actor;
                    run.Actors.Add(actor);
                    CheckNetworkEntityTables(run, actor);
                    CheckEntityTest(run, actor.Entity.ObjectKind == ObjectKind.Pc && actor.Entity.Job == spec.Job,
                        $"{spec.Name} 的玩家型別與職業正確");
                    CheckEntityTest(run, Vector3.Distance(actor.Pos3D, spec.Pos) < 0.15f,
                        $"{spec.Name} 的出生位置正確");
                    LogEntityTest(run, $"{spec.Name}：實體 {actor.Id:X8}，網路槽 {actor.Entity.Identity.Slot / 2}；" +
                        (JobEquipment.Sets.ContainsKey(spec.Job) ? "使用幻境·秘影武器與 99 級職業藍裝護甲，外貌複製自身。" : "沒有對應的職業套裝，保留自身裝備與外貌。"));

                    WaitForNetworkTargetability(run, actor, true, () =>
                    {
                        CheckEntityTest(run, true, $"{spec.Name} 完成入場並可選中");

                        if (++readyCount != actors.Length)
                            return;

                        LogEntityTest(run, "三名模擬玩家已就緒，停留四秒供檢查外貌、裝備、染色和名字；之後同時向前移動。");
                        run.Scheduler.ScheduleAfter(4, () => MoveNetworkPlayers(run, actors, forward, heading), "行動網路模擬玩家");
                    });
                });
            }
        }

        private void MoveNetworkPlayers(EntityBehaviorRun run, SimActor[] actors, Vector2 forward, float heading)
        {
            var arrivedCount = 0;

            foreach (var actor in actors)
            {
                var position = actor.Pos3D;
                var target = new Vector3(new Vector2(position.X, position.Y) + forward * 6, position.Z);
                actor.Entity.ActorMove(target, heading, 30);

                WaitForNetworkMove(run, actor, target, run.Scheduler.ElapsedSeconds + 6, () =>
                {
                    CheckEntityTest(run, actor.Entity.IsTargetable, $"模擬玩家 {actor.Id:X8} 移動後仍可選中");

                    if (++arrivedCount != actors.Length)
                        return;

                    LogEntityTest(run, "三名模擬玩家均已到達，兩秒後檢查網路槽清空並結束測試。");

                    run.Scheduler.ScheduleAfter(2, () =>
                    {
                        foreach (var current in actors)
                        {
                            var slot = current.Entity.Identity.Slot;
                            run.Entities.Delete(current);
                            CheckEntityTest(run, !current.IsActive && !current.Entity.IsAlive &&
                                CharacterManager.Instance().GetBattleCharaPtr(slot / 2) == IntPtr.Zero &&
                                GameObjectManager.Instance().Objects.IndexSorted[slot].IsNull(),
                                $"模擬玩家 {current.Id:X8} 已回收，網路槽已清空");
                        }

                        StopEntityBehaviorTest(run, "網路玩家測試正常完成");
                    }, "回收網路模擬玩家");
                });
            }
        }
    }
}
