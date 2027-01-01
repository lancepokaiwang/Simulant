using Advanced_Combat_Tracker;
using Simulant.ACT;
using Simulant.Core.Entity;
using Simulant.Core.Zone;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using Simulant.Game.FFCS.Component.GUI;
using GameControl = Simulant.Game.FFCS.Client.Game.Control.Control;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;
using TerritoryType = Lumina.Excel.Sheets.TerritoryType;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.UI;
using SimuMagic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Simulant.Core
{
    public sealed partial class PluginHost
    {
        public static PluginHost Instance { get; set; } // 由 PluginMain 在启用和卸载时维护。

        public ExternalProcessMemory Memory => GameInterop.Connection.Memory;

        private readonly Label _statusLabel;
        private readonly SimulantUI _ui;
        private FormEx.StaWindow<TraySliderForm> _updateNotification;

        private readonly object _initLock = new object();
        private readonly object _subscriptionGate = new object();
        private readonly object _disposeGate = new object();
        private readonly SemaphoreSlim _processRefresh = new SemaphoreSlim(0, 1);
        private bool _retryConnection;
        private bool _disconnectPending;
        private FFXIV_ACT_Plugin.FFXIV_ACT_Plugin _subscribedXivPlugin;
        private ParserLog _parserLog;
        private bool _subscriptionsStopped;
        private bool _disposing;
        private volatile bool _disposeCompleted;
        private string _actionRequestTraceError;

        internal PluginLog PluginLog = new PluginLog();
        internal Configuration Configuration { get; private set; } = new Configuration();
        internal PluginUpdater Updater { get; }
        internal string PluginFilePath => ActGlobals.oFormActMain?.ActPlugins
            .FirstOrDefault(entry => entry.pluginObj?.GetType() == typeof(PluginMain))?.pluginFile?.FullName;
        internal string ConfigurationPath { get; } = Path.Combine(Application.StartupPath, "Config", "Simulant.config.xml");

        internal bool GameDataReady { get; private set; }
        internal bool GameDataLoading { get; private set; }

        private readonly GameDataLanguage _gameDataLanguage;
        private GameDataService _gameData;
        private GameImageFile? _gameDataFile;
        private GameImageScan _gameImage;
        internal bool PluginReady { get; private set; }
        internal bool IsInitializing { get; private set; }
        internal bool FirewallEnabled => FirewallService != null && FirewallService.IsEnabled;
        internal bool IsSwitchingTerritory => _ui?.IsSwitchingTerritory == true;
        // 繁中服分支：把同一輪的開場時間交給介面，僅跟隨目前連線的遊戲視窗。
        internal int GameProcessId => _entityProcess?.Id ?? 0;
        internal bool IsGameForeground => Utils.WindowFocus.IsProcessForeground(GameProcessId);
        internal void ShowOpeningCountdown(OpeningCountdown countdown) => _ui?.ShowOpeningCountdown(countdown);
        internal bool CanRunDebug => PluginReady && !IsInitializing && !Disposed && !IsSwitchingTerritory
            && (FirewallEnabled || Configuration.DeveloperMode);

        internal void EnsureDebugAllowed()
        {
            if (!CanRunDebug)
                throw new InvalidOperationException("請等待外掛連線遊戲並完成區域切換；未開啟開發者模式時，除錯操作必須啟用防火牆。");
        }

        internal void SetStudioEnabled(bool enabled)
        {
            // 资源加载、实例创建和临时引用释放使用同一个游戏连接。
            lock (_initLock)
                Studio.SetEnabled(enabled);
        }

        internal void ChangeStudioSettings(Environment.StudioSettings settings)
        {
            lock (_initLock)
                Studio.ChangeSettings(settings);
        }

        internal void SaveStudioSettings()
        {
            lock (_initLock)
            {
                var settings = Studio.Settings;
                if (Configuration.Studio.Equals(settings))
                    return;

                var snapshot = Configuration.Copy();
                snapshot.Studio = settings;
                snapshot.Save(ConfigurationPath);
                Configuration = snapshot;
            }
        }

        internal bool TryGetStudioPlayerTransform(out System.Numerics.Vector3 position, out float heading)
        {
            lock (_initLock)
            {
                position = default;
                heading = 0f;
                return PluginReady && !Disposed && !IsInitializing && !IsSwitchingTerritory &&
                    GameInterop.IsReady && Studio.TryGetPlayerTransform(out position, out heading);
            }
        }

        internal void PollStudio()
        {
            if (!Monitor.TryEnter(_initLock))
                return;

            Exception failure = null;
            try
            {
                if (!Disposed && PluginReady && !IsInitializing)
                    Studio.Update();
            }
            catch (Exception error)
            {
                Studio.StopTracking();
                failure = error;
            }
            finally
            {
                Monitor.Exit(_initLock);
            }

            if (failure != null)
                LogWarning("更新攝影棚失敗：" + failure);
        }

        internal void PollActionRequests()
        {
            if (!Monitor.TryEnter(_initLock))
                return;

            try
            {
                if (!PluginReady || Disposed || IsSwitchingTerritory)
                {
                    PlayerActions.ClearCastTracking();
                    return;
                }

                var requests = FirewallService.DrainActionRequests(out var dropped);
                PlayerActions.HandleActionRequests(requests, dropped);

                if (dropped != 0)
                    LogVerbose($"[技能請求] 採集佇列丟棄 {dropped} 條。");

                _actionRequestTraceError = null;
            }
            catch (Exception error)
            {
                if (_actionRequestTraceError != error.Message)
                    LogWarning("處理技能請求失敗：" + error.Message);

                _actionRequestTraceError = error.Message;
            }
            finally
            {
                Monitor.Exit(_initLock);
            }
        }

        internal void EnsureFirewallAllowed()
        {
            if (!PluginReady || IsInitializing || Disposed || IsSwitchingTerritory)
                throw new InvalidOperationException("請等待外掛連線遊戲並完成區域切換，再啟用防火牆。");

            if (EntityProvider.GetMyself()?.Hp == 0)
                throw new InvalidOperationException("角色已倒地，請復活後再啟用防火牆。");

            if (Configuration.DeveloperMode)
                return;

            var game = GameMain.Instance.ThrowIfNull();
            if (game.TerritoryLoadState.Get() != 2)
                throw new InvalidOperationException("請等待地圖載入完成後再啟用防火牆。");

            var territory = GameDataService.Instance.GetSheet<TerritoryType>().GetRowOrDefault(game.CurrentTerritoryTypeId.Get());
            if (territory?.TerritoryIntendedUse.RowId != (uint)TerritoryIntendedUseEnum.Inn)
                throw new InvalidOperationException("未開啟開發者模式時，僅允許在旅館地圖內啟用防火牆。");
        }

        internal void CancelCastBeforeFirewall()
        {
            var player = EntityProvider.GetMyself();
            if (player == null || !player.Native.CastInfo.IsCasting)
                return;

            // 取消请求和结果都需要正常通信，读条结束前不能开启收发包拦截。
            UIState.Instance().ThrowIfNull().Hotbar.CancelCast();
            var elapsed = Stopwatch.StartNew();
            while (player.Native.CastInfo.IsCasting)
            {
                if (elapsed.ElapsedMilliseconds >= 2000)
                    throw new TimeoutException("遊戲未確認結束讀條，防火牆未開啟。");

                Thread.Sleep(20);
            }

            EnsureFirewallAllowed();
        }

        internal void ChangeSimPlayerJob(Job job, byte level)
        {
            lock (_initLock)
                PlayerActions.ChangeSimPlayerJob(job, level);
        }

        /// <summary>
        /// 繁中服分支新增：清掉還在等伺服器回應的「碰撞位移請求」。
        /// 模擬中場地碰撞推動角色時，客戶端會送出這個請求並等 <see cref="ActorControlCategory.CollisionMoveResponse"/>。
        /// 請求被防火牆擋下，永遠等不到回應，而等待期間客戶端不送任何移動封包。關閉防火牆後伺服器會以為角色還在原地，
        /// 走到旅館大門也顯示「Too far away」（2026-12-30 使用者在國際服 7.58 遇到，已從遊戲記憶體確認）。
        /// 做法是代替伺服器回應「清除請求」，由客戶端自己的函式還原請求內容與狀態。
        /// </summary>
        internal void ReleaseCollisionMove()
        {
            var connection = GameInterop.Connection;
            if (connection == null || Conditions.InstancePtr == IntPtr.Zero)
                return;

            var pending = false;
            var released = false;
            try
            {
                connection.RunInFrame(() =>
                {
                    var waiting = Conditions.Instance().AwaitingCollisionMove;
                    pending = waiting.Get();
                    if (!pending)
                        return;

                    EntityProvider.GetMyself()?.ActorControl(ActorControlCategory.CollisionMoveResponse, a1: 1);
                    released = !waiting.Get();
                });
            }
            catch (Exception error)
            {
                // 只是附帶的清理，失敗時不能讓防火牆關不掉。
                LogWarning("清除碰撞位移請求失敗：" + error.Message + "。關閉防火牆後如果無法和旅館大門互動，請登出再登入。");
                return;
            }

            if (released)
                LogRuntime("已清除等待中的碰撞位移請求，角色移動會恢復回報給伺服器。");
            else if (pending)
                LogWarning("未能清除等待中的碰撞位移請求。關閉防火牆後如果無法和旅館大門互動，請登出再登入。");
        }

        /// <summary>
        /// 用于统一尝试解除预期行为以外的操作（如切换职业、排本、小水晶传送等）造成的防火墙状态卡死。
        /// </summary>
        internal void ResetPlayerConditions()
        {
            // 繁中服分支新增：這個狀態要連請求內容一起清，不能只改旗標。放在最前面，後面的步驟失敗時也已經清掉。
            ReleaseCollisionMove();

            try
            {
                var connection = GameInterop.Connection ?? throw new InvalidOperationException("遊戲已斷開連線。");
                connection.RunInFrame(() =>
                {
                    var conditions = Conditions.Instance();
                    conditions.Normal.Set(true);
                    conditions.Dead.Set(false);
                    conditions.Crafting.Set(false);
                    conditions.Gathering.Set(false);
                    conditions.MeldingMateria.Set(false);
                    conditions.AnimLock.Set(false);
                    conditions.Carrying.Set(false);
                    conditions.RidingPillion.Set(false);
                    conditions.InThatPosition.Set(false);
                    conditions.Occupied.Set(false);
                    conditions.Casting.Set(false);
                    conditions.SufferingStatusAffliction.Set(false);
                    conditions.SufferingStatusAffliction2.Set(false);
                    conditions.Occupied30.Set(false);
                    conditions.OccupiedInEvent.Set(false);
                    conditions.OccupiedInQuestEvent.Set(false);
                    conditions.Occupied33.Set(false);
                    conditions.OccupiedInCutSceneEvent.Set(false);
                    conditions.TradeOpen.Set(false);
                    conditions.Occupied38.Set(false);
                    conditions.Occupied39.Set(false);
                    conditions.ExecutingCraftingAction.Set(false);
                    conditions.PreparingToCraft.Set(false);
                    conditions.ExecutingGatheringAction.Set(false);
                    conditions.Fishing.Set(false);
                    conditions.BetweenAreas.Set(false);
                    conditions.Jumping.Set(false);
                    conditions.UsingChocoboTaxi.Set(false);
                    conditions.OccupiedSummoningBell.Set(false);
                    conditions.BetweenAreas51.Set(false);
                    conditions.SystemError.Set(false);
                    conditions.LoggingOut.Set(false);
                    conditions.MountOrOrnamentTransition.Set(false);
                    conditions.WatchingCutscene.Set(false);
                    conditions.Jumping61.Set(false);
                    conditions.SufferingStatusAffliction63.Set(false);
                    conditions.Mounting.Set(false);
                    conditions.CarryingItem.Set(false);
                    conditions.BeingMoved.Set(false);
                    conditions.Mounting71.Set(false);
                    conditions.SufferingStatusAffliction72.Set(false);
                    conditions.SufferingStatusAffliction73.Set(false);
                    conditions.WatchingCutscene78.Set(false);
                    conditions.Casting87.Set(false);
                    conditions.MountImmobile.Set(false);

                    var ui = Framework.Instance.UIModule.Ptr.As<UIModuleInterface>();
                    try
                    {
                        ClearInteraction(ui); // 清除当前队列中的交互，如点击场景实体、NPC 后正在等待网络数据的交互状态
                    }
                    finally
                    {
                        ui.ToggleUi(UiFlags.All, true); // 部分交互状态会隐藏快捷栏等 UI，这里直接恢复所有 UI 的显示

                        var player = EntityProvider.GetMyself();
                        if (player != null)
                        {
                            // 繁中服分支新增：模擬中的陣亡會把本機角色切到死亡模式。防火牆開啟時這個狀態只存在於本機，一併解除。
                            if (FirewallEnabled && (player.Hp == 0 || player.Mode == Simulant.Game.FFCS.Client.Game.Character.CharacterModes.Dead))
                            {
                                if (player.Hp == 0)
                                    player.SetNetworkVitals(player.MaxHp, checked((ushort)player.MaxMp));
                                player.ActorControl(ActorControlCategory.SetCharacterMode,
                                    (uint)Simulant.Game.FFCS.Client.Game.Character.CharacterModes.Normal);
                            }

                            player.Native.RenderFlags.Set(VisibilityFlags.None);
                            player.Redraw();
                        }
                    }
                });
                LogRuntime("已嘗試解除卡死。如果仍卡在空中，可傳送至滑鼠指向位置（預設分號鍵）。如果卡死是因為防火牆未開啟時的操作，建議小退。");
            }
            catch (Exception error)
            {
                LogWarning("解除卡死失敗：" + error.Message);
            }
        }

        private static void ClearInteraction(UIModuleInterface ui)
        {
            var events = EventFramework.Instance.ThrowIfNull();
            try
            {
                var selector = EventHandlerSelector.Instance();
                uint addonId = selector.AddonId;
                if (addonId != 0)
                    ui.GetRaptureAtkModule2().Ptr.As<AtkModuleInterface>().CloseAddon(addonId);
                if (selector.OptionsCount != 0)
                    events.InteractWithHandlerFromSelector(-1);

                EventId pendingId = events.EventState1.EventId;
                if (pendingId.Id != 0)
                    PacketDispatcher.HandleActorControl(GameControl.Instance().LocalPlayerEntityId,
                        ActorControlCategory.EndInteraction, 0, 0, 0, 0, 0, 0, 0, 0, 0xE0000000, 0);

                // 先结束等待切入的事件，避免当前事件结束后又开始一个场景。
                CancelInteraction(events.EventState2);

                var queue = events.ActiveEvents;
                while (queue.MySize != 0)
                {
                    var head = queue.GetBlock(queue.MyOff).As<EventState>();
                    var cancelled = CancelInteraction(head);
                    var next = events.ActiveEvents;
                    if (next.MySize >= queue.MySize)
                        throw new InvalidOperationException($"客戶端未能結束互動事件 0x{cancelled:X8}。");

                    queue = next;
                }
            }
            finally
            {
                events.ClearFinishedEvents();
            }
        }

        private static uint CancelInteraction(EventState state)
        {
            // 沿用客户端本地取消事件时的结束结果。
            const uint cancelResult = 1;
            EventId id = state.EventId;
            if (id.Id != 0)
                PacketDispatcher.HandleEventFinishPacket(id.Id, state.CurrentEvent, state.CurrentEventParam, cancelResult);
            return id.Id;
        }

        internal Firewall.FirewallService FirewallService;
        internal ZoneService ZoneService;
        internal Environment.EnvironmentService EnvironmentService;
        internal Environment.StudioService Studio { get; }
        internal EntityProvider EntityProvider;
        internal EntitySpawner EntitySpawner;
        internal Party.SimPartyService PartyService;
        internal EntityRegistry EntityRegistry;
        internal Test DebugTest { get; }
        internal SimCommandListener Commands { get; }
        internal SimActionService PlayerActions { get; }
        /// <summary>量網路來回時間（繁中服分支新增）。</summary>
        internal Latency.LatencyService Latency { get; }

        private readonly object _debugGate = new object();
        private SimScheduler _debugScheduler;
        private SimEntityManager _debugEntities;
        private bool _debugStopping;
        private int _debugStoppingThreadId;
        private SimScheduler _stoppingDebugScheduler;
        private (int Id, DateTime Started)? _entityProcess;
        private uint _entityZoneId;
        internal uint CurrentTerritoryId => Volatile.Read(ref _entityZoneId);
        private int _worldGeneration;
        internal int WorldGeneration => Volatile.Read(ref _worldGeneration);

        internal bool HasPendingDebugEntityCleanup
        {
            get
            {
                bool pending;

                lock (_debugGate)
                    pending = _debugStopping || (_debugEntities?.HasPendingCleanup ?? false);

                return pending || (DebugTest?.HasPendingEntityTestCleanup ?? false);
            }
        }

        // 调试入口也有明确的行为和资源归属，不再把调度器藏在实体/生成器中。
        internal SimEntityManager DebugEntities
        {
            get
            {
                EnsureDebugAllowed();
                lock (_debugGate)
                {
                    if (Disposed)
                        throw new ObjectDisposedException(nameof(PluginHost));

                    if (_debugStopping)
                        throw new InvalidOperationException("正在清理除錯實體，請等待清理結束。");

                    if (_debugScheduler == null)
                    {
                        if (_debugEntities?.HasPendingCleanup ?? false)
                            throw new InvalidOperationException("上次除錯實體尚未清理完成，請再次清除後重試。");

                        SimScheduler debugScheduler = null;

                        debugScheduler = new SimScheduler((ex, node) =>
                        {
                            try
                            {
                                LogError($"除錯節點「{node}」失敗：{ex}");
                            }
                            finally
                            {
                                StopDebugEntities(debugScheduler);
                            }
                        });

                        SimEntityManager debugEntities = null;

                        try
                        {
                            debugEntities = new SimEntityManager(EntitySpawner, ex => LogError("除錯實體清理失敗：" + ex))
                            {
                                PlayerBehavior = Configuration.SimulatedParty.Copy()
                            };
                            debugEntities.Scheduler = debugScheduler;
                            debugScheduler.Start();
                        }
                        catch
                        {
                            try
                            {
                                debugScheduler.Dispose();
                            }
                            finally
                            {
                                debugEntities?.Clear();
                            }

                            throw;
                        }

                        _debugScheduler = debugScheduler;
                        _debugEntities = debugEntities;
                    }

                    return _debugEntities;
                }
            }
        }

        internal void StopDebugEntities()
        {
            try
            {
                DebugTest?.StopEntityBehaviorTest();
            }
            finally
            {
                StopDebugEntities(null);
            }
        }

        private void StopDebugEntities(SimScheduler expectedScheduler)
        {
            SimScheduler scheduler;
            SimEntityManager entities;
            var waitedForStop = false;

            lock (_debugGate)
            {
                if (expectedScheduler != null && !ReferenceEquals(_debugScheduler, expectedScheduler))
                    return;

                if (_debugStopping)
                {
                    // 外部停止可能正在等待调度线程；调度线程和同线程重入不能反向等待。
                    if ((_stoppingDebugScheduler?.IsSchedulerThread ?? false) ||
                        _debugStoppingThreadId == Thread.CurrentThread.ManagedThreadId)
                        return;

                    scheduler = _stoppingDebugScheduler;
                    entities = null;

                    while (_debugStopping)
                        Monitor.Wait(_debugGate);

                    waitedForStop = true;
                }
                else
                {
                    scheduler = _debugScheduler;
                    entities = _debugEntities;
                    _debugScheduler = null;
                    _debugStopping = true;
                    _debugStoppingThreadId = Thread.CurrentThread.ManagedThreadId;
                    _stoppingDebugScheduler = scheduler;
                }
            }

            if (waitedForStop)
            {
                // 若停止由调度线程发起，清理完成时该回调仍可能尚未返回。
                scheduler?.Dispose();
                return;
            }

            try
            {
                try
                {
                    scheduler?.Dispose();
                }
                finally
                {
                    entities?.Clear();
                }
            }
            finally
            {
                lock (_debugGate)
                {
                    // 失败记录继续留在原 manager，下一次手动清理只重试这一批资源。
                    if (ReferenceEquals(_debugEntities, entities) && !(entities?.HasPendingCleanup ?? false))
                        _debugEntities = null;

                    _debugStopping = false;
                    _debugStoppingThreadId = 0;
                    _stoppingDebugScheduler = null;
                    Monitor.PulseAll(_debugGate);
                }
            }
        }

        internal void PrepareEntityWorldChange(uint? nextZoneId = null, bool exitingSimulation = false)
        {
            void Cleanup(Action action)
            {
                try
                {
                    action();
                }
                catch (Exception error) when (exitingSimulation)
                {
                    LogWarning("退出模擬時清理失敗：" + error.Message + "；繼續返回真實區域。");
                }
            }

            Cleanup(() => _ui?.StopCurrentSession());
            Cleanup(StopDebugEntities);
            lock (_initLock)
                Studio?.StopTracking();
            Cleanup(VfxManager.Clear);
            Cleanup(() => PlayerActions?.Reset());
            Cleanup(() => PartyService?.RestoreAll());
            Cleanup(() => EntitySpawner?.Clear());
            EntitySpawner?.ResetWorld();
            VfxManager.InvalidateWorld();
            Interlocked.Increment(ref _worldGeneration);
            _parserLog?.ClearEntities();
            // 本地切图已经在这里清理；稍后到达的相同区域通知不应停止新会话。
            Volatile.Write(ref _entityZoneId, nextZoneId ?? XivPluginInterop.plugin?.DataRepository.GetCurrentTerritoryID() ?? 0);
        }

        internal void CompleteEntityWorldChange()
        {
            lock (_initLock)
            {
                if (PluginReady && !IsInitializing && !Disposed)
                    EntitySpawner.ResumeWorld();
            }
        }

        public PluginHost(TabPage pluginScreenSpace, Label pluginStatusText)
        {
            _statusLabel = pluginStatusText;
            pluginScreenSpace.Text = "仿生石";
            StartFileLog();

            try
            {
                Configuration = Simulant.Configuration.Load(ConfigurationPath);

                if (!File.Exists(ConfigurationPath))
                    Configuration.Save(ConfigurationPath);
            }
            catch (Exception error)
            {
                LogError("讀取或建立全域性配置失敗，本次使用預設設定，已有檔案保持不變：" + error);
            }

            FileLog?.SetEnabled(Configuration.WriteLogFile);
            _gameDataLanguage = Configuration.GameDataLanguage;
            Updater = new PluginUpdater(this, typeof(PluginMain).Assembly.GetName().Version);
            _ui = new SimulantUI(this)
            {
                Dock = DockStyle.Fill
            };
            pluginScreenSpace.Controls.Add(_ui);

            FirewallService = new Firewall.FirewallService(this);
            ZoneService = new ZoneService(this);
            EnvironmentService = new Environment.EnvironmentService(this);
            Studio = new Environment.StudioService(this);
            EntityRegistry = new EntityRegistry();
            EntityProvider = new EntityProvider(EntityRegistry,
                () => ZoneService.OfflinePlayerId ?? XivPluginInterop.plugin?.DataRepository.GetCurrentPlayerID() ?? 0);
            EntitySpawner = new EntitySpawner(EntityRegistry, EntityProvider, LogError, () => CanRunDebug);
            PartyService = new Party.SimPartyService(this);
            DebugTest = new Test(this);
            Commands = new SimCommandListener(LogError);
            PlayerActions = new SimActionService(this);
            Latency = new Latency.LatencyService(this);
            Latency.Measured += SaveRoundTrip;
            Commands.Received += _ui.ReceiveSimulationCommand;

            _statusLabel.Text = "仿生石已啟動，等待 FFXIV 解析外掛繫結遊戲。";

            _ = WatchGameProcessAsync();
            if (Configuration.CheckUpdatesOnStartup)
                _ = Updater.CheckAsync();
            else
                LogRuntime(TcBuild.Describe(typeof(PluginMain).Assembly.GetName().Version) + "。啟動時不檢查更新（設定已關閉）。");
        }

        internal void OpenReleasePage()
        {
            try
            {
                // 繁中服分支：開啟繁中版的發布頁面，不是原版的。
                Process.Start(new ProcessStartInfo(TcBuild.ReleasesUrl)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception error)
            {
                LogError("開啟發布頁面失敗：" + error.Message);
            }
        }

        internal void ShowUpdateNotification(string message, string confirmText, Action confirm)
        {
            void ReportError(Exception error) => LogWarning("顯示更新提示失敗：" + error.GetBaseException().Message);

            lock (_disposeGate)
            {
                if (Disposed)
                    return;

                try
                {
                    _updateNotification?.Dispose();
                    _updateNotification = FormEx.ShowOnSta(
                        () => new TraySliderForm("仿生石更新", message, confirmText, confirm),
                        ReportError);
                }
                catch (Exception error)
                {
                    ReportError(error);
                }
            }
        }

        /// <summary>
        /// 繁中服分支新增（更新功能）：安裝更新後重新載入外掛，和在 ACT 的 Plugin Listing 取消勾選再勾選相同，
        /// ACT 會重新從檔案讀取 DLL。通知視窗在自己的執行緒，所以一律排到 ACT 的介面執行緒。
        /// </summary>
        internal void ReloadAfterUpdate()
        {
            var form = ActGlobals.oFormActMain;
            if (form == null || form.IsDisposed || Disposed)
                return;

            form.BeginInvoke((Action)(() =>
            {
                if (Disposed)
                    return;

                if (_ui?.IsPracticeBusy == true)
                {
                    const string busy = "模擬或重播還在進行，沒有重新載入。請先停止，再重新載入以完成更新。";
                    LogWarning(busy);
                    ShowUpdateNotification(busy, "立即重新載入", ReloadAfterUpdate);
                    return;
                }

                var enabled = form.ActPlugins.FirstOrDefault(entry => entry.pluginObj?.GetType() == typeof(PluginMain))?.cbEnabled;
                if (enabled == null)
                {
                    LogWarning("在 ACT 的外掛清單找不到仿生石，請重新啟動 ACT 以完成更新。");
                    return;
                }

                LogRuntime("正在重新載入外掛以完成更新。");
                enabled.Checked = false;
                // 等 ACT 處理完停用留下的介面訊息再啟用。這時這個宿主已經卸載，不能再用日誌。
                form.BeginInvoke((Action)(() =>
                {
                    if (_disposeCompleted)
                        enabled.Checked = true;
                    else
                        MessageBox.Show(form, "舊版沒有清理完成，已停用仿生石。\n請重新啟動 ACT，再到 Plugin Listing 勾選仿生石。新版已經安裝好。",
                            "仿生石更新", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }));
            }));
        }

        private async Task<GameImageScan> PrepareGameAsync(string path, Func<bool> isCurrent)
        {
            var file = new GameImageFile(path);
            var scan = PrepareGameImageAsync(file);
            await Task.WhenAll(scan, LoadGameDataAsync(file, isCurrent));
            return scan.Result;
        }

        private async Task<GameImageScan> PrepareGameImageAsync(GameImageFile file)
        {
            if (_gameImage?.File.Matches(file) == true)
                return _gameImage;

            LogRuntime("正在掃描遊戲 EXE：" + file.Path);
            var image = await Task.Run(() => GameImageScanner.Scan(file));
            if (Disposed)
                return image;

            _gameImage = image;
            foreach (var address in image.Addresses.Where(address => !address.Value.HasValue))
                LogError("地址掃描失敗：" + SigAddressScanner.GetPropKey(address.Key));

            LogRuntime($"EXE 掃描完成，定位地址 {image.Addresses.Count(address => address.Value.HasValue)} / {image.Addresses.Count}。");
            LogMissingAddresses(image);
            return image;
        }

        private async Task LoadGameDataAsync(GameImageFile file, Func<bool> isCurrent)
        {
            GameDataService candidate = null;

            try
            {
                if (_gameDataFile?.Matches(file) == true)
                {
                    if (isCurrent())
                        GameDataReady = true;
                    return;
                }

                GameDataLoading = true;
                _ui?.UpdateControlStates();
                LogRuntime("正在讀取遊戲客戶端資料……");
                candidate = await Task.Run(() => new GameDataService(file.Path, _gameDataLanguage, LogWarning));

                lock (_initLock)
                {
                    if (!isCurrent())
                        return;

                    candidate.Activate();
                    _gameData = candidate;
                    _gameDataFile = file;
                    candidate = null;
                    GameDataReady = true;
                }

                LogRuntime($"Lumina 遊戲資料載入完成（{_gameData.Language}）。");
            }
            catch (Exception error)
            {
                if (isCurrent())
                {
                    GameDataReady = false;
                    LogError("遊戲資料載入失敗：" + error.Message);
                }
            }
            finally
            {
                candidate?.Dispose();
                GameDataLoading = false;
                if (!Disposed)
                    _ui?.UpdateControlStates();
            }
        }

        private volatile bool _roundTripMeasured;

        /// <summary>這次啟動外掛後量到過網路來回時間（否則設定裡的是上次的值）。繁中服分支新增。</summary>
        internal bool RoundTripMeasuredThisRun => _roundTripMeasured;

        /// <summary>以目前設定，下一場模擬實際採用的判定延遲（秒）。繁中服分支新增。</summary>
        internal double EffectiveLatency
        {
            get
            {
                var config = Configuration;
                return Simulant.Core.Latency.LatencyMath.Effective(config.SimLatency, config.AutoNetworkLatency, config.LastRoundTripMs);
            }
        }

        /// <summary>量到網路來回時間時存進設定，下次還沒量到時沿用。在執行緒集區的執行緒上呼叫。繁中服分支新增。</summary>
        private void SaveRoundTrip(int roundTripMs)
        {
            try
            {
                lock (_initLock)
                {
                    if (Disposed)
                        return;

                    var snapshot = Configuration.Copy();
                    snapshot.LastRoundTripMs = roundTripMs;
                    snapshot.Save(ConfigurationPath);
                    Configuration = snapshot;
                    _roundTripMeasured = true;
                }

                var config = Configuration;
                LogRuntime(config.AutoNetworkLatency && config.SimLatency > 0
                    ? FormattableString.Invariant($"下一場模擬的判定延遲：{config.SimLatency:0.00} ＋ 網路 {roundTripMs / 1000.0:0.000} ＝ {EffectiveLatency:0.000} 秒{(EffectiveLatency >= Simulant.Core.Latency.LatencyMath.MaxSeconds ? "（已達上限 1 秒）" : "")}。")
                    : "已存下網路來回時間；「自動加上網路延遲」關閉或模擬判定延遲為 0，判定延遲不變。");
            }
            catch (Exception error)
            {
                LogWarning("儲存網路來回時間失敗：" + error.Message);
            }
        }

        internal void SaveConfiguration(Configuration configuration)
        {
            if (Disposed)
                throw new InvalidOperationException("外掛已解除安裝，不能儲存配置。");

            var stopDebug = Configuration.DeveloperMode && !configuration.DeveloperMode && !FirewallEnabled;
            lock (_initLock)
            {
                var snapshot = configuration.Copy();
                // 全局设置窗口打开期间，区域选择、预设、悬浮窗和摄影棚可能各自保存。
                snapshot.Presets = Configuration.Copy().Presets;
                snapshot.SharedOptions = SharedOptionStore.Copy(Configuration.SharedOptions);
                snapshot.RepeatCount = Configuration.RepeatCount;
                snapshot.QuickControlsLocation = Configuration.QuickControlsLocation;
                snapshot.SelectedTerritoryId = Configuration.SelectedTerritoryId;
                snapshot.SelectedPhaseKey = Configuration.SelectedPhaseKey;
                snapshot.Studio = Configuration.Studio;
                // 繁中服分支：設定視窗開著時可能量到新的網路來回時間，不能用視窗開啟時的舊值蓋掉。
                snapshot.LastRoundTripMs = Configuration.LastRoundTripMs;
                snapshot.Save(ConfigurationPath);

                lock (_subscriptionGate)
                {
                    Configuration = snapshot;
                    if (!snapshot.GenerateParserLogs)
                        StopParserLog();
                    else if (_parserLog == null)
                        StartParserLog();
                    else
                        _parserLog.Filter = snapshot;
                }
                FileLog?.SetEnabled(snapshot.WriteLogFile);
            }

            if (stopDebug)
            {
                try
                {
                    StopDebugEntities();
                }
                catch (Exception error)
                {
                    LogWarning("開發者模式已關閉，停止除錯時發生錯誤：" + error.Message);
                }
            }

            _ui?.UpdateControlStates();
            RequestGameServerSwitch(); // 繁中服分支新增
            SignalProcessRefresh();
            LogRuntime("全域性配置已儲存。未連線時使用配置的遊戲路徑，模擬隊員設定從下一次模擬開始生效。");
        }

        internal void SaveQuickControlsLocation(System.Drawing.Point location)
        {
            try
            {
                lock (_initLock)
                {
                    if (Disposed || Configuration.QuickControlsLocation == location)
                        return;
                    var snapshot = Configuration.Copy();
                    snapshot.QuickControlsLocation = location;
                    snapshot.Save(ConfigurationPath);
                    Configuration = snapshot;
                }
            }
            catch (Exception error)
            {
                LogWarning("儲存快捷控制懸浮窗位置失敗：" + error.Message);
            }
        }

        /// <summary>繁中服分支（版本更新說明）：記下使用者已經看過這一版的更新說明（關掉彈出視窗時）。</summary>
        internal void SaveLastSeenChangelog(string label)
        {
            try
            {
                lock (_initLock)
                {
                    if (Disposed || string.Equals(Configuration.LastSeenChangelog, label, StringComparison.Ordinal))
                        return;
                    var snapshot = Configuration.Copy();
                    snapshot.LastSeenChangelog = label;
                    snapshot.Save(ConfigurationPath);
                    Configuration = snapshot;
                }
            }
            catch (Exception error)
            {
                LogWarning("儲存已看過的更新說明版本失敗：" + error.Message);
            }
        }

        internal void SaveTerritorySelection(int territoryId, string phaseKey)
        {
            try
            {
                lock (_initLock)
                {
                    if (Disposed || (Configuration.SelectedTerritoryId == territoryId && Configuration.SelectedPhaseKey == phaseKey))
                        return;

                    var snapshot = Configuration.Copy();
                    snapshot.SelectedTerritoryId = territoryId;
                    snapshot.SelectedPhaseKey = phaseKey;
                    snapshot.Save(ConfigurationPath);
                    Configuration = snapshot;
                }
            }
            catch (Exception error)
            {
                LogWarning("儲存區域與階段選擇失敗：" + error.Message);
            }
        }

        /// <summary>記住「連續 n 輪」的輪數（繁中服分支新增）。</summary>
        internal void SaveRepeatCount(int count)
        {
            lock (_initLock)
            {
                if (Disposed || Configuration.RepeatCount == count)
                    return;

                var snapshot = Configuration.Copy();
                snapshot.RepeatCount = count;
                snapshot.Save(ConfigurationPath);
                Configuration = snapshot;
            }
        }

        internal void SavePresetOptions(Simulation.SimPresetBase preset)
        {
            lock (_initLock)
            {
                if (Disposed)
                    return;

                var snapshot = Configuration.Copy();
                var values = preset.AllOptions.Select(option =>
                    new KeyValuePair<string, string>(option.PropertyName, option.SerializeValue()));
                var presetChanged = snapshot.UpdatePreset(preset.GetType().FullName, values);
                // 繁中服分支新增：同一個副本的其他預設也採用這次的選擇。
                var sharedChanged = SharedOptionStore.Update(snapshot.SharedOptions, preset.TerritoryId, preset.AllOptions.Select(option =>
                    new KeyValuePair<string, string>(option.ShareKey, option.SerializeCurrentValue())));
                if (!presetChanged && !sharedChanged)
                    return;

                snapshot.Save(ConfigurationPath);
                Configuration = snapshot;
            }
        }

        internal void RetryGameConnection()
        {
            RequestGameServerSwitch(); // 繁中服分支新增
            _retryConnection = true;
            SignalProcessRefresh();
        }

        /// <summary>用解析插件当前绑定的进程校验预扫结果，并在连接就绪后开放操作。</summary>
        private async Task<bool> ConnectGameProcessAsync(Process process, (int Id, DateTime Started) identity)
        {
            bool IsCurrent()
            {
                if (Disposed)
                    return false;

                RefreshXivPlugin();
                return GetProcessIdentity(ReadGameProcess()) == identity;
            }

            IsInitializing = true;
            _ui?.UpdateControlStates();

            try
            {
                if (!System.Environment.Is64BitProcess)
                    throw new InvalidOperationException("模擬器需要 64 位 ACT。");

                var module = process.MainModule;
                var path = module.FileName;
                var image = await PrepareGameAsync(path, IsCurrent);

                lock (_initLock)
                {
                    if (!IsCurrent())
                        return false;

                    if (!GameDataReady)
                        return true;

                    if (!image.File.Matches(new GameImageFile(path)))
                        return false;

                    PluginReady = false;
                    lock (_subscriptionGate)
                    {
                        StopParserLog();
                        Commands.Stop();
                    }

                    ZoneService.CancelPendingPhase();
                    if (GameInterop.IsConnectedTo(process))
                        PrepareEntityWorldChange();

                    GameInterop.Disconnect();

                    // EXE 扫描和旧会话清理期间解析插件都可能切换进程。
                    if (!IsCurrent())
                        return false;

                    try
                    {
                        ClientLayout.Apply(image, Configuration.ClientProfile);
                        GameInterop.Connect(process, module.BaseAddress, image, LogWarning);
                        SigAddressScanner.Bind(image, module.BaseAddress);

                        if (!IsCurrent())
                        {
                            GameInterop.Disconnect();
                            return false;
                        }

                        try
                        {
                            ReservedData.Register();
                        }
                        catch (Exception error)
                        {
                            LogWarning("副本 RSV 和 RSF 資料載入失敗，可在遊戲就緒後重試連線：" + error.Message);
                        }

                        EntitySpawner.ResumeWorld();
                        lock (_subscriptionGate)
                        {
                            Commands.Start(ActGlobals.oFormActMain);
                            PluginReady = true;
                            StartParserLog();
                        }
                    }
                    catch
                    {
                        GameInterop.Disconnect();
                        throw;
                    }

                    RememberGamePath(path);
                }

                LogRuntime($"已連線 FFXIV 程序（PID {identity.Id}），開始監聽 sim 默語命令。");
                LogClientLayout();
                RunClientSelfCheck();
                // 繁中服分支新增：封包編號這時已經定位好，開始量網路來回時間。
                Latency.Start(_subscribedXivPlugin?.DataSubscription);
                _statusLabel.Text = "仿生石已連線遊戲。";
                return true;
            }
            catch (Exception error)
            {
                if (!IsCurrent())
                    return false;

                _statusLabel.Text = PluginReady ? "重試失敗，仍連線到遊戲。" : "連線遊戲失敗，可重試連線。";
                LogError("準備或連線遊戲失敗：" + error);
                return true;
            }
            finally
            {
                IsInitializing = false;
                if (!Disposed)
                    _ui?.UpdateControlStates();
            }
        }

        private void RememberGamePath(string path)
        {
            if (!string.IsNullOrWhiteSpace(Configuration.FfxivPath))
                return;

            try
            {
                var snapshot = Configuration.Copy();
                snapshot.FfxivPath = path;
                snapshot.Save(ConfigurationPath);
                Configuration = snapshot;
                LogRuntime("已儲存解析外掛繫結的遊戲路徑：" + path);
            }
            catch (Exception error)
            {
                LogWarning("儲存自動檢測的遊戲路徑失敗：" + error.Message);
            }
        }

        public bool Disposed { get; private set; }

        public void Dispose()
        {
            lock (_disposeGate)
            {
                if (_disposeCompleted)
                    return;

                if (_disposing)
                    throw new InvalidOperationException("外掛正在解除安裝，請等待本輪清理結束後重試。");

                _disposing = true;

                try
                {
                    lock (_initLock)
                    {
                        Disposed = true;
                        PluginReady = false;
                        Studio?.StopTracking();
                    }

                    if (_ui != null && !_ui.IsDisposed)
                        _ui.Enabled = false;

                    Updater?.Dispose();
                    Latency?.Stop(); // 繁中服分支新增：只取消封包訂閱，不會失敗。

                    List<Exception> failures = null;

                    void TryCleanup(string message, Action cleanup)
                    {
                        try
                        {
                            cleanup();
                        }
                        catch (Exception error)
                        {
                            (failures ?? (failures = new List<Exception>())).Add(
                                new InvalidOperationException(message, error));

                            try
                            {
                                LogError(message + "：" + error);
                            }
                            catch
                            { /* 日志失败不能遮蔽清理错误或中断其余资源回收。 */
                            }
                        }
                    }

                    void ThrowIfFailed()
                    {
                        if (failures != null)
                            throw new AggregateException("外掛解除安裝未完成，清理記錄已保留；請再次解除安裝或重新啟用外掛以重試。", failures);
                    }

                    TryCleanup("解除安裝時取消解析日誌訂閱失敗", () =>
                    {
                        lock (_subscriptionGate)
                            StopParserLog();
                    });

                    TryCleanup("解除安裝時取消命令日誌訂閱失敗", () =>
                    {
                        lock (_subscriptionGate)
                            Commands?.Stop();
                    });

                    // 资源清理失败可留待重试，但不能阻止返回真实环境并恢复通信。
                    TryCleanup("解除安裝時取消離線進場失敗", () => ZoneService?.CancelOfflineEntry());
                    TryCleanup("解除安裝時取消階段等待失敗", () => ZoneService?.CancelPendingPhase());

                    TryCleanup("解除安裝時關閉更新提示失敗", () =>
                    {
                        _updateNotification?.Dispose();
                        _updateNotification = null;
                    });
                    TryCleanup("解除安裝時關閉工具視窗失敗", () => _ui?.CloseToolWindows());
                    TryCleanup("解除安裝時停止模擬失敗", () => _ui?.StopCurrentSession());
                    TryCleanup("解除安裝時停止除錯失敗", StopDebugEntities);
                    TryCleanup("解除安裝時清理模擬技能失敗", () => PlayerActions?.Reset());
                    TryCleanup("解除安裝時恢復小隊失敗", () => PartyService?.RestoreAll());
                    TryCleanup("解除安裝時清理特效失敗", VfxManager.Clear);
                    TryCleanup("解除安裝時釋放實體資源失敗", () => EntitySpawner?.Dispose());

                    TryCleanup("解除安裝時關閉防火牆失敗", () =>
                    {
                        if (FirewallService?.HasPendingCleanup == true || ZoneService?.HasOfflinePractice == true)
                            FirewallService.Disable();
                    });

                    ThrowIfFailed();

                    lock (_subscriptionGate)
                    {
                        // 失败期间继续接收世界失效；全部原生资源清理完成后才取消订阅。
                        _subscriptionsStopped = true;
                        var subscribedPlugin = _subscribedXivPlugin;

                        if (subscribedPlugin != null)
                        {
                            TryCleanup("解除安裝時取消程序訂閱失敗", () =>
                                subscribedPlugin.DataSubscription.ProcessChanged -= OnFFXIVProcessChanged);
                            TryCleanup("解除安裝時取消區域訂閱失敗", () =>
                                subscribedPlugin.DataSubscription.ZoneChanged -= OnFFXIVZoneChanged);

                            if (failures == null)
                            {
                                _subscribedXivPlugin = null;
                                XivPluginInterop.plugin = null;
                            }
                        }
                    }

                    ThrowIfFailed();

                    GameInterop.Disconnect();
                    _gameData?.Dispose();
                    _gameData = null;
                    _gameDataFile = null;
                    _gameImage = null;
                    GameDataReady = false;
                    _ui?.Dispose();

                    if (!_statusLabel.IsDisposed)
                        _statusLabel.Text = "外掛已解除安裝";

                    _disposeCompleted = true;
                    StopFileLog();
                }
                catch
                {
                    try
                    {
                        if (!_statusLabel.IsDisposed)
                            _statusLabel.Text = "外掛解除安裝未完成，請再次解除安裝或重新啟用以重試。";
                    }
                    catch
                    { /* 状态栏失效时仍须向调用方报告原始清理失败。 */
                    }

                    throw;
                }
                finally
                {
                    _disposing = false;
                }
            }
        }

        /// <summary>在 ACT 界面线程串行处理启动预扫、解析插件通知、定期检查和手动重试。</summary>
        private async Task WatchGameProcessAsync()
        {
            // 等待 PluginMain 登记当前宿主后，再开始自动初始化。
            await Task.Yield();
            string attemptedPath = null;
            string observationError = null;
            var connectPending = false;

            while (!_disposeCompleted)
            {
                try
                {
                    RefreshXivPlugin();
                    await ApplyGameServerAsync(); // 繁中服分支新增：依設定的伺服器換遊戲
                    var process = ReadGameProcess();
                    var identity = GetProcessIdentity(process);
                    if (UpdateGameProcess(identity))
                    {
                        connectPending = identity.HasValue;
                        attemptedPath = null;
                        ResetGameClientNotice(); // 繁中服分支新增
                    }

                    var retry = _retryConnection;
                    _retryConnection = false;
                    if (retry)
                        ResetGameClientNotice(); // 繁中服分支新增
                    var oldConnectionClosed = !Disposed && FinishProcessDisconnect();
                    if (!Disposed && identity.HasValue)
                    {
                        connectPending |= retry;
                        if (connectPending && oldConnectionClosed && !FirewallService.HasPendingCleanup)
                            connectPending = !await ConnectGameProcessAsync(process, identity.Value);
                    }
                    else if (!Disposed)
                    {
                        if (retry)
                            LogRuntime("正在等待 FFXIV 解析外掛繫結遊戲程序。");

                        var configuredPath = Configuration.FfxivPath;
                        if (retry || !string.Equals(attemptedPath, configuredPath, StringComparison.OrdinalIgnoreCase))
                        {
                            attemptedPath = configuredPath;
                            var path = FfxivInstallation.Resolve(configuredPath);
                            if (path != null)
                                await PrepareGameAsync(path, () => !Disposed &&
                                    string.Equals(Configuration.FfxivPath, configuredPath, StringComparison.OrdinalIgnoreCase) &&
                                    !GetProcessIdentity(ReadGameProcess()).HasValue);
                        }
                    }

                    // 繁中服分支新增：同時開著兩個以上遊戲時，提示接到的是哪一個。連線還沒處理完時先不檢查。
                    if (!Disposed && !connectPending)
                        await RefreshGameClientsAsync();

                    observationError = null;
                }
                catch (Exception error)
                {
                    if (!Disposed && observationError != error.Message)
                        LogError("準備客戶端或讀取 FFXIV 繫結狀態失敗：" + error.Message);
                    observationError = error.Message;
                }

                // 部分版本的解析插件偶尔漏报 ProcessChanged，定期以 DataRepository 为准。
                if (!_disposeCompleted)
                    await _processRefresh.WaitAsync(1000);
            }
        }

        private void RefreshXivPlugin()
        {
            lock (_subscriptionGate)
            {
                if (Disposed || _subscriptionsStopped)
                    return;

                var parser = ActGlobals.oFormActMain?.ActPlugins
                    .Where(entry => entry.cbEnabled?.Checked != false)
                    .Select(entry => entry.pluginObj as FFXIV_ACT_Plugin.FFXIV_ACT_Plugin)
                    .FirstOrDefault(plugin => plugin?.PluginStarted == true &&
                        plugin.DataRepository != null && plugin.DataSubscription != null);
                var previous = _subscribedXivPlugin;
                if (ReferenceEquals(previous, parser))
                    return;

                if (previous != null)
                {
                    Latency.Stop(); // 繁中服分支新增：舊解析外掛的封包事件不再使用。
                    StopParserLog();
                    previous.DataSubscription.ProcessChanged -= OnFFXIVProcessChanged;
                    previous.DataSubscription.ZoneChanged -= OnFFXIVZoneChanged;
                }

                _subscribedXivPlugin = parser;
                try
                {
                    XivPluginInterop.plugin = parser;
                }
                catch (Exception error)
                {
                    LogWarning("獲取解析外掛日誌寫入服務失敗：" + error.Message);
                }

                if (parser != null)
                {
                    parser.DataSubscription.ProcessChanged += OnFFXIVProcessChanged;
                    parser.DataSubscription.ZoneChanged += OnFFXIVZoneChanged;
                    // 繁中服分支新增：遊戲已經連線時不會再走一次連線流程，換成新的解析外掛重新量。
                    if (PluginReady)
                        Latency.Start(parser.DataSubscription);
                    StartParserLog();
                }
            }
        }

        // 启停随解析插件和游戏连接切换，由 _subscriptionGate 串行处理。
        private void StartParserLog()
        {
            if (!Configuration.GenerateParserLogs || !PluginReady)
                return;

            try
            {
                if (!GameInterop.IsConnectedTo(ReadGameProcess()))
                    return;

                if (XivPluginInterop.LogOutput == null)
                    throw new InvalidOperationException("無法獲取 FF14 解析外掛的日誌寫入服務。");

                var log = new ParserLog(Configuration, ParserLogEntity.Read, LogWarning);
                _subscribedXivPlugin.DataSubscription.NetworkReceived += log.OnNetworkReceived;
                _parserLog = log;
            }
            catch (Exception error)
            {
                LogWarning("啟用解析日誌失敗：" + error.Message);
            }
        }

        private void StopParserLog()
        {
            if (_parserLog == null)
                return;

            _parserLog.Stop();
            _subscribedXivPlugin.DataSubscription.NetworkReceived -= _parserLog.OnNetworkReceived;
            _parserLog = null;
        }

        private Process ReadGameProcess() => _subscribedXivPlugin?.DataRepository?.GetCurrentFFXIVProcess();

        private static (int Id, DateTime Started)? GetProcessIdentity(Process process)
        {
            try
            {
                return process == null || process.HasExited ? ((int, DateTime)?)null : (process.Id, process.StartTime);
            }
            catch (InvalidOperationException)
            {
                // 读取 PID 和启动时间之间进程可能已经退出。
                return null;
            }
        }

        private void OnFFXIVProcessChanged(Process process) => SignalProcessRefresh();

        private void SignalProcessRefresh()
        {
            lock (_processRefresh)
            {
                if (_processRefresh.CurrentCount == 0)
                    _processRefresh.Release();
            }
        }

        /// <summary>切换目标时使旧世界和地址失效，并尝试恢复旧进程中仍存在的防火墙。</summary>
        private bool UpdateGameProcess((int Id, DateTime Started)? identity)
        {
            Exception cleanupError = null;

            lock (_initLock)
            {
                if (_disposeCompleted || _entityProcess == identity)
                    return false;

                _entityProcess = identity;
                PluginReady = false;
                Latency.Stop(); // 繁中服分支新增：遊戲行程改變，重新連線後再量。
                lock (_subscriptionGate)
                {
                    StopParserLog();
                    Commands?.Stop();
                }

                Interlocked.Increment(ref _worldGeneration);
                Studio?.StopTracking();
                VfxManager.InvalidateProcess();
                Volatile.Write(ref _entityZoneId, _subscribedXivPlugin?.DataRepository?.GetCurrentTerritoryID() ?? 0);
                ZoneService?.InvalidateOfflinePractice();
                ZoneService?.InvalidateWorld();
                PartyService?.InvalidateWorld();
                EntitySpawner?.ResetWorld();

                _disconnectPending = true;
                try
                {
                    FirewallService?.ResetProcess();
                    GameInterop.Disconnect();
                    _disconnectPending = false;
                }
                catch (Exception error)
                {
                    // 在旧进程的防火墙恢复完成前，保留它的连接供清理使用。
                    cleanupError = error;
                }
            }

            if (!Disposed)
            {
                _statusLabel.Text = identity.HasValue ? "正在準備連線 FFXIV……" : "等待 FFXIV 解析外掛繫結遊戲。";
                _ui?.OnEntityWorldChanged();
            }

            if (cleanupError != null)
            {
                var message = FirewallService?.HasPendingCleanup == true
                    ? "切換程序時清理舊連線失敗，請重試關閉防火牆："
                    : "切換程序時清理舊連線失敗：";
                LogError(message + cleanupError);
            }

            return true;
        }

        private bool FinishProcessDisconnect()
        {
            lock (_initLock)
            {
                if (!_disconnectPending)
                    return true;

                if (FirewallService.HasPendingCleanup && !FirewallService.TryResetExitedProcess())
                    return false;

                GameInterop.Disconnect();
                _disconnectPending = false;
            }

            _ui?.UpdateControlStates();
            return true;
        }

        private void OnFFXIVZoneChanged(uint zoneId, string zoneName)
        {
            lock (_initLock)
            {
                if (_disposeCompleted || CurrentTerritoryId == zoneId)
                    return;

                _parserLog?.ClearEntities();
                Volatile.Write(ref _entityZoneId, zoneId);
                Interlocked.Increment(ref _worldGeneration);
                Studio?.StopTracking();
                VfxManager.InvalidateWorld();
                ZoneService?.InvalidateWorld();
                PartyService?.InvalidateWorld();
                Latency.ResetPending(); // 繁中服分支新增
                // 外部换图发生后只能失效旧引用，不能再尝试释放上一场景的内存。
                EntitySpawner?.ResetWorld();
                PlayerActions?.Reset();
            }

            _ui?.OnEntityWorldChanged();
        }

        internal void RefreshSpawnPointPicker() => _ui?.RefreshSpawnPointPicker();

        internal void Log(LogType type, string message)
        {
            PluginLog.Add(type, message);
            FileLog?.Write(type, message);
            _ui?.RefreshLogView();
        }

        internal void LogError(string message) => Log(LogType.Error, message);
        internal void LogWarning(string message) => Log(LogType.Warning, message);
        internal void LogRuntime(string message) => Log(LogType.Runtime, message);
        internal void LogSim(string message) => Log(LogType.Sim, message);
        internal void LogVerbose(string message) => Log(LogType.Verbose, message);
    }
}
