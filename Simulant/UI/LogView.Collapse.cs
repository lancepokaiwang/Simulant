using Simulant.Core;
using Simulant.Core.Logging;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Simulant.UI
{
    // 繁中服分支新增（2026-12-13，使用者要求）：執行日誌可以點標題摺起來或展開，像程式編輯器的終端機面板。
    // - 每次載入外掛都是摺起來的，不存設定。
    // - 摺起來時只留標題列（篩選按鈕照樣顯示各類數量），不重建表格；展開時重新篩選，捲到摺起來之後的第一則新錯誤或最新一則。
    // - 摺起來時新增「錯誤」類日誌（程式層面；練習失誤記在「警告」，不算）就在標題列右邊跳提示，點一下展開。
    // 不改 Designer 檔，在建構式之後調整版面（同 SimulantUI.Compact.cs）。主畫面的分隔位置由 SimulantUI.LogCollapse.cs 依 Collapsed 調整。
    // 設計見 docs/superpowers/specs/2026-12-13-log-collapse-design.md。
    public partial class LogView
    {
        private const string CollapsedTitle = "▸ 執行日誌";
        private const string ExpandedTitle = "▾ 執行日誌";
        private static readonly Color HintBack = Color.FromArgb(196, 58, 72);

        private readonly NewErrorTracker _newErrors = new NewErrorTracker();
        private LabelEx _lblErrorHint;
        private ToolTip _collapseToolTip;
        private int _reportedCollapsedHeight = -1;
        private bool _heightCheckPending;
        // 提示是否顯示。不讀 _lblErrorHint.Visible：外掛分頁不在前景時它一律是 false，
        // 但 TableLayoutPanel 照本地狀態排版，用它算高度會把日誌區縮錯（實測）。
        private bool _hintShown;

        /// <summary>日誌是否摺起來。建構完成時為 true。</summary>
        internal bool Collapsed { get; private set; }

        /// <summary>摺疊狀態改變，或摺起來時標題列的高度改變（例如視窗變窄讓篩選按鈕換行）。</summary>
        internal event Action CollapsedChanged;

        /// <summary>摺起來時整個日誌頁需要的高度：日誌卡片的上下內距加標題列在目前寬度下的高度。</summary>
        internal int CollapsedHeight
        {
            get
            {
                var width = ClientSize.Width - Padding.Horizontal - logCard.Padding.Horizontal;
                var hintHeight = 0;
                if (_hintShown)
                {
                    var hint = _lblErrorHint.PreferredSize;
                    width -= hint.Width + _lblErrorHint.Margin.Horizontal;
                    hintHeight = hint.Height + _lblErrorHint.Margin.Vertical;
                }

                var toolbarWidth = Math.Max(1, width - toolbar.Margin.Horizontal);
                var toolbarHeight = toolbar.GetPreferredSize(new Size(toolbarWidth, 0)).Height + toolbar.Margin.Vertical;
                return logCard.Padding.Vertical + Math.Max(toolbarHeight, hintHeight);
            }
        }

        private void ApplyCollapsibleLayout()
        {
            // tableLog 加第二欄（依內容寬）放錯誤提示，表格與搜尋列跨兩欄。
            // 不把標題列另外包一層自動長高的容器：那樣篩選按鈕會在沒有寬度限制下量高度，版面會錯（實測）。
            tableLog.SuspendLayout();
            tableLog.ColumnCount = 2;
            tableLog.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tableLog.SetColumnSpan(dgvLog, 2);
            tableLog.SetColumnSpan(logSearch, 2);

            _lblErrorHint = new LabelEx
            {
                Tone = LabelTone.Small,
                AutoSize = true,
                MinimumSize = new Size(0, 27),
                TextAlign = ContentAlignment.MiddleCenter,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Padding = new Padding(8, 0, 8, 0),
                Margin = new Padding(8, 2, 0, 5),
                Cursor = Cursors.Hand,
                Visible = false,
                AccessibleName = "外掛錯誤提示",
                Name = "lblErrorHint"
            };
            _lblErrorHint.BackColor = HintBack;
            _lblErrorHint.ForeColor = WorkbenchTheme.Text;
            _lblErrorHint.Click += (sender, e) => SetCollapsed(false);
            tableLog.Controls.Add(_lblErrorHint, 1, 0);

            _collapseToolTip = new ToolTip(components);
            lblLogTitle.Cursor = Cursors.Hand;
            lblLogTitle.AccessibleName = "執行日誌（點一下摺起來或展開）";
            lblLogTitle.Width = Math.Max(lblLogTitle.Width, Math.Max(
                TextRenderer.MeasureText(CollapsedTitle, lblLogTitle.Font).Width,
                TextRenderer.MeasureText(ExpandedTitle, lblLogTitle.Font).Width) + lblLogTitle.Padding.Horizontal + 4);
            lblLogTitle.Click += (sender, e) => SetCollapsed(!Collapsed);
            _collapseToolTip.SetToolTip(lblLogTitle, "點一下摺起來或展開");
            tableLog.ResumeLayout();

            // 建構時還沒有日誌：之後 Bind 讀到的啟動錯誤都算新的，會跳提示。
            _newErrors.Start(null);
            ApplyCollapsedLayout(true);
            RaiseCollapsedChanged();
        }

        /// <summary>摺起來或展開；狀態相同時不做事。</summary>
        internal void SetCollapsed(bool collapsed)
        {
            if (collapsed == Collapsed)
                return;

            if (collapsed)
            {
                _newErrors.Start(CurrentErrors());
                ApplyCollapsedLayout(true);
                SetErrorHint(NewErrors.None);
                RaiseCollapsedChanged();
                return;
            }

            var target = _newErrors.Check(CurrentErrors()).First;
            _newErrors.Stop();
            ApplyCollapsedLayout(false);
            SetErrorHint(NewErrors.None);
            RaiseCollapsedChanged();

            // 分隔位置由 CollapsedChanged 同步調整；表格有了大小之後再重新篩選、捲動。
            if (IsHandleCreated)
                BeginInvoke((Action)(() => RefreshAfterExpand(target)));
        }

        private void ApplyCollapsedLayout(bool collapsed)
        {
            Collapsed = collapsed;
            tableLog.SuspendLayout();
            lblLogTitle.Text = collapsed ? CollapsedTitle : ExpandedTitle;
            dgvLog.Visible = !collapsed;
            logSearch.Visible = !collapsed;
            // 列高與 LogView.Designer.cs 的 tableLog.RowStyles 相同。
            tableLog.RowStyles[1] = collapsed ? new RowStyle(SizeType.Absolute, 0F) : new RowStyle(SizeType.Percent, 100F);
            tableLog.RowStyles[2] = new RowStyle(SizeType.Absolute, collapsed ? 0F : 41F);
            // 原本 toolbar 下邊距 8（LogView.Designer.cs），摺起來時不留。
            toolbar.Margin = new Padding(0, 0, 0, collapsed ? 0 : 8);
            tableLog.ResumeLayout();
        }

        private void RaiseCollapsedChanged()
        {
            _reportedCollapsedHeight = Collapsed ? CollapsedHeight : -1;
            CollapsedChanged?.Invoke();
        }

        /// <summary>摺起來時標題列的高度變了，請主畫面重新調整分隔位置。</summary>
        private void NotifyCollapsedHeight()
        {
            if (!Collapsed || _lblErrorHint == null || CollapsedHeight == _reportedCollapsedHeight)
                return;

            RaiseCollapsedChanged();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            ScheduleCollapsedHeightCheck();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ScheduleCollapsedHeightCheck();
        }

        /// <summary>
        /// 大小改變時正在主畫面的版面配置途中，這時改分隔位置，日誌頁不會跟著重排（實測：分隔容器下半部變成 94，日誌頁停在 60）。
        /// 排到這一輪結束之後再檢查。
        /// </summary>
        private void ScheduleCollapsedHeightCheck()
        {
            if (!Collapsed || _lblErrorHint == null || _heightCheckPending || !IsHandleCreated || IsDisposed || Disposing)
                return;

            _heightCheckPending = true;
            BeginInvoke((Action)(() =>
            {
                _heightCheckPending = false;
                if (!IsDisposed && !Disposing)
                    NotifyCollapsedHeight();
            }));
        }

        private List<LogItem> CurrentErrors()
            => _host != null && _host.PluginLog.Snapshot().TryGetValue(LogType.Error, out var errors) ? errors : null;

        /// <summary>摺起來時的重新整理：更新錯誤提示（數量由 UpdateLogCounts 更新）並檢查標題列高度。</summary>
        private void UpdateErrorHint()
        {
            SetErrorHint(_newErrors.Check(_logSnapshot.TryGetValue(LogType.Error, out var errors) ? errors : null));
            // 數字變長會讓篩選按鈕變寬、換行（實測：「詳細 30000」讓高度從 60 變成 94），這裡不在版面配置途中，可以直接檢查。
            NotifyCollapsedHeight();
        }

        private void SetErrorHint(NewErrors errors)
        {
            var visible = errors.Count > 0;
            var text = visible ? NewErrorTracker.HintText(errors.Count) : string.Empty;
            if (_hintShown == visible && _lblErrorHint.Text == text)
            {
                if (visible)
                    _collapseToolTip.SetToolTip(_lblErrorHint, NewErrorTracker.Describe(errors.Latest));
                return;
            }

            _hintShown = visible;
            _lblErrorHint.Text = text;
            _lblErrorHint.Visible = visible;
            _collapseToolTip.SetToolTip(_lblErrorHint, visible ? NewErrorTracker.Describe(errors.Latest) : null);
            NotifyCollapsedHeight();
        }

        private void RefreshAfterExpand(LogItem target)
        {
            if (IsDisposed || Disposing || Collapsed)
                return;

            if (_host != null)
                _logSnapshot = _host.PluginLog.Snapshot();
            UpdateLogCounts();
            ApplyLogFilter();

            var count = _virtualData.Count;
            if (count == 0)
                return;

            var index = target == null ? -1 : _virtualData.FindIndex(item => ReferenceEquals(item, target));
            try
            {
                if (dgvLog.DisplayedRowCount(false) <= 0)
                    return;

                if (index < 0)
                {
                    // 沒有新錯誤，或被「錯誤」篩選濾掉了：捲到最新一則。
                    dgvLog.FirstDisplayedScrollingRowIndex = count - 1;
                    return;
                }

                dgvLog.ClearSelection();
                dgvLog.CurrentCell = dgvLog.Rows[index].Cells[0];
                dgvLog.Rows[index].Selected = true;
                dgvLog.FirstDisplayedScrollingRowIndex = Math.Max(0, index - 2);
            }
            catch (InvalidOperationException)
            {
                // 沒有可供顯示行的空間（例如視窗太矮）時不捲動。
            }
        }
    }
}
