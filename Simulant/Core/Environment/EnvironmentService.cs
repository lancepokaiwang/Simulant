using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Event;
using Simulant.Game.FFCS.Client.Game.InstanceContent;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Graphics.Environment;
using Simulant.Game.FFCS.Client.LayoutEngine;
using Simulant.Game.FFCS.Client.LayoutEngine.Group;
using Simulant.Game.FFCS.Client.System.Framework;
using System;

namespace Simulant.Core.Environment
{
    internal sealed class EnvironmentService
    {
        private readonly PluginHost _host;

        public EnvironmentService(PluginHost host)
        {
            _host = host;
        }

        public void SetWeather(byte weatherId, float transitionTime = 1f)
        {
            var envManager = EnvManager.Instance;
            envManager.Ptr.ThrowIfZero(nameof(SetWeather), 0, "設定天氣");
            WriteWeather(envManager, weatherId, transitionTime);
        }

        private static void WriteWeather(EnvManager envManager, byte weatherId, float transitionTime)
        {
            envManager.ActiveWeather.Set(weatherId);
            envManager.TransitionTime.Set(transitionTime);
        }

        private const long DaySeconds = 86400;

        /// <summary>
        /// 繁中服分支：把畫面的時刻固定在一天中的 <paramref name="secondOfDay"/> 秒，傳入 null 時恢復成跟著時間走。
        /// 有些天氣在不同時刻的光線不同。寫入前先確認讀到的是時鐘；對不上（改版後偏移不同）就不寫，只記警告。
        /// </summary>
        internal bool FreezeTime(long? secondOfDay)
        {
            var framework = Framework.Instance;
            framework.Ptr.ThrowIfZero(nameof(FreezeTime), 0, "固定時刻");
            var now = framework.EorzeaTime.Get();
            var flag = framework.IsEorzeaTimeOverridden.Get();
            // 艾歐澤亞時間是現實時間（Unix 秒）的 144/7 倍；相差一天以上就代表讀到的不是時鐘。
            var expected = DateTimeOffset.UtcNow.ToUnixTimeSeconds() * 144 / 7;
            if (flag > 1 || flag == 0 && Math.Abs(now - expected) > DaySeconds)
            {
                _host.LogWarning($"讀到的遊戲時刻不合理（{now}，旗標 {flag}），不固定時刻。");
                return false;
            }
            if (secondOfDay.HasValue)
            {
                framework.EorzeaTimeOverride.Set(now - now % DaySeconds + secondOfDay.Value);
                framework.IsEorzeaTimeOverridden.Set(1);
            }
            else
                framework.IsEorzeaTimeOverridden.Set(0);
            return true;
        }

        /// <summary>读取已加载的区域及其当前生效的天气和场地效果列表。</summary>
        internal bool TryReadCurrent(out LiveEnvironment current)
        {
            current = default;
            var connection = GameInterop.Connection;
            if (connection == null || !_host.PluginReady || !_host.GameDataReady ||
                _host.IsInitializing || _host.IsSwitchingTerritory || _host.Disposed)
                return false;

            var game = GameMain.Instance;
            if (game.IsNull() || EnvManager.InstancePtrPtr == IntPtr.Zero || game.TerritoryLoadState.Get() != 2)
                return false;

            var territory = game.CurrentTerritoryTypeId.Get();
            uint layerFilterKey = game.CurrentTerritoryFilterKey;
            var manager = EnvManager.Instance;
            if (territory == 0 || manager.IsNull())
                return false;

            var framework = EventFramework.InstancePtrPtr == IntPtr.Zero ? default : EventFramework.Instance;
            var director = framework.IsNull() ? default : framework.ContentDirector;
            var list = director.IsNull() ? default : director.MapEffects;
            var count = list.IsNull() ? 0 : Math.Min((int)list.ItemCount.Get(), ContentDirector.MapEffectList.Capacity);
            var weather = manager.ActiveWeather.Get();
            if (game.TerritoryLoadState.Get() != 2 || territory != game.CurrentTerritoryTypeId.Get() ||
                layerFilterKey != game.CurrentTerritoryFilterKey || !ReferenceEquals(connection, GameInterop.Connection))
                return false;

            current = new LiveEnvironment(connection, territory, layerFilterKey, manager, weather, director, list, count);
            return true;
        }

        internal bool TrySetCurrentWeather(LiveEnvironment shown, byte weather)
        {
            if (!TryReadCurrent(out var current) || !shown.IsSameRegion(current))
                return false;

            // 与 Hyperborea 的天气编辑行为一致，使用半秒过渡。
            WriteWeather(current.Manager, weather, 0.5f);
            return true;
        }

        /// <summary>读取当前场景已加载的动画及其播放状态，副本槽位同时提供记录状态。</summary>
        internal (ushort? Recorded, ushort? Playing, ushort? LastStarted)?[] ReadSceneAnimationPlayback(LiveEnvironment shown,
            (int? Index, uint LayoutId)[] targets)
        {
            var connection = GameInterop.Connection;
            if (connection == null || !TryReadCurrent(out var current) || !shown.IsSameLayout(current))
                return null;

            var memory = connection.Memory;
            var worldAddress = LayoutWorld.InstancePtrPtr;
            var world = worldAddress == IntPtr.Zero ? default : memory.Read<IntPtr>(worldAddress).As<LayoutWorld>();
            var active = world.IsNull() ? default : world.ActiveLayout;
            var global = active.IsNull() ? default : world.GlobalLayout;
            if (active.IsNull() || memory.Read<int>(active.InitState.Ptr) < 7 || !ReferenceEquals(GameInterop.Connection, connection))
                return null;

            var reader = new SharedGroupTimelineReader(memory, active, global);
            var result = new (ushort? Recorded, ushort? Playing, ushort? LastStarted)?[targets.Length];
            for (var i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                ushort? recorded = null;
                if (target.Index is int index)
                {
                    if (index >= current.SlotCount || !reader.HasInstance(target.LayoutId))
                        continue;
                    var item = current.MapEffects.GetItem(index);
                    if (memory.Read<uint>(item.LayoutId.Ptr) != target.LayoutId)
                        continue;
                    var state = memory.Read<ushort>(item.State.Ptr);
                    if (state != 0 || item.IsTimelineApplied.Get())
                        recorded = state;
                }

                var playback = reader.ReadPlayback(target.LayoutId);
                if (target.Index.HasValue || playback.HasValue)
                    result[i] = (recorded, playback?.Playing, playback?.LastStarted);
            }

            return ReferenceEquals(GameInterop.Connection, connection) &&
                TryReadCurrent(out var after) && current.IsSameLayout(after) &&
                memory.Read<IntPtr>(worldAddress) == world.Ptr &&
                world.ActiveLayout.Ptr == active.Ptr && world.GlobalLayout.Ptr == global.Ptr &&
                ReferenceEquals(GameInterop.Connection, connection)
                ? result : null;
        }

        internal static bool TryReadDefaultMapEffects(ContentDirector director, int requiredCount, out ushort?[] flags)
        {
            flags = Array.Empty<ushort?>();
            var list = director.IsNull() ? default : director.MapEffects;
            if (list.IsNull())
                return requiredCount == 0;

            var count = Math.Min((int)list.ItemCount.Get(), ContentDirector.MapEffectList.Capacity);
            if (count < requiredCount)
                return false;
            if (count == 0)
                return true;

            var groups = ReadCurrentSharedGroups();
            if (groups == null)
                return false;

            // 控制器的槽位表可以覆盖同一区域的多套版型，默认初始化只处理当前场景中的组。
            var defaults = new ushort?[count];
            for (var slot = 0; slot < count; slot++)
            {
                uint layoutId = list.GetItem(slot).LayoutId;
                if (layoutId != 0 && groups.HasInstance(layoutId))
                    defaults[slot] = 4;
            }

            flags = defaults;
            return true;
        }

        private static SharedGroupTimelineReader ReadCurrentSharedGroups()
        {
            var world = LayoutWorld.Instance();
            var active = world.IsNull() ? default : world.ActiveLayout;
            return active.IsNull() ? null : new SharedGroupTimelineReader(GameInterop.Connection.Memory, active, world.GlobalLayout);
        }

        /// <summary>预览当前场景的动画。普通场地组的掩码为零时停止正在播放的时间轴。</summary>
        internal bool ApplySceneAnimation(LiveEnvironment shown, int? slot, uint layoutId, ushort mask)
        {
            if (!TryReadCurrent(out var current) || !shown.IsSameLayout(current))
                return false;
            if (slot is int index)
                return index < current.SlotCount && current.MapEffects.GetItem(index).LayoutId == layoutId &&
                    PlayMapEffectDirect(current.Director, (uint)index, mask);

            var reader = ReadCurrentSharedGroups();
            var group = reader?.FindLoadedGroup(layoutId) ?? default;
            if (group.IsNull())
                return false;
            var stop = mask == 0;
            var timelines = stop ? reader.ReadPlayback(group)?.Playing : mask;
            if (!timelines.HasValue)
                return false;
            var applied = true;
            for (var bit = 0; bit < SharedGroupLayoutInstance.TimelineSlotCount; bit++)
                if ((timelines.Value & (1 << bit)) != 0)
                    applied &= stop ? group.StopTimeline((uint)bit) : group.PlayTimeline((uint)bit, 0);
            return applied;
        }

        /// <summary>
        /// 按收包的顶层子函数播放场地效果，以便其他插件检测到事件。地图组尚未就绪时由原生延后播放。<br />
        /// 仅应用于模拟流程中，不应用于地图或阶段的初始化。
        /// </summary>
        /// <remarks>
        /// <paramref name="directorId"/> 为当前副本的完整事件 ID。<br />
        /// 以 ACT 日志 <c>00020001:0F</c> 为例。<br />
        /// · <paramref name="slot"/> 为从 0 开始的槽位索引 <c>0x0F</c>。<br />
        /// · <paramref name="playTimelineMask"/> 为优先播放的动画掩码 <c>0x0002</c>，为 0 时只更新状态。<br />
        /// · <paramref name="saveTimelineMask"/> 为写入槽位的状态掩码 <c>0x0001</c>，供重试和延后补播使用。
        /// </remarks>
        internal void PlayMapEffect(uint directorId, uint slot, ushort playTimelineMask, ushort saveTimelineMask)
        {
            var eventFramework = EventFramework.Instance;
            eventFramework.ContentDirector
                .ThrowIfNull($"當前地圖中不存在 ContentDirector，無法播放場地動畫（槽位 {slot}，動畫 {playTimelineMask}）。");

            // ContentDirector.ApplyMapEffect 的优先播放分支会先按索引访问槽位，再检查 ItemCount。
            if (slot >= ContentDirector.MapEffectList.Capacity)
                throw new ArgumentOutOfRangeException(nameof(slot), $"指定的 MapEffect 槽位 #{slot} 超出範圍 {ContentDirector.MapEffectList.Capacity}。");

            eventFramework.HandleMapEffectPacket(new MapEffectPacket
            {
                EventId = directorId,
                State = saveTimelineMask,
                TimelineIndex = playTimelineMask,
                Index = (byte)slot
            });
        }

        /// <summary>繁中服分支（2026-12-23）：讀回場效槽位的實際狀態（診斷用）。Started 是客戶端有沒有真的播過指定的動畫。</summary>
        internal (bool Started, string Text) DescribeMapEffect(uint slot, ushort mask)
        {
            var director = EventFramework.Instance.ContentDirector;
            var effects = director.IsNull() || slot >= ContentDirector.MapEffectList.Capacity ? default : director.MapEffects;
            if (effects.IsNull() || slot >= effects.ItemCount.Get())
                return (false, $"槽位 0x{slot:X} 不存在");

            var item = effects.GetItem((int)slot);
            var layoutId = (uint)item.LayoutId;
            var groups = ReadCurrentSharedGroups();
            var exists = groups?.HasInstance(layoutId) == true;
            var loaded = exists && !groups.FindLoadedGroup(layoutId).IsNull();
            var playback = loaded ? groups.ReadPlayback(layoutId) : null;
            var started = playback.HasValue && ((playback.Value.Playing | (playback.Value.LastStarted ?? 0)) & mask) != 0;
            return (started, $"場效 0x{slot:X}：佈局 {layoutId}，場景{(exists ? "有" : "沒有")}這個物件，{(loaded ? "已載入" : "未載入")}，" +
                $"記錄 0x{(ushort)item.State.Get():X}，播放中 0x{playback?.Playing ?? 0:X}，最後播放 0x{playback?.LastStarted ?? 0:X}");
        }

        /// <summary>直接播放当前场地动画，成功后同步槽位标记。</summary>
        internal bool PlayMapEffectDirect(uint slot, ushort playTimelineMask, bool logFailure = true)
            => PlayMapEffectDirect(EventFramework.Instance.ContentDirector, slot, playTimelineMask, logFailure);

        private bool PlayMapEffectDirect(ContentDirector director, uint slot, ushort playTimelineMask, bool logFailure = true)
        {
            // 原生入口直接读取 MapEffects 的槽位，调用前确认槽位已配置。
            var effects = director.IsNull() || slot >= ContentDirector.MapEffectList.Capacity ? default : director.MapEffects;
            var layoutId = !effects.IsNull() && slot < effects.ItemCount.Get() ? (uint)effects.GetItem((int)slot).LayoutId : 0u;
            var success = layoutId != 0 && director.PlayMapEffectTimeline(slot, playTimelineMask);

            if (success)
            {
                // 与原生补播成功后的标记一致，避免旧状态覆盖本次播放，并允许下次收包立即播放。
                var item = effects.GetItem((int)slot);
                item.IsTimelinePending.Disable();
                item.IsTimelineApplied.Enable();
            }
            else if (logFailure)
            {
                var missing = layoutId != 0 && ReadCurrentSharedGroups()?.HasInstance(layoutId) == false;
                var reason = missing ? $"當前場景未載入對應場地組（佈局 ID {layoutId}）" : "播放場地動畫失敗";
                _host.LogWarning($"{reason}（槽位 {slot}，動畫 {playTimelineMask}）。");
            }

            return success;
        }

        public void SetBgm(ushort songId)
        {
            const uint eventScene = 0;
            if (songId == 0)
                BGMSystem.Instance().ResetBGM(eventScene);
            else
                BGMSystem.SetBGM(songId, eventScene);
        }

        /// <summary>繁中服分支：把遊戲目前的音樂狀態寫進日誌；讀取失敗不影響模擬。</summary>
        internal void LogBgmState(string when)
        {
            try
            {
                _host.LogVerbose($"[音樂] {when}：{BGMSystem.DescribeScenes()}");
            }
            catch (Exception error)
            {
                _host.LogVerbose($"[音樂] {when}：讀取失敗（{error.Message}）");
            }
        }

        internal void FadeScreen(bool toBlack, uint frames)
            => Framework.Instance.UIModule.FadeMiddle(toBlack, frames);
    }

    internal readonly struct LiveEnvironment
    {
        private readonly GameConnection _connection;

        internal LiveEnvironment(GameConnection connection, uint territoryId, uint layerFilterKey, EnvManager manager, byte weatherId,
            ContentDirector director, ContentDirector.MapEffectList mapEffects, int slotCount)
        {
            _connection = connection;
            TerritoryId = territoryId;
            LayerFilterKey = layerFilterKey;
            Manager = manager;
            WeatherId = weatherId;
            Director = director;
            MapEffects = mapEffects;
            SlotCount = slotCount;
        }

        internal uint TerritoryId { get; }
        internal uint LayerFilterKey { get; }
        internal EnvManager Manager { get; }
        internal byte WeatherId { get; }
        internal ContentDirector Director { get; }
        internal ContentDirector.MapEffectList MapEffects { get; }
        internal int SlotCount { get; }

        internal bool IsSameRegion(LiveEnvironment other) => ReferenceEquals(_connection, other._connection) &&
            TerritoryId == other.TerritoryId && Manager.Ptr == other.Manager.Ptr;

        internal bool IsSameMapEffectList(LiveEnvironment other) => IsSameRegion(other) &&
            Director.Ptr == other.Director.Ptr && MapEffects.Ptr == other.MapEffects.Ptr && SlotCount == other.SlotCount;

        internal bool IsSameLayout(LiveEnvironment other) => LayerFilterKey == other.LayerFilterKey && IsSameMapEffectList(other);
    }
}
