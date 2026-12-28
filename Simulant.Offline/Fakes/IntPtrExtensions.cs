using System;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Simulant.Game
{
    public static class IntPtrExtensions
    {
        public static bool IsZero(this IntPtr ptr) => ptr == IntPtr.Zero;

        public static IntPtr ThrowIfZero(this IntPtr ptr, string error)
        {
            if (ptr == IntPtr.Zero)
                throw new InvalidOperationException(error);

            return ptr;
        }

        public static IntPtr ThrowIfZero(this IntPtr ptr, string callerName, int offset, string opDesc)
        {
            if (ptr == IntPtr.Zero)
                throw new InvalidOperationException($"{callerName} 在 0x{offset:X} 處{opDesc}時指標為空。");

            return ptr;
        }

        public static string Hex(this IntPtr ptr) => $"{(ulong)ptr:X}";

        public static T Read<T>(this IntPtr ptr, int offset = 0,
            [CallerMemberName] string callerName = "")
            where T : struct
        {
            if (ptr == IntPtr.Zero)
                return default;
            return FakeMemory.Read<T>(ptr + offset);
        }

        public static IntPtr ReadPtr(this IntPtr ptr, int offset = 0,
            [CallerMemberName] string callerName = "")
        {
            if (ptr == IntPtr.Zero)
                return default;
            return FakeMemory.Read<IntPtr>(ptr + offset);
        }

        public static byte[] ReadBytes(this IntPtr ptr, int count, int offset = 0,
            [CallerMemberName] string callerName = "")
        {
            if (ptr == IntPtr.Zero)
                return new byte[count];
            return FakeMemory.ReadBytes(ptr + offset, count);
        }

        public static MemoryField<T> Field<T>(this IntPtr ptr, int offset)
            where T : struct
            => new MemoryField<T>(ptr, offset);

        public static MemoryArray<T> ArrayField<T>(this IntPtr ptr, int offset, int length)
            where T : unmanaged
            => new MemoryArray<T>(ptr, offset, length);

        public static MemoryBitField BitField(this IntPtr ptr, int offset, int bit)
            => new MemoryBitField(ptr, offset, bit);

        public static TMemoryObject As<TMemoryObject>(this IntPtr ptr, int offset = 0,
            [CallerMemberName] string callerName = "")
            where TMemoryObject : struct, IMemoryObject
        {
            // when the base pointer is null, always return a TMemoryObject which Ptr is 0.
            if (ptr.IsZero())
                return new TMemoryObject();

            return new TMemoryObject
            {
                Ptr = ptr + offset
            };
        }

        public static void Write<T>(this IntPtr ptr, T value, int offset = 0,
            [CallerMemberName] string callerName = "")
            where T : struct
        {
            if (ptr == IntPtr.Zero)
                return;
            FakeMemory.Write<T>(ptr + offset, value);
        }

        public static void WriteBytes(this IntPtr ptr, byte[] data, int offset = 0,
            [CallerMemberName] string callerName = "")
        {
            if (ptr == IntPtr.Zero)
                return;
            FakeMemory.WriteBytes(ptr + offset, data);
        }

        /// <summary>调用此地址处的游戏函数并等待执行完成。</summary>
        public static void Call(this IntPtr ptr, params object[] args)
        {
            FakeGame.Call<IntPtr>(ptr, args);
        }

        /// <summary>调用此地址处的游戏函数，并以 <typeparamref name="T"/> 类型返回结果。</summary>
        public static T Call<T>(this IntPtr ptr, params object[] args)
            where T : struct
        {
            return FakeGame.Call<T>(ptr, args);
        }

        public static IntPtr GetVFuncPtr(this IntPtr objectPtr, int idx, [CallerMemberName] string callerName = "")
        {
            objectPtr.ThrowIfZero(callerName, 0, "獲取虛擬函式指標");
            var vTablePtr = objectPtr.Read<IntPtr>().ThrowIfZero(callerName, 0, "讀取 vTable 指標");
            return vTablePtr.As<VTable>()[idx];
        }

        public static void CallVFunc(this IntPtr objectPtr, int idx, params object[] args) => FakeGame.VirtualCall(objectPtr, idx);

        public static T CallVFunc<T>(this IntPtr objectPtr, int idx, params object[] args) where T : struct
            => FakeGame.VirtualCall<T>(objectPtr, idx);
    }
}
