using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.Network;
using System;
using System.Collections.Generic;

namespace Simulant.Core.Entity
{
    /// <summary>一次网络角色生成的预留记录。原生角色可能在发包后的若干帧才出现。</summary>
    internal sealed class NetworkCharacterSpawnRequest
    {
        internal NetworkCharacterSpawnRequest(EntitySpawner owner, long generation, byte index, uint entityId,
            ObjectKind objectKind, bool targetable)
        {
            Owner = owner;
            Generation = generation;
            Index = index;
            EntityId = entityId;
            ObjectKind = objectKind;
            Targetable = targetable;
        }

        public uint EntityId { get; }
        public byte Index { get; }
        internal EntitySpawner Owner { get; }
        internal long Generation { get; }
        internal ObjectKind ObjectKind { get; }
        internal bool Targetable { get; }
        internal Action SendPacket { get; set; }
        internal Character Entity { get; set; }
        internal bool CancellationRequested { get; set; }
        internal bool Released { get; set; }
    }

    public sealed partial class EntitySpawner
    {
        private const int NetworkCharacterCapacity = 100;
        private readonly Dictionary<byte, NetworkCharacterSpawnRequest> _networkSpawns =
            new Dictionary<byte, NetworkCharacterSpawnRequest>();
        private long _networkWorldGeneration = 1;

        internal void BeginSpawnNetworkBNpc(NetworkNpcSpawnSpec spec, out NetworkCharacterSpawnRequest request, uint? petOwnerId = null)
        {
            request = null;

            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            // 国服/国际服 7.58。
            // HandleSpawnNpcPacket 在入生成队列前按 CommonSpawnData.SubKind 判断宠物，
            // 宠物分支还会读取同一结构的 OwnerId。
            BeginSpawnNetworkCharacter(ObjectKind.BattleNpc, spec.Targetable,
                index => spec.ToPacket(index, petOwnerId), PacketDispatcher.HandleSpawnNpcPacket, out request);
        }

        internal void BeginSpawnNetworkPlayer(NetworkPlayerSpawnSpec spec, out NetworkCharacterSpawnRequest request,
            bool deferDispatch = false)
        {
            request = null;

            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            BeginSpawnNetworkCharacter(ObjectKind.Pc, spec.Targetable, index =>
            {
                var source = spec.AppearanceSource ?? _provider.GetMyself()
                    ?? throw new InvalidOperationException("未找到用於複製外觀的玩家角色。");
                return spec.ToPacket(index, PlayerAppearanceSnapshot.Capture(source));
            }, PacketDispatcher.HandleSpawnPlayerPacket, out request, deferDispatch);
        }

        private void BeginSpawnNetworkCharacter<TPacket>(ObjectKind objectKind,
            bool targetable, Func<byte, TPacket> buildPacket, Action<uint, TPacket> dispatchPacket,
            out NetworkCharacterSpawnRequest reservedRequest, bool deferDispatch = false)
        {
            reservedRequest = null;

            lock (_gate)
            {
                ValidateNetworkSpawn(objectKind);

                var manager = CharacterManager.Instance();
                var objects = GameObjectManager.Instance().Objects.IndexSorted;
                var index = FindFreeNetworkIndex(manager, objects);
                var entityId = NextAvailableId(manager, objects, objectKind == ObjectKind.Pc);
                var packet = buildPacket(index);

                var request = new NetworkCharacterSpawnRequest(this, _networkWorldGeneration, index, entityId,
                    objectKind, targetable)
                {
                    SendPacket = () => dispatchPacket(entityId, packet)
                };
                // 必须在发包前预留；生成包按槽排队，不能在等待期间用另一种路径占用同槽。
                _networkSpawns.Add(index, request);
                // 即使发包及回滚都失败，调用会话也必须能拿到请求并继续承担回收责任。
                reservedRequest = request;

                if (!deferDispatch)
                    DispatchNetworkCharacter(request);
            }
        }

        /// <summary>发送已预留的生成包。调用方可先取得整队 ID，再逐个发包。</summary>
        internal void DispatchNetworkCharacter(NetworkCharacterSpawnRequest request)
        {
            lock (_gate)
            {
                ValidateNetworkRequestOwner(request);
                if (!IsCurrentNetworkRequest(request) || request.CancellationRequested || request.SendPacket == null)
                    throw new InvalidOperationException("網路角色生成包已經傳送、取消或不屬於當前世界。");

                try
                {
                    ValidateNetworkSpawn(request.ObjectKind);
                    // 预留期间客户端仍在运行，发送之前重新检查原生槽位。
                    var manager = CharacterManager.Instance();
                    var objects = GameObjectManager.Instance().Objects.IndexSorted;
                    var index = request.Index;
                    if (manager.GetBattleCharaPtr(index) != IntPtr.Zero ||
                        !objects[index * 2].IsNull() || !objects[index * 2 + 1].IsNull())
                        throw new InvalidOperationException("預留的網路角色槽位已經被佔用，本次未傳送生成包。");

                    var send = request.SendPacket;
                    // 发包即使抛错也可能已入原生队列，此后按已发包回收。
                    request.SendPacket = null;
                    send();
                }
                catch (Exception spawnError)
                {
                    try
                    {
                        CancelNetworkCore(request);
                    }
                    catch (Exception cleanupError)
                    {
                        LogCleanupError("網路角色生成失敗後取消失敗：", cleanupError);
                        throw new AggregateException("網路角色生成及取消均失敗，清理記錄已保留。", spawnError, cleanupError);
                    }

                    throw;
                }
            }
        }

        private void ValidateNetworkSpawn(ObjectKind objectKind)
        {
            EnsureWorldReady();

            if (_networkSpawnAllowed == null || !_networkSpawnAllowed())
                throw new InvalidOperationException("當前不允許生成網路實體；請完成初始化，未開啟開發者模式時還需啟用防火牆。");

            EnsureNetworkDespawnFunction();
            var spawnFunction = objectKind == ObjectKind.Pc
                ? PacketDispatcher.HandleSpawnPlayerPacketFuncPtr
                : PacketDispatcher.HandleSpawnNpcPacketFuncPtr;

            if (spawnFunction == IntPtr.Zero)
                throw new InvalidOperationException("對應的網路角色生成函式尚未定位。");

            if (PacketDispatcher.HandleActorControlFuncPtr == IntPtr.Zero)
                throw new InvalidOperationException("角色控制函式尚未定位，無法初始化網路角色的可選中狀態。");
        }

        /// <summary>将已在场的网络角色登记到现有的回收流程。</summary>
        // 注：这会将已有的召唤兽当做模拟召唤兽，如果召唤兽被收回或替换，退出模拟时不会恢复。
        internal void OwnNetworkCharacter(Character entity)
        {
            lock (_gate)
            {
                EnsureWorldReady();
                EnsureNetworkDespawnFunction();
                var slot = entity.Identity.Slot;
                if (slot == 0 || slot >= NetworkCharacterCapacity * 2 || (slot & 1) != 0 ||
                    CharacterManager.Instance().GetBattleCharaPtr(slot / 2) != entity.Address ||
                    GameObjectManager.Instance().Objects.IndexSorted[slot].Ptr != entity.Address)
                    throw new InvalidOperationException("接管的角色在戰鬥角色表和物件表中的槽位不一致。");

                var index = (byte)(slot / 2);
                var request = new NetworkCharacterSpawnRequest(this, _networkWorldGeneration, index, entity.Id,
                    entity.ObjectKind, targetable: false);
                _networkSpawns.Add(index, request);
                RegisterNetworkCharacter(request, entity);
            }
        }

        internal Character TryCompleteNetworkCharacter(NetworkCharacterSpawnRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            lock (_gate)
            {
                EnsureWorldReady();
                ValidateNetworkRequestOwner(request);

                if (!IsCurrentNetworkRequest(request) || request.CancellationRequested)
                    throw new InvalidOperationException("網路角色生成請求已取消或不屬於當前世界。");

                if (request.SendPacket != null)
                    return null;

                EnsureNetworkTables();
                var manager = CharacterManager.Instance();
                var objects = GameObjectManager.Instance().Objects.IndexSorted;
                var pointer = manager.GetBattleCharaPtr(request.Index);
                var objectSlot = (ushort)(request.Index * 2);
                var indexed = objects[objectSlot];
                ValidateNetworkOccupant(request, pointer);
                ValidateNetworkOccupant(request, indexed.Ptr);

                if (pointer == IntPtr.Zero || indexed.IsNull())
                {
                    if (pointer == IntPtr.Zero && indexed.IsNull() && !objects[objectSlot + 1].IsNull())
                        throw new InvalidOperationException($"網路角色槽位 {request.Index} 的附屬槽被其他物件佔用。");

                    return null;
                }

                if (pointer != indexed.Ptr)
                    throw new InvalidOperationException($"網路角色槽位 {request.Index} 的兩個物件表指標不一致。");

                if (request.Entity != null)
                {
                    if (!_registry.MatchesCurrent(request.Entity))
                        throw new InvalidOperationException("網路角色已經失效，不能重新登記舊生成請求。");

                    return request.Entity;
                }

                var entity = _registry.RegisterCreated(objectSlot) as Character;

                if (entity == null || entity.Address != pointer || entity.Id != request.EntityId)
                    throw new InvalidOperationException("網路角色登記失敗：物件表中的角色與生成請求不匹配。");

                RegisterNetworkCharacter(request, entity);

                // 先登记回收责任，再初始化；控制调用失败时，取消请求仍能回收本次实体。
                try
                {
                    // AnoMech 1646a706 的 SimPartyNpc.OnPacketSpawned 用 0xC8 完成玩家入场。
                    if (request.ObjectKind == ObjectKind.Pc)
                        entity.ActorControl(ActorControlCategory.ZoneIn);

                    entity.SetTargetable(request.Targetable);
                }
                catch
                {
                    request.CancellationRequested = true;
                    throw;
                }

                return entity;
            }
        }

        private void RegisterNetworkCharacter(NetworkCharacterSpawnRequest request, Character entity)
        {
            request.Entity = entity;
            _owned.Add(entity.Identity, new OwnedEntity
            {
                Entity = entity,
                NetworkRequest = request
            });
        }

        internal void CancelNetworkCharacter(NetworkCharacterSpawnRequest request)
        {
            if (request == null)
                return;

            lock (_gate)
            {
                ValidateNetworkRequestOwner(request);
                CancelNetworkCore(request);
            }
        }

        private void CancelNetworkCore(NetworkCharacterSpawnRequest request)
        {
            // 换图后的请求只作废，绝不读取或销毁新世界同槽的对象。
            if (!IsCurrentNetworkRequest(request))
                return;

            if (request.Index == 0 || request.Index >= NetworkCharacterCapacity)
                throw new ArgumentOutOfRangeException(nameof(request), "無效的模擬角色網路槽位。");

            request.CancellationRequested = true;
            if (request.SendPacket != null)
            {
                // 只预留过托管槽位，无需向客户端发送回收包。
                request.SendPacket = null;
                ReleaseNetworkReservation(request);
                return;
            }

            EnsureNetworkDespawnFunction();
            var manager = CharacterManager.Instance();
            var objects = GameObjectManager.Instance().Objects.IndexSorted;
            var objectSlot = request.Index * 2;
            var pointer = manager.GetBattleCharaPtr(request.Index);
            var indexed = objects[objectSlot];
            ValidateNetworkOccupant(request, pointer);
            ValidateNetworkOccupant(request, indexed.Ptr);

            if (pointer != IntPtr.Zero && indexed.Ptr != IntPtr.Zero && pointer != indexed.Ptr)
                throw new InvalidOperationException($"無法回收網路角色：槽位 {request.Index} 的兩個物件表指標不一致。");

            if (pointer == IntPtr.Zero && indexed.IsNull() && !objects[objectSlot + 1].IsNull())
                throw new InvalidOperationException($"無法回收網路角色：槽位 {request.Index} 只剩無法確認歸屬的附屬物件。");

            if ((pointer != IntPtr.Zero || !indexed.IsNull()) && request.Entity != null &&
                !_registry.MatchesCurrent(request.Entity))
                throw new InvalidOperationException($"無法回收網路角色：槽位 {request.Index} 的生命週期已變化，清理記錄已保留。");

            // 空槽也要发取消包，否则尚未消费的生成包仍会在后续帧创建角色。
            if (request.Entity != null)
                _registry.Invalidate(request.Entity);

            PacketDispatcher.HandleDespawnCharacterPacket(new DespawnCharacterPacket { Index = request.Index });

            if (manager.GetBattleCharaPtr(request.Index) != IntPtr.Zero ||
                !objects[objectSlot].IsNull() || !objects[objectSlot + 1].IsNull())
                throw new InvalidOperationException($"網路角色槽位 {request.Index} 尚未清空，保留記錄以便重試回收。");

            if (request.Entity != null)
                _owned.Remove(request.Entity.Identity);

            ReleaseNetworkReservation(request);
        }

        private void ReleaseNetworkReservation(NetworkCharacterSpawnRequest request)
        {
            _networkSpawns.Remove(request.Index);
            request.Released = true;
        }

        private byte FindFreeNetworkIndex(CharacterManager manager, GameObjectPtrs objects)
        {
            // 0 是自身玩家的网络槽，不能用于模拟角色。
            for (byte index = 1; index < NetworkCharacterCapacity; index++)
            {
                if (_networkSpawns.ContainsKey(index) || manager.GetBattleCharaPtr(index) != IntPtr.Zero)
                    continue;

                if (objects[index * 2].IsNull() && objects[index * 2 + 1].IsNull())
                    return index;
            }

            throw new InvalidOperationException("沒有可用的網路角色槽位，不能生成模擬角色。");
        }

        private void ValidateNetworkOccupant(NetworkCharacterSpawnRequest request, IntPtr pointer)
        {
            if (pointer == IntPtr.Zero)
                return;

            var native = pointer.As<GameObject>();

            if (native.EntityId != request.EntityId || native.ObjectKind != request.ObjectKind ||
                native.ObjectIndex != request.Index * 2 ||
                (request.Entity != null && request.Entity.Address != pointer))
                throw new InvalidOperationException($"網路角色槽位 {request.Index} 已被其他實體佔用，不能按槽位刪除；清理記錄已保留。");
        }

        private bool IsCurrentNetworkRequest(NetworkCharacterSpawnRequest request)
            => !request.Released && request.Generation == _networkWorldGeneration &&
                _networkSpawns.TryGetValue(request.Index, out var current) && ReferenceEquals(current, request);

        private void ValidateNetworkRequestOwner(NetworkCharacterSpawnRequest request)
        {
            if (!ReferenceEquals(request.Owner, this))
                throw new ArgumentException("網路角色生成請求屬於另一個資源管理器。", nameof(request));
        }

        private static void EnsureNetworkTables()
        {
            if (CharacterManager.InstancePtr == IntPtr.Zero || GameObjectManager.InstancePtr == IntPtr.Zero)
                throw new InvalidOperationException("網路角色物件表尚未初始化。");
        }

        private static void EnsureNetworkDespawnFunction()
        {
            EnsureNetworkTables();

            if (PacketDispatcher.HandleDespawnCharacterPacketFuncPtr == IntPtr.Zero)
                throw new InvalidOperationException("網路角色回收函式尚未定位。");
        }

    }
}
