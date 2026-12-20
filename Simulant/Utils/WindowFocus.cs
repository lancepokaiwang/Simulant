using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Simulant.Utils
{
    internal static class WindowFocus
    {
        internal static bool IsProcessForeground(int processId)
        {
            if (processId <= 0)
                return false;
            GetWindowThreadProcessId(GetForegroundWindow(), out var foregroundProcessId);
            return foregroundProcessId == processId;
        }

        // 繁中服分支：預覽時也可以在 ACT 顯示，平時只跟隨前景的遊戲視窗。
        internal static Rectangle ForegroundClient(int gameProcessId, bool preview)
        {
            var window = GetForegroundWindow();
            if (window == IntPtr.Zero || GetWindowThreadProcessId(window, out var processId) == 0 ||
                (processId != gameProcessId && !(preview && processId == GetCurrentProcessId())))
                return Rectangle.Empty;

            var origin = Point.Empty;
            if (!GetClientRect(window, out var rect) || !ClientToScreen(window, ref origin))
                return Rectangle.Empty;
            return new Rectangle(origin.X, origin.Y, rect.Right - rect.Left, rect.Bottom - rect.Top);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            internal int Left, Top, Right, Bottom;
        }

        [DllImport("kernel32.dll")]
        private static extern int GetCurrentProcessId();

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr window, ref Point point);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);
    }
}
