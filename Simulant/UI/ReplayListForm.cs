using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>
    /// 重播清單（繁中服分支新增，模擬重播）：列出重播檔，新的在上；選一場、選起點段落後按「重播」。
    /// 可以多選後永久保留（移到 Kept，自動清理不會刪）或刪除（移到資源回收筒），每場可以寫一句備註，
    /// 可以篩選只看失敗、只看保留或所有區域。只讀每個檔案的開頭與結尾（<see cref="ReplaySummary"/>）；
    /// 選中一場時才在背景整個讀進來，列出可以開始的段落。
    /// </summary>
    internal sealed class ReplayListForm : FormEx
    {
        /// <summary>選中一場時在背景讀出整個紀錄與段落選單。</summary>
        internal delegate (SimReplayRecord Record, ReplayControlModel Model) LoadReplay(string path, ReplaySummary summary);

        private sealed class Row
        {
            internal ReplayFileEntry Entry;
            internal ReplaySummary Summary;
        }

        private const int KeptColumn = 0;
        private const string NoteColumnName = "note";

        private readonly string _directory;
        private readonly uint _territory;
        private readonly LoadReplay _load;
        private readonly DataGridViewEx _grid;
        private readonly ButtonEx _btnReplay;
        private readonly ButtonEx _btnKeep;
        private readonly ButtonEx _btnDelete;
        private readonly ComboBoxEx _cbxStart;
        private readonly Label _lblEmpty;
        private readonly Label _lblCount;
        private readonly CheckBoxEx _chkFailed;
        private readonly CheckBoxEx _chkKept;
        private readonly CheckBoxEx _chkAllTerritories;
        private readonly ContextMenuStripEx _menu;
        private readonly ToolTip _toolTip = new ToolTip();
        private readonly Timer _startChoicesTimer = new Timer { Interval = 150 };
        private readonly List<Row> _rows = new List<Row>();
        private bool _populating;
        private ReplayNotes _notes;
        private int _unreadable;
        private int _loadVersion;
        private string _readingPath;
        private Task<(SimReplayRecord Record, ReplayControlModel Model)> _reading;
        internal Task<(SimReplayRecord Record, ReplayControlModel Model)> SelectedRead { get; private set; }
        private (string Path, SimReplayRecord Record, ReplayControlModel Model)? _loaded;

        internal ReplayListForm(string directory, uint territory, LoadReplay load)
        {
            _directory = directory;
            _territory = territory;
            _load = load;
            Text = "重播";
            Icon = PluginWindowIcon;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            Size = new Size(1100, 540);
            MinimumSize = new Size(760, 340);

            // ── 上方：篩選 ──
            _chkFailed = MakeFilter("只看失敗", "只列出失敗的場次。");
            _chkKept = MakeFilter("只看保留", "只列出永久保留的場次。");
            _chkAllTerritories = MakeFilter("所有區域", "也列出其他區域的場次（要先載入那個區域才能重播）。");
            _lblCount = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                ForeColor = WorkbenchTheme.Muted,
                Font = WorkbenchTheme.SmallFont,
                Margin = new Padding(0, 0, 0, 0)
            };
            var filters = new TableLayoutPanel { Dock = DockStyle.Top, Height = 34, ColumnCount = 5, RowCount = 1, Padding = new Padding(8, 6, 8, 0) };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filters.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            filters.Controls.Add(_chkFailed, 0, 0);
            filters.Controls.Add(_chkKept, 1, 0);
            filters.Controls.Add(_chkAllTerritories, 2, 0);
            filters.Controls.Add(_lblCount, 4, 0);

            // ── 中間：清單 ──
            _grid = new DataGridViewEx
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = false,
                EditMode = DataGridViewEditMode.EditProgrammatically,
                MultiSelect = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                TabIndex = 0
            };
            _grid.RowTemplate.Height = 26;
            // 短欄位依內容自動寬度，只有預設、結果、備註三欄分剩下的寬度。
            var keptColumn = AddColumn("★", 0);
            keptColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            keptColumn.Width = 30;
            keptColumn.DefaultCellStyle = new DataGridViewCellStyle { ForeColor = WorkbenchTheme.Yellow, Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(1, 0, 1, 0) };
            keptColumn.HeaderCell.Style.Padding = new Padding(1, 0, 1, 0);
            keptColumn.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            keptColumn.ToolTipText = "★＝永久保留（自動清理不會刪）";
            AddColumn("開始時間", 0);
            AddColumn("預設", 120);
            AddColumn("職能", 0);
            AddColumn("模式", 0);
            AddColumn("種子", 0);
            AddColumn("結果", 160);
            AddColumn("長度", 0);
            AddColumn("插件版本", 0);
            var noteColumn = AddColumn("備註", 140);
            noteColumn.Name = NoteColumnName;
            noteColumn.ReadOnly = false;
            noteColumn.ToolTipText = "雙擊重播，按 F2 或用右鍵編輯備註";
            _grid.CellMouseDoubleClick += (sender, e) =>
            {
                if (e.Button != MouseButtons.Left || e.RowIndex < 0 || e.ColumnIndex < 0)
                    return;
                // 使用實際雙擊的列，即使之前複選或段落清單仍在讀取。
                if (_grid.Rows[e.RowIndex].Tag is Row row)
                    Accept(row);
            };
            _grid.CellEndEdit += (sender, e) => SaveNote(e.RowIndex);
            _grid.SelectionChanged += (sender, e) =>
            {
                if (!_populating)
                    OnSelectionChanged();
            };
            // 用方向鍵快速換列時不要每一列都在背景讀一次整個檔案：停下來 150 毫秒才讀。
            _startChoicesTimer.Tick += (sender, e) =>
            {
                _startChoicesTimer.Stop();
                var selected = SelectedRows();
                LoadStartChoices(selected.Count == 1 ? selected[0] : null);
            };
            _grid.CellMouseDown += (sender, e) =>
            {
                // 右鍵點到沒選中的列時改選那一列，右鍵選單才會作用在看到的那一列上。
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && !_grid.Rows[e.RowIndex].Selected)
                {
                    _grid.ClearSelection();
                    _grid.Rows[e.RowIndex].Selected = true;
                    _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[Math.Max(1, e.ColumnIndex)];
                }
            };

            _lblEmpty = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = WorkbenchTheme.Muted,
                Visible = false
            };

            // ── 下方：起點與按鈕（高 28）──
            var lblStart = new Label
            {
                Text = "起點",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                ForeColor = WorkbenchTheme.Muted,
                Font = WorkbenchTheme.SmallFont,
                Margin = new Padding(0, 0, 6, 0)
            };
            _cbxStart = new ComboBoxEx
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                IgnoreWheelWhenClosed = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 8, 0),
                Font = WorkbenchTheme.SmallFont,
                IntegralHeight = false,
                MaxDropDownItems = 16,
                AccessibleName = "重播起點段落"
            };
            _toolTip.SetToolTip(_cbxStart, "從頭重播，或從某個段落或段落裡的小機制開始（之前的位置、血量、狀態照紀錄還原），一路播到紀錄結束。");
            _btnKeep = MakeButton("永久保留", ButtonTone.Default, (sender, e) => ToggleKeep());
            _toolTip.SetToolTip(_btnKeep, "保留的重播檔移到 Kept 資料夾，自動清理不會刪，也不算在最近 50 個裡。");
            _btnDelete = MakeButton("刪除", ButtonTone.Danger, (sender, e) => DeleteSelected());
            _toolTip.SetToolTip(_btnDelete, "把選取的重播檔移到資源回收筒（Delete 鍵）。");
            var btnFolder = MakeButton("開啟資料夾", ButtonTone.Default, (sender, e) => OpenFolder(null));
            _btnReplay = MakeButton("重播", ButtonTone.Start, (sender, e) => Accept());
            _toolTip.SetToolTip(_btnReplay, "照紀錄的模式、選項與種子重跑那一場；你本人旁觀，替身照當時的走位（Enter）。");
            var btnCancel = MakeButton("取消", ButtonTone.Default, null);
            btnCancel.DialogResult = DialogResult.Cancel;
            CancelButton = btnCancel;

            var buttons = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 42, ColumnCount = 9, RowCount = 1, Padding = new Padding(8, 6, 8, 8) };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 16F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68F));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            buttons.Controls.Add(lblStart, 0, 0);
            buttons.Controls.Add(_cbxStart, 1, 0);
            buttons.Controls.Add(_btnKeep, 3, 0);
            buttons.Controls.Add(_btnDelete, 4, 0);
            buttons.Controls.Add(btnFolder, 5, 0);
            buttons.Controls.Add(_btnReplay, 7, 0);
            buttons.Controls.Add(btnCancel, 8, 0);

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 6, 8, 0) };
            body.Controls.Add(_grid);
            body.Controls.Add(_lblEmpty);
            Controls.Add(body);
            Controls.Add(buttons);
            Controls.Add(filters);

            // ── 右鍵選單 ──
            _menu = new ContextMenuStripEx();
            var miReplay = new ToolStripMenuItem("重播", null, (sender, e) => Accept()) { ShortcutKeyDisplayString = "Enter" };
            var miKeep = new ToolStripMenuItem("永久保留", null, (sender, e) => SetKept(true));
            var miUnkeep = new ToolStripMenuItem("取消保留", null, (sender, e) => SetKept(false));
            var miNote = new ToolStripMenuItem("編輯備註", null, (sender, e) => EditNote(_grid.CurrentCell?.RowIndex ?? -1)) { ShortcutKeyDisplayString = "F2" };
            var miDelete = new ToolStripMenuItem("刪除", null, (sender, e) => DeleteSelected()) { ShortcutKeyDisplayString = "Delete" };
            var miShow = new ToolStripMenuItem("在檔案總管中顯示", null, (sender, e) => OpenFolder(SelectedRows().FirstOrDefault()?.Entry.Path));
            // 2026-12-14 使用者要求：複製那一場的種子，貼到主畫面的「種子」欄就能用同一個種子自己再打一次。
            var miCopySeed = new ToolStripMenuItem("複製種子碼", null, (sender, e) => CopySeed());
            _menu.Items.AddRange(new ToolStripItem[] { miReplay, miCopySeed, new ToolStripSeparator(), miKeep, miUnkeep, miNote, new ToolStripSeparator(), miShow, miDelete });
            _menu.Opening += (sender, e) =>
            {
                var selected = SelectedRows();
                if (selected.Count == 0)
                {
                    e.Cancel = true;
                    return;
                }
                miReplay.Enabled = selected.Count == 1;
                miCopySeed.Enabled = selected.Count == 1 && selected[0].Summary.SeedForCopy() != null;
                miKeep.Enabled = selected.Any(row => !row.Entry.Kept);
                miUnkeep.Enabled = selected.Any(row => row.Entry.Kept);
                miNote.Enabled = selected.Count == 1;
                miShow.Enabled = selected.Count == 1;
            };
            _grid.ContextMenuStrip = _menu;

            LoadRows();
        }

        /// <summary>選中的重播檔路徑；按「重播」關閉後有值。</summary>
        internal string SelectedPath { get; private set; }
        internal ReplaySummary SelectedSummary { get; private set; }
        /// <summary>選的起點計畫（繁中服分支，重播跳轉：段落或小機制）；null 是從頭。</summary>
        internal ReplayStartPlan SelectedPlan { get; private set; }
        /// <summary>已經在背景讀好的紀錄與段落選單（還沒讀好時為 null，由呼叫端自己讀）。</summary>
        internal SimReplayRecord SelectedRecord { get; private set; }
        internal ReplayControlModel SelectedModel { get; private set; }

        /// <summary>weight 為 0：依內容與標題自動寬度；大於 0：分配剩下的寬度。</summary>
        private DataGridViewTextBoxColumn AddColumn(string header, int weight)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            if (weight > 0)
                column.FillWeight = weight;
            else
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            _grid.Columns.Add(column);
            return column;
        }

        private CheckBoxEx MakeFilter(string text, string tip)
        {
            var box = new CheckBoxEx
            {
                Text = text,
                Style = CheckBoxStyle.Chip,
                AutoSize = false,
                Size = new Size(TextRenderer.MeasureText(text, WorkbenchTheme.SmallFont).Width + 30, 24),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 8, 0),
                Font = WorkbenchTheme.SmallFont
            };
            box.CheckedChanged += (sender, e) => Populate();
            _toolTip.SetToolTip(box, tip);
            return box;
        }

        private static ButtonEx MakeButton(string text, ButtonTone tone, EventHandler click)
        {
            var button = new ButtonEx { Text = text, Tone = tone, Dock = DockStyle.Fill, Margin = new Padding(4, 0, 0, 0), Font = WorkbenchTheme.SmallFont };
            if (click != null)
                button.Click += click;
            return button;
        }

        // ── 讀取與顯示 ──

        private void LoadRows()
        {
            _rows.Clear();
            _unreadable = 0;
            IReadOnlyList<ReplayFileEntry> entries;
            try
            {
                entries = ReplayLibrary.List(_directory);
            }
            catch (Exception)
            {
                entries = new ReplayFileEntry[0];
            }

            foreach (var entry in entries)
            {
                try
                {
                    _rows.Add(new Row { Entry = entry, Summary = ReplaySummary.Read(entry.Path) });
                }
                catch (Exception)
                {
                    _unreadable++;
                }
            }

            try
            {
                _notes = ReplayNotes.Load(_directory);
            }
            catch (Exception)
            {
                _notes = new ReplayNotes();
            }

            Populate();
        }

        private ReplayListFilter CurrentFilter => new ReplayListFilter
        {
            OnlyFailed = _chkFailed.Checked,
            OnlyKept = _chkKept.Checked,
            AllTerritories = _chkAllTerritories.Checked
        };

        /// <summary>依篩選條件重新填表；每一列的 Tag 是它的檔案，之後都從 Tag 找檔案，不靠列的順序。</summary>
        private void Populate()
        {
            if (_grid.IsCurrentCellInEditMode)
                _grid.EndEdit();
            var keep = new HashSet<string>(SelectedRows().Select(row => row.Entry.FileName), StringComparer.OrdinalIgnoreCase);
            var filter = CurrentFilter;
            _populating = true;
            try
            {
                PopulateRows(filter, keep);
            }
            finally
            {
                _populating = false;
            }
            OnSelectionChanged();
        }

        private void PopulateRows(ReplayListFilter filter, HashSet<string> keep)
        {
            _grid.Rows.Clear();
            var shown = 0;
            foreach (var row in _rows.Where(row => ReplayLibrary.Matches(row.Summary, row.Entry.Kept, filter, _territory)))
            {
                var text = row.Summary.Describe();
                var index = _grid.Rows.Add(row.Entry.Kept ? "★" : string.Empty, text.Started, text.Preset, text.Role, text.Mode,
                    text.Seed, text.Result, text.Length, text.Plugin, _notes.Get(row.Entry.FileName) ?? string.Empty);
                _grid.Rows[index].Tag = row;
                shown++;
            }

            var total = _rows.Count(row => filter.AllTerritories || ReplayLibrary.Matches(row.Summary, row.Entry.Kept, new ReplayListFilter(), _territory));
            _lblCount.Text = shown == total ? $"共 {total} 場" : $"顯示 {shown} 場（共 {total} 場）";
            _grid.Visible = shown > 0;
            _lblEmpty.Visible = shown == 0;
            if (shown == 0)
            {
                _lblEmpty.Text = total == 0
                    ? "這個區域還沒有重播檔。開始模擬時會自動記錄，存放在日誌資料夾的 " + SimReplayFiles.FolderName + " 裡。"
                    : "沒有符合篩選條件的場次。";
                if (_unreadable > 0)
                    _lblEmpty.Text += $"\n（另有 {_unreadable} 個檔案讀不出來。）";
            }

            _grid.ClearSelection();
            foreach (DataGridViewRow gridRow in _grid.Rows)
                if (gridRow.Tag is Row row && keep.Contains(row.Entry.FileName))
                    gridRow.Selected = true;
            if (_grid.SelectedRows.Count == 0 && _grid.Rows.Count > 0)
                _grid.Rows[0].Selected = true;
        }

        private List<Row> SelectedRows()
            => _grid.SelectedRows.Cast<DataGridViewRow>().OrderBy(row => row.Index).Select(row => row.Tag as Row).Where(row => row != null).ToList();

        private void OnSelectionChanged()
        {
            var selected = SelectedRows();
            _btnReplay.Enabled = selected.Count == 1;
            _btnDelete.Enabled = selected.Count > 0;
            _btnKeep.Enabled = selected.Count > 0;
            _btnKeep.Text = selected.Count > 0 && selected.All(item => item.Entry.Kept) ? "取消保留" : "永久保留";
            var row = selected.Count == 1 ? selected[0] : null;
            _startChoicesTimer.Stop();
            if (row != null && _loaded?.Path != row.Entry.Path && _load != null)
            {
                // 先顯示「讀取中」並停用，避免按「重播」時拿到上一場的段落。
                ++_loadVersion;
                _cbxStart.Items.Clear();
                _cbxStart.Items.Add(ReplayChapterItem.Hint("讀取段落中…"));
                _cbxStart.SelectedIndex = 0;
                _cbxStart.Enabled = false;
                _startChoicesTimer.Start();
            }
            else
                LoadStartChoices(row);
        }

        // ── 起點段落 ──

        private void LoadStartChoices(Row row)
        {
            var version = ++_loadVersion;
            _cbxStart.Items.Clear();
            if (row == null || _load == null)
            {
                _cbxStart.Items.Add(ReplayChapterItem.Hint(row == null ? "（選一場）" : "從頭"));
                _cbxStart.SelectedIndex = 0;
                _cbxStart.Enabled = false;
                return;
            }

            if (_loaded?.Path == row.Entry.Path)
            {
                ShowStartChoices(_loaded.Value.Model);
                return;
            }

            _cbxStart.Items.Add(ReplayChapterItem.Hint("讀取段落中…"));
            _cbxStart.SelectedIndex = 0;
            _cbxStart.Enabled = false;
            var path = row.Entry.Path;
            var summary = row.Summary;
            _readingPath = path;
            _reading = Task.Run(() => _load(path, summary));
            _reading.ContinueWith(task =>
            {
                if (IsDisposed || Disposing || !IsHandleCreated)
                    return;
                BeginInvoke((Action)(() =>
                {
                    if (version != _loadVersion || IsDisposed)
                        return;
                    if (task.IsFaulted || task.Result.Model == null)
                    {
                        _cbxStart.Items.Clear();
                        _cbxStart.Items.Add(ReplayChapterItem.Hint("從頭（讀不出段落）"));
                        _cbxStart.SelectedIndex = 0;
                        _cbxStart.Enabled = false;
                        return;
                    }

                    _loaded = (path, task.Result.Record, task.Result.Model);
                    ShowStartChoices(task.Result.Model);
                }));
            }, TaskScheduler.Default);
        }

        private void ShowStartChoices(ReplayControlModel model)
        {
            _cbxStart.Items.Clear();
            // 繁中服分支（重播跳轉）：段落與段落裡的小機制兩層，小機制縮排（同浮動視窗）。
            var items = (model.Chapters ?? new ReplayChapter[0]).Select(ReplayChapterItem.Of).ToArray();
            _cbxStart.Items.AddRange(items.Cast<object>().ToArray());
            if (_cbxStart.Items.Count == 0)
                _cbxStart.Items.Add(ReplayChapterItem.Hint("從頭"));
            _cbxStart.SelectedIndex = 0;
            _cbxStart.Enabled = _cbxStart.Items.Count > 1;
            _cbxStart.DropDownWidth = Math.Max(_cbxStart.Width, items
                .Select(item => TextRenderer.MeasureText(item.Text ?? string.Empty, _cbxStart.Font).Width + 28)
                .DefaultIfEmpty(0).Max());
        }

        // ── 動作 ──

        private void Accept(Row clicked = null)
        {
            if (_grid.IsCurrentCellInEditMode || DialogResult == DialogResult.OK)
                return;
            var selected = SelectedRows();
            var row = clicked ?? (selected.Count == 1 ? selected[0] : null);
            if (row == null)
                return;
            _startChoicesTimer.Stop();
            ++_loadVersion;
            SelectedPath = row.Entry.Path;
            if (_readingPath == SelectedPath)
                SelectedRead = _reading;
            SelectedSummary = row.Summary;
            if (_loaded?.Path == row.Entry.Path)
            {
                SelectedRecord = _loaded.Value.Record;
                SelectedModel = _loaded.Value.Model;
                // 選「從頭」以外的項目：和浮動視窗的選單一樣算出起點計畫（小機制的起點至少包含它的前 5 秒）。
                var chapter = (_cbxStart.SelectedItem as ReplayChapterItem)?.Chapter;
                SelectedPlan = chapter == null || (chapter.Segment == null && !chapter.IsMechanic) ? null
                    : ReplaySeek.PlanFor(SelectedRecord, SelectedModel.Segments, chapter.Target,
                        chapter.IsMechanic ? ReplaySeek.ChapterPauseLead : 0, chapter.Name);
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private void CopySeed()
        {
            var selected = SelectedRows();
            var seed = selected.Count == 1 ? selected[0].Summary.SeedForCopy() : null;
            if (seed == null)
                return;
            try
            {
                // 不用 SetText（2026-12-17 使用者回報會報錯）：它放好內容後還會再開一次剪貼簿，把內容留到 ACT 關閉之後；
                // 別的程式在內容變動時占用剪貼簿超過約 1 秒，這一步就丟出例外，其實種子已經複製好了。
                // 第二個參數 false 略過這一步，代價是關掉 ACT 後剪貼簿裡的種子會消失。開不了剪貼簿時每 0.1 秒重試，最多 20 次。
                Clipboard.SetDataObject(seed, false, 20, 100);
                // 篩選列右邊的場次數暫時改成提示，下次重新填表時恢復。
                _lblCount.Text = "已複製種子 " + seed + "（貼到主畫面的「種子」欄）";
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "無法複製到剪貼簿：" + error.Message + "\n\n種子是 " + seed + "，可以直接輸入主畫面的「種子」欄。", "重播", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ToggleKeep()
        {
            var selected = SelectedRows();
            SetKept(!(selected.Count > 0 && selected.All(row => row.Entry.Kept)));
        }

        private void SetKept(bool kept)
        {
            var failed = new List<string>();
            foreach (var row in SelectedRows().Where(row => row.Entry.Kept != kept))
            {
                try
                {
                    var path = kept ? ReplayLibrary.Keep(_directory, row.Entry.Path) : ReplayLibrary.Unkeep(_directory, row.Entry.Path);
                    if (_loaded?.Path == row.Entry.Path)
                        _loaded = (path, _loaded.Value.Record, _loaded.Value.Model);
                    row.Entry = new ReplayFileEntry { Path = path, Kept = kept };
                }
                catch (Exception error)
                {
                    failed.Add(row.Entry.FileName + "：" + error.Message);
                }
            }

            Populate();
            if (failed.Count > 0)
                MessageBox.Show(this, (kept ? "下列檔案無法保留：\n" : "下列檔案無法取消保留：\n") + string.Join("\n", failed),
                    "重播", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void DeleteSelected()
        {
            if (_grid.IsCurrentCellInEditMode)
                return;
            var selected = SelectedRows();
            if (selected.Count == 0)
                return;

            var kept = selected.Count(row => row.Entry.Kept);
            var message = (selected.Count == 1 ? "要刪除這個重播檔嗎？" : $"要刪除選取的 {selected.Count} 個重播檔嗎？") +
                (kept > 0 ? $"\n其中 {kept} 個是永久保留的。" : string.Empty) + "\n重播檔和對應的失誤截圖會移到資源回收筒。";
            if (MessageBox.Show(this, message, "刪除重播檔", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            var failed = new List<string>();
            foreach (var row in selected)
            {
                try
                {
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(row.Entry.Path,
                        Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                    _rows.Remove(row);
                    ReplayPictures.Remove(row.Entry.Path, image =>
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(image,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin));
                    if (_loaded?.Path == row.Entry.Path)
                        _loaded = null;
                }
                catch (OperationCanceledException)
                { /* 使用者在系統的錯誤對話框按了取消。 */
                }
                catch (Exception error)
                {
                    failed.Add(row.Entry.FileName + "：" + error.Message);
                }
            }

            SaveNotes();
            Populate();
            if (failed.Count > 0)
                MessageBox.Show(this, "下列檔案無法刪除：\n" + string.Join("\n", failed), "重播", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void EditNote(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _grid.Rows.Count)
                return;
            _grid.ClearSelection();
            _grid.Rows[rowIndex].Selected = true;
            _grid.CurrentCell = _grid.Rows[rowIndex].Cells[NoteColumnName];
            _grid.BeginEdit(true);
        }

        private void SaveNote(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _grid.Rows.Count || !(_grid.Rows[rowIndex].Tag is Row row))
                return;
            var cell = _grid.Rows[rowIndex].Cells[NoteColumnName];
            _notes.Set(row.Entry.FileName, cell.Value as string);
            cell.Value = _notes.Get(row.Entry.FileName) ?? string.Empty;
            SaveNotes();
        }

        private void SaveNotes()
        {
            try
            {
                _notes.Save(_directory, _rows.Select(row => row.Entry.FileName));
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "無法儲存備註：" + error.Message, "重播", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenFolder(string selectFile)
        {
            try
            {
                Directory.CreateDirectory(_directory);
                if (selectFile != null && File.Exists(selectFile))
                    Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "/select,\"" + selectFile + "\"", UseShellExecute = true });
                else
                    Process.Start(new ProcessStartInfo { FileName = _directory, UseShellExecute = true });
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "無法開啟資料夾：" + error.Message, "重播", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // 表格會先把 Enter 當成「移到下一列」處理，所以在 ProcessCmdKey 先攔下來；編輯備註時交給表格。
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_grid.Visible && _grid.Focused && !_grid.IsCurrentCellInEditMode)
            {
                switch (keyData)
                {
                    case Keys.Enter:
                        Accept();
                        return true;
                    case Keys.Delete:
                        DeleteSelected();
                        return true;
                    case Keys.F2:
                        EditNote(_grid.CurrentCell?.RowIndex ?? -1);
                        return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip.Dispose();
                _menu.Dispose();
                _startChoicesTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
