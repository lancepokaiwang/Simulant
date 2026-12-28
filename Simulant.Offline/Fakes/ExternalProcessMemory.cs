using Simulant.Game;
using System;
using System.Diagnostics;

namespace SimuMagic
{
    /// <summary>代替真正的跨行程記憶體：讀寫本行程。</summary>
    public sealed class ExternalProcessMemory : IDisposable
    {
        public bool IsProcessOpen => true;
        public Process Process { get; } = Process.GetCurrentProcess();
        public IntPtr ProcessHandle => new IntPtr(1);
        public IntPtr ImageBase => IntPtr.Zero;
        public T Read<T>(IntPtr address) where T : struct => FakeMemory.Read<T>(address);
        public byte[] ReadBytes(IntPtr address, int count) => FakeMemory.ReadBytes(address, count);
        public void Write<T>(IntPtr address, T value) where T : struct => FakeMemory.Write(address, value);
        public int WriteBytes(IntPtr address, byte[] data)
        {
            FakeMemory.WriteBytes(address, data);
            return data.Length;
        }
        public IntPtr AllocateMemory(int size) => FakeMemory.Allocate(size);
        public bool FreeMemory(IntPtr address) => true;
        public IDisposable AcquireFrame(bool hardLock = false) => null;
        public ExternalProcessMemory Executor => this;
        public uint FrameCount => (uint)(Simulant.Simulation.Timeline.VirtualTime.Seconds * 60);
        public T CallInjected64<T>(IntPtr address, params object[] args) where T : struct => FakeGame.Call<T>(address, args);
        public void Dispose() { }
    }
}
