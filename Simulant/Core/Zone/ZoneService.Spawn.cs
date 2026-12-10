using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Graphics.Environment;
using Simulant.Game.FFCS.Client.LayoutEngine;
using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using TerritoryType = Lumina.Excel.Sheets.TerritoryType;

namespace Simulant.Core.Zone
{
    internal sealed partial class ZoneService
    {
        internal uint CurrentTerritoryId
        {
            get
            {
                var tracked = _host.CurrentTerritoryId;
                if (tracked != 0)
                    return tracked;

                var connection = GameInterop.Connection;
                var game = GameMain.Instance;
                if (connection == null || game.IsNull())
                    return 0;

                try
                {
                    return game.CurrentTerritoryTypeId.Get();
                }
                catch (Exception) when (!ReferenceEquals(connection, GameInterop.Connection))
                {
                    return 0;
                }
            }
        }

        internal Task<SpawnPoint[]> GetSpawnPointsAsync(uint territoryId)
        {
            lock (_stateGate)
            {
                if (territoryId == _simulatedTerritoryId && _spawnData != null)
                    return Task.FromResult(_spawnData.Points);
            }

            var data = GameDataService.Instance;
            return Task.Run(() => data.GetSheet<TerritoryType>().TryGetRow(territoryId, out var territory)
                ? TerritorySpawnData.Scan(data, territory).Points : Array.Empty<SpawnPoint>());
        }

        internal bool TryMoveToSpawnPoint(uint territoryId, int worldGeneration, SpawnPoint point)
        {
            void CheckCurrent()
            {
                if (!_host.FirewallEnabled || _host.WorldGeneration != worldGeneration || !IsMapReady(territoryId, out _))
                    throw new OperationCanceledException("請等待當前地圖載入完成，再前往出生點。");
            }

            try
            {
                CheckCurrent();
                var connection = GameInterop.Connection ?? throw new InvalidOperationException("遊戲已斷開連線。");
                connection.RunInFrame(() => PlacePlayer(point.Position, CheckCurrent));
                _host.LogSim($"已前往出生點：{point}");
                return true;
            }
            catch (Exception error)
            {
                _host.LogWarning("前往出生點失敗：" + error.Message);
                return false;
            }
        }

        internal async Task SwitchSceneVariantAsync(uint territoryId, uint layerFilterKey)
        {
            var connection = GameInterop.Connection ?? throw new InvalidOperationException("遊戲已斷開連線。");
            var worldGeneration = _host.WorldGeneration;
            var data = GameDataService.Instance;
            var territory = data.GetSheet<TerritoryType>().GetRow(territoryId);
            var spawns = TerritorySpawnData.Scan(data, territory, layerFilterKey);
            byte weather = 0;

            void CheckCurrent()
            {
                if (!_host.FirewallEnabled || !IsInSimulatedTerritory ||
                    _host.WorldGeneration != worldGeneration || !ReferenceEquals(connection, GameInterop.Connection))
                    throw new OperationCanceledException("場景切換所屬的模擬區域已失效。");
            }

            connection.RunInFrame(() =>
            {
                CheckCurrent();
                if (!IsMapReady(territoryId, out _))
                    throw new InvalidOperationException("請等待當前區域載入完成，再切換版型。");

                weather = EnvManager.Instance.ActiveWeather;
                PlacePlayer(spawns.Recommended?.Position, CheckCurrent, layerFilterKey);
                lock (_stateGate)
                    _spawnData = spawns;
            });

            bool Ready()
            {
                CheckCurrent();
                return IsMapReady(territoryId, out _) && GameMain.Instance.CurrentTerritoryFilterKey == layerFilterKey;
            }

            await _phaseApplication.WaitUntilAsync(_ => Ready(), CancellationToken.None, "目標版型就緒");
            if (weather == 0)
                weather = TerritoryEnvironmentData.ReadDefaults(data, territoryId).Weather;

            if (weather != 0)
                connection.RunInFrame(() =>
                {
                    if (!Ready())
                        throw new OperationCanceledException("恢復天氣時目標版型已變化。");

                    _host.EnvironmentService.SetWeather(weather);
                });
        }

        private void PlacePlayer(Vector3? position, Action checkCurrent, uint? layerFilterKey = null)
        {
            checkCurrent();
            var me = _host.EntityProvider.GetMyself() ?? throw new InvalidOperationException("無法獲取玩家實體，不能設定出生點。");
            checkCurrent();
            // 这里直接设置 Pos 可能卡在半空中，实测 ActorSetPos 可以防止角色卡住
            me.ActorSetPos(position ?? me.Pos3D, me.Heading, layerFilterKey);
        }

        private Task PrepareSpawns(TerritoryType? territory, int worldVersion)
        {
            if (!territory.HasValue)
                return Task.CompletedTask;

            try
            {
                var spawns = TerritorySpawnData.Scan(GameDataService.Instance, territory.Value);
                lock (_stateGate)
                {
                    EnsureWorld(worldVersion);
                    _spawnData = spawns;
                }

                return OpenEntranceAsync(territory.Value.RowId, spawns.BarrierLayoutIds, worldVersion);
            }
            catch (Exception error)
            {
                if (!(error is OperationCanceledException))
                    _host.LogWarning("讀取出生點失敗：" + error.Message);
                return Task.CompletedTask;
            }
        }

        private async Task OpenEntranceAsync(uint territoryId, uint[] layoutIds, int worldVersion)
        {
            if (layoutIds.Length == 0)
                return;

            var clock = Stopwatch.StartNew();
            try
            {
                await _entranceApplication.ApplyAsync(async token =>
                {
                    await _entranceApplication.WaitUntilAsync(current =>
                    {
                        EnsureWorld(worldVersion);
                        return IsMapReady(territoryId, out _);
                    }, token, "出生圈所在的地圖佈局就緒");

                    var connection = GameInterop.Connection ?? throw new OperationCanceledException("遊戲已斷開連線。");
                    var cleared = 0;
                    connection.RunInFrame(() =>
                    {
                        token.ThrowIfCancellationRequested();
                        EnsureWorld(worldVersion);
                        if (!IsMapReady(territoryId, out _))
                            throw new OperationCanceledException("出生圈所屬的地圖佈局已切換。");

                        var world = LayoutWorld.Instance();
                        var layout = world.ActiveLayout;
                        foreach (var id in layoutIds)
                        {
                            token.ThrowIfCancellationRequested();
                            var group = world.GetLayoutInstance(InstanceType.SharedGroup, id);
                            if (group.IsNull() || group.Layout.Ptr != layout.Ptr)
                                continue;

                            group.SetActive(false);
                            group.SetColliderActive(false);
                            cleared++;
                        }
                    });

                    _host.LogVerbose(FormattableString.Invariant(
                        $"[出生圈計時] 區域 {territoryId}，{clock.Elapsed.TotalSeconds:F3} 秒：關閉 {cleared}/{layoutIds.Length} 個場地組。"));
                });
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception error)
            {
                _host.LogWarning("解除出生圈失敗：" + error.Message);
            }
        }
    }
}
