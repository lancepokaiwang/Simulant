using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using NativeCharacter = Simulant.Game.FFCS.Client.Game.Character.Character;

namespace Simulant.Game
{
    /// <summary>遊戲記憶體換成本行程自己配置的記憶體，結構與偏移照用。</summary>
    internal static class FakeMemory
    {
        internal static T Read<T>(IntPtr address) where T : struct
        {
            FakeGame.Advance();
            return typeof(T).IsEnum
                ? (T)Enum.ToObject(typeof(T), Marshal.PtrToStructure(address, Enum.GetUnderlyingType(typeof(T))))
                : typeof(T) == typeof(bool) ? (T)(object)(Marshal.ReadByte(address) != 0) : Marshal.PtrToStructure<T>(address);
        }

        internal static byte[] ReadBytes(IntPtr address, int count)
        {
            FakeGame.Advance();
            var bytes = new byte[count];
            Marshal.Copy(address, bytes, 0, count);
            return bytes;
        }

        internal static void Write<T>(IntPtr address, T value) where T : struct
        {
            if (typeof(T).IsEnum)
                Marshal.StructureToPtr(Convert.ChangeType(value, Enum.GetUnderlyingType(typeof(T))), address, false);
            else if (typeof(T) == typeof(bool))
                Marshal.WriteByte(address, (bool)(object)value ? (byte)1 : (byte)0);
            else
                Marshal.StructureToPtr(value, address, false);
        }

        internal static void WriteBytes(IntPtr address, byte[] data) => Marshal.Copy(data, 0, address, data.Length);

        internal static IntPtr Allocate(int size)
        {
            var pointer = Marshal.AllocHGlobal(size);
            Marshal.Copy(new byte[size], 0, pointer, size);
            return pointer;
        }
    }

    /// <summary>
    /// 模擬會用到的客戶端行為：生成、刪除、移動、瞬移、擊退、狀態、讀條與模式。其餘原生呼叫不做事、回傳零。
    /// 這裡的規則是「客戶端照封包做」的簡化版，不含畫面。
    /// </summary>
    internal static class FakeGame
    {
        private const int EventObjectStart = 449;
        private sealed class Motion
        {
            internal IntPtr Address;
            internal Vector2 From, To;
            internal double Start, End;
            internal bool Knockback;
        }

        private static readonly Dictionary<IntPtr, string> Functions = new Dictionary<IntPtr, string>();
        private static readonly Dictionary<IntPtr, Motion> Motions = new Dictionary<IntPtr, Motion>();
        private static readonly Dictionary<IntPtr, (double Start, float Total)> Casts = new Dictionary<IntPtr, (double, float)>();
        private static readonly List<(double At, Action Action)> Pending = new List<(double, Action)>();
        private static readonly Dictionary<IntPtr, uint> Bases = new Dictionary<IntPtr, uint>();
        private static double _now = -1;
        private static bool _advancing;
        /// <summary>只看不動的執行緒（主程式記首領位置）設成 true，讀記憶體時不推進模擬，否則會和排程執行緒同時改字典。</summary>
        [ThreadStatic] internal static bool Observing;
        internal static readonly SortedDictionary<string, int> Ignored = new SortedDictionary<string, int>();
        /// <summary>看得見的狀態（EnableDraw／DisableDraw 的結果）。</summary>
        internal static readonly HashSet<IntPtr> Visible = new HashSet<IntPtr>();
        internal static Action<string> Trace;
        private static IntPtr _fade, _control;

        /// <summary>接下來幾次退白幕會丟例外，用來檢查還原有沒有重試。</summary>
        internal static int FailFadeIn;
        /// <summary>轉白的呼叫執行到一半時要做的事（只有一次），用來檢查暫停和轉白撞在一起。</summary>
        internal static Action WhiteOutHook;

        /// <summary>模擬借用的畫面現在的狀態：白幕與演出鏡頭。</summary>
        internal static string ScreenState()
            => $"白幕 {(_fade == IntPtr.Zero ? 0 : System.Runtime.InteropServices.Marshal.ReadInt32(_fade + 0x28))}，演出鏡頭 {(_control == IntPtr.Zero || System.Runtime.InteropServices.Marshal.ReadIntPtr(_control + 0x7690) == IntPtr.Zero ? "無" : "有")}";

        /// <summary>介面代理的表，只放模擬會用到的 EventFade（編號 8）。</summary>
        private static readonly IntPtr Agents = FakeMemory.Allocate(0x1200);

        internal static void Initialize()
        {
            foreach (var type in typeof(FakeGame).Assembly.GetTypes().Where(type => !type.ContainsGenericParameters))
                foreach (var property in type.GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (property.PropertyType != typeof(IntPtr) || !property.CanWrite || property.GetCustomAttribute<SigPatternAttribute>() == null)
                        continue;
                    var address = FakeMemory.Allocate(0x10000);
                    if (property.Name.EndsWith("PtrPtr", StringComparison.Ordinal))
                        FakeMemory.Write(address, FakeMemory.Allocate(0x10000));
                    property.SetValue(null, address);
                    Functions[address] = type.Name + "." + property.Name;
                }
            FakeMemory.Write(Agents + 0x20 + 8 * IntPtr.Size, FakeMemory.Allocate(0x100));
            // 開場的場地效果會先查槽位有沒有設定，給一份全部有編號的清單。
            var director = FakeMemory.Allocate(0x2000);
            var effects = FakeMemory.Allocate(0x700);
            for (var slot = 0; slot < 128; slot++)
                FakeMemory.Write(effects + slot * 0x0C, slot + 1);
            FakeMemory.Write(effects + 0x602, (ushort)128);
            FakeMemory.Write(director + 0xC90, effects);
            FakeMemory.Write(director + 0xCE8, effects);
            FakeMemory.Write(Simulant.Game.FFCS.Client.Game.Event.EventFramework.Instance.Ptr + 0x158, director);
            // 遊戲時間是現實時間的 144／7 倍，外掛會檢查這個關係。
            Framework.Instance.EorzeaTime.Set(DateTimeOffset.UtcNow.ToUnixTimeSeconds() * 144 / 7);
        }

        private static IntPtr Slot(int slot) => GameObjectManager.InstancePtr + 0x20 + slot * 8;
        private static IntPtr CharacterSlot(int index) => CharacterManager.InstancePtr + 0x50 + index * 8;

        /// <summary>首領的目標圈半徑〔BossMod〕；追擊距離與近戰距離都看它。</summary>
        private static float KnownRadius(uint baseId)
        {
            switch (baseId)
            {
                case 19167: case 19287: case 19288: return 4;
                case 19180: case 19202: return 5;
                case 19195: return 13.8f;
                case 18661: return 7.8f;
                default: return 0.5f;
            }
        }

        private static float Radius(uint baseId)
        {
            var known = KnownRadius(baseId);
            return known >= 1 ? known : SheetRadii.GetOrAdd(baseId, SheetRadius);
        }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<uint, float> SheetRadii = new System.Collections.Concurrent.ConcurrentDictionary<uint, float>();

        /// <summary>查表結果和上面列的數值對照，確認換算方式。</summary>
        internal static string CompareRadii() => string.Join("、", new uint[] { 19167, 19287, 19288, 19180, 19202, 19195, 18661, 19513, 15720 }
            .Select(id => $"{id}：列出 {KnownRadius(id)}，查表 {SheetRadius(id):F2}"));

        /// <summary>上面沒有列的敵人，用骨架半徑乘上縮放〔遊戲資料〕。查不到時用 0.5。</summary>
        private static float SheetRadius(uint baseId)
        {
            var data = Simulant.Game.Data.GameDataService.Instance;
            if (!data.GetSheet<Lumina.Excel.Sheets.BNpcBase>().TryGetRow(baseId, out var npc) ||
                !data.GetSheet<Lumina.Excel.Sheets.ModelSkeleton>().TryGetRow(npc.ModelChara.Value.Model, out var skeleton))
                return 0.5f;
            var radius = skeleton.Radius * npc.Scale;
            return radius > 0 ? radius : 0.5f;
        }

        internal static IntPtr SpawnCharacter(int index, uint id, CommonSpawnData data)
        {
            var address = FakeMemory.Allocate(0x4000);
            var native = new NativeCharacter { Ptr = address };
            native.EntityId.Set(id);
            native.ObjectIndex.Set((ushort)(index * 2));
            native.ObjectKind.Set(data.ObjectKind);
            native.BaseId.Set(data.BaseId);
            native.OwnerId.Set(data.OwnerId);
            native.Position.Set(data.Position);
            native.Rotation.Set(PacketCodec.DecodeUShortHeading(data.Rotation));
            native.HitboxRadius.Set(Radius(data.BaseId));
            native.Scale.Set(1);
            native.ModelScale.Set(1);
            native.Alpha.Set(1);
            native.Health.Set(data.HealthPoints);
            native.MaxHealth.Set(data.MaxHealthPoints);
            native.Mana.Set(data.ResourcePoints);
            native.MaxMana.Set(data.MaxResourcePoints);
            native.Level.Set(data.Level);
            native.ClassJob.Set((Job)data.ClassJobId);
            native.TargetableStatus.Set(ObjectTargetableFlags.IsTargetable | ObjectTargetableFlags.ReadyToDraw);
            native.Mode.Set(CharacterModes.Normal);
            // DrawObject 不為空，代表模型載入完成。
            FakeMemory.Write(address + 0x100, FakeMemory.Allocate(0x1000));
            FakeMemory.Write(CharacterSlot(index), address);
            FakeMemory.Write(Slot(index * 2), address);
            Bases[address] = data.BaseId;
            Visible.Add(address);
            return address;
        }

        internal static string PartyPositions()
        {
            var names = new[] { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
            // 1～8 號是模擬小隊，依職能順序生成；0 號是本機角色。
            return string.Join(" ", Enumerable.Range(1, 8).Select(index => Marshal.ReadIntPtr(CharacterSlot(index))).Select((address, slot)
                => address == IntPtr.Zero ? names[slot] + "(無)" : $"{names[slot]}({Position(address).X:F1},{Position(address).Y:F1})"));
        }

        /// <summary>場上首領的模型編號、位置、面向（度，0 是南）與能不能選中。</summary>
        internal static IEnumerable<string> BossPositions()
        {
            for (var index = 0; index < 100; index++)
            {
                var address = Marshal.ReadIntPtr(CharacterSlot(index));
                if (address == IntPtr.Zero || KnownRadius(BaseOf(address)) < 1)
                    continue;
                var native = new NativeCharacter { Ptr = address };
                bool targetable = ((ObjectTargetableFlags)native.TargetableStatus).HasFlag(ObjectTargetableFlags.IsTargetable);
                yield return $"{BaseOf(address)} {Position(address).X:F2},{Position(address).Y:F2} 朝{(float)native.Rotation * 180 / Math.PI:F0} 選{(targetable ? 1 : 0)}";
            }
        }

        /// <summary>
        /// 有方向的範圍，判定的方向和施放者自己的面向不同。遊戲照施放者的面向播特效，所以畫面會朝向別的地方〔2026-12-30 錄影〕。
        /// </summary>
        internal static void TraceFacing(Simulation.Runtime.ActionDef action, uint caster, float facing, IEnumerable<uint> targets)
        {
            var source = Find(caster);
            // 門神（19195）不追第一仇恨，沒有停頓的問題。
            if (source != IntPtr.Zero && KnownRadius(BaseOf(source)) >= 1 && BaseOf(source) != 19195)
            {
                if (!Content.HeavyweightShared.BossLocks.Seconds.ContainsKey(action.Id))
                    Trace?.Invoke($"沒有停頓資料 {action.Id} 由 {BaseOf(source)}");
                Held[source] = (action.Id, VirtualTime.Seconds, Math.Max(Held.TryGetValue(source, out var held) ? held.Until : 0, VirtualTime.Seconds + Content.HeavyweightShared.BossLocks.Of(action.Id)));
            }
            if (source == IntPtr.Zero || !Directional(action))
                return;
            var shown = new NativeCharacter { Ptr = source }.Rotation;
            var gap = Math.Abs(Math.IEEERemainder(facing - shown, 2 * Math.PI));
            if (gap > 0.02)
                Trace?.Invoke($"朝向不符 {action.Id} 由 {BaseOf(source)} 判定 {facing * 180 / Math.PI:F0} 畫面 {shown * 180 / Math.PI:F0}");
            // 照畫面上的範圍，打到的人應該站在裡面。隊員的判定位置最多晚 1 秒，邊緣留 2 公尺。
            // 模型編號 0 是隊員打首領，不檢查。
            var origin = Position(source);
            foreach (var id in BaseOf(source) == 0 ? Enumerable.Empty<uint>() : targets)
            {
                var spot = Position(Find(id));
                if (Enumerable.Range(0, 24).Any(step => action.Area.Contains(spot + 2 * new Vector2((float)Math.Sin(step * Math.PI / 12), (float)Math.Cos(step * Math.PI / 12)), origin, shown))
                    || action.Area.Contains(spot, origin, shown))
                    continue;
                Trace?.Invoke($"畫面沒打到 {action.Id} 由 {BaseOf(source)}（{origin.X:F1},{origin.Y:F1}）朝 {shown * 180 / Math.PI:F0}，中招的人在（{spot.X:F1},{spot.Y:F1}）");
            }
        }

        // 首領最近一招、出手的時間與停頓結束的時間。
        private static readonly Dictionary<IntPtr, (uint Action, double At, double Until)> Held = new Dictionary<IntPtr, (uint, double, double)>();

        /// <summary>首領要追第一仇恨或轉向他。出招後的停頓還沒結束就動，實戰不會發生〔FF Logs〕。</summary>
        internal static void TraceFollow(uint boss, Vector2 direction, bool moving)
        {
            var source = Find(boss);
            if (source == IntPtr.Zero || !Held.TryGetValue(source, out var held))
                return;
            var gap = Math.Abs(Math.IEEERemainder(Math.Atan2(direction.X, direction.Y) - new NativeCharacter { Ptr = source }.Rotation, 2 * Math.PI));
            if (!moving && gap < 0.05)
                return;
            if (VirtualTime.Seconds < held.Until - 0.02)
                Trace?.Invoke($"停頓中{(moving ? "追擊" : "轉向")} {BaseOf(source)} 出招 {held.Action} 後 {VirtualTime.Seconds - held.At:F2} 秒，要停到 {held.Until - held.At:F1} 秒");
            else if (held.Action != 0)
                Trace?.Invoke($"停頓結束 {BaseOf(source)} 出招 {held.Action} 後 {VirtualTime.Seconds - held.At:F2} 秒");
            Held[source] = (0, held.At, held.Until);
        }

        private static bool Directional(Simulation.Runtime.ActionDef action)
        {
            try
            {
                return action.Area.HasDirection;
            }
            catch (Exception)
            {
                return false; // 只有演出、技能表沒有範圍的招式
            }
        }

        /// <summary>普攻走另一條路，另外記，和逐招對照用的「命中」分開。</summary>
        internal static void TraceAuto(uint action, IEnumerable<uint> targets)
            => Trace?.Invoke($"普攻 {action} 打到 {string.Join(",", targets.Select(Index).Where(index => index >= 0))}");

        /// <summary>隊員的槽位，MT 是 0；不是隊員傳回 -1。</summary>
        private static int Index(uint id) => Enumerable.Range(1, 8).FirstOrDefault(index => Marshal.ReadIntPtr(CharacterSlot(index)) is var address && address != IntPtr.Zero && address == Find(id)) - 1;

        /// <summary>記下一招由誰放、打到哪些隊員（MT 起算 0～7），用來和公開紀錄逐招對照。</summary>
        internal static void TraceHits(uint action, uint caster, IEnumerable<uint> targets)
        {
            if (Index(caster) < 0)
            {
                var source = Find(caster);
                if (BaseOf(source) == 9020)
                    Trace?.Invoke($"輔助施放 {action} 實體 {caster}");
                if (source != IntPtr.Zero && !Visible.Contains(source))
                    Trace?.Invoke($"隱藏中出招 {action} 來源模型 {BaseOf(source)}");
                Trace?.Invoke($"命中 {action} 由 {BaseOf(source)} 打到 {string.Join(",", targets.Select(Index).Where(index => index >= 0).Distinct().OrderBy(index => index))}");
            }
        }

        // 上一次檢查就留在場內的，避開「剛隱藏、還沒移走」的瞬間。
        private static HashSet<IntPtr> _hiddenOnStage = new HashSet<IntPtr>();

        /// <summary>隱藏卻留在場內的模型。遊戲裡會一直被客戶端重新顯示而閃爍〔2026-12-29 遊戲日誌〕，離線環境不會重現，所以直接檢查位置。</summary>
        internal static IEnumerable<string> HiddenOnStage()
        {
            var found = new HashSet<IntPtr>(Enumerable.Range(0, 100).Select(index => Marshal.ReadIntPtr(CharacterSlot(index)))
                .Where(address => address != IntPtr.Zero && !Visible.Contains(address) && BaseOf(address) != 0 && BaseOf(address) != 9020 &&
                    Vector2.Distance(Position(address), new Vector2(100, 100)) < 100));
            var stayed = found.Where(_hiddenOnStage.Contains).ToArray();
            _hiddenOnStage = found;
            return stayed.Select(address => $"隱藏卻留在場內 {BaseOf(address)}（{Position(address).X:F1}, {Position(address).Y:F1}）");
        }

        internal static uint BaseOf(IntPtr address) => Bases.TryGetValue(address, out var id) ? id : 0;

        private static void Remove(int slot)
        {
            var address = Marshal.ReadIntPtr(Slot(slot));
            Motions.Remove(address);
            Casts.Remove(address);
            Visible.Remove(address);
            FakeMemory.Write(Slot(slot), IntPtr.Zero);
            if (slot < 200)
                FakeMemory.Write(CharacterSlot(slot / 2), IntPtr.Zero);
        }

        private static IntPtr Find(uint id)
        {
            for (var slot = 0; slot < GameObjectPtrs.Count; slot++)
            {
                var address = Marshal.ReadIntPtr(Slot(slot));
                if (address != IntPtr.Zero && (uint)Marshal.ReadInt32(address + 0x78) == id)
                    return address;
            }
            return IntPtr.Zero;
        }

        private static T Packet<T>(object argument) where T : struct
        {
            var bytes = ((RemoteInput)argument).Bytes;
            var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            try
            {
                return Marshal.PtrToStructure<T>(handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }
        }

        /// <summary>讀記憶體之前，先把移動、狀態倒數、讀條與延後的生成推進到現在。</summary>
        internal static void Advance()
        {
            var now = VirtualTime.Seconds;
            if (Observing || now == _now || _advancing)
                return;
            _advancing = true;
            var elapsed = _now < 0 ? 0 : now - _now;
            _now = now;
            foreach (var item in Pending.Where(item => item.At <= now).ToArray())
            {
                Pending.Remove(item);
                item.Action();
            }
            foreach (var motion in Motions.Values.ToArray())
            {
                var part = motion.End <= motion.Start ? 1 : Math.Min(1, (now - motion.Start) / (motion.End - motion.Start));
                Place(motion.Address, Vector2.Lerp(motion.From, motion.To, (float)(motion.Knockback ? part * (2 - part) : part)));
                if (part >= 1)
                    Motions.Remove(motion.Address);
            }
            foreach (var item in Casts.ToArray())
            {
                var cast = new NativeCharacter { Ptr = item.Key }.CastInfo;
                var current = now - item.Value.Start;
                cast.CurrentCastTime.Set((float)Math.Min(current, item.Value.Total));
                if (current >= item.Value.Total)
                {
                    cast.IsCasting.Set(false);
                    Casts.Remove(item.Key);
                }
            }
            for (var index = 0; index < 100 && elapsed > 0; index++)
            {
                var address = Marshal.ReadIntPtr(CharacterSlot(index));
                if (address == IntPtr.Zero)
                    continue;
                var table = new NativeCharacter { Ptr = address }.StatusManager.Ptr + 8;
                for (var status = 0; status < StatusManager.StatusCount; status++)
                {
                    var entry = table + status * StatusManager.StatusSize;
                    if (Marshal.ReadInt16(entry) == 0)
                        continue;
                    var left = Marshal.PtrToStructure<float>(entry + 4);
                    if (left <= 0)
                        continue;
                    // 倒數到零後狀態留著，等外掛送移除（和客戶端相同）。
                    FakeMemory.Write(entry + 4, Math.Max(0.001f, left - (float)elapsed));
                }
            }
            _advancing = false;
        }

        private static Vector2 Position(IntPtr address)
        {
            var position = Marshal.PtrToStructure<Vector3>(address + 0xB0);
            return new Vector2(position.X, position.Z);
        }

        private static void Place(IntPtr address, Vector2 position)
        {
            FakeMemory.Write(address + 0xB0, position.X);
            FakeMemory.Write(address + 0xB8, position.Y);
        }

        internal static void VirtualCall(IntPtr target, int index) => VirtualCall<IntPtr>(target, index);

        internal static T VirtualCall<T>(IntPtr target, int index) where T : struct
        {
            object result = null;
            switch (index)
            {
                case 4: result = true; break;
                case 6: result = target + 0x30; break;
                case 7: result = Marshal.PtrToStructure<float>(target + 0xD0); break;
                case 12:
                    if (Visible.Add(target))
                        Trace?.Invoke($"顯示 {BaseOf(target)}（{Position(target).X:F1}, {Position(target).Y:F1}）");
                    break;
                case 13:
                    if (Visible.Remove(target))
                        Trace?.Invoke($"隱藏 {BaseOf(target)}");
                    break;
                case 37: result = Agents; break;
                case 58: result = true; break;
            }
            return result is T value ? value : default;
        }

        internal static T Call<T>(IntPtr function, object[] args) where T : struct
        {
            Advance();
            var name = Functions.TryGetValue(function, out var known) ? known : "?";
            object result = null;
            switch (name)
            {
                case "PacketDispatcher.HandleSpawnPlayerPacketFuncPtr":
                    {
                        var data = Packet<SpawnPlayerPacket>(args[1]).Common;
                        Pending.Add((VirtualTime.Seconds + 0.02, () => SpawnCharacter(data.SpawnIndex, (uint)args[0], data)));
                        break;
                    }
                case "PacketDispatcher.HandleSpawnNpcPacketFuncPtr":
                    {
                        var data = Packet<SpawnNpcPacket>(args[1]).Common;
                        Pending.Add((VirtualTime.Seconds + 0.02, () => SpawnCharacter(data.SpawnIndex, (uint)args[0], data)));
                        break;
                    }
                case "PacketDispatcher.HandleDespawnCharacterPacketFuncPtr":
                    Remove(((RemoteInput)args[1]).Bytes[0] * 2);
                    break;
                case "PacketDispatcher.HandleSpawnObjectPacketFuncPtr":
                    {
                        var packet = Packet<SpawnObjectPacket>(args[1]);
                        Trace?.Invoke($"場地物件生成 槽位 {packet.ObjectIndex} 種類 {packet.ObjectKind} 原型 {packet.BaseId}");
                        var address = FakeMemory.Allocate(0x1000);
                        FakeMemory.Write(address + 0x78, (uint)args[0]);
                        FakeMemory.Write(address + 0x84, packet.BaseId);
                        FakeMemory.Write(address + 0x8C, (ushort)(EventObjectStart + packet.ObjectIndex));
                        FakeMemory.Write(address + 0x90, packet.ObjectKind);
                        FakeMemory.Write(Slot(EventObjectStart + packet.ObjectIndex), address);
                        break;
                    }
                case "PacketDispatcher.HandleDespawnObjectPacketFuncPtr":
                    Trace?.Invoke($"場地物件移除 槽位 {((RemoteInput)args[1]).Bytes[0]}");
                    Remove(EventObjectStart + ((RemoteInput)args[1]).Bytes[0]);
                    break;
                case "PacketDispatcher.HandleActorMovePacketFuncPtr":
                    Move((uint)args[0], Packet<ActorMovePacket>(args[1]));
                    break;
                case "PacketDispatcher.HandleActorSetPosPacketFuncPtr":
                    {
                        var address = Find((uint)args[0]);
                        var packet = Packet<ActorSetPosPacket>(args[1]);
                        if (address == IntPtr.Zero)
                            break;
                        Motions.Remove(address);
                        var target = new Vector2(packet.Position.X, packet.Position.Z);
                        if (Visible.Contains(address) && Vector2.Distance(Position(address), target) > 1)
                            Trace?.Invoke($"瞬移 {BaseOf(address)}：({Position(address).X:F1}, {Position(address).Y:F1}) → ({target.X:F1}, {target.Y:F1})");
                        Place(address, target);
                        FakeMemory.Write(address + 0xC0, PacketCodec.DecodeUShortHeading(packet.Rotation));
                        break;
                    }
                case "PacketDispatcher.HandleActorCastPacketFuncPtr":
                    {
                        var address = Find((uint)args[0]);
                        var packet = Packet<ActorCastPacket>(args[1]);
                        if (address == IntPtr.Zero)
                            break;
                        var cast = new NativeCharacter { Ptr = address }.CastInfo;
                        if (BaseOf(address) == 9020)
                            Trace?.Invoke($"輔助讀條 {packet.ActionId} 實體 {(uint)args[0]} 秒數 {packet.CastTime:F2}");
                        cast.ActionId.Set(packet.ActionId);
                        cast.IsCasting.Set(true);
                        cast.CurrentCastTime.Set(0);
                        cast.BaseCastTime.Set(packet.CastTime);
                        cast.TotalCastTime.Set(packet.CastTime);
                        FakeMemory.Write(address + 0xC0, PacketCodec.DecodeUShortHeading(packet.RotationInt));
                        Casts[address] = (VirtualTime.Seconds, packet.CastTime);
                        break;
                    }
                case "PacketDispatcher.HandleStatusEffectListDoublePacketFuncPtr":
                    {
                        var address = Find((uint)args[0]);
                        var packet = Packet<StatusEffectListDoublePacket>(args[1]);
                        var native = new NativeCharacter { Ptr = address };
                        native.Health.Set(packet.CurrentHP);
                        native.MaxHealth.Set(packet.MaxHP);
                        native.Mana.Set(packet.CurrentMP);
                        native.Level.Set(packet.Level);
                        break;
                    }
                case "PacketDispatcher.HandleActorControlFuncPtr":
                    result = Control((uint)args[0], (ActorControlCategory)(ushort)args[1], (uint)args[2], (uint)args[3], (uint)args[4]);
                    break;
                case "StatusManager.SetStatusFuncPtr":
                    {
                        var entry = (IntPtr)args[0] + 8 + (int)args[1] * StatusManager.StatusSize;
                        FakeMemory.Write(entry, (ushort)args[2]);
                        FakeMemory.Write(entry + 2, (ushort)args[4]);
                        FakeMemory.Write(entry + 4, (float)args[3]);
                        FakeMemory.Write(entry + 8, (ulong)args[5]);
                        TraceStatus((IntPtr)args[0], "給", (ushort)args[2], $"{(float)args[3]:F1} 秒 參數 {(ushort)args[4]}");
                        result = true;
                        break;
                    }
                case "GameObject.SetNameFuncPtr":
                    {
                        var name64 = new byte[64];
                        Marshal.Copy((IntPtr)args[1], name64, 0, 64);
                        Marshal.Copy(name64, 0, (IntPtr)args[0] + 0x30, 64);
                        break;
                    }
                case "StatusManager.GetStatusIndexFuncPtr":
                    result = FindStatus((IntPtr)args[0], (uint)args[1], (uint)args[2]);
                    break;
                case "StatusManager.HasStatusFuncPtr":
                    result = FindStatus((IntPtr)args[0], (uint)args[1], (uint)args[2]) >= 0;
                    break;
                case "Character.HasStatusFuncPtr":
                    result = FindStatus(new NativeCharacter { Ptr = (IntPtr)args[0] }.StatusManager.Ptr, (uint)args[1], 0xE0000000) >= 0;
                    break;
                case "Character.SetModeFuncPtr":
                    new NativeCharacter { Ptr = (IntPtr)args[0] }.Mode.Set((CharacterModes)(byte)args[1]);
                    break;
                case "Character.ClearCastAnimationAndStateFuncPtr":
                    Casts.Remove((IntPtr)args[0]);
                    new NativeCharacter { Ptr = (IntPtr)args[0] }.CastInfo.IsCasting.Set(false);
                    break;
                case "Character.KnockbackFuncPtr":
                    {
                        var address = (IntPtr)args[0];
                        var from = Position(address);
                        float angle = (float)args[1], distance = (float)args[2], seconds = (float)args[3];
                        Motions[address] = new Motion
                        {
                            Address = address,
                            From = from,
                            To = from + new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle)) * distance,
                            Start = VirtualTime.Seconds,
                            End = VirtualTime.Seconds + seconds,
                            Knockback = true
                        };
                        break;
                    }
                case "AgentEventFade.FadeFuncPtr":
                    _fade = (IntPtr)args[0];
                    if (Convert.ToInt32(args[1]) == 1)
                        Interlocked.Exchange(ref WhiteOutHook, null)?.Invoke();
                    if (FailFadeIn > 0 && Convert.ToInt32(args[1]) != 1)
                    {
                        FailFadeIn--;
                        throw new InvalidOperationException("離線檢查：退白幕時故意出錯");
                    }
                    FakeMemory.Write((IntPtr)args[0] + 0x28, Convert.ToInt32(args[1]) == 1 ? 2 : 0);
                    Trace?.Invoke($"畫面轉白 {(Convert.ToInt32(args[1]) == 1 ? "開" : "關")} {args[2]} 秒");
                    break;
                case "Control.CreateTimelineCameraFuncPtr":
                    _control = (IntPtr)args[0];
                    FakeMemory.Write((IntPtr)args[0] + 0x7690, FakeMemory.Allocate(0x10));
                    Trace?.Invoke("鏡頭演出 開");
                    break;
                case "Control.ReleaseTimelineCameraFuncPtr":
                    FakeMemory.Write((IntPtr)args[0] + 0x7690, IntPtr.Zero);
                    Trace?.Invoke("鏡頭演出 關");
                    break;
                case "VfxObject.CreateActorFuncPtr":
                    result = FakeMemory.Allocate(0x1000);
                    break;
                case "ContentDirector.PlayMapEffectTimelineFuncPtr":
                    result = true;
                    Trace?.Invoke($"場地效果 {args[1]}, {args[2]}");
                    break;
                case "EventFramework.HandleMapEffectPacketFuncPtr":
                    Trace?.Invoke("地圖效果 " + string.Join(", ", args.Select(item => item is RemoteInput input ? BitConverter.ToString(input.Bytes) : Convert.ToString(item))));
                    break;
                default:
                    Ignored.TryGetValue(name, out var count);
                    Ignored[name] = count + 1;
                    break;
            }
            return result is T value ? value : default;
        }

        // 隊員身上的狀態，用來和戰報逐筆比對小隊列表看得到的減益。
        private static void TraceStatus(IntPtr manager, string what, ushort status, string detail)
        {
            for (var slot = 0; slot < GameObjectPtrs.Count; slot++)
            {
                var address = Marshal.ReadIntPtr(Slot(slot));
                if (address == IntPtr.Zero)
                    continue;
                var native = new NativeCharacter { Ptr = address };
                if (native.StatusManager.Ptr != manager)
                    continue;
                if (native.ObjectKind.Get() == ObjectKind.Pc)
                    Trace?.Invoke($"狀態{what} {status} 對象 {(uint)native.EntityId.Get():X} {detail}");
                return;
            }
        }

        private static int FindStatus(IntPtr manager, uint status, uint source)
        {
            for (var index = 0; index < StatusManager.StatusCount; index++)
            {
                var entry = manager + 8 + index * StatusManager.StatusSize;
                if ((ushort)Marshal.ReadInt16(entry) == status && (source == 0xE0000000 || (uint)Marshal.ReadInt32(entry + 8) == source))
                    return index;
            }
            return -1;
        }

        private static void Move(uint id, ActorMovePacket packet)
        {
            var address = Find(id);
            if (address == IntPtr.Zero)
                return;
            var from = Position(address);
            var to = new Vector2(PacketCodec.DecodeUShortCoord(packet.RawX), PacketCodec.DecodeUShortCoord(packet.RawZ));
            FakeMemory.Write(address + 0xC0, PacketCodec.DecodeUShortHeading(packet.RawHeading));
            // 速度 0 是直接就位（落地、回到場中、原地轉向），不是慢慢走過去。
            if (packet.SpeedParam == 0)
            {
                Motions.Remove(address);
                Place(address, to);
                return;
            }
            var distance = Vector2.Distance(from, to);
            // 封包報的是伺服器的現在位置，客戶端照速度平滑追上。
            var speed = Math.Max(0.1f, packet.SpeedParam / 10f);
            Motions[address] = new Motion
            {
                Address = address,
                From = from,
                To = to,
                Start = VirtualTime.Seconds,
                End = VirtualTime.Seconds + distance / speed
            };
        }

        private static object Control(uint id, ActorControlCategory category, uint a1, uint a2, uint a3)
        {
            var address = Find(id);
            if (address == IntPtr.Zero)
                return IntPtr.Zero;
            var native = new NativeCharacter { Ptr = address };
            var manager = native.StatusManager.Ptr;
            switch (category)
            {
                case ActorControlCategory.Tether:
                    foreach (var end in new[] { Find(id), Find(a3) })
                        if (end != IntPtr.Zero && !Visible.Contains(end))
                            Trace?.Invoke($"隱藏中連線 {a2} 端點模型 {BaseOf(end)}");
                    break;
                case ActorControlCategory.TargetIcon:
                    Trace?.Invoke($"點名圖示 {a1} 給 {a2:X}");
                    break;
                case ActorControlCategory.LoseEffect:
                    {
                        var index = FindStatus(manager, a1, a3);
                        if (index >= 0)
                            TraceStatus(manager, "收", (ushort)a1, null);
                        if (index >= 0)
                            FakeMemory.WriteBytes(manager + 8 + index * StatusManager.StatusSize, new byte[StatusManager.StatusSize]);
                        break;
                    }
                case ActorControlCategory.UpdateEffect:
                    FakeMemory.Write(manager + 8 + (int)a1 * StatusManager.StatusSize + 2, (ushort)a3);
                    break;
                case ActorControlCategory.SetCharacterMode:
                    native.Mode.Set((CharacterModes)(byte)a1);
                    break;
            }
            return IntPtr.Zero;
        }
    }
}
