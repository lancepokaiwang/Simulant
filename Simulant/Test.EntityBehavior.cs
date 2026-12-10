using Simulant.Game.Data;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using ActionRow = Lumina.Excel.Sheets.Action;
using static Simulant.Utils.Maths.Angles;

namespace Simulant
{
    internal partial class Test
    {
        private const uint EntityTestActionId = 0x299E; // 流体摆动：3.5 秒读条、90 度扇形预兆。
        private readonly object _entityTestGate = new object();
        private EntityBehaviorRun _entityBehaviorRun;

        // 一次测试的资源集中保存，停止时只回收本次生成的角色。
        private sealed class EntityBehaviorRun
        {
            public SimScheduler Scheduler;
            public SimEntityManager Entities;
            public readonly List<SimActor> Actors = new List<SimActor>();
            public int Checks;
            public int CleanupErrors;
            public int StoppingThreadId;
            public bool CleanupCompleted;
        }

        private void ToggleEntityBehaviorTest(EntityTestKind kind)
        {
            EntityBehaviorRun previous;

            lock (_entityTestGate)
                previous = _entityBehaviorRun;

            if (previous != null)
            {
                StopEntityBehaviorTest(previous, "手動停止");
                return;
            }

            EnsureEntityTestReady();
            var castTime = 0f;

            if (kind == EntityTestKind.NetworkNpc)
            {
                if (!GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(EntityTestActionId, out var action) ||
                    (action.Cast100ms / 10f) < 3 || action.Omen.RowId == 0 || unchecked((int)action.AnimationEnd.RowId) < 0)
                    throw new InvalidOperationException("實體測試技能資料不完整，需要帶讀條、預兆和結束動畫的流體擺動。");

                castTime = (action.Cast100ms / 10f);
            }

            var run = new EntityBehaviorRun();

            run.Scheduler = new SimScheduler((ex, node) =>
            {
                try
                {
                    _host.LogError($"[實體測試] 節點「{node}」失敗：{ex}");
                }
                finally
                {
                    StopEntityBehaviorTest(run, "異常終止");
                }
            });

            run.Entities = new SimEntityManager(_host.EntitySpawner, ex =>
            {
                run.CleanupErrors++;
                _host.LogError("[實體測試] 回收失敗：" + ex);
            })
            {
                Scheduler = run.Scheduler,
                PlayerBehavior = _host.Configuration.SimulatedParty.Copy()
            };

            try
            {
                lock (_entityTestGate)
                {
                    EnsureEntityTestReady();

                    if (_entityBehaviorRun != null)
                        throw new InvalidOperationException("已有實體測試正在執行。");

                    _entityBehaviorRun = run;

                    if (kind == EntityTestKind.NetworkParty)
                    {
                        run.Scheduler.Schedule(0, () => BeginPartyTest(run), "生成小佇列表測試角色");
                        LogEntityTest(run, "小佇列表測試開始。將生成七名模擬玩家和一隻 NPC，顯示自身加七人的小隊，分階段檢查血量、狀態與仇恨。名單就緒後保留三十秒，再次點選“除錯”可停止。");
                    }
                    else if (kind == EntityTestKind.NetworkPlayer)
                    {
                        run.Scheduler.Schedule(0, () => BeginNetworkPlayerTest(run), "生成網路模擬玩家");
                        LogEntityTest(run, "網路玩家測試開始。將生成騎士、白魔法師和繪靈法師，驗證職業套裝、複製外觀、可選中、移動與回收。再次點選“除錯”可停止。");
                    }
                    else if (kind == EntityTestKind.NetworkNpc)
                    {
                        run.Scheduler.Schedule(0, () => BeginNetworkEntityTest(run, castTime), "生成網路測試角色");
                        LogEntityTest(run, "網路生成測試開始。將驗證戰鬥列表、ActorControl、ActorMove、回收和重新生成；再次點選“除錯”可停止。按住 Shift 點選可執行原有三實體本地測試。");
                    }
                    else
                    {
                        run.Scheduler.Schedule(0, () => BeginEntityMovementTest(run), "生成並移動測試角色");
                        LogEntityTest(run, "本地生成與移動測試開始。請觀察玩家前方三個實體；左右以玩家起始朝向為準，再次點選“除錯”可隨時停止。");
                    }

                    run.Scheduler.Start();
                }
            }
            catch
            {
                StopEntityBehaviorTest(run, "啟動失敗");
                // 启动前置检查失败时，本次状态可能尚未登记。
                run.Scheduler.Dispose();
                run.Entities.Clear();
                throw;
            }
        }

        private void EnsureEntityTestReady()
        {
            _host.EnsureDebugAllowed();

            if (!_host.GameDataReady)
                throw new InvalidOperationException("請等待遊戲資料載入完成後再執行實體測試。");
        }

        private void BeginEntityMovementTest(EntityBehaviorRun run)
        {
            EnsureEntityTestReady();
            var player = _host.EntityProvider.GetMyself();

            if (player == null || !player.IsAlive)
                throw new InvalidOperationException("未找到有效的玩家實體，無法確定測試位置。");

            var origin = player.Pos3D;
            var heading = player.Heading;
            var forward = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
            // 水平坐标的第二轴指向南；面向南时，角色右侧应为西（负 X）。
            var right = new Vector2(-forward.Y, forward.X);
            var center = new Vector2(origin.X, origin.Y) + forward * 5;

            for (var i = 0; i < 3; i++)
            {
                var actor = run.Entities.SpawnBNpc(4909, 3765, 90);
                run.Actors.Add(actor);
                var start = center + right * ((i - 1) * 8);
                actor.Pos3D = new Vector3(start, origin.Z);
                actor.Heading = heading;
                actor.SetReadyToDraw();
                actor.EnableDraw();
                LogEntityTest(run, FormattableString.Invariant($"角色 {(char)('A' + i)}：實體 ID {actor.Id:X8}，起點（{start.X:0.00}, {start.Y:0.00}）。"));
            }

            var a = run.Actors[0];
            var b = run.Actors[1];
            var c = run.Actors[2];
            var targetA = a.Pos + forward * 10;
            var targetB = b.Pos + forward * 10;
            b.Heading = heading + (float)Deg(90);
            var preservedHeading = b.Heading;
            var movementStartedAt = run.Scheduler.ElapsedSeconds;
            var aArrived = false;
            var bArrived = false;
            var stopVerified = false;
            var arrivalTimeout = run.Scheduler.ScheduleAfter(12, () =>
            {
                throw new TimeoutException("實體測試超時：未收到全部到達回撥。");
            }, "等待移動到達回撥超時");
            Action tryFinishMovement = () =>
            {
                if (!aArrived || !bArrived || !stopVerified)
                    return;

                arrivalTimeout.Cancel();
                CheckEntityTest(run, Vector2.Distance(a.Pos, targetA) < 0.05f &&
                    Vector2.Distance(b.Pos, targetB) < 0.05f, "改目標與正常移動均準確到達");
                var angle = b.Heading - preservedHeading;
                CheckEntityTest(run, Math.Abs(Math.Atan2(Math.Sin(angle), Math.Cos(angle))) < 0.01,
                    "移動時保留指定朝向");

                foreach (var actor in run.Actors)
                    CheckEntityTest(run, Math.Abs(actor.Pos3D.Z - origin.Z) < 0.05f, "移動保持高度");

                StopEntityBehaviorTest(run, "本地移動測試正常完成");
            };
            a.MoveTo(targetA, 2, animationId: 13);

            b.MoveTo(targetB, 4, faceMovement: false, animationId: 13, onArrived: () =>
            {
                bArrived = true;
                LogEntityTest(run, FormattableString.Invariant($"B 到達回撥，起步後 {run.Scheduler.ElapsedSeconds - movementStartedAt:0.00} 秒，位置（{b.Pos.X:0.00}, {b.Pos.Y:0.00}）。"));
                tryFinishMovement();
            });

            c.MoveTo(c.Pos + forward * 10, 1.5f, animationId: 13);
            LogEntityTest(run, "A（左）途中改目標；B（中）向前移動並保留朝向；C（右）一秒後主動停止。B 移動 10 單位、速度 4，預計耗時 2.50 秒。");

            run.Scheduler.ScheduleAfter(1, () =>
            {
                targetA += right * 4;

                a.MoveTo(targetA, 4, animationId: 13, onArrived: () =>
                {
                    aArrived = true;
                    LogEntityTest(run, FormattableString.Invariant($"A 到達回撥，起步後 {run.Scheduler.ElapsedSeconds - movementStartedAt:0.00} 秒，位置（{a.Pos.X:0.00}, {a.Pos.Y:0.00}）。"));
                    tryFinishMovement();
                });

                c.StopMoving();
                var stoppedPosition = c.Pos3D;
                LogEntityTest(run, FormattableString.Invariant($"A 已替換移動目標；C 已主動停止，位置（{stoppedPosition.X:0.00}, {stoppedPosition.Y:0.00}）。"));

                run.Scheduler.ScheduleAfter(0.5, () =>
                {
                    CheckEntityTest(run, !c.IsMoving && Vector3.Distance(c.Pos3D, stoppedPosition) < 0.05f,
                        "停止後位置保持不變");
                    stopVerified = true;
                    tryFinishMovement();
                }, "驗證主動停止");
            }, "途中改目標並停止第三個角色");
        }

        private void LogEntityTest(EntityBehaviorRun run, string message)
            => _host.LogRuntime(FormattableString.Invariant($"[實體測試] {run.Scheduler.ElapsedSeconds:0.00} 秒：{message}"));

        private void CheckEntityTest(EntityBehaviorRun run, bool condition, string description)
        {
            if (!condition)
                throw new InvalidOperationException("實體測試未透過：" + description);

            run.Checks++;
            LogEntityTest(run, "透過：" + description);
        }

        internal void StopEntityBehaviorTest() => StopEntityBehaviorTest(null, "宿主停止或場景變化");

        internal bool HasPendingEntityTestCleanup
        {
            get
            {
                lock (_entityTestGate)
                    return _entityBehaviorRun != null && !_entityBehaviorRun.Scheduler.IsRunning &&
                        _entityBehaviorRun.Entities.HasPendingCleanup;
            }
        }

        private void StopEntityBehaviorTest(EntityBehaviorRun expected, string reason)
        {
            EntityBehaviorRun run;
            var waitForWorkerOnly = false;

            lock (_entityTestGate)
            {
                run = _entityBehaviorRun;

                if (run == null || (expected != null && !ReferenceEquals(run, expected)))
                    return;

                if (run.StoppingThreadId != 0)
                {
                    // 外部线程停止时可能正在等待本回调退出；调度线程和重入的清理线程不能反向等待。
                    if (run.Scheduler.IsSchedulerThread || run.StoppingThreadId == Thread.CurrentThread.ManagedThreadId)
                        return;

                    while (!run.CleanupCompleted)
                        Monitor.Wait(_entityTestGate);

                    waitForWorkerOnly = true;
                }
                else
                {
                    run.StoppingThreadId = Thread.CurrentThread.ManagedThreadId;
                    run.CleanupCompleted = false;
                }
            }

            if (waitForWorkerOnly)
            {
                // 清理可能由调度线程自己完成；外部停止还需等当前回调真正退出。
                run.Scheduler.Dispose();
                return;
            }

            // 不能持锁等待线程：正在执行的完成/异常回调也会进入停止入口。
            var previousCleanupErrors = run.CleanupErrors;

            try
            {
                try
                {
                    run.Scheduler.Dispose();
                }
                finally
                {
                    run.Entities.Clear();
                }

                var clean = !run.Scheduler.IsRunning && run.Scheduler.PendingCount == 0 &&
                    !run.Entities.HasPendingCleanup && run.CleanupErrors == previousCleanupErrors;

                foreach (var actor in run.Actors)
                    clean &= !actor.IsActive && !actor.IsMoving;

                if (!clean)
                    _host.LogError($"[實體測試] {reason}，清理檢查未透過；本次回收異常 {run.CleanupErrors - previousCleanupErrors} 次。" +
                        "如仍有待回收實體，可再次點選除錯或執行清理重試。");
                else
                    LogEntityTest(run, $"{reason}，已透過 {run.Checks} 項檢查，排程佇列與角色行為已清理。請另行確認畫面中沒有殘留實體或預兆。");
            }
            finally
            {
                lock (_entityTestGate)
                {
                    run.CleanupCompleted = true;
                    run.StoppingThreadId = 0;

                    if (ReferenceEquals(_entityBehaviorRun, run) && !run.Entities.HasPendingCleanup)
                        _entityBehaviorRun = null;

                    Monitor.PulseAll(_entityTestGate);
                }
            }
        }
    }
}
