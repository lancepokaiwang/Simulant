using SimuMagic;
using System;
using System.Diagnostics;

namespace Simulant.Game
{
    public sealed partial class GameConnection : IDisposable
    {
        public ExternalProcessMemory Memory { get; } = new ExternalProcessMemory();
        internal IntPtr ImageBase => IntPtr.Zero;
        internal GameImageScan Image => null;
        public void Call(IntPtr address, params object[] args) => FakeGame.Call<IntPtr>(address, args);
        public T Call<T>(IntPtr address, params object[] args) where T : struct => FakeGame.Call<T>(address, args);
        internal void RunInFrame(Action action) => action();
        public void Dispose() { }
    }

    public static class GameInterop
    {
        public static GameConnection Connection { get; } = new GameConnection();
        public static bool IsReady => true;
        internal static bool IsConnectedTo(Process process) => false;
        internal static void Connect(Process process, IntPtr imageBase, GameImageScan image, Action<string> logWarning) { }
        internal static void Disconnect() { }
    }
}
