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
        internal bool Replay, Skill;
        internal string Picture;
        internal int DeathSlot = -1;
        public override string ToString() => ReplaySummary.LengthText(T) + "   " + (Picture == null ? "" : "〔截圖〕") + Text;
    }

    /// <summary>
    /// 起點選單的一項（繁中服分支，重播跳轉）：段落或段落裡的小機制；小機制縮排。Chapter 為 null 時是「讀取中」之類的提示。
    /// </summary>
    internal sealed class ReplayChapterItem
    {
        /// <summary>小機制前面的縮排：四個全形空白。</summary>
        internal const string Indent = "　　　　";

        internal ReplayChapter Chapter;
        internal string Text;

        internal static ReplayChapterItem Of(ReplayChapter chapter)
            => new ReplayChapterItem { Chapter = chapter, Text = (chapter.Depth >= 1 ? Indent : string.Empty) + chapter.Label };

        internal static ReplayChapterItem Hint(string text) => new ReplayChapterItem { Text = text };

        public override string ToString() => Text;
    }

    /// <summary>浮動視窗不會變的資訊：由紀錄算好後交給視窗（繁中服分支新增）。</summary>
    internal sealed class ReplayControlModel
    {
        internal string Title;
        internal SimReplayRecord Record;
        internal ReplayTrack Track;
        /// <summary>紀錄裡的段落（給 ReplaySeek.PlanFor 選起點）。</summary>
        internal IReadOnlyList<ReplaySegment> Segments;
        /// <summary>起點選單：第一項是「從頭」，其餘是段落與段落裡的小機制，依時間排序。</summary>
        internal IReadOnlyList<ReplayChapter> Chapters;
        /// <summary>進度條上的段落分界：最上層之下第一層段落的零點與名稱。</summary>
        internal IReadOnlyList<(double T, string Label)> Boundaries;
        internal IReadOnlyList<ReplayMarker> RecordedMarkers;
        /// <summary>紀錄的結尾（END 或最後一筆軌跡）。</summary>
        internal double RecordedEnd;

        /// <summary>這個段落在選單上的名稱；null 為「從頭」。</summary>
        internal string LabelOf(ReplaySegment segment)
            => segment == null ? "從頭"
                : Chapters?.FirstOrDefault(chapter => !chapter.IsMechanic && SameSegment(chapter.Segment, segment))?.Label ?? segment.Key;

        /// <summary>時間 t（紀錄時間）所在的選單項目：目標點不晚於 t 的最後一項。</summary>
        internal ReplayChapter ChapterAt(double t)
        {
            ReplayChapter found = null;
            foreach (var chapter in Chapters ?? new ReplayChapter[0])
                if (chapter.Target <= t + 0.01 && (found == null || chapter.Target >= found.Target))
                    found = chapter;
            return found;
        }

        internal static bool SameSegment(ReplaySegment a, ReplaySegment b)
            => a == null ? b == null : b != null && a.Key == b.Key && a.Occurrence == b.Occurrence;
    }

    /// <summary>浮動視窗每次更新時讀到的重播狀態（繁中服分支新增）。</summary>
    internal sealed class ReplayViewState
    {
        internal static readonly ReplayViewState Idle = new ReplayViewState();

        internal bool Loading;
        internal bool Running;
        internal bool Paused;
        /// <summary>從段落開始時，段落的零點已經對上紀錄。</summary>
        internal bool Aligned = true;
        internal double Now;
        /// <summary>使用者選的點（紀錄時間）；沒有在播時進度條的游標停在這裡。</summary>
        internal double Target;
        /// <summary>播到這裡自動暫停（紀錄時間）；null 表示不暫停。</summary>
        internal double? PauseAt;
        /// <summary>自動暫停的目標名稱（選單的小機制或段落）；拖曳時為 null。</summary>
        internal string TargetLabel;
        internal IReadOnlyList<ReplayDiff> Diffs = new ReplayDiff[0];
    }

    /// <summary>
    /// 重播的浮動控制視窗（繁中服分支新增）：和快捷控制同樣是無邊框、置頂、顯示時不搶焦點、可拖動、拖邊緣調整大小、在自己的 STA 執行緒。
    /// 時間軸是整份紀錄（段落分界、紀錄的失敗與陣亡、重播的差異；滑鼠停留顯示內容），點或拖曳跳到那個時間；
    /// 起點選單分段落與段落裡的小機制兩層，選了就跳過去；播放、暫停、停止。關閉視窗等於停止。
    /// 選單不吃滾輪（游標停在上面縮放鏡頭會改掉選項），播放時跟著目前的位置換選項。
    /// </summary>
    internal sealed partial class ReplayControlForm : FormEx
    {
        private const int MarkerHitRadius = 5;
        /// <summary>視窗邊緣這麼寬的範圍可以拖動調整大小（等於視窗的內距）。</summary>
        private const int Grip = 6;
        /// <summary>進度條左右留的空白（像素）。</summary>
        private const int BarMargin = 8;

        private readonly ReplayControlModel _model;
        private readonly Func<ReplayViewState> _poll;
        private readonly Action<double, double, string, bool> _seek;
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
        private readonly ComboBoxEx _cbxChapter;
        private readonly ToolTip _toolTip = new ToolTip { InitialDelay = 150, ReshowDelay = 50 };
        private ReplayViewState _state = ReplayViewState.Idle;
        private string _shownTip;
        private ReplayChapter _syncedChapter;
        /// <summary>拖曳中游標所在的紀錄時間；沒有拖曳時為 null。</summary>
        private double? _dragT;

        /// <param name="seek">跳到某個時間：目標點（紀錄時間）、起點至少要包含目標點前幾秒、目標名稱（拖曳時為 null）。</param>
        internal ReplayControlForm(ReplayControlModel model, Func<ReplayViewState> poll, Action<double, double, string, bool> seek,
            Action play, Action pause, Action<double> setRate, Action stop)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _poll = poll ?? throw new ArgumentNullException(nameof(poll));
            _seek = seek;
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
            MinimumSize = new Size(770, 148);
            Size = new Size(910, 158);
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

            _timeline = new DoubleBufferedPanel { Dock = DockStyle.Fill, Cursor = Cursors.Hand };
            _timeline.Paint += PaintTimeline;
            _timeline.MouseDown += TimelineMouseDown;
            _timeline.MouseMove += TimelineMouseMove;
            _timeline.MouseUp += TimelineMouseUp;
            _timeline.MouseCaptureChanged += (sender, e) =>
            {
                // 拖曳中、左鍵還按著卻失去滑鼠（例如切換視窗）：不跳轉。放開左鍵時的正常釋放由 MouseUp 處理。
                if (_dragT.HasValue && !_timeline.Capture && (Control.MouseButtons & MouseButtons.Left) != 0)
                {
                    _dragT = null;
                    _timeline.Invalidate();
                }
            };
            _timeline.MouseLeave += (sender, e) => HideTip();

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
            _toolTip.SetToolTip(_lblTime, "目前時間／紀錄的長度。");
            _btnPlay = MakeButton("播放", ButtonTone.Start, (sender, e) => _play?.Invoke());
            _btnPause = MakeButton("暫停", ButtonTone.Repeat, (sender, e) => _pause?.Invoke());
            _btnStop = MakeButton("停止", ButtonTone.Danger, (sender, e) => { EndPreview(); _stop?.Invoke(); });
            _toolTip.SetToolTip(_btnPlay, "暫停中：繼續。沒有在播：從進度條的游標開始。");
            _cbxChapter = new ComboBoxEx
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                IgnoreWheelWhenClosed = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(8, 0, 0, 0),
                Font = WorkbenchTheme.SmallFont,
                IntegralHeight = false,
                MaxDropDownItems = 20,
                AccessibleName = "重播起點"
            };
            var items = (model.Chapters ?? new ReplayChapter[0]).Select(ReplayChapterItem.Of).ToArray();
            _cbxChapter.Items.AddRange(items.Cast<object>().ToArray());
            if (_cbxChapter.Items.Count > 0)
                _cbxChapter.SelectedIndex = 0;
            // 選單比較窄時，展開的清單仍然顯示完整的名稱。
            _cbxChapter.DropDownWidth = Math.Max(180, items
                .Select(item => TextRenderer.MeasureText(item.Text ?? string.Empty, WorkbenchTheme.SmallFont).Width + 28)
                .DefaultIfEmpty(0).Max());
            // 只有使用者自己選的才跳轉；程式跟著播放位置換選項時不會觸發這個事件。
            _cbxChapter.SelectionChangeCommitted += (sender, e) =>
            {
                if (!(_cbxChapter.SelectedItem is ReplayChapterItem item) || item.Chapter == null)
                    return;
                var chapter = item.Chapter;
                EndPreview();
                _syncedChapter = chapter;
                _seek?.Invoke(chapter.Target, chapter.IsMechanic ? ReplaySeek.ChapterPauseLead : 0, chapter.Name, false);
            };
            _toolTip.SetToolTip(_cbxChapter, "選一個段落或小機制，進度條的游標會跳過去；沒有在播時按「播放」開始，播放中會直接從那裡重新開始。" +
                "從包含那一點的段落開頭開始，一路播下去。");

            var controls = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                ColumnCount = 5,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54F));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            controls.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            controls.MouseDown += DragWindow;
            controls.Controls.Add(_lblTime, 0, 0);
            controls.Controls.Add(_btnPlay, 1, 0);
            controls.Controls.Add(_btnPause, 2, 0);
            controls.Controls.Add(_btnStop, 3, 0);
            controls.Controls.Add(_cbxChapter, 4, 0);

            Controls.Add(_timeline);
            Controls.Add(controls);
            Controls.Add(header);
            Controls.Add(BuildReviewControls(setRate));
            Controls.Add(_map);

            _timer = new Timer { Interval = 200 };
            // 原生清單另有視窗。只暫緩自動選章，不讓播放更新依賴 DropDownClosed。
            foreach (var box in new[] { _cbxChapter, _rates, _roles, _events })
                ProtectList(box);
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

        private double End => Math.Max(1, _model.RecordedEnd);

        /// <summary>播放中且已經對上紀錄時是目前時間；其他時候是記下的目標點。</summary>
        private double CursorT => _dragT ?? (_state.Running && _state.Aligned ? _state.Now : _state.Target);

        private void ApplyState(ReplayViewState state)
        {
            _state = state ?? ReplayViewState.Idle;
            // 切換視窗或清單搶走滑鼠時可能收不到 MouseUp，不能繼續固定在拖曳位置。
            if (_dragT.HasValue && !_timeline.Capture)
            {
                _dragT = null;
                HideTip();
            }
            UpdateReview();
            SyncChapter();
            var end = ReplaySummary.LengthText(End);
            string text;
            if (_state.Loading)
                text = "正在載入重播…";
            else if (!_state.Running)
                text = string.Format(CultureInfo.InvariantCulture, "{0} / {1}（未播放）", ReplaySummary.LengthText(_state.Target), end);
            else if (!_state.Aligned)
                text = "等待段落開始…";
            else
            {
                text = string.Format(CultureInfo.InvariantCulture, "{0} / {1}{2}", ReplaySummary.LengthText(Math.Max(0, _state.Now)), end,
                    _state.Paused ? "（暫停）" : string.Empty);
                if (_state.Now < _state.Target && !_state.Paused)
                    text += "（前往 " + (_state.TargetLabel ?? ReplaySummary.LengthText(_state.Target)) + "…）";
            }
            _lblTime.Text = text;
            _btnPlay.Text = _state.Loading ? "載入中" : _state.Paused ? "繼續" : "播放";
            _btnPlay.Enabled = !_state.Loading && (!_state.Running || _state.Paused);
            _btnPause.Enabled = _state.Running && !_state.Paused;
            _btnStop.Enabled = _state.Running;
            _timeline.Invalidate();
        }

        /// <summary>選單跟著目前的位置（播放中）或目標點（沒有在播）換項目。清單展開中不動，免得打斷選擇。</summary>
        private void SyncChapter()
        {
            if (_state.Loading || _dragT.HasValue || _cbxChapter.DroppedDown ||
                _rates.DroppedDown || _roles.DroppedDown || _events.DroppedDown)
                return;
            var chapter = _model.ChapterAt(CursorT);
            if (chapter == null || ReferenceEquals(chapter, _syncedChapter))
                return;
            // 使用者剛選的小機制在目標點之前開始播放：選單停在使用者選的那一項，到了才跟著換。
            if (_syncedChapter != null && _syncedChapter.Target > CursorT && _state.Running)
                return;
            _syncedChapter = chapter;
            foreach (var item in _cbxChapter.Items)
                if (item is ReplayChapterItem entry && ReferenceEquals(entry.Chapter, chapter))
                {
                    _cbxChapter.SelectedItem = entry;
                    break;
                }
        }

        // ── 時間軸 ──

        private Rectangle BarBounds
        {
            get
            {
                var client = _timeline.ClientRectangle;
                return new Rectangle(client.Left + BarMargin, client.Top + client.Height / 2 - 2, Math.Max(10, client.Width - BarMargin * 2), 8);
            }
        }

        private float X(double t)
        {
            var bar = BarBounds;
            return ReplayTimelineGeometry.XAt(t, bar.Left, bar.Width, End);
        }

        private double TimeAt(int x)
        {
            var bar = BarBounds;
            return ReplayTimelineGeometry.TimeAt(x, bar.Left, bar.Width, End);
        }

        private IEnumerable<ReplayMarker> Markers()
        {
            foreach (var marker in _model.RecordedMarkers)
                yield return marker;
            foreach (var diff in _state.Diffs)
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

            // 段落分界：細線，名稱寫在進度條上方，放不下就省略。
            var boundaries = _model.Boundaries ?? new (double T, string Label)[0];
            for (var i = 0; i < boundaries.Count; i++)
            {
                var x = X(boundaries[i].T);
                using (var pen = new Pen(WorkbenchTheme.Stroke, 1))
                    graphics.DrawLine(pen, x, bar.Top - 3, x, bar.Bottom + 3);
                var right = i + 1 < boundaries.Count ? X(boundaries[i + 1].T) : bar.Right;
                var room = (int)(right - x) - 4;
                var label = boundaries[i].Label ?? string.Empty;
                if (room > 24 && label.Length > 0)
                    TextRenderer.DrawText(graphics, label, WorkbenchTheme.SmallFont,
                        new Rectangle((int)x + 2, 0, room, Math.Max(10, bar.Top - 10)), WorkbenchTheme.Muted,
                        TextFormatFlags.Bottom | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }

            var cursor = X(CursorT);
            if (_state.Running && _state.Aligned && !_dragT.HasValue && cursor > bar.Left + 1)
                using (var progress = WorkbenchTheme.RoundedRect(new RectangleF(bar.Left, bar.Top, cursor - bar.Left, bar.Height), 4))
                using (var fill = new SolidBrush(WorkbenchTheme.Accent))
                    graphics.FillPath(fill, progress);

            // 自動暫停的目標點。
            if (_state.Running && _state.PauseAt.HasValue && _state.Now < _state.PauseAt.Value)
                using (var brush = new SolidBrush(WorkbenchTheme.Mint))
                {
                    var target = X(_state.PauseAt.Value);
                    graphics.FillPolygon(brush, new[] { new PointF(target - 3, bar.Top - 1), new PointF(target + 3, bar.Top - 1), new PointF(target, bar.Top + 4) });
                }

            foreach (var marker in Markers().OrderByDescending(item => item.Skill))
            {
                var x = X(marker.T);
                using (var brush = new SolidBrush(marker.Color))
                {
                    // 紀錄的標記畫在下方，重播的差異畫在上方。
                    if (marker.Skill)
                        graphics.FillEllipse(brush, x - 2.5f, bar.Bottom + 3, 5, 5);
                    else if (marker.Replay)
                        graphics.FillPolygon(brush, new[] { new PointF(x - 4, bar.Top - 9), new PointF(x + 4, bar.Top - 9), new PointF(x, bar.Top - 2) });
                    else
                        graphics.FillPolygon(brush, new[] { new PointF(x - 4, bar.Bottom + 9), new PointF(x + 4, bar.Bottom + 9), new PointF(x, bar.Bottom + 2) });
                }
            }

            using (var pen = new Pen(_dragT.HasValue ? WorkbenchTheme.Mint : WorkbenchTheme.Text, 2))
                graphics.DrawLine(pen, cursor, bar.Top - 6, cursor, bar.Bottom + 6);
        }

        private void TimelineMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            _dragT = TimeAt(e.X);
            _timeline.Capture = true;
            ShowTip("前往 " + ReplaySummary.LengthText(_dragT.Value), e.Location);
            _timeline.Invalidate();
        }

        private void TimelineMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragT.HasValue)
            {
                _dragT = TimeAt(e.X);
                ShowTip("前往 " + ReplaySummary.LengthText(_dragT.Value), e.Location);
                _timeline.Invalidate();
                return;
            }

            var hits = Markers().Where(marker => Math.Abs(X(marker.T) - e.X) <= MarkerHitRadius)
                .OrderBy(marker => Math.Abs(X(marker.T) - e.X)).ThenBy(marker => marker.Skill)
                .Select(marker => string.Format(CultureInfo.InvariantCulture, "{0}　{1}", ReplaySummary.LengthText(marker.T), marker.Text))
                .Take(6)
                .ToArray();
            ShowTip(hits.Length == 0 ? "點或拖曳跳到 " + ReplaySummary.LengthText(TimeAt(e.X)) : string.Join("\n", hits), e.Location);
        }

        private void TimelineMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !_dragT.HasValue)
                return;
            var target = TimeAt(e.X);
            _dragT = null;
            _timeline.Capture = false;
            HideTip();
            // 拖曳的點不提前（小機制才提前 5 秒選起點）；2026-12-16 起不自動暫停。
            _syncedChapter = null;
            _state = new ReplayViewState
            {
                Running = _state.Running,
                Paused = _state.Paused,
                Aligned = _state.Aligned,
                Now = _state.Now,
                Target = target,
                Diffs = _state.Diffs
            };
            EndPreview();
            _seek?.Invoke(target, 0, null, false);
            _timeline.Invalidate();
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
