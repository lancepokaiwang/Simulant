using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.Event;
using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Simulant.Core.Zone
{
    internal sealed partial class ZoneService
    {
        internal bool IsApplyingPhase => _phaseApplication.IsPending;

        public Task<bool> EnterPhase(PhaseData phaseData) => PreparePhase(phaseData, applyMapEffects: true);

        internal async Task<bool> PreparePhase(PhaseData phaseData, bool applyMapEffects)
        {
            try
            {
                if (!IsInSimulatedTerritory)
                    throw new InvalidOperationException("當前不在模擬區域中，無法進入階段。");

                var openingEntrance = _openingEntrance;
                var applied = await ApplyPhaseData(phaseData, applyMapEffects);
                await openingEntrance;
                return applied;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception ex)
            {
                _host.LogError("進入階段失敗：" + ex.ToString());
                return false;
            }
        }

        private Task<bool> ApplyPhaseData(PhaseData phaseData, bool applyMapEffects)
        {
            int worldVersion;
            uint territoryId;
            Vector3? spawn;
            bool placeBeforeReady;
            GreenScreenStage greenScreen;

            lock (_stateGate)
            {
                territoryId = _simulatedTerritoryId ?? throw new OperationCanceledException();
                worldVersion = _worldVersion;
                greenScreen = territoryId == GreenScreenStage.TerritoryId ? _greenScreen : null;
                var recommended = _spawnData?.Recommended;
                var phaseSpawn = phaseData.Spawn;
                spawn = phaseSpawn ?? (greenScreen != null ? TerritorySpawnData.GreenScreenPosition : recommended?.Position);
                placeBeforeReady = greenScreen == null && (phaseSpawn.HasValue || recommended?.Circle != null);
            }

            // 繁中服分支：副本可以只指定天氣，其餘照區域資料。
            var useDefaults = phaseData.ReadsTerritory && greenScreen == null;
            var defaults = useDefaults ? TerritoryEnvironmentData.ReadDefaults(GameDataService.Instance, territoryId) : default;
            var weather = useDefaults && phaseData.Weather == 0 ? defaults.Weather : phaseData.Weather;
            var bgm = useDefaults ? defaults.Bgm : phaseData.BGM;
            var mapEffectFlags = phaseData.MapEffectFlags;
            var clock = Stopwatch.StartNew();
            _host.LogSim($"進入階段 {phaseData.Name}：天氣 {weather}，BGM {bgm}，座標 {spawn?.ToString(null, System.Globalization.CultureInfo.InvariantCulture) ?? "null"}");

            void CheckCurrent(CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                EnsureWorld(worldVersion);
            }

            void SetSpawn(CancellationToken token)
            {
                CheckCurrent(token);

                if (!spawn.HasValue)
                    return;

                PlacePlayer(spawn.Value, () => CheckCurrent(token));
            }

            var needsDirector = useDefaults && ContentDirectorId != 0;

            foreach (var flag in mapEffectFlags)
                needsDirector |= flag.HasValue;

            string lastState = null;

            bool Ready(CancellationToken token)
            {
                CheckCurrent(token);
                var ready = IsMapReady(territoryId, out var state);

                if (ready && (needsDirector || useDefaults))
                {
                    var framework = EventFramework.Instance;
                    var director = framework.IsNull() ? default : framework.ContentDirector;
                    var directorReady = !director.IsNull();
                    ready = !needsDirector || directorReady;
                    state += $"；場地效果控制器已建立={directorReady}";
                    if (ready && useDefaults)
                    {
                        ready = EnvironmentService.TryReadDefaultMapEffects(director, defaults.RequiredMapEffectCount, out var flags);
                        mapEffectFlags = flags;
                        state += $"；場地效果槽位已就緒={ready}";
                    }
                }

                if (state != lastState)
                {
                    lastState = state;
                    _host.LogVerbose(FormattableString.Invariant($"[場地初始化] 區域 {territoryId}，{clock.Elapsed.TotalSeconds:F3} 秒：{state}"));
                }

                return ready;
            }

            void Apply(CancellationToken token)
            {
                CheckCurrent(token);
                if (greenScreen != null)
                {
                    greenScreen.ActivateFloor();
                    SetSpawn(token);
                    _host.LogRuntime("區域 1 已載入綠幕地板，角色已放置到場地內。");
                }
                else if (!placeBeforeReady)
                {
                    SetSpawn(token);
                }

                _host.EnvironmentService.SetWeather(weather);
                CheckCurrent(token);
                _host.EnvironmentService.SetBgm(bgm);
            }

            return _phaseApplication.ApplyAsync(token =>
            {
                if (placeBeforeReady)
                    SetSpawn(token);
            }, Apply, Ready, async token =>
            {
                if (applyMapEffects)
                {
                    // 地图就绪后，副本的部分场地组仍可能在加载。
                    await _phaseApplication.ApplyMapEffectsAsync(mapEffectFlags, (slot, mask) =>
                    {
                        CheckCurrent(token);
                        return _host.EnvironmentService.PlayMapEffectDirect(slot, mask, logFailure: false);
                    }, token);
                }

                CheckCurrent(token);
                _host.LogVerbose(FormattableString.Invariant($"[場地初始化] 區域 {territoryId}，{clock.Elapsed.TotalSeconds:F3} 秒：階段「{phaseData.Name}」已就緒。"));
                _host.EnvironmentService.LogBgmState("階段就緒");
            });
        }
    }
}
