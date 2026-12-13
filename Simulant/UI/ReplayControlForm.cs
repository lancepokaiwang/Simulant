using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>時間軸上的一個標記（紀錄的失敗、陣亡，或重播的差異）。</summary>
    internal sealed class ReplayMarker
    {
        internal double T;
        internal string Text;
        internal Color Color;
        /// <summary>重播的差異（畫在時間軸上方）；false 是紀錄的事件（畫在下方）。</summary>
        internal bool Replay;
    }

    /// <summary>段落選單的一項；Segment 為 null 表示從頭。</summary>
    internal sealed class ReplaySegmentChoice
    {
        internal ReplaySegment Segment;
        internal string Label;
        public override string ToString() => Label;
    }

    /// <summary>浮動視窗不會變的資訊：由紀錄算好後交給視窗（繁中服分支新增）。</summary>
    internal sealed class ReplayControlModel
    {
        internal string Title;
        /// <summary>第一項是「從頭」，其餘是可以單獨開始的段落，依時間排序。</summary>
        internal IReadOnlyList<ReplaySegmentChoice> Choices;
        internal IReadOnlyList<ReplayMarker> RecordedMarkers;
        /// <summary>紀錄的結尾（END 或最後一筆軌跡）。</summary>
        internal double RecordedEnd;

        internal string LabelOf(ReplaySegment segment)
            => Choices.FirstOrDefault(choice => SameSegment(choice.Segment, segment))?.Label ?? "從頭";

        /// <summary>目前起點之後的下一個可以開始的段落；沒有時為 null。</summary>
        internal ReplaySegmentChoice Next(ReplaySegment current)
        {
            var from = current?.RecordedOrigin ?? double.NegativeInfinity;
            return Choices.Where(choice => choice.Segment != null && choice.Segment.RecordedOrigin > from + 0.01)
                .OrderBy(choice => choice.Segment.RecordedOrigin).FirstOrDefault();
        }

        internal (double Start, double End) Range(ReplaySegment start)
        {
            if (start == null)
                return (0, Math.Max(1, RecordedEnd));
            var end = start.RecordedEnd < RecordedEnd ? start.RecordedEnd : RecordedEnd;
            return (start.RecordedOrigin, Math.Max(start.RecordedOrigin + 1, end));
        }

        internal static bool SameSegment(ReplaySegment a, ReplaySegment b)
            => a == null ? b == null : b != null && a.Key == b.Key && a.Occurrence == b.Occurrence;
    }

    /// <summary>浮動視窗每次更新時讀到的重播狀態（繁中服分支新增）。</summary>
    internal sealed class ReplayViewState
    {
        internal static readonly ReplayViewState Idle = new ReplayViewState();

        internal bool Running;
        internal bool Paused;
        /// <summary>從段落開始時，段落的零點已經對上紀錄。</summary>
        internal bool Aligned = true;
        internal double Now;
        internal ReplaySegment Start;
        internal IReadOnlyList<ReplayDiff> Diffs = new ReplayDiff[0];
    }

    /// <summary>
    /// 重播的浮動控制視窗（繁中服分支新增）：和快捷控制同樣是無邊框、置頂、顯示時不搶焦點、可拖動、拖邊緣調整大小、在自己的 STA 執行緒。
    /// 段落選單、「從這段開始」、時間軸（目前範圍、紀錄的失敗與陣亡、重播的差異；滑鼠停留顯示內容）、播放、暫停、停止。
    /// 點時間軸左右兩端的段落名稱可以從那一段重新開始；關閉視窗等於停止。
    /// 段落選單不吃滾輪（游標停在上面縮放鏡頭會改掉選項），每次開始後自動選到正在播的段落。
    /// </summary>
    internal sealed class ReplayControlForm : FormEx
    {
        private const int MaxLabelWidth = 120;
        private const int MarkerHitRadius = 5;
        /// <summary>視窗邊緣這麼寬的範圍可以拖動調整大小（等於視窗的內距）。</summary>
        private const int Grip = 6;

        private readonly ReplayControlModel _model;
        private readonly Func<ReplayViewState> _poll;
        private readonly Action<ReplaySegment> _startFrom;
        private readonly Action _play;
        private readonly Action _pause;
        private readonly Action _stop;
        private readonly Timer _timer;
        private readonly Label _lblTitle;
        private readonly Label _lblTime;
        private readonly Panel _timeline;
        private readonly ButtonEx _btnPlay;
        private readonly ButtonEx _btnPause;
        private readonly ButtonEx _btnStop;
        private readonly ComboBoxEx _cbxSegment;
        private readonly ButtonEx _btnFrom;
        private readonly ToolTip _toolTip = new ToolTip { InitialDelay = 150, ReshowDelay = 50 };
        private ReplayViewState _state = ReplayViewState.Idle;
        private string _shownTip;
        private ReplaySegment _syncedStart;
        private bool _startSynced;

        internal ReplayControlForm(ReplayControlModel model, Func<ReplayViewState> poll, Action<ReplaySegment> startFrom,
            Action play, Action pause, Action stop)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _poll = poll ?? throw new ArgumentNullException(nameof(poll));
            _startFrom = startFrom;
            _play = play;
            _pause = pause;
            _stop = stop;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = WorkbenchTheme.QuickControl.Background;
            Opacity = 0.93;
            AccessibleName = "重播控制";
            Padding = new Padding(Grip + 2, Grip, Grip + 2, Grip);
            MinimumSize = new Size(480, 96);
            Size = new Size(700, 102);
            var area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Left + (area.Width - Width) / 2, area.Bottom - Height - 40);

            _lblTitle = new Label
            {
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                ForeColor = WorkbenchTheme.Text,
                Font = WorkbenchTheme.SmallFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "重播：" + model.Title
            };
            _lblTitle.MouseDown += DragWindow;
            var btnClose = new ButtonEx { Text = "✕", Dock = DockStyle.Right, Width = 26, Tone = ButtonTone.Danger, TabStop = false };
            btnClose.Click += (sender, e) => Close();
            _toolTip.SetToolTip(btnClose, "關閉＝停止重播");
            var header = new Panel { Dock = DockStyle.Top, Height = 22 };
            header.Controls.Add(_lblTitle);
            header.Controls.Add(btnClose);
            header.MouseDown += DragWindow;

            _timeline = new DoubleBufferedPanel { Dock = DockStyle.Fill, Cursor = Cursors.Default };
            _timeline.Paint += PaintTimeline;
            _timeline.MouseMove += TimelineMouseMove;
            _timeline.MouseLeave += (sender, e) => HideTip();
            _timeline.MouseClick += TimelineClick;

            _lblTime = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                ForeColor = WorkbenchTheme.Muted,
                Font = WorkbenchTheme.SmallFont,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Margin = new Padding(0, 0, 4, 0)
            };
            _lblTime.MouseDown += DragWindow;
            _toolTip.SetToolTip(_lblTime, "目前時間／這一段的長度。已經結束時，按「播放」從同一個起點重新開始。");
            _btnPlay = MakeButton("播放", ButtonTone.Start, (sender, e) => _play?.Invoke());
            _btnPause = MakeButton("暫停", ButtonTone.Repeat, (sender, e) => _pause?.Invoke());
            _btnStop = MakeButton("停止", ButtonTone.Danger, (sender, e) => _stop?.Invoke());
            _toolTip.SetToolTip(_btnPlay, "暫停中：繼續。已經結束：從同一個起點重新開始。");
            _cbxSegment = new ComboBoxEx
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                IgnoreWheelWhenClosed = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(8, 0, 4, 0),
                Font = WorkbenchTheme.SmallFont,
                IntegralHeight = false,
                MaxDropDownItems = 16,
                AccessibleName = "重播起點段落"
            };
            _cbxSegment.Items.AddRange(model.Choices.Cast<object>().ToArray());
            if (_cbxSegment.Items.Count > 0)
                _cbxSegment.SelectedIndex = 0;
            // 選單比較窄時，展開的清單仍然顯示完整的段落名稱。
            _cbxSegment.DropDownWidth = Math.Max(160, model.Choices
                .Select(choice => TextRenderer.MeasureText(choice.Label ?? string.Empty, WorkbenchTheme.SmallFont).Width + 28)
                .DefaultIfEmpty(0).Max());
            _toolTip.SetToolTip(_cbxSegment, "選一個段落，再按「從這段開始」。每次開始後會自動選到正在播的段落。");
            _btnFrom = MakeButton("從這段開始", ButtonTone.Primary,
                (sender, e) => _startFrom?.Invoke((_cbxSegment.SelectedItem as ReplaySegmentChoice)?.Segment));
            _btnFrom.Margin = Padding.Empty;
            _toolTip.SetToolTip(_btnFrom, "用同一個重播檔，從選的段落重新開始（段落之前的位置、血量、狀態照紀錄還原）。");

            var controls = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                ColumnCount = 6,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86F));
            controls.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            controls.MouseDown += DragWindow;
            controls.Controls.Add(_lblTime, 0, 0);
            controls.Controls.Add(_btnPlay, 1, 0);
            controls.Controls.Add(_btnPause, 2, 0);
            controls.Controls.Add(_btnStop, 3, 0);
            controls.Controls.Add(_cbxSegment, 4, 0);
            controls.Controls.Add(_btnFrom, 5, 0);

            Controls.Add(_timeline);
            Controls.Add(controls);
            Controls.Add(header);

            _timer = new Timer { Interval = 200 };
            _timer.Tick += (sender, e) => ApplyState(_poll());
            _timer.Start();
            ApplyState(_poll());
        }

        protected override bool ShowWithoutActivation => true;

        // 按鈕高 28（列高 30，上下各留 1）。
        private ButtonEx MakeButton(string text, ButtonTone tone, EventHandler click)
        {
            var button = new ButtonEx { Text = text, Tone = tone, Dock = DockStyle.Fill, Margin = new Padding(0, 1, 4, 1), Font = WorkbenchTheme.SmallFont };
            button.Click += click;
            return button;
        }

        private void ApplyState(ReplayViewState state)
        {
            _state = state ?? ReplayViewState.Idle;
            SyncSegmentChoice();
            var (start, end) = _model.Range(_state.Start);
            _lblTime.Text = !_state.Running ? "已結束"
                : !_state.Aligned ? "等待段落開始…"
                : string.Format(CultureInfo.InvariantCulture, "{0} / {1}{2}",
                    ReplaySummary.LengthText(Math.Max(0, _state.Now - start)), ReplaySummary.LengthText(end - start),
                    _state.Paused ? "（暫停）" : string.Empty);
            _btnPlay.Enabled = !_state.Running || _state.Paused;
            _btnPause.Enabled = _state.Running && !_state.Paused;
            _btnStop.Enabled = _state.Running;
            _timeline.Invalidate();
        }

        /// <summary>
        /// 起點換了（剛從某個段落開始）就把選單選到那一段：選單顯示的永遠是正在播的段落，
        /// 直到使用者自己選別的。清單展開中不動，免得打斷選擇。
        /// </summary>
        private void SyncSegmentChoice()
        {
            if (_startSynced && ReplayControlModel.SameSegment(_syncedStart, _state.Start))
                return;
            if (_cbxSegment.DroppedDown)
                return;

            var match = _model.Choices.FirstOrDefault(choice => ReplayControlModel.SameSegment(choice.Segment, _state.Start));
            if (match != null)
                _cbxSegment.SelectedItem = match;
            _syncedStart = _state.Start;
            _startSynced = true;
        }

        // ── 時間軸 ──

        private int LabelWidth => Math.Min(MaxLabelWidth, Math.Max(70, _timeline.ClientSize.Width / 5));

        private Rectangle BarBounds
        {
            get
            {
                var client = _timeline.ClientRectangle;
                return new Rectangle(client.Left + LabelWidth, client.Top + client.Height / 2 - 4, Math.Max(10, client.Width - LabelWidth * 2), 8);
            }
        }

        private Rectangle LeftLabelBounds => new Rectangle(0, 0, LabelWidth - 6, _timeline.ClientSize.Height);
        private Rectangle RightLabelBounds => new Rectangle(_timeline.ClientSize.Width - LabelWidth + 6, 0, LabelWidth - 6, _timeline.ClientSize.Height);

        private float X(double t)
        {
            var (start, end) = _model.Range(_state.Start);
            var bar = BarBounds;
            var fraction = Math.Max(0, Math.Min(1, (t - start) / (end - start)));
            return bar.Left + (float)(fraction * bar.Width);
        }

        private IEnumerable<ReplayMarker> Markers()
        {
            var (start, end) = _model.Range(_state.Start);
            foreach (var marker in _model.RecordedMarkers)
                if (marker.T >= start && marker.T <= end)
                    yield return marker;
            foreach (var diff in _state.Diffs)
                if (diff.T >= start - 1 && diff.T <= end + 1)
                    yield return new ReplayMarker { T = diff.T, Text = "重播差異：" + diff.Text, Color = WorkbenchTheme.Yellow, Replay = true };
        }

        private void PaintTimeline(object sender, PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bar = BarBounds;

            using (var track = WorkbenchTheme.RoundedRect(bar, 4))
            using (var fill = new SolidBrush(WorkbenchTheme.Field))
                graphics.FillPath(fill, track);

            if (_state.Running && _state.Aligned)
            {
                var now = X(_state.Now);
                if (now > bar.Left + 1)
                    using (var progress = WorkbenchTheme.RoundedRect(new RectangleF(bar.Left, bar.Top, now - bar.Left, bar.Height), 4))
                    using (var fill = new SolidBrush(WorkbenchTheme.Accent))
                        graphics.FillPath(fill, progress);
                using (var pen = new Pen(WorkbenchTheme.Text, 2))
                    graphics.DrawLine(pen, now, bar.Top - 6, now, bar.Bottom + 6);
            }

            foreach (var marker in Markers())
            {
                var x = X(marker.T);
                using (var brush = new SolidBrush(marker.Color))
                {
                    // 紀錄的標記畫在下方，重播的差異畫在上方。
                    if (marker.Replay)
                        graphics.FillPolygon(brush, new[] { new PointF(x - 4, bar.Top - 9), new PointF(x + 4, bar.Top - 9), new PointF(x, bar.Top - 2) });
                    else
                        graphics.FillPolygon(brush, new[] { new PointF(x - 4, bar.Bottom + 9), new PointF(x + 4, bar.Bottom + 9), new PointF(x, bar.Bottom + 2) });
                }
            }

            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(graphics, "↻ " + _model.LabelOf(_state.Start), WorkbenchTheme.SmallFont, LeftLabelBounds,
                WorkbenchTheme.Mint, flags | TextFormatFlags.Left);
            var next = _model.Next(_state.Start);
            if (next != null)
                TextRenderer.DrawText(graphics, next.Label + " ▶", WorkbenchTheme.SmallFont, RightLabelBounds,
                    WorkbenchTheme.Mint, flags | TextFormatFlags.Right);
        }

        private void TimelineMouseMove(object sender, MouseEventArgs e)
        {
            if (LeftLabelBounds.Contains(e.Location))
            {
                _timeline.Cursor = Cursors.Hand;
                ShowTip("從「" + _model.LabelOf(_state.Start) + "」重新開始", e.Location);
                return;
            }

            var next = _model.Next(_state.Start);
            if (next != null && RightLabelBounds.Contains(e.Location))
            {
                _timeline.Cursor = Cursors.Hand;
                ShowTip("從下一段「" + next.Label + "」開始", e.Location);
                return;
            }

            _timeline.Cursor = Cursors.Default;
            var hits = Markers().Where(marker => Math.Abs(X(marker.T) - e.X) <= MarkerHitRadius)
                .Select(marker => string.Format(CultureInfo.InvariantCulture, "{0}　{1}", ReplaySummary.LengthText(marker.T), marker.Text))
                .Take(6)
                .ToArray();
            if (hits.Length == 0)
                HideTip();
            else
                ShowTip(string.Join("\n", hits), e.Location);
        }

        private void TimelineClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            if (LeftLabelBounds.Contains(e.Location))
                _startFrom?.Invoke(_state.Start);
            else if (RightLabelBounds.Contains(e.Location) && _model.Next(_state.Start) is ReplaySegmentChoice next)
                _startFrom?.Invoke(next.Segment);
        }

        private void ShowTip(string text, Point location)
        {
            if (_shownTip == text)
                return;
            _shownTip = text;
            _toolTip.Show(text, _timeline, location.X + 12, location.Y + 16);
        }

        private void HideTip()
        {
            if (_shownTip == null)
                return;
            _shownTip = null;
            _toolTip.Hide(_timeline);
        }

        // ── 視窗 ──

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            ReleaseCapture();
            SendMessage(Handle, WmNcLeftButtonDown, (IntPtr)HtCaption, IntPtr.Zero);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            DragWindow(this, e);
        }

        // 無邊框視窗：游標在邊緣（內距）時回報成邊框，交給 Windows 處理拖動調整大小。
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WmNcHitTest || m.Result.ToInt64() != HtClient)
                return;

            var position = m.LParam.ToInt64();
            var point = PointToClient(new Point((short)(position & 0xFFFF), (short)((position >> 16) & 0xFFFF)));
            var left = point.X < Grip;
            var right = point.X >= ClientSize.Width - Grip;
            var top = point.Y < Grip;
            var bottom = point.Y >= ClientSize.Height - Grip;
            var hit = top ? (left ? HtTopLeft : right ? HtTopRight : HtTop)
                : bottom ? (left ? HtBottomLeft : right ? HtBottomRight : HtBottom)
                : left ? HtLeft : right ? HtRight : HtClient;
            if (hit != HtClient)
                m.Result = (IntPtr)hit;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(WorkbenchTheme.Stroke))
                e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 使用者關閉視窗等於停止重播。外掛自己關閉時（Form.Close 也是 UserClosing），
            // 擁有者先斷開 ReplayWindowLink，這裡的停止就不會生效。
            if (e.CloseReason == CloseReason.UserClosing)
                _stop?.Invoke();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Dispose();
                _toolTip?.Dispose();
            }
            base.Dispose(disposing);
        }

        private const int WmNcLeftButtonDown = 0xA1;
        private const int WmNcHitTest = 0x84;
        private const int HtCaption = 0x2;
        private const int HtClient = 1, HtLeft = 10, HtRight = 11, HtTop = 12, HtTopLeft = 13, HtTopRight = 14,
            HtBottom = 15, HtBottomLeft = 16, HtBottomRight = 17;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        private sealed class DoubleBufferedPanel : Panel
        {
            internal DoubleBufferedPanel()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.ResizeRedraw, true);
            }
        }
    }
}
