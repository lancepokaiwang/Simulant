using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.LayoutEngine;
using System;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    internal sealed partial class PersonalArena
    {
        private int _roomGeneration;
        private bool _away;
        private double _nextPad;
        private static readonly string[] Directions = { "東北", "東南", "南", "出口" };

        private bool _opened, _pads, _arrivalChecked;
        private IntPtr _roomLayout;

        private bool CurrentRoom(GameConnection connection)
        {
            var zone = _host.ZoneService;
            if (connection == null || connection != GameInterop.Connection || _roomGeneration != _host.WorldGeneration ||
                _host.Disposed || _host.IsSwitchingTerritory || !_host.FirewallEnabled ||
                zone?.IsInSimulatedTerritory != true || zone.ContentDirectorId != Scene.DirectorId) return false;
            var game = GameMain.Instance.ThrowIfNull();
            return game.TerritoryLoadState.Get() == 2 && game.CurrentTerritoryTypeId.Get() == Scene.TerritoryId;
        }

        private ILayoutInstance RoomGroup()
        {
            if (LayoutWorld.InstancePtrPtr == IntPtr.Zero || LayoutWorld.GetLayoutInstanceFuncPtr == IntPtr.Zero)
                return default;
            var world = LayoutWorld.Instance().ThrowIfNull();
            var layout = world.ActiveLayout.ThrowIfNull();
            if (layout.InitState.Get() != 7 || (_roomLayout != IntPtr.Zero && layout.Ptr != _roomLayout)) return default;
            var group = world.GetLayoutInstance(InstanceType.SharedGroup, NecronRoom.GroupId);
            if (group.IsNull() || group.Layout.Ptr != layout.Ptr) return default;
            _roomLayout = layout.Ptr;
            return group;
        }

        private void PrepareRoom()
        {
            _roomGeneration = _host.WorldGeneration;
            try
            {
                var connection = GameInterop.Connection;
                connection?.RunInFrame(() =>
                {
                    if (!CurrentRoom(connection)) return;
                    var group = RoomGroup();
                    if (group.IsNull() || group.IsActive) return;
                    _opened = true;
                    group.SetActive(true);
                    group.SetColliderActive(true);
                });
            }
            catch (Exception ex) { _host.LogWarning("[個人場地] 預載失敗：" + ex.Message); }
        }

        private void ShowPads(bool visible)
        {
            if (_pads == visible) return;
            try
            {
                if (!CurrentRoom(GameInterop.Connection)) return;
                _pads = visible;
                foreach (var slot in NecronRoom.PadSlots)
                    Arena.PlayMapEffect(slot, visible ? (ushort)2 : (ushort)8, visible ? (ushort)1 : (ushort)4);
            }
            catch (Exception ex) { _host.LogWarning("[個人場地] 跳台效果：" + ex.Message); }
        }

        private void ResetRoom()
        {
            ShowPads(false);
            if (!_opened || _away) return;
            try
            {
                var connection = GameInterop.Connection;
                connection?.RunInFrame(() =>
                {
                    if (!CurrentRoom(connection)) return;
                    var group = RoomGroup();
                    if (group.IsNull()) return;
                    group.SetActive(false);
                    group.SetColliderActive(false);
                    _opened = false;
                });
            }
            catch (Exception ex) { _host.LogWarning("[個人場地] 還原失敗：" + ex.Message); }
        }

        private bool RoomStable()
        {
            var local = Arena.LocalPlayer ?? Player;
            var z = local.Pos3D.Z;
            if (!_arrivalChecked && Now >= 1)
            {
                _arrivalChecked = true;
                _host.LogSim($"[個人場地] 落地高度 {z:F2}，練習角色 {Player.Pos3D.Z:F2}。");
                if (!NecronRoom.AtEntryHeight(z))
                {
                    LeaveNativeRoom();
                    _native = false;
                    _roomCenter = Center;
                    _roomHeight = 0;
                    for (int i = 0; i < Count; i++)
                        if (_hands[i].Alive)
                            _hands[i].Actor.ActorSetPos(new Vector3(Center + new Vector2(Count == 1 ? 0 : i == 0 ? -4 : 4, -7.5f), 0), 0);
                    Say("房間落點未載入，已返回主場，擊殺後走 A → D → 3。");
                    return false;
                }
            }
            if (_arrivalChecked && NecronRoom.BelowRoom(z)) { Fail("個人場地", "掉落場外"); return false; }
            return true;
        }

        private bool MoveLocal(Vector3 destination, bool returning = false)
        {
            var connection = GameInterop.Connection;
            if (connection == null) return false;
            var local = Arena.LocalPlayer ?? Player;
            bool moved = false;
            connection.RunInFrame(() =>
            {
                if (!CurrentRoom(connection)) throw new InvalidOperationException("已離開模擬場景。");
                if (!local.IsActive || _host.EntityProvider.GetMyself()?.Id != local.Id)
                    throw new InvalidOperationException("本機角色不符。");
                if (!returning)
                {
                    var ground = CollisionInspector.HasFloor(connection, destination);
                    var group = RoomGroup();
                    bool loaded = !group.IsNull() && group.IsActive;
                    _host.LogSim($"[個人場地] 目標高度 {destination.Z:F1}，地面 {ground}，房間啟用 {loaded}，預載 {_opened}。");
                    // Distant collision can be streamed out until the observer is in the room.
                    // Only the recorded entrance has a verified group and guarded landing.
                    if (!ground && !(loaded && destination == NecronRoom.Entry)) return;
                }
                _away = true;
                local.ActorSetPos(destination, (float)Math.PI);
                if (IsDemo && Player.IsActive && Player.Id != local.Id)
                {
                    Player.StopMoving();
                    var standIn = destination == NecronRoom.Entry ? destination - Vector3.UnitY * 5 : destination;
                    Player.ActorSetPos(standIn, (float)Math.PI);
                }
                _away = !returning;
                moved = true;
            });
            return moved;
        }

        private bool TryEnterNativeRoom(out Vector2 center, out float height)
        {
            center = new Vector2(100, -100);
            height = NecronRoom.Entry.Z;
            try
            {
                if (MoveLocal(NecronRoom.Entry))
                {
                    InRoom(true);
                    _host.LogSim($"[個人場地] 已進入獨立房間，示範 {IsDemo}，高度 {(Arena.LocalPlayer ?? Player).Pos3D.Z:F1}。");
                    return true;
                }
                _host.LogWarning("[個人場地] 未能確認房間地板或模擬區域，改用原場地。");
            }
            catch (Exception ex)
            {
                LeaveNativeRoom();
                _host.LogWarning("[個人場地] 進房失敗：" + ex.Message);
            }
            return false;
        }

        private bool NativeExitReached()
        {
            if (!_arrivalChecked || Now < _nextPad || (!IsDemo && !NecronRoom.OnPad(_gate, Player.Pos3D))) return false;
            if (_gate == NecronRoom.Landings.Length) return true;
            try
            {
                if (MoveLocal(NecronRoom.Landings[_gate]))
                {
                    _nextPad = Now + (IsDemo ? 2.5 : .6);
                    Say("下一個方向：" + Directions[_gate++]);
                    return false;
                }
            }
            catch (Exception ex) { _host.LogWarning("[個人場地] 跳台：" + ex.Message); }
            Say("跳台未載入，直接返回主場。");
            return true;
        }

        private void LeaveNativeRoom()
        {
            try
            {
                if (_away && !MoveLocal(NecronRoom.Return, returning: true))
                    _host.LogWarning("[個人場地] 場景或玩家已變更，取消傳送。");
            }
            catch (Exception ex) { _host.LogWarning("[個人場地] 返回失敗：" + ex.Message); }
            finally { InRoom(false); }
        }
    }
}
