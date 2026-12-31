using Simulant.ACT;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.UI.Agent;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Concurrent;
using System.Numerics;
using System.Threading;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Core
{
    /// <summary>防火墙期间的本机模拟技能，独立于副本的启动、停止和判定。</summary>
    internal sealed partial class SimActionService
    {
        private readonly PluginHost _host;
        private readonly object _gate = new object();
        private SimScheduler _scheduler;
        private SimEntityManager _entities;
        private SimEntityManager _encounterEntities;
        private JobActionsBase _jobActions;
        private ActionRequest _lastActionRequest;
        private (EntityIdentity Player, uint Sequence, Vector2 Position)? _castOrigin;
        private (EntityIdentity Player, ActionRequest Request)? _pendingCast;
        /// <summary>繁中服分支新增：這一輪已經警告過「沒有模擬效果」的技能編號（每個只記一次）。</summary>
        private readonly ConcurrentDictionary<uint, byte> _unhandledWarned = new ConcurrentDictionary<uint, byte>();
        /// <summary>
        /// 繁中服分支（2026-12-19）新增（絕 亞歷山大殲滅戰 P4 靜止命令，本機角色的出手紀錄）：已經記成「開始讀條」、還沒記結束的讀條請求，
        /// 以及它是不是讀完了、客戶端有沒有真的在讀（判斷規則在 LocalPlayerCastTracker，有單元測試）。
        /// 和 _pendingCast 一樣只在 _gate 內或 ClearCastTracking 改動。
        /// </summary>
        private readonly LocalPlayerCastTracker _castLog = new LocalPlayerCastTracker();

        internal SimActionService(PluginHost host) => _host = host;

        internal SimEntityManager Entities => _entities;
        internal SimEntityManager EncounterEntities => Volatile.Read(ref _encounterEntities);

        private bool Enabled => _host.FirewallEnabled && _host.PluginReady && !_host.Disposed && !_host.IsSwitchingTerritory;

        internal void BeginSimulation(SimEntityManager encounterEntities, byte? level = null, byte dutyAction = 0)
        {
            lock (_gate)
            {
                if (!Enabled)
                    return;

                Volatile.Write(ref _encounterEntities, encounterEntities);
                _unhandledWarned.Clear();
                if (level.HasValue)
                {
                    EnsureScheduler();
                    PrepareSimPlayer(level.Value);
                }
                ShowDutyAction(dutyAction);
            }
        }

        internal void EndSimulation(SimEntityManager encounterEntities)
        {
            lock (_gate)
            {
                if (ReferenceEquals(_encounterEntities, encounterEntities))
                {
                    try
                    {
                        ResetCore(endingSimulation: true);
                    }
                    finally
                    {
                        HideDutyAction(); // 排程停了才收，免得「啟用」又跑一次。
                    }
                }
            }
        }

        /// <summary>
        /// 暫停練習者技能那一邊的排程（週期效果、自動攻擊等）；繁中服分支新增，模擬重播暫停時和副本的排程一起停。
        /// </summary>
        internal void PauseSimulation()
        {
            lock (_gate)
                _scheduler?.Pause();
        }

        /// <summary>恢復 <see cref="PauseSimulation"/> 暫停的排程，並在這一邊的排程上用剩餘時間重送狀態（繁中服分支新增）。</summary>
        internal void ResumeSimulation()
        {
            lock (_gate)
            {
                var scheduler = _scheduler;
                var entities = _entities;
                if (scheduler == null)
                    return;
                scheduler.Resume();
                if (entities != null)
                    scheduler.ScheduleAfter(0, entities.RefreshStatusTimers, "恢復模擬：重送練習者的狀態");
            }
        }

        internal void ResetCooldowns()
        {
            if (!_host.FirewallEnabled)
                return;

            try
            {
                var connection = GameInterop.Connection;
                connection?.RunInFrame(() => ClearCooldownGroups(ActionManager.Instance.ThrowIfNull(), connection));
            }
            catch (Exception error)
            {
                _host.LogWarning("重置技能冷卻失敗：" + error.Message);
            }
        }

        private static void ClearCooldownGroups(ActionManager manager, GameConnection connection)
        {
            var cooldowns = manager._cooldowns;
            var emptyCooldowns = new byte[cooldowns.Length * RecastDetail.Size];
            if (connection.Memory.WriteBytes(cooldowns.Ptr, emptyCooldowns) != emptyCooldowns.Length)
                throw new InvalidOperationException("未能完整重置技能冷卻。");
        }

        private void EnsureScheduler()
        {
            if (_scheduler != null)
                return;

            ClearActionEntities();
            if (_entities != null)
                throw new InvalidOperationException("上次模擬的本機技能尚未清理。");

            _scheduler = new SimScheduler((error, node) => _host.LogWarning("模擬技能失敗：" + error.Message));
            _entities = new SimEntityManager(_host.EntitySpawner, error => _host.LogWarning("清理模擬技能狀態失敗：" + error.Message))
            {
                Scheduler = _scheduler,
                CombatLog = new SimCombatLog(() => _host.Configuration.GenerateActLogs, XivNetworkLog.WriteLine, _host.LogWarning)
            };
            _scheduler.Start();
            StartPlayerTicks(_scheduler, _entities);
        }

        /// <summary>按发送顺序处理本机技能请求，并检查本机读条期间的位移。</summary>
        internal void HandleActionRequests(ActionRequest[] requests, uint dropped)
        {
            lock (_gate)
            {
                HandleActionRequestsCore(requests, dropped);
                // 繁中服分支（2026-12-19，絕 亞歷山大殲滅戰 P4 靜止命令）：讀條請求不再等待結算時（讀完、取消、被打斷、換成下一招），
                // 在本機角色的出手紀錄裡結束這段讀條。HandleActionRequestsCore 結束讀條的路徑很多，統一在這裡比對，不逐一修改原作者的程式。
                // 讀條的位移追蹤（_castOrigin）對上這段讀條的序號，表示客戶端確實在讀；從來沒對上又沒讀完的（例如請求被退回）不留紀錄。
                if (_castLog.Current is ActionRequest logged && _castOrigin.HasValue && _castOrigin.Value.Sequence == logged.SourceSequence)
                    _castLog.MarkSeen(logged);
                FinishLoggedCast(_castLog.EndIfNotPending(_pendingCast?.Request));
            }
        }

        private void HandleActionRequestsCore(ActionRequest[] requests, uint dropped)
        {
            ushort cancelSequence = 0;
            foreach (var request in requests)
            {
                _host.LogVerbose(request.ToString());
                if (request.Kind == ActionRequestKind.Countdown)
                {
                    var start = request.Countdown;
                    AgentCountDownSettingDialog.Instance().StartCountdown(start.InitiatorId, start.Seconds,
                        start.FromTextCommand != 0, start.RecordReadyCheck);
                    var encounter = EncounterEntities;
                    if (encounter?.StartAfterCountdown is Action begin)
                    {
                        encounter.StartAfterCountdown = null;
                        encounter.Scheduler.ScheduleAfter(start.Seconds, begin, "倒計時結束，開始戰鬥");
                    }
                }
                else if (request.Kind == ActionRequestKind.CountdownCancel)
                    AgentCountDownSettingDialog.Instance().CancelCountdown(request.Countdown.InitiatorId);
                else if (request.Kind == ActionRequestKind.CancelCast)
                    cancelSequence = _lastActionRequest?.SourceSequence ?? 0;
                else if (request.Kind == ActionRequestKind.Normal || request.Kind == ActionRequestKind.Ground ||
                    request.Kind == ActionRequestKind.TargetedGround)
                    _lastActionRequest = request;
            }

            // 主动取消包没有请求序号。丢包时无法确定它前面的技能请求，跳过这批主动取消。
            if (dropped != 0)
            {
                _lastActionRequest = null;
                cancelSequence = 0;
            }

            var player = Enabled ? _host.EntityProvider.GetMyself() : null;
            if (player == null)
            {
                ClearCastTracking();
                return;
            }

            EnsureScheduler();

            var previousPending = _pendingCast?.Request;
            QueueCapturedActions(player, requests);
            var cast = player.Native.CastInfo;
            var sequence = cast.SourceSequence.Get();
            var actionId = cast.ActionId.Get();
            var actionType = cast.ActionType.Get();
            var requestForCast = _lastActionRequest;
            var casting = (bool)cast.IsCasting;
            if (_pendingCast.HasValue)
            {
                var pending = _pendingCast.Value;
                var request = pending.Request;
                var matches = sequence == request.SourceSequence && actionId == request.ActionId &&
                    actionType == (byte)request.ActionType;
                if (dropped != 0 || pending.Player != player.Identity || cancelSequence == request.SourceSequence ||
                    (ushort)cast.ResponseSourceSequence.Get() == request.SourceSequence)
                {
                    _pendingCast = null;
                }
                else if (casting && matches)
                {
                    if (RejectLockedAction(player, request))
                    {
                        _pendingCast = null;
                        _castOrigin = null;
                        return;
                    }

                    requestForCast = request;
                }
                else if (ReferenceEquals(request, previousPending))
                {
                    _pendingCast = null;
                    if (!casting && matches)
                    {
                        var total = cast.TotalCastTime.Get();
                        if (total > 0 && cast.CurrentCastTime.Get() >= total)
                            QueueCapturedResult(player, request);
                    }
                }
            }
            if (!casting || sequence == 0 || (ushort)cast.ResponseSourceSequence.Get() == sequence ||
                requestForCast == null || requestForCast.SourceSequence != sequence ||
                requestForCast.ActionId != actionId || (byte)requestForCast.ActionType != actionType)
            {
                _castOrigin = null;
                return;
            }

            var position = player.Pos;
            var origin = _castOrigin;
            if (!origin.HasValue || origin.Value.Player != player.Identity || origin.Value.Sequence != sequence)
            {
                origin = (player.Identity, sequence, position);
                _castOrigin = origin;
            }

            var byRequest = cancelSequence == sequence;
            var slidecastWindow = _host.Configuration.SlidecastWindow;
            // CastInfo 记录本次读条确定的总时长和当前进度，滑步按两者的差判断。
            var remaining = cast.TotalCastTime.Get() - cast.CurrentCastTime.Get();
            // 用施法期间的水平位置变化判定，转向和亚厘米的坐标抖动不计入。
            var byMovement = remaining > slidecastWindow &&
                Vector2.DistanceSquared(position, origin.Value.Position) > 0.0001f;
            if (!Enabled)
                return;
            if (!byRequest && !byMovement)
            {
                if (remaining <= slidecastWindow && _pendingCast?.Request.SourceSequence == sequence)
                {
                    var request = _pendingCast.Value.Request;
                    _pendingCast = null;
                    QueueCapturedResult(player, request);
                }
                return;
            }

            var cancelled = false;
            GameInterop.Connection?.RunInFrame(() =>
            {
                // 同一帧核对并取消，避免期间开始新读条、确认技能或走进滑步窗口。
                if (!cast.IsCasting || cast.SourceSequence.Get() != sequence || cast.ActionId.Get() != actionId ||
                    (ushort)cast.ResponseSourceSequence.Get() == sequence ||
                    (!byRequest && cast.TotalCastTime.Get() - cast.CurrentCastTime.Get() <= slidecastWindow))
                    return;

                player.ActorControl(ActorControlCategory.CancelCast, a2: actionType, a3: actionId, a4: 1);
                cancelled = true;
            });
            if (cancelled)
            {
                if (_pendingCast?.Request.SourceSequence == sequence)
                    _pendingCast = null;
                _host.LogVerbose($"[詠唱取消] 技能={actionId} 序號={sequence} 原因={(byRequest ? "主動取消" : "移動")}");
            }
        }

        internal void ClearCastTracking()
        {
            // 繁中服分支（2026-12-19）：不再追蹤讀條時，出手紀錄裡的讀條也一起結束。
            FinishLoggedCast(_castLog.End());
            _lastActionRequest = null;
            _castOrigin = null;
            _pendingCast = null;
        }

        private void QueueCapturedActions(Character player, ActionRequest[] requests)
        {
            foreach (var request in requests)
            {
                if (request.Kind == ActionRequestKind.StatusOff)
                {
                    _entities.ReconcileCancelledStatus(player, request.StatusId, request.StatusSourceId);
                    EncounterEntities?.ReconcileCancelledStatus(player, request.StatusId, request.StatusSourceId);
                    continue;
                }

                if (request.Kind == ActionRequestKind.PetCommand)
                {
                    QueueCapturedResult(player, request);
                    continue;
                }

                if (request.Kind == ActionRequestKind.CancelCast || request.SourceSequence == 0 ||
                    (request.ActionType != ActionType.Action && request.ActionType != ActionType.GeneralAction))
                    continue;

                if (RejectLockedAction(player, request))
                    continue;

                // 通用极限技需要先按量表找到实际技能，再交给原生咏唱时间计算。
                var actionId = request.ActionType == ActionType.Action
                    ? request.ActionId
                    : EncounterEntities?.GetLimitBreakActionId(request) ?? 0;
                // 按客户端修正后的时间分流。光速等效果把时长减到零时直接结算。
                // 繁中服分支（2026-12-19）：修正後的讀條毫秒數留下來給出手紀錄用（原本只比較是否大於零，呼叫次數不變）。
                var castMilliseconds = actionId != 0 ? ActionManager.GetAdjustedCastTime(ActionType.Action, actionId) : 0;
                request.RequiresCast = castMilliseconds > 0;
                if (request.RequiresCast)
                {
                    _pendingCast = (player.Identity, request);
                    // 繁中服分支（2026-12-19，絕 亞歷山大殲滅戰 P4 靜止命令）：記下本機角色開始讀條；結束在 HandleActionRequests 比對。
                    BeginLoggedCast(request, castMilliseconds / 1000.0);
                }
                else
                    QueueCapturedResult(player, request);
            }
        }

        private void QueueCapturedResult(Character player, ActionRequest request)
        {
            // 繁中服分支（2026-12-19）：出手紀錄裡的這段讀條是讀完的（不是被取消），結束時間取到讀條條走完。
            _castLog.MarkCompleted(request);
            if (Enabled)
                _scheduler.ScheduleAfter(0, () => ExecuteCapturedAction(player, request), "結算本機技能請求");
        }

        private JobActionsBase SelectJobActions(Job job) => _jobActions = JobActionsBase.For(job);

        private void ExecuteCapturedAction(Character player, ActionRequest request)
        {
            if (!Enabled || !player.IsAlive || _host.EntityProvider.GetMyself()?.Identity != player.Identity || player.Hp == 0)
                return;

            if (request.Kind == ActionRequestKind.PetCommand)
            {
                var command = (PetCommand)request.ActionId;
                if (_entities.TryHandlePetCommand(player, command, request.GroundPosition) && command == PetCommand.回收)
                    SelectJobActions(player.Job)?.OnPetDismissed();
                return;
            }

            // 技能请求入队后可能受到眩晕，结算前再核对一次。
            if (RejectLockedAction(player, request))
                return;

            // 繁中服分支（2026-12-19，絕 亞歷山大殲滅戰 P4 靜止命令）：記下本機角色用了技能（包含外掛自己結算的、沒有模擬效果的與極限技）。
            // 讀條技能在開始讀條時已經記成一段讀條，這裡只記瞬發的。
            if (!request.RequiresCast)
                LogLocalPlayerAction(request.ActionId, LocalPlayerActionKind.Instant);

            var job = player.Job;
            var jobActions = SelectJobActions(job);
            var encounter = EncounterEntities;
            if (encounter?.TryUseLimitBreak(player, request) == true)
                return;
            if (TryUseDutyAction(player, request))
                return;

            ResolveCapturedAction(player, request, job, jobActions);
        }

        private void ResolveCapturedAction(Character player, ActionRequest request, Job job, JobActionsBase jobActions)
        {
            if (request.Kind == ActionRequestKind.Normal && ReferenceEquals(PluginHost.Instance, _host) &&
                GeneralActions.TryHandleAction(request))
                return;
            if (request.ActionType == ActionType.Action && ReferenceEquals(PluginHost.Instance, _host) &&
                jobActions?.TryHandleAction(player, request) == true)
                return;
            if (request.ActionType != ActionType.Action)
                return;

            if (request.Kind == ActionRequestKind.Normal && request.ActionId == SimEntityManager.GetInvulnerability(job).Action)
            {
                if (!_entities.UseInvulnerability(_entities.Attach(player), request))
                    player.RejectActionResult(request, 582);
                return;
            }

            // 繁中服分支新增（2026-12-19）：按了外掛沒有模擬的技能時記一次警告，方便找出漏掉的技能
            // （例如等級 80 的副本裡，遊戲送的是升級前的編號）。
            if ((request.Kind == ActionRequestKind.Normal || request.Kind == ActionRequestKind.Ground ||
                 request.Kind == ActionRequestKind.TargetedGround) && _unhandledWarned.TryAdd(request.ActionId, 0))
                _host.LogWarning($"技能 {request.ActionId}（{job}）沒有模擬效果，按了不會有作用。");
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增（絕 亞歷山大殲滅戰 P4 靜止命令）：本機角色出手紀錄寫在副本那一邊的管理器上，時間取副本的排程器
        /// （和預設的時間軸相同）；沒有副本在跑時不記。先讀時間再進紀錄的鎖，不在任何鎖內呼叫別的鎖。
        /// 本人旁觀（示範模式與重播，PlayerActionsBlocked）時也不記：本人不是練習者，他的一般動作（衝刺等）和普攻不能算成練習者出手；
        /// 重播時練習者的出手由重播驅動照紀錄寫入。
        /// 繁中服分支（2026-12-19）審查第二輪：重播另外看 ReplayPlayback.Current。PlayerActionsBlocked 要等替身就位（AnnounceDemo）才設定，
        /// 原本重播開始後的準備階段仍會把旁觀者本人的動作記進出手紀錄；重播從頭到尾只用紀錄裡的 LA 行。
        /// </summary>
        private static bool TryGetLocalActionLog(SimEntityManager encounter, out LocalPlayerActionLog log, out double now)
        {
            var scheduler = encounter?.Scheduler;
            if (scheduler == null || encounter.PlayerActionsBlocked || Simulant.SimReplay.ReplayPlayback.Current != null)
            {
                log = null;
                now = 0;
                return false;
            }

            log = encounter.LocalPlayerActions;
            now = scheduler.ElapsedSeconds;
            return true;
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增：記一筆本機角色的瞬發技能或普攻，同時寫進重播檔（LA 行，重播時照樣寫回出手紀錄）。
        /// 可在任一執行緒呼叫。
        /// </summary>
        private void LogLocalPlayerAction(uint actionId, LocalPlayerActionKind kind)
        {
            if (!TryGetLocalActionLog(EncounterEntities, out var log, out var now))
                return;

            log.Record(now, actionId, kind);
            Simulant.SimReplay.ReplayCapture.Current?.LocalPlayerAction(new LocalPlayerActionRecord(now, now, actionId, kind));
        }

        /// <summary>繁中服分支（2026-12-19）新增：記一段本機角色開始讀條；在 _gate 內呼叫。</summary>
        private void BeginLoggedCast(ActionRequest request, double expectedSeconds)
        {
            if (!TryGetLocalActionLog(EncounterEntities, out var log, out var now))
            {
                FinishLoggedCast(_castLog.End());
                return;
            }

            // 新的讀條開始，表示上一段已經結束（正常情況下比對時已經結束過）。
            FinishLoggedCast(_castLog.Begin(request));
            log.BeginCast(request, now, request.ActionId, expectedSeconds);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增：結束出手紀錄裡的那段讀條（讀完或取消），整段寫進重播檔（LA 行）；
        /// 客戶端從來沒有真的開始讀、也沒有讀完的直接丟掉。在 _gate 內或 ClearCastTracking 呼叫。
        /// </summary>
        private void FinishLoggedCast(LocalPlayerCastEnd end)
        {
            if (end.IsNone || !TryGetLocalActionLog(EncounterEntities, out var log, out var now))
                return;

            if (end.Discard)
                log.DiscardCast(end.Request);
            else if (log.EndCast(end.Request, now, end.Completed, out var record))
                Simulant.SimReplay.ReplayCapture.Current?.LocalPlayerAction(record);
        }

        private bool RejectLockedAction(Character player, ActionRequest request)
        {
            // 繁中服分支新增：示範模式下本人只旁觀，技能一律退回（衝刺等一般動作不受影響）。
            var spectating = request.ActionType == ActionType.Action && EncounterEntities?.PlayerActionsBlocked == true;
            if (!spectating && !player.AreActionsLocked())
                return false;

            player.RejectActionResult(request, 572);
            return true;
        }

        internal void Reset()
        {
            lock (_gate)
            {
                // 這裡會放掉這一場的記錄，之後 EndSimulation 就不會再進來收按鈕。
                try
                {
                    ResetCore(endingSimulation: false);
                }
                finally
                {
                    HideDutyAction();
                }
            }
        }

        private void ResetCore(bool endingSimulation, bool keepEncounter = false)
        {
            // 先停本机调度，避免在清理状态或量谱时还有一个技能正在结算。
            _scheduler?.Dispose();
            _scheduler = null;
            if (!keepEncounter)
                Volatile.Write(ref _encounterEntities, null);
            ClearCastTracking();
            var jobActions = _jobActions;
            _jobActions = null;

            try
            {
                if (jobActions != null)
                {
                    var player = endingSimulation && Enabled && ReferenceEquals(PluginHost.Instance, _host)
                        ? _host.EntityProvider.GetMyself()
                        : null;

                    var canWritePlayerState = player != null && ReferenceEquals(jobActions, JobActionsBase.For(player.Job));
                    jobActions.OnSimEnd(canWritePlayerState);
                }
            }
            finally
            {
                ClearActionEntities();
            }
        }

        private void ClearActionEntities()
        {
            _entities?.Clear();
            if (_entities?.HasPendingCleanup != true)
                _entities = null;
        }
    }
}
