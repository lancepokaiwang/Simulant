using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Simulant.SimReplay
{
    internal sealed class FailureCapture
    {
        private readonly string _replay;
        private readonly int _game;
        private readonly Action<string> _warn;
        private static int _busy;
        private int _reported;

        internal FailureCapture(string replay, int game, Action<string> warn)
        {
            _replay = replay;
            _game = game;
            _warn = warn;
        }

        // 判定執行緒只派送請求。視窗無法提供影像時不擷取桌面。
        internal void Request(double time)
        {
            if (_game <= 0 || Interlocked.CompareExchange(ref _busy, 1, 0) != 0) return;
            try
            {
                var window = GetForegroundWindow();
                var started = Stopwatch.StartNew();
                if (IsGame(window) && ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        if (started.ElapsedMilliseconds <= 250 && IsGame(window))
                            Save(window, time);
                    }
                    catch (Exception error) { Report(error); }
                    finally { Interlocked.Exchange(ref _busy, 0); }
                })) return;
            }
            catch (Exception error) { Report(error); }
            Interlocked.Exchange(ref _busy, 0);
        }

        private void Report(Exception error)
        {
            if (Interlocked.Exchange(ref _reported, 1) != 0) return;
            try { _warn("失誤截圖未儲存，重播仍會繼續記錄。" + error.Message); }
            catch (Exception) { }
        }

        private bool IsGame(IntPtr window) => window != IntPtr.Zero && window == GetForegroundWindow() &&
            GetWindowThreadProcessId(window, out var pid) != 0 && pid == _game && !IsIconic(window);

        private void Save(IntPtr window, double time)
        {
            if (!GetClientRect(window, out var bounds)) return;
            var w = bounds.Right - bounds.Left;
            var h = bounds.Bottom - bounds.Top;
            if (w < 160 || h < 120 || (long)w * h > 34000000) return;
            using (var frame = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(frame))
                {
                    var dc = g.GetHdc();
                    try
                    {
                        // PW_CLIENTONLY | PW_RENDERFULLCONTENT
                        if (!IsGame(window) || !PrintWindow(window, dc, 3))
                            throw new IOException("遊戲視窗不支援擷取。");
                    }
                    finally { g.ReleaseHdc(dc); }
                }
                if (!IsGame(window)) return;
                if (!HasImage(frame)) throw new IOException("遊戲視窗回傳空白影像。");
                using (var data = new MemoryStream())
                {
                    frame.Save(data, ImageFormat.Jpeg);
                    if (!File.Exists(_replay)) return;
                    var folder = ReplayPictures.Folder(_replay);
                    Directory.CreateDirectory(folder);
                    if (!ReplayPictures.Plain(folder)) return;
                    var file = ReplayPictures.Picture(_replay, time);
                    using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        data.WriteTo(output);
                }
            }
        }

        internal static bool HasImage(Bitmap frame)
        {
            var first = frame.GetPixel(0, 0);
            for (int y = 1; y < 16; y++)
                for (int x = 1; x < 16; x++)
                    if (frame.GetPixel(frame.Width * x / 16, frame.Height * y / 16) != first)
                        return true;
            return false;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { internal int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out Rect bounds);
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr window, IntPtr dc, uint flags);
    }
}
