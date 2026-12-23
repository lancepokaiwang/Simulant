using Simulant.Simulation.Timeline;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>繁中服分支：只顯示本機開場提示，不搶焦點、不接收滑鼠，也不建立自己的時鐘。</summary>
    internal sealed class CountdownOverlay : FormEx
    {
        private const int WidthAt1080 = 376;
        private const int HeightAt1080 = 164;
        private int _number = -1;
        private bool _paused, _loading;
        private byte _opacity;
        private Point _position;
        private Bitmap _image;

        internal CountdownOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            TopMost = true;
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                cp.ExStyle |= 0x80000 | 0x20 | 0x8000000 | 0x80;
                return cp;
            }
        }

        internal void ShowLoading(Rectangle client) => ShowFrame(client, default, true);

        internal void ShowFrame(Rectangle client, OpeningCountdown.Frame frame, bool loading = false)
        {
            var scale = Math.Min(client.Width / (float)WidthAt1080, Math.Max(0.72f, Math.Min(2f, client.Height / 1080f)));
            var size = new Size((int)(WidthAt1080 * scale), (int)(HeightAt1080 * scale));
            var position = new Point(client.Left + (client.Width - size.Width) / 2,
                client.Top + Math.Max(0, client.Height / (loading ? 2 : 3) - size.Height / 2));
            var opacity = (byte)(loading || frame.Paused ? 255 : 255 * Math.Min(1, (1 - frame.Age) / (frame.Number == 0 ? 0.28 : 0.12)));
            bool redraw = loading != _loading || _image == null || size != _image.Size || _number != frame.Number || _paused != frame.Paused;
            if (!redraw && Visible && position == _position && opacity == _opacity)
                return;

            if (redraw)
            {
                _image?.Dispose();
                _image = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(_image))
                    DrawContent(g, scale, frame.Number, frame.Paused, loading);
                _loading = loading;
                _number = frame.Number;
                _paused = frame.Paused;
            }
            _position = position;
            _opacity = opacity;
            if (!Visible)
                Bounds = new Rectangle(position, size);
            Present(_image, position, opacity);
            if (!Visible)
                Show();
        }

        // 數字與「戰鬥開始」均為本機字型繪製，背景逐像素透明。
        internal static void Draw(Graphics g, float scale, int number, bool paused)
            => DrawContent(g, scale, number, paused, false);

        private static void DrawContent(Graphics g, float scale, int number, bool paused, bool loading)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(scale, scale);
            g.TranslateTransform(WidthAt1080 / 2f, HeightAt1080 / 2f);
            bool pull = number == 0;
            var label = loading ? "重播載入中…" : paused ? "已暫停" : pull ? "戰鬥開始" : number.ToString(CultureInfo.InvariantCulture);
            bool text = loading || paused || pull;
            using (var font = new Font(text ? "Microsoft JhengHei" : "Georgia", 12, FontStyle.Bold))
            using (var family = font.FontFamily)
            using (var format = StringFormat.GenericTypographic)
            using (var path = new GraphicsPath())
            using (var matrix = new Matrix())
            {
                path.AddString(label, family, (int)FontStyle.Bold, loading ? 42 : text ? 56 : 111,
                    PointF.Empty, format);
                var bounds = path.GetBounds();
                matrix.Translate(-bounds.Left - bounds.Width / 2, -bounds.Top - bounds.Height / 2);
                path.Transform(matrix);
                bounds = path.GetBounds();

                float inner = bounds.Right + 15;
                foreach (var direction in new[] { -1, 1 })
                {
                    var tip = direction * (inner + (text ? 30 : 57));
                    using (var shadow = new Pen(Color.FromArgb(145, 41, 20, 10), 3))
                    using (var gold = new SolidBrush(Color.FromArgb(244, 255, 220, 136)))
                    using (var highlight = new Pen(gold, 1.5f))
                    {
                        g.DrawLine(shadow, direction * inner, 0, tip, 0);
                        g.DrawLine(highlight, direction * inner, 0, tip, 0);
                        g.FillPolygon(gold, new[] { new PointF(tip - 4, 0), new PointF(tip, -4),
                            new PointF(tip + 4, 0), new PointF(tip, 4) });
                    }
                }

                using (var glow = new Pen(Color.FromArgb(48, 255, 145, 26), 16) { LineJoin = LineJoin.Round })
                using (var edge = new Pen(Color.FromArgb(245, 49, 25, 13), 7) { LineJoin = LineJoin.Round })
                using (var rim = new Pen(Color.FromArgb(255, 185, 85), text ? 1 : 2) { LineJoin = LineJoin.Round })
                using (var fill = new LinearGradientBrush(bounds, Color.FromArgb(255, 255, 248),
                    Color.FromArgb(255, 197, 76), LinearGradientMode.Vertical))
                {
                    g.DrawPath(glow, path);
                    g.DrawPath(edge, path);
                    g.DrawPath(rim, path);
                    g.FillPath(fill, path);
                }
            }
        }

        private void Present(Bitmap image, Point position, byte opacity)
        {
            var dc = CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero)
                throw new Win32Exception();
            IntPtr bitmap = IntPtr.Zero, original = IntPtr.Zero;
            try
            {
                bitmap = image.GetHbitmap(Color.FromArgb(0));
                original = SelectObject(dc, bitmap);
                if (original == IntPtr.Zero)
                    throw new Win32Exception();
                var size = image.Size;
                var origin = Point.Empty;
                var blend = new Blend { Opacity = opacity, AlphaFormat = 1 };
                if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref position, ref size, dc, ref origin, 0, ref blend, 2))
                    throw new Win32Exception();
            }
            finally
            {
                if (original != IntPtr.Zero)
                    SelectObject(dc, original);
                if (bitmap != IntPtr.Zero)
                    DeleteObject(bitmap);
                DeleteDC(dc);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _image?.Dispose();
                _image = null;
            }
            base.Dispose(disposing);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Blend
        {
            internal byte Operation, Flags, Opacity, AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dest, ref Point position,
            ref Size size, IntPtr source, ref Point origin, uint colorKey, ref Blend blend, uint flags);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr dc);
    }
}
