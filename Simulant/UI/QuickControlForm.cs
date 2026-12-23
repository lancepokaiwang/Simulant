using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.Character;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>模拟副本内的快捷控制；单击执行，拖动移动，边缘缩放。</summary>
    internal sealed class QuickControlForm : FormEx
    {
        private static readonly long FocusLossDelayTicks = Stopwatch.Frequency / 4;
        private static readonly IntPtr TopmostWindow = new IntPtr(-1);
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpNoActivate = 0x0010;
        private const int JobSelectionIconId = 62147;

        private enum ButtonId
        {
            Start,
            Retry,
            Stop,
            Jobs,
            More
        }

        private readonly ButtonId[] ButtonOrder = { ButtonId.Start, ButtonId.Retry, ButtonId.Stop, ButtonId.Jobs, ButtonId.More };
        private int Columns => ButtonOrder.Length + 3;
        private readonly ContextMenuStrip _menu = new ContextMenuStripEx();
        private string _status = "";
        private bool _paused;
        private bool _playing;
        private bool _replay;

        private string ActionHint()
        {
            if (_hover == null) return _paused ? "已暫停" : _replay ? "重播中" : _playing ? "模擬中" : "";
            bool available = _enabled.Contains(_hover.Value);
            switch (_hover)
            {
                case ButtonId.Start: return !available ? "準備中" : _playing ? "暫停" : _paused ? "繼續" : "開始模擬";
                case ButtonId.Retry: return !available ? "尚無上一場" : _replay ? "重新播放" : "重複上次起點";
                case ButtonId.Stop: return available ? "停止" : "尚未開始";
                case ButtonId.Jobs: return "切換職業";
                default: return "更多操作";
            }
        }
        private Action _primary;
        private (string Label, Action Run)[] _actions;
        private bool _autoFold;
        private bool _folded;

        private void ShowMenu()
        {
            _jobSelection.Hide();
            while (_menu.Items.Count > 0) _menu.Items[0].Dispose();
            foreach (var command in _actions)
                _menu.Items.Add(command.Label, null, (_, __) => command.Run?.Invoke()).Enabled = command.Run != null;
            _menu.Items.Add(new ToolStripSeparator());
            var opacity = new ToolStripMenuItem("不透明度");
            foreach (var value in new[] { 60, 75, 88, 100 })
                opacity.DropDownItems.Add(new ToolStripMenuItem($"{value}%", null, (_, __) => Opacity = value / 100d)
                    { Checked = Math.Abs(Opacity * 100 - value) < 1 });
            _menu.Items.Add(opacity);
            var order = new ToolStripMenuItem("移到最左側");
            var names = new[] { "開始／暫停", "重複上次", "停止", "職業" };
            for (int i = 1; i < ButtonOrder.Length - 1; i++)
            {
                int index = i;
                order.DropDownItems.Add(names[(int)ButtonOrder[i]], null, (_, __) =>
                {
                    var first = ButtonOrder[index];
                    Array.Copy(ButtonOrder, 0, ButtonOrder, 1, index);
                    ButtonOrder[0] = first;
                    Invalidate();
                });
            }
            _menu.Items.Add(order);
            _menu.Items.Add("還原預設排列", null, (_, __) => { Array.Sort(ButtonOrder); Invalidate(); });
            _menu.Items.Add(new ToolStripMenuItem("滑鼠移開時收合") { Checked = _autoFold });
            _menu.Items[_menu.Items.Count - 1].Click += (_, __) => _autoFold = !_autoFold;
            _menu.Show(this, new Point(ClientSize.Width * 4 / Columns, Height));
        }
        private readonly Timer _visibilityTimer;
        private readonly Dictionary<ButtonId, (Action Execute, Color Accent)> _buttons;
        private readonly HashSet<ButtonId> _enabled = new HashSet<ButtonId> { ButtonId.Jobs, ButtonId.More };
        private readonly JobSelectionForm _jobSelection;
        private readonly Bitmap _jobSelectionIcon;
        private ButtonId? _hover;
        private ButtonId? _pressed;
        private Point _mouseOrigin;
        private Rectangle _originalBounds;
        private AnchorStyles _resizeEdges;
        private bool _dragging;
        private bool _updatingLimits;
        private long? _focusLostAt;
        internal event Action<Point> LocationCommitted;
        internal Func<bool> IsGameForeground { get; set; }

        internal QuickControlForm(Action retry, Action stop, Action<Job> selectJob)
        {
            var data = GameDataService.Instance;
            _jobSelection = new JobSelectionForm(data, selectJob);
            _jobSelection.VisibleChanged += (_, __) => Invalidate();
            _jobSelectionIcon = GameIcon.Load(data, JobSelectionIconId);
            _buttons = new Dictionary<ButtonId, (Action Execute, Color Accent)>
            {
                [ButtonId.Start] = (() => _primary?.Invoke(), WorkbenchTheme.Mint),
                [ButtonId.Retry] = (retry, WorkbenchTheme.Yellow),
                [ButtonId.Stop] = (stop, WorkbenchTheme.Red),
                [ButtonId.Jobs] = (ToggleJobSelection, WorkbenchTheme.Text),
                [ButtonId.More] = (ShowMenu, WorkbenchTheme.Text)
            };
            _visibilityTimer = new Timer { Interval = 33 };
            _visibilityTimer.Tick += (_, __) => UpdateVisibility();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            Opacity = 0.88;
            StartPosition = FormStartPosition.Manual;
            BackColor = WorkbenchTheme.QuickControl.Background;
            AccessibleName = "模擬快捷控制";
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);

            var screen = Screen.PrimaryScreen;
            Location = screen.WorkingArea.Location;
            UpdateScreenLimits();
            var width = screen.Bounds.Width * Columns / 48;
            Size = new Size(width, CompactHeight(width, screen.Bounds.Height / 12));
            // 隐藏期间继续检测游戏窗口的焦点。
            _visibilityTimer.Start();
        }

        // 不设 ACT 为所属窗口，防止 ACT 最小化时连带隐藏；操作也不夺走游戏焦点。
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                return parameters;
            }
        }

        internal void UpdateState(bool canStart, bool canRetry, bool canStop, bool playing, bool paused, bool replay,
            string status, Action primary, (string Label, Action Run)[] actions)
        {
            _primary = primary;
            _status = status;
            _playing = playing;
            _paused = paused;
            _replay = replay;
            _actions = actions;
            SetEnabled(ButtonId.Start, canStart);
            SetEnabled(ButtonId.Retry, canRetry);
            SetEnabled(ButtonId.Stop, canStop);
            Invalidate();
            UpdateVisibility();
        }

        private void SetEnabled(ButtonId button, bool enabled)
        {
            if (enabled)
                _enabled.Add(button);
            else
                _enabled.Remove(button);
        }

        private void ToggleJobSelection()
        {
            if (_jobSelection.Visible)
                _jobSelection.Hide();
            else
            {
                _jobSelection.PlaceNear(Bounds);
                _jobSelection.Show(this);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible && _jobSelection?.Visible == true)
                _jobSelection.Hide();
        }

        private void UpdateVisibility()
        {
            if (_menu.Visible) return;
            var fold = _autoFold && !Capture && !_jobSelection.Visible &&
                !(_folded ? new Rectangle(Location, new Size(Width / Columns, Height)) : Bounds).Contains(Cursor.Position);
            if (_folded != fold)
            {
                _folded = fold;
                UpdateOutline();
                Invalidate();
            }
            if (IsGameForeground?.Invoke() == false)
            {
                if (!Visible)
                    return;

                // 切换焦点时前台句柄可能短暂为空，延后 250 毫秒再隐藏。
                var now = Stopwatch.GetTimestamp();
                var lostAt = _focusLostAt ?? now;
                _focusLostAt = lostAt;
                if (now - lostAt >= FocusLossDelayTicks)
                    Hide();
                return;
            }

            if (Visible && WindowState == FormWindowState.Normal && !_focusLostAt.HasValue)
                return;

            _focusLostAt = null;
            if (WindowState != FormWindowState.Normal)
                WindowState = FormWindowState.Normal;
            if (!Visible)
            {
                RestoreLocation(Location);
                Show();
            }

            SetWindowPos(Handle, TopmostWindow, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
        }

        private float Inset => Math.Min(ClientSize.Width / 2f, ClientSize.Height / 2f) * 0.12f;

        private int CompactHeight(int width, int requestedHeight)
            => Math.Max(MinimumSize.Height, Math.Min(requestedHeight, width / Columns));

        private IEnumerable<(ButtonId Button, RectangleF Bounds)> LayoutButtons()
        {
            var width = ClientSize.Width / (float)Columns;
            var inset = Inset;
            for (var column = 0; column < ButtonOrder.Length; column++)
            {
                var bounds = new RectangleF(column * width + inset, inset, width - inset * 2, ClientSize.Height - inset * 2);
                yield return (ButtonOrder[column], bounds);
            }
        }

        private ButtonId? ButtonAt(Point point)
        {
            foreach (var (button, bounds) in LayoutButtons())
                if (bounds.Contains(point))
                    return button;
            return null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (_folded)
            {
                var tab = new Rectangle(0, 0, ClientSize.Width / Columns, ClientSize.Height);
                TextRenderer.DrawText(e.Graphics, "»", WorkbenchTheme.SectionFont, tab, WorkbenchTheme.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            int left = ClientSize.Width * ButtonOrder.Length / Columns;
            var area = new Rectangle(left, 0, ClientSize.Width - left, ClientSize.Height);
            var hint = ActionHint();
            const TextFormatFlags align = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            bool twoLines = area.Height >= 34 && hint.Length > 0;
            int line = twoLines ? area.Height / 2 : area.Height;
            using (var font = new Font(WorkbenchTheme.BodyFont.FontFamily,
                Math.Max(9, Math.Min(area.Width / 6.4f, line * .72f)), GraphicsUnit.Pixel))
            {
                TextRenderer.DrawText(e.Graphics, twoLines || hint.Length == 0 || (_hover == null && !_paused) ? _status : hint, font,
                    new Rectangle(left, 0, area.Width, line), WorkbenchTheme.Text, align);
                if (twoLines)
                    TextRenderer.DrawText(e.Graphics, hint, font, new Rectangle(left, line, area.Width, line),
                        _paused ? WorkbenchTheme.Yellow : WorkbenchTheme.Accent, align);
            }
            foreach (var (button, bounds) in LayoutButtons())
            {
                var active = _enabled.Contains(button);
                var hover = active && _hover == button && !_dragging;
                var background = hover ? WorkbenchTheme.QuickControl.ButtonHover : WorkbenchTheme.QuickControl.Button;
                if ((hover && Capture && _pressed == button) || (button == ButtonId.Jobs && _jobSelection.Visible))
                    background = WorkbenchTheme.QuickControl.ButtonPressed;
                using (var shape = WorkbenchTheme.RoundedRect(bounds, Inset))
                using (var fill = new SolidBrush(background))
                    e.Graphics.FillPath(fill, shape);

                var side = Math.Min(bounds.Width, bounds.Height);
                var x = bounds.Left + bounds.Width / 2;
                var y = bounds.Top + bounds.Height / 2;
                var accent = _buttons[button].Accent;
                if (button == ButtonId.Jobs)
                {
                    if (_jobSelectionIcon != null)
                    {
                        var iconSize = side * 0.82f;
                        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        e.Graphics.DrawImage(_jobSelectionIcon, new RectangleF(x - iconSize / 2, y - iconSize / 2, iconSize, iconSize));
                    }
                    else
                    {
                        using (var font = new Font(WorkbenchTheme.SmallFont.FontFamily, side * 0.55f, GraphicsUnit.Pixel))
                            TextRenderer.DrawText(e.Graphics, "職", font, Rectangle.Round(bounds), accent,
                                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                    continue;
                }

                var size = side * 0.44f;
                using (var icon = new SolidBrush(active ? accent : WorkbenchTheme.QuickControl.DisabledAction(accent)))
                {
                    if (button == ButtonId.More)
                    {
                        for (int dot = -1; dot <= 1; dot++)
                            e.Graphics.FillEllipse(icon, x + dot * size * .45f - size * .11f, y - size * .11f, size * .22f, size * .22f);
                    }
                    else if (button == ButtonId.Start && _playing)
                    {
                        foreach (int sign in new[] { -1, 1 })
                            e.Graphics.FillRectangle(icon, x + size * (sign * .3f - .13f), y - size * .5f, size * .26f, size);
                    }
                    else if (button == ButtonId.Start)
                        e.Graphics.FillPolygon(icon, new[]
                        {
                            new PointF(x - size * 0.38f, y - size * 0.6f),
                            new PointF(x - size * 0.38f, y + size * 0.6f),
                            new PointF(x + size * 0.66f, y)
                        });
                    else if (button == ButtonId.Retry)
                        PaintRetryIcon(e.Graphics, icon, x, y, size);
                    else
                        using (var square = WorkbenchTheme.RoundedRect(new RectangleF(x - size / 2, y - size / 2, size, size), size * 0.12f))
                            e.Graphics.FillPath(icon, square);
                }
            }
        }

        private static void PaintRetryIcon(Graphics graphics, SolidBrush icon, float x, float y, float size)
        {
            var diameter = size * 0.86f;
            var tipX = x + size * 0.34f;
            using (var pen = new Pen(icon.Color, Math.Max(1.5f, size * 0.26f)) { StartCap = LineCap.Round })
                graphics.DrawArc(pen, tipX - diameter, y - diameter / 2, diameter, diameter, 82, 278);

            graphics.FillPolygon(icon, new[]
            {
                new PointF(tipX - size * 0.29f, y - size * 0.08f),
                new PointF(tipX + size * 0.29f, y - size * 0.08f),
                new PointF(tipX, y + size * 0.47f)
            });
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateOutline();
        }

        private void UpdateOutline()
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;
            using (var outline = WorkbenchTheme.RoundedRect(ClientRectangle, Inset * 1.7f))
            {
                var old = Region;
                var region = new Region(outline);
                if (_folded) region.Intersect(new Rectangle(0, 0, ClientSize.Width / Columns, ClientSize.Height));
                Region = region;
                old?.Dispose();
            }
            if (_jobSelection?.Visible == true)
                _jobSelection.PlaceNear(Bounds);
        }

        private AnchorStyles ResizeEdges(Point point)
        {
            var edges = AnchorStyles.None;
            if (point.X < Inset)
                edges |= AnchorStyles.Left;
            else if (point.X >= ClientSize.Width - Inset)
                edges |= AnchorStyles.Right;
            if (point.Y < Inset)
                edges |= AnchorStyles.Top;
            else if (point.Y >= ClientSize.Height - Inset)
                edges |= AnchorStyles.Bottom;
            return edges;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;
            _mouseOrigin = MousePosition;
            _originalBounds = Bounds;
            _resizeEdges = ResizeEdges(e.Location);
            _pressed = _folded ? null : ButtonAt(e.Location);
            _dragging = false;
            Capture = true;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Capture)
            {
                var delta = Size.Subtract((Size)MousePosition, (Size)_mouseOrigin);
                var threshold = SystemInformation.DragSize;
                if (Math.Abs(delta.Width) >= threshold.Width / 2 || Math.Abs(delta.Height) >= threshold.Height / 2)
                    _dragging = true;
                if (_dragging)
                {
                    if (_resizeEdges == AnchorStyles.None)
                        Location = _originalBounds.Location + delta;
                    else
                        ResizeWindow(delta);
                    Invalidate();
                }
                return;
            }

            var edges = ResizeEdges(e.Location);
            var horizontal = (edges & (AnchorStyles.Left | AnchorStyles.Right)) != 0;
            var vertical = (edges & (AnchorStyles.Top | AnchorStyles.Bottom)) != 0;
            Cursor = horizontal && vertical
                ? (edges == (AnchorStyles.Left | AnchorStyles.Top) || edges == (AnchorStyles.Right | AnchorStyles.Bottom)
                    ? Cursors.SizeNWSE : Cursors.SizeNESW)
                : horizontal ? Cursors.SizeWE : vertical ? Cursors.SizeNS :
                    ButtonAt(e.Location) is ButtonId id ? (_enabled.Contains(id) ? Cursors.Hand : Cursors.Default) : Cursors.SizeAll;
            var hover = ButtonAt(e.Location);
            if (_hover != hover)
            {
                _hover = hover;
                Invalidate();
            }
        }

        private void ResizeWindow(Size delta)
        {
            var left = (_resizeEdges & AnchorStyles.Left) != 0;
            var top = (_resizeEdges & AnchorStyles.Top) != 0;
            var width = _originalBounds.Width + (left ? -delta.Width : (_resizeEdges & AnchorStyles.Right) != 0 ? delta.Width : 0);
            var height = _originalBounds.Height + (top ? -delta.Height : (_resizeEdges & AnchorStyles.Bottom) != 0 ? delta.Height : 0);
            width = Math.Max(MinimumSize.Width, Math.Min(MaximumSize.Width, width));
            height = CompactHeight(width, Math.Min(MaximumSize.Height, height));
            Bounds = new Rectangle(left ? _originalBounds.Right - width : _originalBounds.Left,
                top ? _originalBounds.Bottom - height : _originalBounds.Top, width, height);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !Capture)
                return;
            // 松开前保存点击结果；拖动越过阈值后，即使移回原处也不执行按钮。
            var button = !_dragging && _resizeEdges == AnchorStyles.None && _pressed == ButtonAt(e.Location) ? _pressed : null;
            Capture = false;
            RestoreLocation(Location);
            if (Location != _originalBounds.Location)
                LocationCommitted?.Invoke(Location);
            if (button is ButtonId clicked && _enabled.Contains(clicked))
            {
                _buttons[clicked].Execute();
                Invalidate();
            }
        }

        internal void RestoreLocation(Point location)
        {
            Location = location;
            // 显示器数量或分辨率改变后，把保存的位置限制在当前可用屏幕内。
            var area = Screen.FromRectangle(Bounds).WorkingArea;
            Location = new Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)),
                Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)));
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
            {
                _pressed = null;
                _dragging = false;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = null;
            Invalidate();
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            UpdateScreenLimits();
            if (_jobSelection?.Visible == true)
                _jobSelection.PlaceNear(Bounds);
        }

        private void UpdateScreenLimits()
        {
            if (_updatingLimits)
                return;
            _updatingLimits = true;
            try
            {
                var screen = Screen.FromRectangle(Bounds);
                var minWidth = screen.Bounds.Width * Columns / 72;
                MaximumSize = new Size(screen.Bounds.Width * Columns / 30, screen.Bounds.Height / 20);
                MinimumSize = new Size(minWidth, Math.Min(screen.Bounds.Height / 40, minWidth / Columns));
                Height = CompactHeight(Width, Height);
            }
            finally
            {
                _updatingLimits = false;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 只能由退出副本、关闭配置或卸载插件释放，不能在练习中单独关闭。
            if (e.CloseReason == CloseReason.UserClosing)
                e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _menu.Dispose();
                _visibilityTimer?.Dispose();
                _jobSelection?.Dispose();
                _jobSelectionIcon?.Dispose();
            }
            base.Dispose(disposing);
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    }
}
