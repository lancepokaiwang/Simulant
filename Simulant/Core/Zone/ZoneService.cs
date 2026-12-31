using Simulant.Game;
using Simulant.Game.Data;
using Lumina.Excel.Sheets;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.LayoutEngine;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Game.FFCS.Client.UI;
using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.Core.Zone
{
    internal sealed partial class ZoneService
    {
        private readonly PluginHost _host;
        private readonly object _stateGate = new object();
        private readonly PhaseApplication _phaseApplication = new PhaseApplication();
        private readonly PhaseApplication _entranceApplication = new PhaseApplication();
        private Task _openingEntrance = Task.CompletedTask;
        private TerritorySpawnData _spawnData;
        private uint? _simulatedTerritoryId;
        private int _worldVersion;
        private GreenScreenStage _greenScreen;
        public ZoneService(PluginHost host)
        {
            _host = host;
        }

        internal GreenScreenStage ActiveGreenScreen
        {
            get
            {
                GreenScreenStage stage;
                lock (_stateGate)
                {
                    stage = _simulatedTerritoryId == GreenScreenStage.TerritoryId ? _greenScreen : null;
                }

                return stage?.IsReady == true ? stage : null;
            }
        }

        private const uint InstanceContentDirectorPrefix = 0x80030000;
        private const uint PublicContentDirectorPrefix = 0x80040000;

        // 保留完整编号，切换区域时用同一个编号清理旧 Director。
        private uint _loadedContentDirectorId;

        internal uint ContentDirectorId
        {
            get
            {
                lock (_stateGate)
                    return _loadedContentDirectorId;
            }
        }

        private (uint TerritoryId, Vector3 Position, (Job Job, ulong Mainhand, ulong Offhand) JobState)? _initialState;
        private TerritoryReturnState _returnState;

        private enum TerritoryReturnState
        {
            InPlace,
            LoadRequired,
            LoadRequested
        }

        public bool IsInSimulatedTerritory
        {
            get
            {
                lock (_stateGate)
                    return _simulatedTerritoryId.HasValue;
            }
        }

        /// <summary>模拟切区已开始，仍需完成返回原区域。</summary>
        internal bool HasPendingReturn
        {
            get
            {
                lock (_stateGate)
                    return _returnState != TerritoryReturnState.InPlace;
            }
        }

        internal void CancelPendingPhase()
        {
            _phaseApplication.Cancel();
            _entranceApplication.Cancel();
        }

        // 外部换图/进程退出时只丢弃归属，不在新世界中清理旧副本实例。
        internal void InvalidateWorld()
        {
            GreenScreenStage greenScreen;
            lock (_stateGate)
            {
                _worldVersion++;
                _simulatedTerritoryId = null;
                ClearInitialState();
                _playerJobChangePending = false;
                _loadedContentDirectorId = 0;
                _spawnData = null;
                greenScreen = _greenScreen;
                _greenScreen = null;
            }

            CancelPendingPhase();
            _host.PlayerActions?.InvalidateSimLevel();
            ReleaseGreenScreen(greenScreen);
        }

        private void EnsureWorld(int worldVersion)
        {
            lock (_stateGate)
                if (_worldVersion != worldVersion)
                    throw new OperationCanceledException("地圖操作所屬的世界已經失效。");
        }

        public bool TryEnterTerritory(int territoryId)
        {
            CancelPendingPhase();

            GreenScreenStage newStage = null;
            try
            {
                int worldVersion;
                GreenScreenStage greenScreen = null;

                lock (_stateGate)
                {
                    if (_returnState == TerritoryReturnState.LoadRequested)
                        throw new InvalidOperationException("尚未確認返回原區域，請先重試退出模擬。");
                    if (!_initialState.HasValue)
                        throw new InvalidOperationException("請先開啟防火牆，記錄模擬前的區域和角色狀態。");

                    worldVersion = _worldVersion;
                    if (territoryId == GreenScreenStage.TerritoryId)
                        greenScreen = _greenScreen;
                }

                GameMain.Instance.ThrowIfNull();

                if (territoryId == GreenScreenStage.TerritoryId && greenScreen == null)
                    greenScreen = newStage = GreenScreenStage.Load();

                var territory = GameDataService.Instance.GetSheet<TerritoryType>().GetRowOrDefault((uint)territoryId);

                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _returnState = TerritoryReturnState.LoadRequired;
                    _simulatedTerritoryId = null;
                    _greenScreen?.BeginTransition();
                    if (newStage != null)
                    {
                        _greenScreen = newStage;
                        newStage = null;
                    }
                }

                LoadTerritoryInternal(territoryId, territory, worldVersion);

                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _simulatedTerritoryId = (uint)territoryId;
                }

                _openingEntrance = PrepareSpawns(territory, worldVersion);
                var placeName = greenScreen != null ? GreenScreenStage.Name
                    : territory?.PlaceName.ValueNullable?.Name.ExtractText() ?? "未知區域";
                _host.LogSim($"已進入區域：{placeName} ({territoryId})");

                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception ex)
            {
                _host.LogError("進入區域失敗：" + ex.ToString());
                return false;
            }
            finally
            {
                ReleaseGreenScreen(newStage);
            }
        }

        public bool ExitToInitialTerritory()
        {
            CancelPendingPhase();

            try
            {
                int worldVersion;
                (uint TerritoryId, Vector3 Position, (Job Job, ulong Mainhand, ulong Offhand) JobState)? initialState;
                TerritoryReturnState returnState;

                lock (_stateGate)
                {
                    worldVersion = _worldVersion;
                    initialState = _initialState;
                    returnState = _returnState;
                }

                if (!initialState.HasValue)
                {
                    _host.PlayerActions?.RestoreSimPlayer();
                    return true;
                }

                // 已回到大厅时解除旧区域和角色的恢复责任。
                var player = _host.EntityProvider.GetMyself();

                if (player == null || !player.IsAlive)
                {
                    InvalidateWorld();
                    return true;
                }

                var (territoryId, position, jobState) = initialState.Value;
                var reloadTerritory = returnState != TerritoryReturnState.InPlace;
                TerritoryType? territory = null;
                if (reloadTerritory)
                {
                    territory = GameDataService.Instance.GetSheet<TerritoryType>().GetRowOrDefault(territoryId);
                    lock (_stateGate)
                    {
                        EnsureWorld(worldVersion);
                        _simulatedTerritoryId = null;
                        _greenScreen?.BeginTransition();
                    }

                    if (returnState == TerritoryReturnState.LoadRequired)
                    {
                        LoadTerritoryInternal((int)territoryId, territory, worldVersion, exitingSimulation: true);

                        lock (_stateGate)
                        {
                            EnsureWorld(worldVersion);
                            _returnState = TerritoryReturnState.LoadRequested;
                        }
                    }

                    WaitForInitialTerritory(territoryId, worldVersion);
                }
                else
                    _host.PlayerActions?.Reset();

                RestorePlayerClass(jobState, worldVersion);
                RestoreInitialPosition(position, worldVersion);
                // 繁中服分支新增：角色已離開模擬場地，不會再產生新的請求；此時防火牆還開著，清除後不會把模擬中的座標送出去。
                _host.ReleaseCollisionMove();

                if (reloadTerritory)
                {
                    EnsureWorld(worldVersion);
                    _host.EnvironmentService.SetBgm(0);

                    GreenScreenStage greenScreen;
                    lock (_stateGate)
                    {
                        EnsureWorld(worldVersion);
                        if (!IsMapReady(territoryId, out var state))
                            throw new InvalidOperationException("恢復位置後，原區域尚未就緒：" + state);

                        _returnState = TerritoryReturnState.InPlace;
                        greenScreen = _greenScreen;
                        _greenScreen = null;
                    }
                    ReleaseGreenScreen(greenScreen);
                }
                _host.PlayerActions?.RestoreSimPlayer();

                if (reloadTerritory)
                {
                    var placeName = territory?.PlaceName.ValueNullable?.Name.ExtractText() ?? "未知區域";
                    _host.LogSim($"已返回真實區域：{placeName} ({territoryId})");
                }

                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception ex)
            {
                _host.LogError("恢復原區域或角色狀態失敗：" + ex.Message);
                return false;
            }
        }

        private void ReleaseGreenScreen(GreenScreenStage stage)
        {
            try
            {
                stage?.Dispose();
            }
            catch (Exception ex)
            {
                _host.LogWarning("未能釋放綠幕場景資源：" + ex.Message);
            }
        }

        internal void RecordInitialState()
        {
            uint territoryId;
            Vector3 position;

            lock (_stateGate)
            {
                if (_initialState.HasValue)
                    return;

                territoryId = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();
                if (territoryId == 0)
                    throw new InvalidOperationException("當前真實區域尚未就緒，無法記錄開啟防火牆前的狀態。");

                var player = _host.EntityProvider.GetMyself()
                    ?? throw new InvalidOperationException("無法獲取玩家實體，不能記錄開啟防火牆前的狀態。");
                position = player.Pos3D;
                _initialState = (territoryId, position, CapturePlayerJob(player));
            }

            _host.LogRuntime($"已記錄真實地圖：{territoryId}");
            _host.LogRuntime(FormattableString.Invariant($"已記錄真實位置：{position.X}, {position.Y}, {position.Z}"));
        }

        internal void ClearInitialState()
        {
            lock (_stateGate)
            {
                _initialState = null;
                _originalMainhand = null;
                _originalOffhand = null;
                _returnState = TerritoryReturnState.InPlace;
            }
        }

        private void WaitForInitialTerritory(uint territoryId, int worldVersion)
        {
            // ACT 的卸载入口是同步的。限时等待游戏进程完成换图，超时后保留记录供重试。
            var clock = Stopwatch.StartNew();

            while (true)
            {
                EnsureWorld(worldVersion);
                if (IsMapReady(territoryId, out var state))
                    return;

                if (clock.Elapsed.TotalSeconds >= 5)
                    throw new TimeoutException($"等待原區域 {territoryId} 就緒超過 5 秒：{state}");

                Thread.Sleep(50);
            }
        }

        private void RestoreInitialPosition(Vector3 initialPosition, int worldVersion)
        {
            EnsureWorld(worldVersion);
            var me = _host.EntityProvider.GetMyself()
                ?? throw new InvalidOperationException("無法獲取玩家實體，不能恢復真實位置。");

            EnsureWorld(worldVersion);
            // 用 ActorSetPos 同步位置，避免角色停在半空。
            me.ActorSetPos(initialPosition, me.Heading);
            EnsureWorld(worldVersion);
            var actual = me.Pos3D;
            if (!(Vector3.Distance(actual, initialPosition) <= 0.1f))
                throw new InvalidOperationException(FormattableString.Invariant(
                    $"真實位置驗證失敗：期望 {initialPosition}，實際 {actual}。"));

            _host.LogRuntime(FormattableString.Invariant($"已恢復真實位置：{actual.X}, {actual.Y}, {actual.Z}"));
        }

        private static bool IsMapReady(uint territoryId, out string state)
        {
            var game = GameMain.Instance.ThrowIfNull();
            var world = LayoutWorld.Instance();
            var layout = world.IsNull() ? default : world.ActiveLayout;
            var loadState = game.TerritoryLoadState.Get();
            var currentTerritory = game.CurrentTerritoryTypeId.Get();
            var layoutTerritory = layout.IsNull() ? 0u : layout.TerritoryTypeId;
            var layerFilterKey = layout.IsNull() ? 0u : layout.LayerFilterKey;
            var initState = layout.IsNull() ? -1 : layout.InitState.Get();
            state = $"地圖載入狀態={loadState}，當前區域={currentTerritory}；"
                + (layout.IsNull() ? "場地尚不存在" : $"場地區域={layoutTerritory}，版型={layerFilterKey}，初始化狀態={initState}");

            // 原生按指定版型加载时，LayoutManager 的区域编号为 0。
            var matchingLayout = layoutTerritory == territoryId ||
                (layoutTerritory == 0 && layerFilterKey != 0 && layerFilterKey == game.CurrentTerritoryFilterKey);
            return territoryId != 0 && loadState == 2 && currentTerritory == territoryId && matchingLayout && initState == 7;
        }

        private void LoadTerritoryInternal(int territoryId, TerritoryType? territory, int worldVersion, bool exitingSimulation = false)
        {
            EnsureWorld(worldVersion);
            _entranceApplication.Cancel();

            lock (_stateGate)
                _spawnData = null;

            _host.PrepareEntityWorldChange((uint)territoryId, exitingSimulation);
            GameInterop.Connection.RunInFrame(() => SwitchTerritoryInFrame(territoryId, territory, worldVersion));
            EnsureWorld(worldVersion);
            _host.CompleteEntityWorldChange();
            _host.PlayerActions.ResetCooldowns();
        }

        private void SwitchTerritoryInFrame(int territoryId, TerritoryType? territory, int worldVersion)
        {
            EnsureWorld(worldVersion);
            var player = _host.EntityProvider.GetMyself()
                ?? throw new InvalidOperationException("無法確認本機角色，不能清理舊區域。");
            uint loadedDirectorId;

            lock (_stateGate)
            {
                EnsureWorld(worldVersion);
                loadedDirectorId = _loadedContentDirectorId;
            }

            if (loadedDirectorId != 0)
            {
                _host.LogVerbose($"FinalizeContentDirector: {loadedDirectorId:X8}");
                EnsureWorld(worldVersion);
                EventFramework.Instance.FinalizeInstanceContent(loadedDirectorId);

                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _loadedContentDirectorId = 0;
                }
            }

            // 同一帧内按原生入口回收旧区域对象，再卸载布局。客户端的整区清理会同时销毁本机角色。
            _host.LogVerbose("回收舊區域物件");
            EnsureWorld(worldVersion);
            ClearOtherCharacters(player.Address);
            ClientObjectManager.Instance.ThrowIfNull().DeleteAllObjects();
            EventObjectManager.Instance.ThrowIfNull().Clear();
            StandObjectManager.Instance().ThrowIfNull().Clear();
            ReactionEventObjectManager.Instance().ThrowIfNull().DeleteAllObjects();

            EnsureWorld(worldVersion);
            DisableCurrentObjects(worldVersion);

            var nextDirectorId = ResolveContentDirectorId(territory);

            if (nextDirectorId != 0)
            {
                _host.LogVerbose($"SetupContentDirector: {nextDirectorId:X8}");
                EnsureWorld(worldVersion);
                EventFramework.Instance.SetupInstanceContent(nextDirectorId, nextDirectorId & 0xFFFF);

                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _loadedContentDirectorId = nextDirectorId;
                }
            }

            _host.LogVerbose($"LoadZone: {territoryId}");
            EnsureWorld(worldVersion);
            GameMain.Instance.ThrowIfNull().LoadZone((uint)territoryId);

            _host.LogVerbose($"SetTerritoryTypeId: {territoryId}");
            EnsureWorld(worldVersion);
            EventFramework.Instance.ThrowIfNull().SetTerritoryTypeId((ushort)territoryId);

            // 原生 ZoneInit 也会通知 UIModule，卫月在此更新当前区域。
            // 繁中服分支新增：7.3x 不送，因為送了也沒有作用。
            // 來源：2026-12-15 反組譯使用者的繁中服衛月（Dalamud 13.0.0.16）：ClientState 的 UIModule.HandlePacket 鉤子
            // 只處理職業切換與等級變化，目前地圖只在原生 ZoneInit 封包處理函式（HandleZoneInitPacket）的鉤子裡更新。
            // 國際服的新版衛月（15.0.4.3）才在 UIModule 收到 ZoneInit 時更新地圖，上游（PR #17）針對的是這個版本。
            // 另外繁中服衛月附帶的 FFXIVClientStructs（第 6966 版）沒有封包類型 5 與 ZoneInitPacket，7.3x 的版面也無從核對。
            // 繁中服衛月改版成在 UIModule 處理 ZoneInit 時，再重新評估。
            if (ClientLayout.IsLegacy73)
                return;

            _host.LogVerbose($"UIModule ZoneInit: {territoryId}");
            EnsureWorld(worldVersion);
            Framework.Instance.UIModule.Ptr.As<UIModuleInterface>().HandleZoneInitPacket(new ZoneInitPacket
            {
                TerritoryTypeId = (ushort)territoryId
            });
        }

        private static void ClearOtherCharacters(IntPtr player)
        {
            var manager = CharacterManager.Instance().ThrowIfNull();
            var characters = manager.BattleCharas.Get();
            if (player == IntPtr.Zero || Array.IndexOf(characters, player) < 0)
                throw new InvalidOperationException("原生角色表中未找到本機角色，不能清理舊區域。");

            for (var index = 0; index < characters.Length; index++)
            {
                var character = characters[index];
                if (character != IntPtr.Zero && character != player)
                    manager.DeleteCharacterAtIndex(index);
            }
        }

        // 需要扫描全部实体（含本地实体），似乎有实体模型的时候游戏有概率会炸
        // to-do: EntityProvider
        private void DisableCurrentObjects(int worldVersion)
        {
            var count = 0;

            foreach (var entity in GameObjectManager.Instance().Objects.IndexSorted.GameObjects)
            {
                EnsureWorld(worldVersion);

                if (entity.IsNull())
                    continue;

                try
                {
                    entity.DisableDraw();
                }
                catch (Exception ex)
                {
                    _host.LogWarning("DisableDraw 失敗：" + ex.Message);
                }

                count++;
            }

            _host.LogVerbose($"DisableDraw 時實體總數：{count}");
        }

        private static uint ResolveContentDirectorId(TerritoryType? territory)
        {
            var content = territory?.ContentFinderCondition.ValueNullable?.Content;
            if (!content.HasValue || content.Value.RowId == 0)
                return 0;

            var reference = content.Value;
            if (reference.Is<InstanceContent>())
                return InstanceContentDirectorPrefix | reference.RowId;
            if (reference.Is<PublicContent>())
                return PublicContentDirectorPrefix | reference.RowId;
            return 0;
        }
    }
}
