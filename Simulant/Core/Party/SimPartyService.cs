using Simulant.ACT;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Control;
using Simulant.Game.FFCS.Client.Game.Group;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Simulation.Runtime;
using SimuMagic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading;

namespace Simulant.Core.Party
{
    /// <summary>借用客户端主小队；原生收包负责入队和界面，停止时恢复进入前的名单。</summary>
    internal sealed class SimPartyService
    {
        private readonly PluginHost _host;
        private readonly object _gate = new object();
        private object _owner;
        private ExternalProcessMemory _memory;
        private IntPtr _process, _group, _uiState;
        private UpdatePartyPacket _original, _shown;
        private SimActor[] _shownActors;
        private byte[][] _memberValues;
        private MemberDetails[] _memberDetails;
        private byte[] _hate;
        private int _worldVersion, _snapshotVersion;
        private readonly Dictionary<IntPtr, TargetEnmity> _targetEnmity = new Dictionary<IntPtr, TargetEnmity>();
        private Entity.Character _combatPlayer;
        private IntPtr _targetSystem, _displayedEnmityTarget;
        private bool _restoreCombat;

        private sealed class TargetEnmity
        {
            internal Entity.Character Target;
            internal UpdateHatePacket Packet;
        }

        private sealed class MemberDetails
        {
            internal Vector3 Position;
            internal byte Flags, Shield;
            internal byte[] Name;
        }

        internal SimPartyService(PluginHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
        }

        internal bool IsOwnedBy(object owner)
        {
            lock (_gate)
                return owner != null && ReferenceEquals(owner, _owner);
        }

        internal void Show(object owner, IReadOnlyList<SimActor> members)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));

            lock (_gate)
            {
                var worldVersion = Volatile.Read(ref _worldVersion);

                _host.EnsureDebugAllowed();

                if (_owner != null && !ReferenceEquals(_owner, owner))
                    throw new InvalidOperationException("已有另一場模擬佔用原生小佇列表，請先停止它。");

                if (members == null || members.Count < 2 || members.Count > UpdateHatePacket.Capacity)
                    throw new ArgumentException("模擬小隊必須包含自己及隊員，共 2-8 人。", nameof(members));

                var self = _host.EntityProvider.GetMyself();

                if (self == null || !self.IsAlive)
                    throw new InvalidOperationException("無法取得當前玩家。");

                var ids = new HashSet<uint>();

                foreach (var actor in members)
                {
                    if (actor == null || !actor.IsActive || !actor.Entity.IsAlive || actor.Entity.ObjectKind != ObjectKind.Pc || !ids.Add(actor.Id))
                        throw new ArgumentException("小隊成員必須是有效且不重複的玩家實體。", nameof(members));

                    if (actor.Id != self.Id && ((actor.Id & 0xFFFF0000) != 0x10FF0000 ||
                        actor.Entity.Native.ObjectIndex < 2 || actor.Entity.Native.ObjectIndex >= 200 || actor.Entity.Native.ObjectIndex % 2 != 0))
                        throw new ArgumentException("其他隊員必須透過網路管線生成。", nameof(members));
                }

                if (!ids.Contains(self.Id))
                    throw new ArgumentException("模擬小隊必須包含當前玩家。", nameof(members));

                var ordered = members.OrderByDescending(a => a.Id == self.Id).ToArray();
                var packet = new UpdatePartyPacket
                {
                    MemberCount = (byte)ordered.Length
                };

                for (var i = 0; i < ordered.Length; i++)
                    packet.SetMember(i, FromActor(ordered[i]));

                if (_owner == null)
                    Capture(worldVersion);

                EnsureContext();
                // 单人开始模拟时用这两个占位值作为小队 ID，队员仍使用各自的 EntityId。
                // ACT 的 PartyProcessor 只在 PartyId_2 的第 5 个字节（PartyFlag1）为 1 时匹配成员，
                // Triggernometry 据此判断 InParty。
                packet.PartyId = _original.PartyId != 0 ? _original.PartyId : 0x00000000_FFFFFFFFL;
                packet.PartyId_2 = _original.PartyId_2 != 0 ? _original.PartyId_2 : 0x00000001_FFFFFFFEL;

                // 原生调用可能已经改过名单再抛异常，必须先登记恢复责任。
                _owner = owner;
                _shown = packet;
                _shownActors = ordered;
                PacketDispatcher.HandleUpdatePartyPacket(packet);
                EnsureContext();
                VerifyRoster(packet);
            }
        }

        private unsafe UpdatePartyPacketMember FromActor(SimActor actor)
        {
            var native = actor.Entity.Native;
            var id = actor.Id;
            var member = new UpdatePartyPacketMember
            {
                EntityId = id,
                AccountId = native.AccountId,
                ContentId = native.ContentId,
                PetEntityId = 0xE0000000,
                CompanionEntityId = 0xE0000000,
                CurrentHP = actor.Entity.Hp,
                MaxHP = actor.Entity.MaxHp,
                CurrentMP = checked((ushort)actor.Entity.Mp),
                MaxMP = checked((ushort)actor.Entity.MaxMp),
                HomeWorld = native.HomeWorld,
                TerritoryType = checked((ushort)(XivPluginInterop.plugin?.DataRepository.GetCurrentTerritoryID() ?? 0)),
                Valid = 1,
                ClassJob = (byte)actor.Entity.Job,
                Level = actor.Entity.Level,
                Sex = native.DrawData.Ptr.Read<byte>(0x221)
            };

            if (member.AccountId == 0)
                member.AccountId = 0xFF00000000000000UL | id;

            if (member.ContentId == 0)
                member.ContentId = 0xFF00000000000000UL | id;

            CopyName(native.GetName().ReadBytes(64), member.Name);
            CopyStatuses(native.StatusManager.Ptr.ReadBytes(UpdatePartyPacketMember.StatusCount * 0x10, 8), ref member);
            return member;
        }

        private unsafe void Capture(int worldVersion)
        {
            _snapshotVersion = worldVersion;
            _memory = GameInterop.Connection?.Memory ?? throw new InvalidOperationException("無法訪問遊戲記憶體。");
            _process = _memory.ProcessHandle;
            _group = GroupManager.InstancePtr;
            _uiState = UIState.InstancePtr;
            EnsureContext();
            var group = GroupManager.Instance().MainGroup;
            byte count = group.MemberCount;
            uint leader = group.PartyLeaderIndex;

            if (count > 8 || (count != 0 && leader >= count))
                throw new InvalidOperationException("原生小隊人數或隊長索引異常，請核對客戶端版本與結構佈局。");

            if (group.AllianceFlags != 0)
                throw new InvalidOperationException("當前處於團隊中，請先離開團隊再使用模擬小隊。");

            _original = new UpdatePartyPacket
            {
                MemberCount = count,
                LeaderIndex = count == 0 ? (byte)0 : (byte)leader,
                PartyId = count == 0 ? 0 : (long)group.PartyId,
                PartyId_2 = count == 0 ? 0 : (long)group.PartyId_2
            };
            _memberValues = new byte[count][];
            _memberDetails = new MemberDetails[count];

            for (var i = 0; i < count; i++)
            {
                var original = group.GetPartyMember(i);
                var member = new UpdatePartyPacketMember
                {
                    EntityId = original.EntityId,
                    AccountId = original.AccountId,
                    ContentId = original.ContentId,
                    PetEntityId = original.PetEntityId,
                    CompanionEntityId = original.CompanionEntityId,
                    CurrentHP = original.CurrentHP,
                    MaxHP = original.MaxHP,
                    CurrentMP = original.CurrentMP,
                    MaxMP = original.MaxMP,
                    HomeWorld = original.HomeWorld,
                    TerritoryType = original.TerritoryType,
                    Valid = 1,
                    ClassJob = original.ClassJob,
                    Sex = original.Sex,
                    Level = original.Level,
                    SyncedLevel = ((byte)original.Flags & 8) != 0 ? (byte)original.Level : (byte)0
                };
                _memberDetails[i] = new MemberDetails
                {
                    Position = original.Position,
                    Flags = original.Flags,
                    Shield = original.DamageShield,
                    Name = original.Name.Get()
                };
                CopyName(_memberDetails[i].Name, member.Name);
                // 排除 StatusManager.Owner 指针，保存全部 60 条状态及计数、标志等尾部值。
                _memberValues[i] = ReadExact(original.Ptr + 8, 0x3D8);
                CopyStatuses(_memberValues[i], ref member);
                _original.SetMember(i, member);
            }

            _hate = ReadExact(UIState.Instance().Hate.Ptr, Hate.Size);
            EnsureContext();
        }

        internal void RemoveMember(object owner, uint id)
        {
            lock (_gate)
            {
                if (!IsOwnedBy(owner))
                    return;

                var index = -1;

                for (var i = 0; i < _shown.MemberCount; i++)
                    if (_shown.GetMember(i).EntityId == id)
                    {
                        index = i;
                        break;
                    }

                if (index < 0)
                    return;

                if (index == 0 || _shown.MemberCount <= 2)
                {
                    Restore(owner);
                    return;
                }

                EnsureContext();
                var packet = _shown;
                var remaining = _shownActors.Where(actor => actor.Id != id).ToArray();
                packet.MemberCount = (byte)remaining.Length;

                // 整包移除成员时重新采样角色，不能把初次入队的血量和状态重放给留下的队员。
                for (var i = 0; i < UpdatePartyPacket.Capacity; i++)
                    packet.SetMember(i, i < remaining.Length ? FromActor(remaining[i]) : default);

                PacketDispatcher.HandleUpdatePartyPacket(packet);
                EnsureContext();
                VerifyRoster(packet);
                _shown = packet;
                _shownActors = remaining;
                foreach (var target in _targetEnmity.Values)
                {
                    var enmity = new UpdateHatePacket();
                    for (var i = 0; i < target.Packet.MemberCount; i++)
                    {
                        var entry = target.Packet.GetMember(i);
                        if (entry.EntityId != id)
                            enmity.SetMember(enmity.MemberCount++, entry);
                    }

                    target.Packet = enmity;
                }
                _displayedEnmityTarget = IntPtr.Zero;
                RefreshEnmity(owner);
            }
        }

        /// <summary>提供当前目标的小队仇恨百分比；原生列表自行显示顺序和仇恨条。</summary>
        internal void SetEnmity(object owner, uint targetId, IReadOnlyList<SimActor> members, IReadOnlyList<int> enmity)
        {
            lock (_gate)
            {
                if (!IsOwnedBy(owner))
                    throw new InvalidOperationException("本會話尚未顯示模擬小隊。");

                if ((targetId & 0xFFFF0000) != 0x40FF0000 || !_host.EntityProvider.GetCharacters().Any(e => e.Id == targetId && e.IsAlive))
                    throw new ArgumentException("仇恨目標必須是有效的模擬戰鬥實體。", nameof(targetId));

                if (members == null || enmity == null || members.Count != enmity.Count || members.Count > UpdateHatePacket.Capacity)
                    throw new ArgumentException("仇恨值必須與小隊成員一一對應。");

                var ids = new HashSet<uint>();
                var entries = new List<UpdateHatePacketMember>();

                for (var i = 0; i < members.Count; i++)
                {
                    var actor = members[i];

                    if (actor == null || !actor.IsActive || !actor.Entity.IsAlive ||
                        actor.Id == 0 || actor.Id == 0xE0000000 || !ids.Add(actor.Id) ||
                        !Enumerable.Range(0, _shown.MemberCount).Any(j => _shown.GetMember(j).EntityId == actor.Id) ||
                        enmity[i] < 0 || enmity[i] > 100)
                        throw new ArgumentException("仇恨成員必須在本小隊中且不重複，數值範圍為 0-100。");

                    entries.Add(new UpdateHatePacketMember
                    {
                        EntityId = actor.Id,
                        Enmity = (byte)enmity[i]
                    });
                }

                EnsureContext();

                if (TargetSystem.InstancePtr == IntPtr.Zero || PacketDispatcher.HandleUpdateHatePacketFuncPtr == IntPtr.Zero ||
                    PacketDispatcher.HandleActorControlFuncPtr == IntPtr.Zero)
                    throw new InvalidOperationException("目標系統或仇恨、戰鬥狀態更新函式尚未定位，請重新初始化。");

                var target = _host.EntityProvider.GetCharacters().First(e => e.Id == targetId && e.IsAlive);

                if (target.ObjectKind != ObjectKind.BattleNpc)
                    throw new ArgumentException("仇恨目標必須是模擬戰鬥 NPC。", nameof(targetId));

                var packet = new UpdateHatePacket
                {
                    MemberCount = (byte)entries.Count
                };
                var sorted = entries.OrderByDescending(e => e.Enmity).ToArray();

                for (var i = 0; i < sorted.Length; i++)
                    packet.SetMember(i, sorted[i]);

                EnterCombat();
                _targetSystem = TargetSystem.InstancePtr;
                var address = target.Address;
                _targetEnmity[address] = new TargetEnmity { Target = target, Packet = packet };
                if (_displayedEnmityTarget == address)
                    _displayedEnmityTarget = IntPtr.Zero;
                RefreshEnmity(owner);
            }
        }

        private void EnterCombat()
        {
            if (_combatPlayer != null)
                return;

            var self = _host.EntityProvider.GetMyself();

            if (self == null || !self.IsAlive)
                throw new InvalidOperationException("無法取得當前玩家以進入模擬戰鬥。");

            var wasInCombat = self.Native.InCombat.Get();
            // Sapphire 的 SetBattle 使用 a1=1 入战；先登记责任，兼容调用部分成功后抛错。
            _combatPlayer = self;
            _restoreCombat = !wasInCombat;

            if (_restoreCombat)
            {
                EnsureContext();
                self.ActorControl(ActorControlCategory.SetBattle, 1);
            }
        }

        /// <summary>目标切换可能清空客户端仇恨；由会话低频检查，仅在选中对应目标且数据变化时发送。</summary>
        internal void RefreshEnmity(object owner)
        {
            lock (_gate)
            {
                if (!IsOwnedBy(owner) || _targetEnmity.Count == 0)
                    return;

                EnsureContext();
                if (TargetSystem.InstancePtr != _targetSystem)
                    throw new InvalidOperationException("目標系統已變化，停止更新舊場景的仇恨。");

                var selected = GetSelectedTarget();

                if (!_targetEnmity.TryGetValue(selected, out var state) || !state.Target.IsAlive)
                {
                    _targetEnmity.Remove(selected);
                    _displayedEnmityTarget = IntPtr.Zero;
                    return;
                }

                if (_displayedEnmityTarget == selected && MatchesEnmity(state.Packet))
                    return;

                EnsureContext();
                PacketDispatcher.HandleUpdateHatePacket(state.Target.Id, state.Packet);
                EnsureContext();

                // 显示数据未同步时下次补发，不因小队栏显示中断机制。
                _displayedEnmityTarget = MatchesEnmity(state.Packet) ? selected : IntPtr.Zero;
            }
        }

        internal static IntPtr GetSelectedTarget(bool preferSoftTarget = false)
        {
            if (TargetSystem.InstancePtr == IntPtr.Zero)
                return IntPtr.Zero;

            var targets = TargetSystem.Instance();
            IntPtr target = targets.Target;
            if (!preferSoftTarget && target != IntPtr.Zero)
                return target;

            var softTarget = targets.SoftTarget.Get();
            return softTarget != IntPtr.Zero ? softTarget : target;
        }

        private bool MatchesEnmity(UpdateHatePacket packet)
        {
            var data = ReadExact(_uiState + 8, Hate.Size);

            // 国服/国际服 7.58。
            // HandleUpdateHatePacket 只写成员和人数，0x104 的目标 ID 保留原值。
            // 选中目标已在发送前核对。
            if (BitConverter.ToInt32(data, 0x100) != packet.MemberCount)
                return false;

            for (var i = 0; i < packet.MemberCount; i++)
            {
                var entry = packet.GetMember(i);

                if (BitConverter.ToUInt32(data, i * 8) != entry.EntityId ||
                    BitConverter.ToInt32(data, i * 8 + 4) != entry.Enmity)
                    return false;
            }

            return true;
        }

        internal void Restore(object owner)
        {
            lock (_gate)
            {
                if (!IsOwnedBy(owner))
                    return;

                // 掉线或原角色消失后，旧小队和战斗状态已没有可恢复的对象。
                var player = _host.EntityProvider.GetMyself();
                if (player == null || (_combatPlayer != null && !_combatPlayer.IsAlive))
                {
                    Forget();
                    return;
                }

                EnsureContext();
                var original = _original;
                for (var i = 0; i < original.MemberCount; i++)
                {
                    var member = original.GetMember(i);
                    if (member.EntityId != player.Id || member.PetEntityId == 0 || member.PetEntityId == 0xE0000000)
                        continue;

                    // 本机宠物可能已随模拟回收，恢复小队时只保留仍在场的宠物引用。
                    if (!_host.EntityProvider.GetCharacters().Any(character => character.Id == member.PetEntityId))
                    {
                        member.PetEntityId = 0xE0000000;
                        original.SetMember(i, member);
                    }
                    break;
                }
                PacketDispatcher.HandleUpdatePartyPacket(original);
                EnsureContext();
                VerifyRoster(original);
                var group = GroupManager.Instance().MainGroup;

                for (var i = 0; i < _original.MemberCount; i++)
                {
                    var member = group.GetPartyMember(i);
                    WriteExact(member.Ptr + 8, _memberValues[i]);
                    var details = _memberDetails[i];
                    WriteExact(member.Name.Ptr, details.Name);
                    WriteExact(member.Flags.Ptr, new[]
                    {
                        details.Flags
                    });
                    WriteExact(member.DamageShield.Ptr, new[]
                    {
                        details.Shield
                    });
                    WriteExact(member.Position.Ptr, BitConverter.GetBytes(details.Position.X)
                        .Concat(BitConverter.GetBytes(details.Position.Y)).Concat(BitConverter.GetBytes(details.Position.Z)).ToArray());
                }

                WriteExact(_uiState + 8, _hate);

                if (_restoreCombat && _combatPlayer.IsAlive)
                {
                    EnsureContext();
                    _combatPlayer.ActorControl(ActorControlCategory.SetBattle, 0);
                }

                // 只有全部恢复成功后才能放弃责任；失败时可再次停止以重试。
                Forget();
            }
        }

        internal void RestoreAll()
        {
            lock (_gate)
            {
                if (_owner != null)
                    Restore(_owner);
            }
        }

        internal void InvalidateWorld()
        {
            // 换图通常不会改变全局地址；先让正在执行的旧操作失效，再等待它释放锁。
            Interlocked.Increment(ref _worldVersion);

            lock (_gate)
                Forget();
        }

        private void Forget()
        {
            _owner = null;
            _memory = null;
            _memberValues = null;
            _memberDetails = null;
            _hate = null;
            _original = default;
            _shown = default;
            _shownActors = null;
            _targetEnmity.Clear();
            _combatPlayer = null;
            _restoreCombat = false;
            _targetSystem = IntPtr.Zero;
            _displayedEnmityTarget = IntPtr.Zero;
        }

        private void EnsureContext()
        {
            var current = GameInterop.Connection?.Memory;

            if (_snapshotVersion != Volatile.Read(ref _worldVersion) ||
                _memory == null || current == null || _memory != current ||
                !_memory.IsProcessOpen || _process == IntPtr.Zero || current.ProcessHandle != _process || _memory.ProcessHandle != _process ||
                _group == IntPtr.Zero || GroupManager.InstancePtr != _group || _uiState == IntPtr.Zero || UIState.InstancePtr != _uiState)
                throw new InvalidOperationException("模擬小隊所屬的程序或原生結構已變化，不能寫回舊快照。");
        }

        private void VerifyRoster(UpdatePartyPacket packet)
        {
            var group = GroupManager.Instance().MainGroup;

            if (group.MemberCount != packet.MemberCount)
                throw new InvalidOperationException("客戶端未接受小隊人數，請核對小隊更新函式和結構佈局。");

            for (var i = 0; i < packet.MemberCount; i++)
                if (group.GetPartyMember(i).EntityId != packet.GetMember(i).EntityId)
                    throw new InvalidOperationException("客戶端小隊成員與請求不符，已保留恢復責任。");
        }

        private byte[] ReadExact(IntPtr address, int count)
        {
            var data = _memory.ReadBytes(address, count);

            if (data == null || data.Length != count)
                throw new InvalidOperationException("讀取原生小隊快照不完整。");

            return data;
        }

        private void WriteExact(IntPtr address, byte[] data)
        {
            EnsureContext();

            if (_memory.WriteBytes(address, data) != data.Length)
                throw new InvalidOperationException("寫入原生小隊資料不完整，請重試停止模擬。");
        }

        private static unsafe void CopyName(byte[] source, byte* destination)
        {
            var count = Array.IndexOf(source, (byte)0);

            if (count < 0)
                count = source.Length;

            var chars = Encoding.UTF8.GetChars(source, 0, count);
            var bytes = new byte[UpdatePartyPacketMember.NameLength - 1];
            Encoding.UTF8.GetEncoder().Convert(chars, 0, chars.Length, bytes, 0, bytes.Length, true,
                out _, out var written, out _);

            for (var i = 0; i < written; i++)
                destination[i] = bytes[i];
        }

        private static void CopyStatuses(byte[] values, ref UpdatePartyPacketMember member)
        {
            if (values == null || values.Length < UpdatePartyPacketMember.StatusCount * 0x10)
                throw new InvalidOperationException("讀取小隊狀態資料不完整。");

            for (var i = 0; i < UpdatePartyPacketMember.StatusCount; i++)
            {
                var offset = i * 0x10;
                member.SetStatus(i, new UpdatePartyPacketStatus
                {
                    StatusId = BitConverter.ToUInt16(values, offset),
                    Param = BitConverter.ToUInt16(values, offset + 2),
                    RemainingTime = BitConverter.ToSingle(values, offset + 4),
                    SourceEntityId = BitConverter.ToUInt32(values, offset + 8)
                });
            }
        }
    }
}
