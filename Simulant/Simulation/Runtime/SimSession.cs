using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core.Logging;
using Simulant.Game;
using CharacterModes = Simulant.Game.FFCS.Client.Game.Character.CharacterModes;
using Simulant.SimReplay;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Simulant.Simulation.Runtime
{
    public sealed class SimSession : IDisposable
    {
        private enum RoundState
        {
            Inactive,
            Started,
            Finished
        }

        private static readonly DirectorCommand[] WipeCommands =
        {
            DirectorCommand.FadeOut,
            DirectorCommand.ClearBattleTalk,
            DirectorCommand.Reset,
            DirectorCommand.Ready,
            DirectorCommand.Recommence
        };

        private readonly PluginHost _host;
        private SimPresetBase _run;
        private readonly SimEntityManager _entityManager;
        private readonly SimPresetBase _preset;
        private readonly object _lifecycleLock = new object();
        private SimScheduler _scheduler;
        private CancellationTokenSource _combatWait;
        // 機制失敗或正常演完後，場上的東西留給使用者看，到停止或開始下一輪才清理。
        private int _sceneRetained;
        private volatile bool _waymarksPendingCleanup;
        private volatile IReadOnlyList<ushort?> _initialMapEffects;
        private int _nextMapEffectToRestore;
        private int _environmentWorld;
        private volatile bool _disposed;
        private RoundState _roundState;
        private int _stopping;

        public int RandomSeed { get; }
        /// <summary>
        /// 繁中服分支（2026-12-19）：建立會話時傳入的預設，也就是介面上的那一個（重播時是重播新建的實例），取區域編號、開始階段與名稱用。
        /// 注意不是執行那一輪的實例：<see cref="Start"/> 會用 <see cref="SimPresetBase.CreateRun"/> 另外建立一個（_run），
        /// 預設在執行中改的狀態只在那個實例上。要不要停止後重新載入場地，讀 <see cref="ReloadZoneAfterStop"/>。
        /// </summary>
        internal SimPresetBase Preset => _preset;

        // 繁中服分支（2026-12-19）：清理時從執行實例讀到的 ReloadZoneAfterStop（1＝要求過）。
        // 原本介面讀 Preset（介面上的模板）的 ReloadZoneAfterStop，模板從來不執行，所以永遠是 false，停止後從來沒有重新載入場地。
        // 執行實例在清理時就被清掉（_run 設成 null），所以在清理當下記下來；在 Start 重設。
        private int _reloadZoneAfterStop;

        /// <summary>
        /// 繁中服分支（2026-12-19）：這一輪的執行實例要求停止後重新載入場地（<see cref="SimPresetBase.ReloadZoneAfterStop"/>）。
        /// 清理時記下，之後 _run 被清掉也保留：涵蓋使用者停止、自然結束（FinishTimeline 在排程執行緒上清理）與清理失敗後再停止一次。
        /// 還沒清理時讀執行實例目前的值。
        /// </summary>
        internal bool ReloadZoneAfterStop => Volatile.Read(ref _reloadZoneAfterStop) != 0 ||
            (Volatile.Read(ref _run)?.ReloadZoneAfterStop ?? false);

        /// <summary>
        /// 繁中服分支（2026-12-19）：這一輪開始時的世界序號（<see cref="PluginHost.WorldGeneration"/>）。
        /// 停止後世界序號還是這個值，代表這一輪之後區域沒有重新載入過，要求的重新載入還沒做。
        /// </summary>
        internal int StartedWorld => _environmentWorld;
        public bool IsRunning => _scheduler?.IsRunning == true;
        private int _exerciseCompleted;
        // UI 端只接手一次停止與場地復原，避免清理失敗時每半秒重試。
        // 繁中服分支（使用者決定 2026-12-31）：一般練習演完後保留場地，等使用者停止；只有重播播到結尾時自動接手清理。
        internal bool TakeCompletedStop() => _replay != null && Interlocked.CompareExchange(ref _exerciseCompleted, 2, 1) == 1;
        /// <summary>本輪練習已演完（預設呼叫了完成通知）。</summary>
        internal bool ExerciseCompleted => Volatile.Read(ref _exerciseCompleted) != 0;
        internal bool HasPendingCleanup => _entityManager.HasPendingCleanup || _waymarksPendingCleanup ||
            _initialMapEffects != null || _host.EnvironmentService.ScreenBorrowed || Volatile.Read(ref _sceneRetained) != 0;
        internal long RestartNotBefore { get; private set; }

        internal static int DelayMillisecondsUntil(long timestamp)
            => (int)Math.Ceiling(Math.Max(0, timestamp - Stopwatch.GetTimestamp()) * 1000d / Stopwatch.Frequency);

        /// <param name="replay">
        /// 繁中服分支（模擬重播）：照這份紀錄重播；這時不記錄重播檔，判定延遲、隊員行為、失誤致死用紀錄的值。
        /// </param>
        internal SimSession(PluginHost host, SimPresetBase preset, int? randomSeed = null, ReplayPlayback replay = null)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _preset = preset ?? throw new ArgumentNullException(nameof(preset));
            _replay = replay;

            _entityManager = new SimEntityManager(_host.EntitySpawner,
                ex => _host.LogError("清理模擬實體失敗：" + ex))
            {
                CombatLog = new SimCombatLog(() => _host.Configuration.GenerateActLogs, XivNetworkLog.WriteLine, _host.LogWarning),
                EnemyList = new SimEnemyList(_host)
            };

            RandomSeed = randomSeed ?? (BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & int.MaxValue);
        }

        private void FinishTimeline()
        {
            if (Volatile.Read(ref _sceneRetained) != 0)
                return;

            // 在排程執行緒上：不等寫檔完成，背景會寫完並關檔。
            EndRecording("completed", string.Empty, waitMilliseconds: 0);
            if (_replay == null)
            {
                RetainCompletedScene();
                return;
            }

            EndReplay("completed", string.Empty);
            _scheduler.Cancel();
            // 自然收尾时保留场地标点，显式停止时再清除并发送重开通知。
            Cleanup(clearWaymarks: false);
            // 自然播完也要讓 UI 接手清理標點和場地。重播啟動時已取消連續練習。
            Volatile.Write(ref _exerciseCompleted, 1);
        }

        /// <summary>
        /// 繁中服分支（使用者決定 2026-12-31，取代 2026-12-22 的自動清場）：練習演完時只結束錄影並脫離戰鬥，
        /// 角色、標點與場地都留著，到使用者停止、開始下一輪或換預設時才清理（和機制失敗後相同）。
        /// 時間軸在原本清場的那一刻停住，所以之後不會再有判定、持續傷害或普攻。在排程執行緒上呼叫。
        /// </summary>
        private void RetainCompletedScene()
        {
            // 先記下狀態再停排程：介面看到「沒在執行」時，已經讀得到這一輪是演完而不是失敗。
            Volatile.Write(ref _sceneRetained, 1);
            Volatile.Write(ref _exerciseCompleted, 1);
            _scheduler.Cancel();
            ReturnScreen("演完後");
            _host.EnvironmentService.ReleaseScreen();
            Interrupt(cancelCasts: true);
            FinishRound();
            _host.LogSim("本輪已演完，紀錄已結束。場地與角色會留著，按「停止模擬」或開始下一輪時才清理。");
        }

        public void Start()
        {
            if (Monitor.IsEntered(_lifecycleLock) || _scheduler?.IsSchedulerThread == true)
                throw new InvalidOperationException("不能在本會話的啟動、停止或時間軸節點內重啟會話，請等待當前呼叫退出後再開始。");

            lock (_lifecycleLock)
            {
                if (_disposed)
                    throw new ObjectDisposedException(nameof(SimSession));

                if (IsRunning)
                    throw new InvalidOperationException("SimSession 已在執行中。");

                var world = _host.WorldGeneration;
                StopCore();

                if (_disposed)
                    throw new ObjectDisposedException(nameof(SimSession));

                if (HasPendingCleanup)
                    throw new InvalidOperationException("上次模擬的實體或場地尚未完全清理，請先停止並重試清理。");

                _environmentWorld = world;
                WaitUntil(RestartNotBefore);
                RestoreDeadPlayer();
                // 繁中服分支（2026-12-19）：上一輪（同一個會話再開始時）記下的重新載入要求不帶到這一輪。
                // 介面每次都建新的會話，這裡是防禦性的；放在上面的 StopCore 之後，它清理上一輪時記下的值才會被清掉。
                Volatile.Write(ref _reloadZoneAfterStop, 0);
                Volatile.Write(ref _exerciseCompleted, 0);
                RestartNotBefore = 0;

                _scheduler = new SimScheduler(HandleFailure, InterruptAfterFailure, FinishRound);
                AttachNodeTrace(_scheduler);

                try
                {
                    _run = _preset.CreateRun(_host);
                    _run.FinishTimeline = FinishTimeline;
                    _run.ExerciseCompleted = () =>
                    {
                        // 只有根預設有此回呼。讓目前的結算節點完整返回，再收尾。
                        // 重播依紀錄的終點或選定段落結束，不截斷舊錄影。
                        if (_replay != null)
                            _replay.OnExerciseCompleted();
                        else
                            _scheduler.ScheduleAfter(0, FinishTimeline, "本輪完成，結束錄影");
                    };
                    // 繁中服分支（模擬重播）：先開始記錄，之後發出的段落亂數、選項、零點都會寫進重播檔。
                    // 重播本身不記錄；改成掛上重播，之後的選項、設定、零點與判定都照紀錄對照。
                    if (_replay == null)
                        _recorder = StartRecording(_preset.DemoSelected && !RecordDemoAsReplay);
                    else
                    {
                        _replay.BindClock(() => _scheduler.ElapsedSeconds);
                        ReplayPlayback.Attach(_replay);
                        _host.LogSim(_replay.DescribeStart(TcBuild.Describe(typeof(PluginMain).Assembly.GetName().Version)));
                    }
                    // 繁中服分支（模擬重播）：機制亂數改成每個段落各自一條，由種子導出；隊員行為仍用上面那條。
                    // 從段落開始重播時，那個段落的亂數從紀錄裡的第幾次開始。
                    SegmentRandom = new SegmentRandomSource(RandomSeed, _replay?.FirstOccurrence);
                    _untracedSegmentRandom = SegmentRandom;
                    _run.UseSegmentRandom(SegmentRandom);
                    // 繁中服分支：隊員行為的亂數導出方式不變，舊重播檔才對得上；走位亂數另外導出，不影響點名。
                    var random = new Random(RandomSeed);
                    _entityManager.BehaviorRandom = new Random(random.Next());
                    _run.MovementRandom = new Random(random.Next());
                    _entityManager.Scheduler = _scheduler;
                    _run.Scheduler = _scheduler;
                    // 行为来自插件全局配置；每次模拟取独立快照，不受窗口编辑或预设切换影响。
                    _entityManager.PlayerBehavior = _replay?.Behavior(_host.Configuration.SimulatedParty)
                        ?? _host.Configuration.SimulatedParty.Copy();
                    // 繁中服分支（2026-12-23）：練習者是近戰時，模擬近戰站他的另一側；遠程、補師讓位時避開他。
                    var run = _run;
                    _entityManager.PracticePlayer = () => PracticePosition(run);
                    // 繁中服分支（網路延遲）：開始時只決定一次，判定與重播標頭用同一個值；重播用紀錄裡的值。
                    _entityManager.SelfJudgementAdvance = _replay?.Latency ?? ChooseLatency(_host.Configuration);
                    _entityManager.DirectorId = _host.ZoneService?.ContentDirectorId ?? 0;
                    _run.Prepare(_entityManager);
                    LogSessionParameters(world);
                    WriteRecordingHeader();

                    _initialMapEffects = _preset.InitialMapEffects;
                    _nextMapEffectToRestore = 0;
                    var slot = 0;
                    if (!ApplyInitialMapEffects(ref slot))
                        throw new OperationCanceledException("模擬所屬區域已變更。");

                    var waymarks = _preset.Waymarks;
                    if (waymarks != null)
                    {
                        // 写入中途失败也要清理标点。
                        _waymarksPendingCleanup = true;
                        GameMarkers.PlaceWaymarks(waymarks);
                        _entityManager.CombatLog.Waymarks(waymarks);
                    }

                    // 繁中服分支：只有原作者的副本自動開怪時等進戰日誌（見 SimPresetBase.WaitsForCombatLog）。
                    Action onPartyReady = null;
                    if (_host.Configuration.GenerateActLogs && _run.WaitsForCombatLog)
                    {
                        _combatWait = new CancellationTokenSource();
                        var cancellation = _combatWait.Token;
                        onPartyReady = () => WaitForCombatLog(cancellation);
                    }
                    else
                        PreparePlayer();
                    if (_recorder != null)
                    {
                        _recorder.BeginSampling(_scheduler, _run);
                        _host.LogSim((_recorder.DiagnosticsOnly ? "示範除錯軌跡：" : "本場重播檔：") + _recorder.FileName);
                    }
                    // 繁中服分支（模擬重播）：重播驅動照紀錄移動八個位子、設定敵人血量、由替身做練習者當時的事。
                    if (_replay != null)
                        new ReplayDriver(_host, _replay, _scheduler, _run, _entityManager, ReachReplayEnd, () => Pause()).Begin();
                    _scheduler.Start(() => _run.Start(onPartyReady));
                }
                catch (Exception error)
                {
                    _roundState = RoundState.Inactive;
                    // 繁中服分支（模擬重播）：開始失敗時重播檔記成錯誤與原因，不是一般的停止。
                    EndRecording("error", "開始模擬失敗：" + error.Message, waitMilliseconds: 3000);
                    EndReplay("error", "開始重播失敗：" + error.Message);
                    StopCore();
                    throw;
                }
            }
        }

        /// <summary>
        /// 本機角色若仍是倒地狀態就恢復（繁中服分支新增）。模擬中的陣亡會把本機角色切到死亡模式，
        /// 這個狀態只存在於本機客戶端，伺服器不會幫忙解除；所以每一輪結束與開始時都檢查一次。
        /// 防火牆關閉時代表角色狀態來自真實伺服器，不處理。
        /// </summary>
        private void RestoreDeadPlayer()
        {
            try
            {
                if (!_host.FirewallEnabled)
                    return;

                var player = _host.EntityProvider.GetMyself();
                if (player == null || !player.IsAlive || (player.Hp != 0 && player.Mode != CharacterModes.Dead))
                    return;

                if (player.Hp == 0)
                    player.SetNetworkVitals(player.MaxHp, checked((ushort)player.MaxMp));
                player.ActorControl(ActorControlCategory.SetCharacterMode, (uint)CharacterModes.Normal);
                player.ActorControl(ActorControlCategory.RaiseAnimation);
                _host.LogSim("本機角色仍為倒地狀態，已恢復為可操作。");
            }
            catch (Exception error)
            {
                _host.LogWarning("恢復本機角色的倒地狀態失敗：" + error.Message + "。如果角色無法操作，請使用「解除卡死」。");
            }
        }

        /// <summary>把時間軸節點的執行情況寫進日誌檔（只在啟用日誌檔時；繁中服分支新增）。</summary>
        private static void AttachNodeTrace(SimScheduler scheduler)
        {
            if (!SimTrace.Enabled)
                return;

            var filter = new NodeTraceFilter();
            // 只有排程執行緒會呼叫，filter 不需要加鎖。
            scheduler.NodeTrace = (name, due, actual) =>
            {
                if (filter.ShouldLog(name, actual, out var suppressed))
                    SimTrace.Write(SimTrace.DescribeNode(name, due, actual, suppressed));
            };
        }

        // ── 重播檔記錄（繁中服分支新增）──
        /// <summary>示範模式也寫成可以重播的檔案。只有離線檢查會打開（遊戲裡示範模式只留除錯軌跡）。</summary>
        internal static bool RecordDemoAsReplay = false;

        private SimReplayRecorder _recorder;
        private DateTime _recordingStartedAt;

        /// <summary>建立本場的重播檔。檔案在這裡同步建立，檔名才不會和緊接著開始的下一場相同；失敗只警告，本場不記錄。</summary>
        private SimReplayRecorder StartRecording(bool diagnostics)
        {
            var kind = diagnostics ? "示範除錯軌跡" : "重播檔";
            try
            {
                var directory = diagnostics ? Path.Combine(_host.ResolveLogDirectory(), SimReplayFiles.DebugFolder)
                    : _host.ResolveReplayDirectory();
                Directory.CreateDirectory(directory);
                try
                {
                    if (diagnostics)
                        SimReplayFiles.PruneDiagnostics(directory);
                    else
                        SimReplayFiles.Prune(directory, SimReplayFiles.Keep - 1);
                }
                catch (Exception)
                { /* 清不掉舊檔不影響本場記錄。 */
                }
                _recordingStartedAt = DateTime.Now;
                var fileName = SimReplayFiles.FileName(_recordingStartedAt, _preset.TerritoryId, RandomSeed);
                var path = SimReplayFiles.UniquePath(directory, diagnostics
                    ? Path.ChangeExtension(fileName, SimReplayFiles.DebugExtension) : fileName);
                var stream = new StreamWriter(path, false, new UTF8Encoding(true));
                SimReplayRecorder recorder;
                try
                {
                    Action<string> report = message => _host.LogWarning(kind + "寫入失敗，本場停止記錄：" + message);
                    recorder = new SimReplayRecorder(new SimReplayWriter(() => stream, report), () => _scheduler.ElapsedSeconds,
                        Path.GetFileName(path), report, diagnostics);
                }
                catch
                {
                    // 寫入器或記錄器建立失敗：關掉已經開啟的檔案，不留下鎖住的空檔。
                    stream.Dispose();
                    throw;
                }
                // 一開始就綁定這一場，準備階段施加的狀態也能把隊員寫成位子編號。
                recorder.Bind(_run);
                if (!diagnostics)
                {
                    if (_host.Configuration.CaptureReplayFailures)
                    {
                        var pictures = new FailureCapture(path, _host.GameProcessId, message => _host.LogWarning(message));
                        recorder.OnFailure = pictures.Request;
                    }
                    ReplayCapture.Attach(recorder);
                }
                return recorder;
            }
            catch (Exception error)
            {
                _host.LogWarning("無法建立" + kind + "，本場不記錄：" + error.Message);
                return null;
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-23）新增：練習者活著時傳回他的位置，以及他是不是近戰 DPS；示範模式與重播（自己的位子是替身）傳回 null。
        /// </summary>
        private (bool Melee, System.Numerics.Vector2 Pos)? PracticePosition(SimPresetBase run)
        {
            if (_replay != null || run.ReplayDemo)
                return null;

            var party = run.ReplayParty;
            var self = run.ReplaySelf;
            var actor = party != null && self >= 0 && self < party.Count ? party[self] : null;
            if (actor?.IsActive != true || actor.Entity.Hp == 0)
                return null;
            return (SimJobActions.For(actor.Job)?.Melee == true && !SimEntityManager.IsTankJob(actor.Job), actor.Pos);
        }

        /// <summary>重現本場需要的條件。選項、段落亂數與零點由各處掛勾另外寫入。</summary>
        private void WriteRecordingHeader()
        {
            var recorder = _recorder;
            if (recorder == null)
                return;

            var config = _host.Configuration;
            var behavior = _entityManager.PlayerBehavior;
            recorder.Header("plugin", TcBuild.Describe(typeof(PluginMain).Assembly.GetName().Version));
            recorder.Header("client", ClientLayout.Active.DisplayName);
            recorder.Header("preset", _preset.GetType().FullName);
            recorder.Header("presetName", _preset.Name);
            recorder.Header("territory", _preset.TerritoryId.ToString(CultureInfo.InvariantCulture));
            recorder.Header("level", _preset.Level.ToString(CultureInfo.InvariantCulture));
            recorder.Header("seed", RandomSeed.ToString(CultureInfo.InvariantCulture));
            recorder.Header("self", _run.ReplaySelf.ToString(CultureInfo.InvariantCulture));
            recorder.Header("demo", _run.ReplayDemo ? "1" : "0");
            // 繁中服分支（網路延遲）：記實際採用的判定延遲（底值＋網路），重播照這個值；網路的部分另記，只供參考。
            recorder.Header("latency", _entityManager.SelfJudgementAdvance.ToString("0.###", CultureInfo.InvariantCulture));
            if (_networkLatencyMs.HasValue)
                recorder.Header("networkLatency", _networkLatencyMs.Value.ToString(CultureInfo.InvariantCulture));
            recorder.Header("slidecast", config.SlidecastWindow.ToString("0.###", CultureInfo.InvariantCulture));
            recorder.Header("deathOnFailure", config.DeathOnFailure ? "1" : "0");
            // 隊員的職業由練習者的職業決定（其餘依職能依序挑），重播時用同一個職業才會是同一組隊員。
            var job = _host.EntityProvider.GetMyself()?.Job;
            if (job.HasValue)
                recorder.Header("job", ((byte)job.Value).ToString(CultureInfo.InvariantCulture));
            // 繁中服分支（2026-12-23）：加上 uptime，重播時才知道要不要套用新的走位與減傷規則。
            recorder.Header("behavior", FormattableString.Invariant(
                $"attack={behavior.AttackTarget};idleRadius={behavior.IdleRadius:0.##};routeAngle={behavior.RouteAngleDegrees:0.##};delayArrival={behavior.DelayArrival};uptime={(behavior.UptimePositioning ? 1 : 0)};tether={(behavior.LightTetherRange ? 1 : 0)};morn={(behavior.MornAfahHpCheck ? 1 : 0)};exa={(behavior.RandomExaflareLight ? 1 : 0)}"));
            recorder.Header("started", _recordingStartedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            recorder.Header("file", recorder.FileName);
        }

        /// <summary>寫入結果並關檔。結果以第一次呼叫為準（例如機制失敗之後再按停止，結果仍是失敗）。</summary>
        /// <param name="waitMilliseconds">最多等寫完幾毫秒；從排程執行緒呼叫時傳 0，不拖住時間軸。</param>
        private void EndRecording(string result, string reason, int waitMilliseconds)
        {
            var recorder = Interlocked.Exchange(ref _recorder, null);
            if (recorder == null)
                return;

            recorder.End(result, reason, SegmentRandom?.Issued ?? Array.Empty<SegmentStreams>(), waitMilliseconds);
            ReplayCapture.Detach(recorder);
        }

        // ── 重播（繁中服分支新增）──
        private readonly ReplayPlayback _replay;

        /// <summary>這一場是重播時的重播；一般模擬為 null。</summary>
        internal ReplayPlayback Replay => _replay;

        internal void SetReplayRate(double rate)
        {
            var scheduler = _scheduler;
            if (_replay == null || scheduler == null || scheduler.ReplayRate == rate)
                return;
            scheduler.ReplayRate = rate;

            // 進行中的讀條由客戶端照真實時間走，要跟著換成新速度；之後開始的讀條在送出時換算。
            var entities = _entityManager;
            if (!IsRunning || entities == null)
                return;
            scheduler.ScheduleAfter(0, () =>
            {
                foreach (var actor in entities.SnapshotActors())
                {
                    try
                    {
                        actor.RescaleCast();
                    }
                    catch (Exception error)
                    {
                        _host.LogWarning("切換播放速度時更新讀條失敗：" + error.Message);
                    }
                }
            }, "切換播放速度：更新讀條");
        }

        /// <summary>是否暫停中（重播的浮動視窗用）。</summary>
        internal SimPresetBase QuickRun => Volatile.Read(ref _run);
        internal bool IsPaused => _scheduler?.IsPaused == true;

        /// <summary>
        /// 暫停（繁中服分支新增，模擬重播）：副本的排程器與練習者技能的排程器一起停，時鐘不走、沒有節點執行。
        /// </summary>
        internal bool Pause()
        {
            var scheduler = _scheduler;
            if (scheduler == null || !IsRunning || scheduler.IsPaused)
                return false;
            scheduler.Pause();
            _host.EnvironmentService.HoldScreen(true);
            HoldScreen(true);
            _host.PlayerActions.PauseSimulation();
            if (_replay != null)
                _replay.Paused = true;
            _host.LogSim("模擬已暫停。");
            return true;
        }

        /// <summary>繁中服分支（2026-12-31）：暫停時歸還演出藏起來的介面與鏡頭，恢復之前也不再借；失敗只記警告，不影響暫停。</summary>
        private void HoldScreen(bool held)
        {
            try
            {
                Volatile.Read(ref _run)?.HoldScreen(held);
            }
            catch (Exception error)
            {
                _host.LogWarning("暫停時還原介面與鏡頭失敗：" + error.Message);
            }
        }

        /// <summary>
        /// 從暫停恢復：先讓排程器繼續，再在排程執行緒上用剩餘時間重送所有狀態與進行中的讀條，客戶端的倒數才會和排程相同。
        /// </summary>
        internal bool Resume()
        {
            var scheduler = _scheduler;
            if (scheduler == null || !IsRunning || !scheduler.IsPaused)
                return false;
            if (_replay != null)
                _replay.Paused = false;
            _host.EnvironmentService.HoldScreen(false);
            HoldScreen(false);
            scheduler.Resume();
            _host.PlayerActions.ResumeSimulation();
            var entities = _entityManager;
            scheduler.ScheduleAfter(0, () =>
            {
                entities.RefreshStatusTimers();
                foreach (var actor in entities.SnapshotActors())
                {
                    try
                    {
                        actor.RefreshCast();
                    }
                    catch (Exception error)
                    {
                        _host.LogWarning("恢復時重送讀條失敗：" + error.Message);
                    }
                }
            }, "恢復模擬：重送狀態與讀條");
            _host.LogSim("模擬已恢復。");
            return true;
        }

        /// <summary>重播播到紀錄（或段落）的結尾：當成自然結束收尾，保留場地。在排程執行緒上呼叫。</summary>
        private void ReachReplayEnd()
        {
            EndReplay("completed", "到達紀錄的結尾");
            FinishTimeline();
        }

        /// <summary>重播結束：寫總結並卸下。只有第一次呼叫有效。</summary>
        private void EndReplay(string result, string reason)
        {
            var replay = _replay;
            if (replay == null || ReplayPlayback.Current != replay)
                return;

            try
            {
                replay.Finish(result, reason);
            }
            catch (Exception error)
            {
                _host.LogWarning("重播總結失敗：" + error.Message);
            }
            finally
            {
                ReplayPlayback.Detach(replay);
            }
        }

        /// <summary>本場模擬的段落亂數來源（繁中服分支新增，模擬重播用）。</summary>
        internal SegmentRandomSource SegmentRandom { get; private set; }
        private SegmentRandomSource _untracedSegmentRandom;

        /// <summary>
        /// 把每個段落用了幾次亂數與結果摘要寫進日誌檔（繁中服分支新增）。
        /// 用同一個種子分別跑全程與單獨一段，同一段的摘要相同，代表單獨重跑時抽籤和全程一致。
        /// </summary>
        private void TraceSegmentRandom()
        {
            // 同一個會話可能多次經過停止流程；每場只寫一次。
            var source = Interlocked.Exchange(ref _untracedSegmentRandom, null);
            if (source == null || !SimTrace.Enabled)
                return;

            foreach (var segment in source.Issued)
                SimTrace.Write(FormattableString.Invariant(
                    $"[段落亂數] {segment.Key} 第 {segment.Occurrence} 次：種子 {segment.Exercise.Seed}，抽 {segment.Exercise.Draws} 次，摘要 {segment.Exercise.Digest:X16}"));
        }

        /// <summary>這場採用的網路來回時間（毫秒）；沒有加網路延遲或重播時是 null。繁中服分支新增。</summary>
        private int? _networkLatencyMs;
        private string _latencyNote;

        /// <summary>實際採用的判定延遲：底值＋網路來回時間（繁中服分支新增，見 Core/Latency/LatencyMath.cs）。</summary>
        private double ChooseLatency(Configuration config)
        {
            var latency = Core.Latency.LatencyMath.Effective(config.SimLatency, config.AutoNetworkLatency, config.LastRoundTripMs);
            var roundTrip = Core.Latency.LatencyMath.Normalize(config.LastRoundTripMs);
            var applied = config.SimLatency > 0 && config.AutoNetworkLatency && roundTrip.HasValue;
            _networkLatencyMs = applied ? roundTrip : null;
            _latencyNote = !applied
                ? (config.SimLatency <= 0 ? "（已關閉）"
                    : !config.AutoNetworkLatency ? "（未加網路延遲）" : "（還沒量到網路延遲，只用底值）")
                : FormattableString.Invariant(
                    $"（底值 {config.SimLatency:0.00}＋網路 {roundTrip.Value / 1000.0:0.000}，{(_host.RoundTripMeasuredThisRun ? "這次量到" : "沿用上次量到")}{(latency >= Core.Latency.LatencyMath.MaxSeconds ? "，已達上限 1 秒" : "")}）");
            return latency;
        }

        /// <summary>記下重現本場模擬需要的條件；選項另由預設在載入時逐項記錄。</summary>
        private void LogSessionParameters(int world)
        {
            var behavior = _entityManager.PlayerBehavior;
            _host.LogSim(FormattableString.Invariant(
                $"模擬條件：預設類別 {_preset.GetType().Name}，區域 {_preset.TerritoryId}，等級 {_preset.Level}，種子 {RandomSeed}，") +
                FormattableString.Invariant(
                $"判定延遲 {_entityManager.SelfJudgementAdvance:0.000} 秒{(_replay == null ? _latencyNote : "（重播紀錄）")}，滑步視窗 {_host.Configuration.SlidecastWindow:0.00} 秒，世界序號 {world}，") +
                FormattableString.Invariant(
                $"隊員行為：攻擊 {behavior.AttackTarget}、走動半徑 {behavior.IdleRadius:0.##}、繞路角度 {behavior.RouteAngleDegrees:0.##}、延遲到位 {behavior.DelayArrival}。"));
        }

        private void WaitForCombatLog(CancellationToken cancellation)
        {
            var warning = _host.Commands.Combat.Wait(() =>
            {
                // 若确认前取消，给这次请求的 104 留出完整的一秒，避免迟到的日志启动下一轮。
                RestartNotBefore = Stopwatch.GetTimestamp() + Stopwatch.Frequency;
                _run.EnterCombat();
            }, cancellation);
            RestartNotBefore = 0;
            cancellation.ThrowIfCancellationRequested();
            if (_environmentWorld != _host.WorldGeneration)
                throw new OperationCanceledException("模擬所屬區域已變更。");

            // 繁中服分支：等不到日誌時只警告，模擬照常開始（使用者同意，2026-12-27）。
            if (warning != null)
                _host.LogWarning(warning);

            PreparePlayer();
        }

        private void PreparePlayer()
        {
            // 学者和召唤师的职业初始化也会生成实体。
            _host.PlayerActions.BeginSimulation(_entityManager, checked((byte)_preset.Level), _preset.DutyAction);
            _host.PlayerActions.ResetCooldowns();
            _roundState = RoundState.Started;
        }

        private void HandleFailure(Exception error, string node)
        {
            Interlocked.Exchange(ref _sceneRetained, 1);
            var alreadyReported = error is SimMechanicFailedException failure && failure.AlreadyReported;
            var reason = error is SimMechanicFailedException ? error.Message :
                $"節點「{node ?? "未命名"}」執行失敗：{error.Message}";
            EndRecording(error is SimMechanicFailedException ? "failed" : "error", reason, waitMilliseconds: 0);
            EndReplay(error is SimMechanicFailedException ? "failed" : "error", reason);

            try
            {
                if (error is SimMechanicFailedException)
                {
                    if (!alreadyReported)
                        _host.LogWarning(reason);
                }
                else
                    _host.LogError($"時間軸節點「{node ?? "未命名"}」執行失敗：{error}");
            }
            finally
            {
                try
                {
                    if (!alreadyReported)
                        GameChat.SendEcho(reason, playSound: true);
                    // 繁中服移植新增：明確告知模擬已經中止，避免誤以為插件故障。
                    var notice = error is SimMechanicFailedException
                        ? "【模擬已終止】機制失敗（致命傷害或全滅條件），本輪到此為止。請按「開始模擬」或「重複上場」重新開始。"
                        : "【模擬已終止】模擬執行時發生錯誤，詳情請看 ACT 的插件紀錄。請按「停止模擬」後重新開始。";
                    _host.LogSim(notice);
                    GameChat.SendEcho(notice, playSound: !alreadyReported ? false : true);
                }
                catch (Exception chatError)
                {
                    _host.LogWarning("模擬錯誤的聊天提示傳送失敗：" + chatError.Message);
                }
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-31）：模擬出錯後場上的角色保留給使用者看，到按停止才清理；
        /// 演出藏起來的介面、鏡頭與白幕要馬上還，不然使用者看不到「模擬已終止」的提示，也沒有畫面可以操作。
        /// </summary>
        private void InterruptAfterFailure()
        {
            ReturnScreen("模擬出錯後");
            // 进战确认或职业初始化失败时还没有可保留的现场，立即还原战斗状态和场地。
            if (_roundState == RoundState.Inactive)
                StopCore();
            else
            {
                _host.EnvironmentService.ReleaseScreen();
                Interrupt(cancelCasts: false);
            }
        }

        private void ReturnScreen(string when)
        {
            try
            {
                _run?.ReturnScreen();
            }
            catch (Exception error)
            {
                _host.LogWarning(when + "還原介面與鏡頭失敗：" + error.Message);
            }
        }

        private void Interrupt(bool cancelCasts)
        {
            try
            {
                _entityManager.Interrupt(cancelCasts);
            }
            catch (Exception interruptError)
            {
                _host.LogError("中斷模擬行為失敗，已保留清理責任：" + interruptError);
            }
        }

        public void Stop()
        {
            // 外部停止可能持有生命周期锁并等待当前节点；节点不能再反向等待该锁。
            if (_scheduler?.IsSchedulerThread == true)
            {
                StopCore();
                return;
            }

            lock (_lifecycleLock)
                StopCore();
        }

        private void StopCore()
        {
            EndRecording("stopped", string.Empty, waitMilliseconds: 3000);
            EndReplay("stopped", string.Empty);
            // 先停调度再唤醒等待，手动停止引发的取消不会被报告为初始化失败。
            var wait = Interlocked.Exchange(ref _combatWait, null);
            if (wait != null)
            {
                _scheduler.Cancel();
                wait.Cancel();
            }
            // Dispose 先取消并等待当前节点退出，再允许释放节点引用的原生实体。
            _scheduler?.Dispose();
            wait?.Dispose();
            if (Interlocked.Exchange(ref _stopping, 1) != 0)
                return;

            TraceSegmentRandom();

            try
            {
                _host.PlayerActions.EndSimulation(_entityManager);
            }
            finally
            {
                try
                {
                    ClearPartyMarks();
                    if (_roundState != RoundState.Inactive)
                        StopRound();
                    else
                    {
                        // 重开还要满足停止后至少半秒的间隔。
                        if (wait != null)
                            RestartNotBefore = Math.Max(RestartNotBefore, Stopwatch.GetTimestamp() + Stopwatch.Frequency / 2);
                        Cleanup();
                    }
                }
                finally
                {
                    Volatile.Write(ref _stopping, 0);
                }
            }
        }

        /// <summary>调度停止后按客户端当前头标立即清除，队员回收前逐条记录实际被清标的人。</summary>
        private void ClearPartyMarks()
        {
            var party = _entityManager.Party;
            if (party.Count == 0 || _environmentWorld != _host.WorldGeneration)
                return;

            // 外部标记和换标都可能改变目标，不能按预设曾经安排的头标清理。
            var targets = GameMarkers.ReadTargetMarkers();
            var source = _host.EntityProvider.GetMyself();
            for (var i = 0; i < targets.Length; i++)
            {
                var target = party.Find(actor => actor.Id == targets[i]);
                if (target == null)
                    continue;

                GameMarkers.ClearMarker((MarkerType)i, source?.Id ?? MarkingController.NoTarget);
                _entityManager.CombatLog.Mark(false, i, source, target.Id, target.Entity);
            }
        }

        /// <summary>只结束本轮战斗，保留现场和后续演出。停止或重开会取消尚未执行的收尾节点。</summary>
        private void FinishRound()
        {
            if (_roundState != RoundState.Started || _environmentWorld != _host.WorldGeneration)
                return;

            _entityManager.TryRestoreCombat();
            _roundState = RoundState.Finished;
            _entityManager.CombatLog.DirectorSequence(_entityManager.DirectorId, WipeCommands);
        }

        private void StopRound()
        {
            var finished = _roundState == RoundState.Finished;
            _roundState = RoundState.Inactive;
            Interrupt(cancelCasts: true);
            var stoppedAt = Stopwatch.GetTimestamp();
            RestartNotBefore = stoppedAt + Stopwatch.Frequency / 2;

            try
            {
                if (finished)
                    Cleanup();
                else
                    CleanupWithWipe(stoppedAt);
            }
            finally
            {
                _host.PlayerActions.ResetCooldowns();
            }
        }

        private void CleanupWithWipe(long stoppedAt)
        {
            // 提前停止仍按原有间隔发送团灭日志，在清除台词后、重置副本前清场。
            ExceptionDispatchInfo cleanupError = null;
            for (var i = 0; i < WipeCommands.Length; i++)
            {
                WaitUntil(stoppedAt, i * 100);
                _entityManager.LogDirector(WipeCommands[i]);
                if (WipeCommands[i] != DirectorCommand.ClearBattleTalk)
                    continue;

                try
                {
                    Cleanup();
                }
                catch (Exception error)
                {
                    cleanupError = ExceptionDispatchInfo.Capture(error);
                }
            }
            cleanupError?.Throw();
        }

        private static void WaitUntil(long timestamp, int offsetMilliseconds = 0)
        {
            var deadline = timestamp + Stopwatch.Frequency * offsetMilliseconds / 1000;
            int delay;
            while ((delay = DelayMillisecondsUntil(deadline)) > 0)
                Thread.Sleep(delay);
        }

        private bool ApplyInitialMapEffects(ref int slot)
        {
            var effects = _initialMapEffects;
            for (; slot < effects.Count; slot++)
            {
                if (_environmentWorld != _host.WorldGeneration)
                    return false;
                if (effects[slot] is ushort mask && !_host.EnvironmentService.PlayMapEffectDirect((uint)slot, mask, logFailure: false))
                    throw new InvalidOperationException($"無法應用場地效果（槽位 0x{slot:X2}，動畫 0x{mask:X}）。");
            }
            return _environmentWorld == _host.WorldGeneration;
        }

        private void Cleanup(bool clearWaymarks = true)
        {
            Interlocked.Exchange(ref _sceneRetained, 0);
            // 繁中服分支：先還借用的畫面（白幕、演出鏡頭）；還不掉時 HasPendingCleanup 維持 true，再按一次停止會重試。
            _host.EnvironmentService.HoldScreen(false);
            _host.EnvironmentService.ReleaseScreen();

            try
            {
                var run = Interlocked.Exchange(ref _run, null);
                if (run != null)
                {
                    // 繁中服分支（2026-12-19）：在 run.Stop() 之前記下執行實例要不要停止後重新載入場地（見 ReloadZoneAfterStop）。
                    RecordReloadZoneAfterStop(run);
                    try
                    {
                        run.Stop();
                    }
                    finally
                    {
                        RestoreDeadPlayer();
                        _entityManager.Clear();
                    }
                    _host.LogSim("模擬已停止。");
                }
                else if (_entityManager.HasPendingCleanup)
                    _entityManager.Clear();
            }
            finally
            {
                // 机制回收也可能播放场地效果，等它完成后再恢复初始状态。
                if (_initialMapEffects != null && (!_entityManager.HasPendingCleanup || _environmentWorld != _host.WorldGeneration))
                {
                    try
                    {
                        ApplyInitialMapEffects(ref _nextMapEffectToRestore);
                        _initialMapEffects = null;
                    }
                    catch (Exception ex)
                    {
                        _host.LogError("恢復模擬場地效果失敗，請再次停止模擬重試：" + ex);
                    }
                }
                if (clearWaymarks && _waymarksPendingCleanup)
                {
                    try
                    {
                        if (_environmentWorld == _host.WorldGeneration)
                            GameMarkers.ClearWaymarks();
                        _waymarksPendingCleanup = false;
                    }
                    catch (Exception ex)
                    {
                        _host.LogError("清理模擬場地標點失敗，已保留清理責任，請再次停止模擬重試：" + ex);
                    }
                }
            }
        }

        /// <summary>繁中服分支（2026-12-19）：清理時從執行實例讀 ReloadZoneAfterStop 並記下；讀取失敗只警告，不影響清理。</summary>
        private void RecordReloadZoneAfterStop(SimPresetBase run)
        {
            try
            {
                if (run.ReloadZoneAfterStop)
                    Volatile.Write(ref _reloadZoneAfterStop, 1);
            }
            catch (Exception error)
            {
                _host.LogWarning("讀取預設是否要在停止後重新載入場地失敗：" + error.Message);
            }
        }

        public void Dispose()
        {
            if (_scheduler?.IsSchedulerThread == true)
            {
                _disposed = true;
                StopCore();
                return;
            }

            lock (_lifecycleLock)
            {
                _disposed = true;
                StopCore();
            }
        }
    }
}
