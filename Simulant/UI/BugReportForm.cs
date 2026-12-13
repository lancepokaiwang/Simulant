using Simulant.Core;
using Simulant.Core.Logging;
using Simulant.Game;
using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>
    /// 錯誤回報視窗（繁中服分支新增）：玩家寫下發生了什麼事，勾選要附上的日誌與重播檔，按「建立回報檔」後
    /// 在 SimulantLogs\Reports\ 產生 Report-時間.zip，並用檔案總管打開所在的資料夾、選取那個檔（使用者指定）。
    /// 打包邏輯在 <see cref="BugReport"/>，這裡只收集輸入。
    /// </summary>
    internal sealed class BugReportForm : FormEx
    {
        private const string Title = "回報問題";

        private sealed class ReplayRow
        {
            internal string Path;
            internal ReplayListRow Row;
        }

        private readonly PluginHost _host;
        private readonly IReadOnlyList<string> _state;
        private readonly string _logDirectory;
        private readonly IReadOnlyList<string> _currentLogs;
        private readonly IReadOnlyList<string> _previousLogs;
        private readonly TextBoxEx _txtDescription;
        private readonly TextBoxEx _txtSteps;
        private readonly CheckBoxEx _chkCurrentLog;
        private readonly CheckBoxEx _chkPreviousLog;
        private readonly CheckBoxEx _chkState;
        private readonly DataGridViewEx _grid;
        private readonly Label _lblReplays;
        private readonly Label _lblSize;
        private readonly Label _lblStatus;
        private readonly ButtonEx _btnCreate;
        private readonly ButtonEx _btnCancel;
        private readonly ToolTip _toolTip = new ToolTip();
        private bool _packing;

        internal BugReportForm(PluginHost host, IReadOnlyList<string> state)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _state = state ?? Array.Empty<string>();
            Text = Title;
            Icon = PluginWindowIcon;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            Size = new Size(760, 720);
            MinimumSize = new Size(620, 600);

            // ── 日誌：這次啟動與上一次啟動 ──
            _logDirectory = host.FileLog?.Directory ?? host.ResolveLogDirectory();
            string[] names;
            try
            {
                names = Directory.Exists(_logDirectory)
                    ? Directory.GetFiles(_logDirectory, LogFileFormat.FilePrefix + "*" + LogFileFormat.FileExtension).Select(Path.GetFileName).ToArray()
                    : new string[0];
            }
            catch (Exception)
            {
                names = new string[0];
            }

            var current = host.FileLog?.CurrentPath;
            var currentName = current == null ? null : Path.GetFileName(current);
            _currentLogs = BugReport.CurrentRunLogs(names, currentName).Select(name => Path.Combine(_logDirectory, name)).ToList();
            _previousLogs = BugReport.PreviousRunLogs(names, currentName).Select(name => Path.Combine(_logDirectory, name)).ToList();

            // ── 版面 ──
            _txtDescription = MakeTextBox("發生了什麼事");
            _txtSteps = MakeTextBox("怎麼重現或原本預期會怎樣");
            _txtDescription.TextChanged += (sender, e) => UpdateState();

            _chkCurrentLog = MakeCheck(_currentLogs.Count > 0 ? "這次啟動的日誌" : "這次啟動的日誌（輸出日誌檔已關閉）", _currentLogs.Count > 0);
            _chkPreviousLog = MakeCheck(_previousLogs.Count > 0
                ? "上一次啟動的日誌（" + RunStarted(_previousLogs[0]) + "；ACT 當掉重開後勾這個）"
                : "上一次啟動的日誌（沒有）", false);
            _chkState = MakeCheck("目前的區域、預設、選項、種子、職能、模式", true);
            _toolTip.SetToolTip(_chkState, string.Join(System.Environment.NewLine, _state));

            _lblReplays = MakeLabel("讀取重播檔中…", WorkbenchTheme.Muted);
            _grid = new DataGridViewEx
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                Margin = new Padding(0, 0, 0, 4)
            };
            _grid.RowTemplate.Height = 24;
            var check = new DataGridViewCheckBoxColumn
            {
                HeaderText = "附上",
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 48
            };
            _grid.Columns.Add(check);
            AddColumn("開始時間", 0);
            AddColumn("預設", 120);
            AddColumn("結果", 160);
            // 點列上任何一格就切換勾選，不用瞄準小方框。
            _grid.CellClick += (sender, e) =>
            {
                if (e.RowIndex < 0 || _packing)
                    return;
                var cell = _grid.Rows[e.RowIndex].Cells[0];
                cell.Value = !(cell.Value is bool value && value);
                UpdateState();
            };

            _lblSize = MakeLabel(string.Empty, WorkbenchTheme.Muted);
            var lblPrivacy = MakeLabel("分享前可以打開壓縮檔檢查內容。日誌含遊戲安裝路徑，使用者資料夾的路徑已遮掉；重播檔不含角色名字。", WorkbenchTheme.Muted);

            _lblStatus = MakeLabel(string.Empty, WorkbenchTheme.Muted);
            _lblStatus.Anchor = AnchorStyles.Left;
            _btnCreate = new ButtonEx { Text = "建立回報檔", Tone = ButtonTone.Start, Dock = DockStyle.Fill, Margin = new Padding(4, 0, 0, 0), Font = WorkbenchTheme.SmallFont };
            _btnCreate.Click += async (sender, e) => await CreateReportAsync();
            _toolTip.SetToolTip(_btnCreate, "在 SimulantLogs\\Reports 產生回報檔，並打開所在的資料夾。");
            _btnCancel = new ButtonEx { Text = "取消", Tone = ButtonTone.Default, Dock = DockStyle.Fill, Margin = new Padding(4, 0, 0, 0), Font = WorkbenchTheme.SmallFont, DialogResult = DialogResult.Cancel };
            CancelButton = _btnCancel;

            var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            buttons.Controls.Add(_lblStatus, 0, 0);
            buttons.Controls.Add(_btnCreate, 1, 0);
            buttons.Controls.Add(_btnCancel, 2, 0);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12, 10, 12, 10) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            void Add(Control control, SizeType type = SizeType.AutoSize, float height = 0)
            {
                layout.RowStyles.Add(new RowStyle(type, height));
                layout.Controls.Add(control, 0, layout.RowStyles.Count - 1);
            }

            Add(MakeLabel("發生了什麼事？（必填）", WorkbenchTheme.Text));
            Add(_txtDescription, SizeType.Absolute, 120);
            Add(MakeLabel("怎麼重現／原本預期會怎樣（選填）", WorkbenchTheme.Text));
            Add(_txtSteps, SizeType.Absolute, 84);
            Add(MakeLabel("附上：", WorkbenchTheme.Text));
            Add(_chkCurrentLog);
            Add(_chkPreviousLog);
            Add(_chkState);
            Add(_lblReplays);
            Add(_grid, SizeType.Percent, 100);
            Add(_lblSize);
            Add(lblPrivacy);
            Add(buttons, SizeType.Absolute, 34);
            layout.RowCount = layout.RowStyles.Count;
            Controls.Add(layout);

            foreach (var box in new[] { _chkCurrentLog, _chkPreviousLog })
                box.CheckedChanged += (sender, e) => UpdateState();

            Shown += async (sender, e) => await LoadReplaysAsync();
            FormClosing += (sender, e) =>
            {
                // 打包中關掉視窗會讓使用者以為沒有產生檔案。
                if (_packing)
                    e.Cancel = true;
            };
            UpdateState();
        }

        // ── 元件 ──

        private static TextBoxEx MakeTextBox(string accessibleName) => new TextBoxEx
        {
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 0, 8),
            Font = WorkbenchTheme.BodyFont,
            AccessibleName = accessibleName
        };

        private static CheckBoxEx MakeCheck(string text, bool isChecked) => new CheckBoxEx
        {
            Text = text,
            Checked = isChecked,
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 2),
            Font = WorkbenchTheme.SmallFont
        };

        private static Label MakeLabel(string text, Color color) => new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = color,
            Font = WorkbenchTheme.SmallFont,
            Margin = new Padding(0, 4, 0, 2)
        };

        /// <summary>weight 為 0：依內容自動寬度；大於 0：分配剩下的寬度。</summary>
        private void AddColumn(string header, int weight)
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
        }

        /// <summary>日誌檔名開頭的啟動時間，例如 Simulant-20261213-143127.log → 2026-12-13 14:31:27。</summary>
        private static string RunStarted(string path)
        {
            var name = Path.GetFileName(path);
            const int length = 15; // yyyyMMdd-HHmmss
            if (name.Length >= LogFileFormat.FilePrefix.Length + length &&
                DateTime.TryParseExact(name.Substring(LogFileFormat.FilePrefix.Length, length), "yyyyMMdd-HHmmss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var started))
                return started.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            return name;
        }

        // ── 重播檔清單 ──

        private async Task LoadReplaysAsync()
        {
            var directory = _host.ResolveReplayDirectory();
            List<ReplayRow> rows;
            try
            {
                rows = await Task.Run(() => ReadReplays(directory));
            }
            catch (Exception)
            {
                rows = new List<ReplayRow>();
            }

            if (IsDisposed || Disposing)
                return;

            foreach (var row in rows)
            {
                var index = _grid.Rows.Add(false, row.Row.Started, row.Row.Preset, row.Row.Result);
                _grid.Rows[index].Tag = row;
            }

            if (_grid.Rows.Count > 0)
                _grid.Rows[0].Cells[0].Value = true;
            _lblReplays.Text = rows.Count > 0
                ? "重播檔（點一下切換要不要附上，新的在上）："
                : "重播檔：沒有";
            _lblReplays.ForeColor = rows.Count > 0 ? WorkbenchTheme.Text : WorkbenchTheme.Muted;
            UpdateState();
        }

        /// <summary>所有區域的重播檔（含永久保留），新的在上；讀不了的跳過。</summary>
        private static List<ReplayRow> ReadReplays(string directory)
        {
            var rows = new List<ReplayRow>();
            foreach (var entry in ReplayLibrary.List(directory))
            {
                try
                {
                    rows.Add(new ReplayRow { Path = entry.Path, Row = ReplaySummary.Read(entry.Path).Describe() });
                }
                catch (Exception)
                { /* 壞掉或正在寫入的檔案不列出。 */
                }
            }

            return rows;
        }

        private IEnumerable<ReplayRow> CheckedReplays()
            => _grid.Rows.Cast<DataGridViewRow>()
                .Where(row => row.Cells[0].Value is bool value && value)
                .Select(row => row.Tag as ReplayRow)
                .Where(row => row != null);

        // ── 狀態與打包 ──

        private List<BugReportAttachment> Attachments()
        {
            var attachments = new List<BugReportAttachment>();
            if (_chkCurrentLog.Checked)
                attachments.AddRange(_currentLogs.Select(path => new BugReportAttachment { Path = path, Folder = "logs" }));
            if (_chkPreviousLog.Checked)
                attachments.AddRange(_previousLogs.Select(path => new BugReportAttachment { Path = path, Folder = "logs" }));
            attachments.AddRange(CheckedReplays().Select(row => new BugReportAttachment
            {
                Path = row.Path,
                Folder = "replays",
                Note = row.Row.Started + "　" + row.Row.Preset + "　" + row.Row.Result
            }));
            return attachments;
        }

        private void UpdateState()
        {
            long total = 0;
            foreach (var attachment in Attachments())
            {
                try
                {
                    total += new FileInfo(attachment.Path).Length;
                }
                catch (Exception)
                { /* 檔案剛被刪掉：打包時會記成無法附上。 */
                }
            }

            _lblSize.Text = "選取的檔案共 " + FormatSize(total) + "（壓縮前）";
            _btnCreate.Enabled = !_packing && !string.IsNullOrWhiteSpace(_txtDescription.Text);
            _btnCancel.Enabled = !_packing;
            _txtDescription.ReadOnly = _txtSteps.ReadOnly = _packing;
            _chkState.Enabled = !_packing;
            _chkCurrentLog.Enabled = !_packing && _currentLogs.Count > 0;
            _chkPreviousLog.Enabled = !_packing && _previousLogs.Count > 0;
        }

        private static string UserProfileFolder()
        {
            try
            {
                return System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>1 MB 以上用 MB（一位小數），以下用 KB，避免小檔案顯示成 0.0 MB。</summary>
        private static string FormatSize(long bytes)
            => bytes >= 1024 * 1024
                ? (bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB"
                : Math.Ceiling(bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";

        private async Task CreateReportAsync()
        {
            if (_packing || string.IsNullOrWhiteSpace(_txtDescription.Text))
                return;

            var content = new BugReportContent
            {
                CreatedAt = DateTime.Now,
                Description = _txtDescription.Text,
                Steps = _txtSteps.Text,
                Environment = _host.DescribeEnvironment()
                    // 這一行是給日誌檔讀者的說明，回報裡用不到。
                    .Where(line => !line.StartsWith("追蹤訊息", StringComparison.Ordinal))
                    .Concat(new[] { "客戶端版本：" + ClientLayout.Active.DisplayName })
                    .ToList(),
                State = _chkState.Checked ? _state : null,
                Attachments = Attachments(),
                UserProfile = UserProfileFolder()
            };
            var reports = Path.Combine(_logDirectory, BugReport.FolderName);
            var fileLog = _host.FileLog;

            _packing = true;
            _lblStatus.Text = "打包中…";
            UpdateState();
            try
            {
                var path = await Task.Run(() =>
                {
                    // 模擬進行中也能建立：先等日誌佇列寫進檔案，回報才看得到最新的紀錄。
                    fileLog?.Drain(500);
                    var created = BugReport.Create(content, reports);
                    BugReport.Prune(reports, BugReport.Keep);
                    return created;
                });

                long size = 0;
                try
                {
                    size = new FileInfo(path).Length;
                }
                catch (Exception)
                { /* 只影響顯示的大小。 */
                }

                _host.LogRuntime("已建立回報檔：" + Path.GetFileName(path) + "（" + FormatSize(size) + "）");
                try
                {
                    Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "/select,\"" + path + "\"", UseShellExecute = true });
                }
                catch (Exception error)
                {
                    _host.LogWarning("無法開啟回報檔所在的資料夾：" + error.Message);
                }

                _packing = false;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception error)
            {
                _packing = false;
                _lblStatus.Text = string.Empty;
                _host.LogWarning("建立回報檔失敗：" + error.Message);
                if (!IsDisposed)
                {
                    UpdateState();
                    MessageBox.Show(this, "建立回報檔失敗：" + error.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _toolTip.Dispose();
            base.Dispose(disposing);
        }
    }
}
