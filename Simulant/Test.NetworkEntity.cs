using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using static Simulant.Utils.Maths.Angles;

namespace Simulant
{
    internal partial class Test
    {
        private void BeginNetworkEntityTest(EntityBehaviorRun run, float castTime)
        {
            EnsureEntityTestReady();
            var player = _host.EntityProvider.GetMyself();

            if (player == null || !player.IsAlive)
                throw new InvalidOperationException("未找到有效的玩家實體，無法確定網路測試位置。");

            var origin = player.Pos3D;
            var heading = player.Heading;
            var forward = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
            var start = new Vector3(new Vector2(origin.X, origin.Y) + forward * 5, origin.Z);
            var target = new Vector3(new Vector2(start.X, start.Y) + forward * 8, origin.Z);
            var moveHeading = heading + (float)Deg(45);
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 4909,
                BNpcNameId = 3765,
                Level = 90,
                Pos = start,
                Heading = heading
            };
            var requestedAt = run.Scheduler.ElapsedSeconds;

            run.Entities.SpawnNetworkBNpc(spec, actor =>
            {
                run.Actors.Add(actor);
                CheckNetworkEntityTables(run, actor);
                CheckEntityTest(run, Vector3.Distance(actor.Pos3D, start) < 0.15f, "網路包中的生成座標生效");
                LogEntityTest(run, FormattableString.Invariant($"網路角色 {actor.Id:X8} 在 {run.Scheduler.ElapsedSeconds - requestedAt:0.000} 秒後就緒，物件槽 {actor.Entity.Identity.Slot}。請觀察模型、名稱與可選中狀態。"));

                WaitForNetworkTargetability(run, actor, true, () =>
                {
                    CheckEntityTest(run, true, "網路角色預設可選中（標誌位及客戶端判斷均為真）");
                    actor.Entity.SetTargetable(false);

                    WaitForNetworkTargetability(run, actor, false, () =>
                    {
                        CheckEntityTest(run, true, "ActorControl 已關閉可選中狀態");
                        actor.Entity.SetTargetable(true);

                        WaitForNetworkTargetability(run, actor, true, () =>
                        {
                            CheckEntityTest(run, true, "ActorControl 已開啟可選中狀態");
                            BeginNetworkMovementTest(run, actor, spec, target, moveHeading, castTime);
                        });
                    });
                });
            });
        }

        private void BeginNetworkMovementTest(EntityBehaviorRun run, SimActor actor, NetworkNpcSpawnSpec spec,
            Vector3 target, float moveHeading, float castTime)
        {
            // 此段只发送移动包，不运行 SimActor.MoveTo 或直接写位置。
            actor.Entity.ActorMove(target, moveHeading, 40);
            var moveStartedAt = run.Scheduler.ElapsedSeconds;
            LogEntityTest(run, "已傳送 ActorMove：向前 8 單位，朝向轉動 45 度，速度引數 40（約每秒 4 單位）。請觀察客戶端移動插值和移動動畫，移動方向與朝向有意不同。");

            WaitForNetworkMove(run, actor, target, moveStartedAt + 6, () =>
            {
                CheckEntityTest(run, actor.Entity.IsTargetable, "移動結束後仍可選中");
                var delta = actor.Heading - moveHeading;
                CheckEntityTest(run, Math.Abs(Math.Atan2(Math.Sin(delta), Math.Cos(delta))) < 0.02,
                    "ActorMove 的朝向生效");
                LogEntityTest(run, FormattableString.Invariant($"ActorMove 在 {run.Scheduler.ElapsedSeconds - moveStartedAt:0.000} 秒後到達；接下來讀條，預兆延遲 0.5 秒。"));
                actor.Cast(EntityTestActionId, omenDelay: 0.5f);
                CheckEntityTest(run, actor.Entity.CastingActionId == EntityTestActionId, "原生 ActorCast 寫入讀條狀態");

                run.Scheduler.ScheduleAfter(castTime + 0.5, () =>
                {
                    CheckEntityTest(run, actor.Entity.CastingActionId == 0 && actor.Entity.IsTargetable,
                        "網路角色完成讀條且仍可選中");
                    var oldId = actor.Id;
                    var slot = actor.Entity.Identity.Slot;
                    run.Entities.Delete(actor);
                    CheckEntityTest(run, !actor.IsActive && !actor.Entity.IsAlive &&
                        CharacterManager.Instance().GetBattleCharaPtr(slot / 2) == IntPtr.Zero &&
                        GameObjectManager.Instance().Objects.IndexSorted[slot].IsNull(),
                        "Despawn 已清空戰鬥列表及物件表，舊引用失效");

                    run.Entities.SpawnNetworkBNpc(spec, next =>
                    {
                        run.Actors.Add(next);
                        CheckNetworkEntityTables(run, next);
                        CheckEntityTest(run, next.Id != oldId, "回收後重新生成使用新的實體身份");

                        WaitForNetworkTargetability(run, next, true, () =>
                        {
                            CheckEntityTest(run, true, "重新生成的角色預設可選中");
                            next.Entity.ActorMove(target, spec.Heading, 20);
                            LogEntityTest(run, "已重新生成併傳送移動包，半秒後整體停止並回收。還可重新執行並立即停止，驗證尚未就緒的生成請求能夠取消。");
                            run.Scheduler.ScheduleAfter(0.5, () => StopEntityBehaviorTest(run, "網路測試正常完成"), "停止網路實體測試");
                        });
                    });
                }, "回收並重新生成網路角色");
            });
        }

        private void WaitForNetworkTargetability(EntityBehaviorRun run, SimActor actor, bool expected, Action ready)
        {
            // 登记早于模型加载完成；只轮询检查，不反复发送控制包掩盖后续状态覆盖。
            var deadline = run.Scheduler.ElapsedSeconds + 3;
            Action poll = null;

            poll = () =>
            {
                var flags = (ObjectTargetableFlags)actor.Entity.Native.TargetableStatus;
                var flag = (flags & ObjectTargetableFlags.IsTargetable) != 0;
                var targetable = actor.Entity.IsTargetable;
                var detail = $"實體 {actor.Id:X8}，可選中標誌 0x{(byte)flags:X2}，客戶端判斷：{(targetable ? "可選中" : "不可選中")}";

                if (flag == expected && targetable == expected)
                {
                    LogEntityTest(run, detail);
                    ready();
                }
                else if (run.Scheduler.ElapsedSeconds >= deadline)
                    throw new TimeoutException($"等待{(expected ? "開啟" : "關閉")}可選中狀態超時：{detail}。");
                else
                    run.Scheduler.ScheduleAfter(0.05, poll, "等待網路角色可選中狀態");
            };

            run.Scheduler.ScheduleAfter(0.05, poll, "等待網路角色可選中狀態");
        }

        private void CheckNetworkEntityTables(EntityBehaviorRun run, SimActor actor)
        {
            var slot = actor.Entity.Identity.Slot;
            CheckEntityTest(run, slot >= 2 && slot < 200 && slot % 2 == 0 &&
                CharacterManager.Instance().GetBattleCharaPtr(slot / 2) == actor.Entity.Address &&
                GameObjectManager.Instance().Objects.IndexSorted[slot].Ptr == actor.Entity.Address,
                "角色已進入網路戰鬥列表，兩個物件表指向同一實體");
        }

        private void WaitForNetworkMove(EntityBehaviorRun run, SimActor actor, Vector3 target, double deadline, Action arrived)
        {
            run.Scheduler.ScheduleAfter(0.05, () =>
            {
                if (!actor.IsActive)
                    throw new InvalidOperationException("等待網路移動時角色意外失效。");

                if (Vector3.Distance(actor.Pos3D, target) < 0.15f)
                {
                    CheckEntityTest(run, true, "ActorMove 在未直接寫座標的情況下到達目標（容許網路座標量化誤差）");
                    arrived();
                }
                else if (run.Scheduler.ElapsedSeconds >= deadline)
                    throw new TimeoutException(FormattableString.Invariant($"ActorMove 未到達目標，當前位置 {actor.Pos3D}，目標 {target}。"));
                else
                    WaitForNetworkMove(run, actor, target, deadline, arrived);
            }, "等待客戶端消費移動包");
        }
    }
}
