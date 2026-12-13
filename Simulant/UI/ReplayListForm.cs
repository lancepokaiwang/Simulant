using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>
    /// 重播清單（繁中服分支新增，模擬重播）：列出目前區域的重播檔，新的在上；選一場後按「重播」。
    /// 只讀每個檔案的開頭與結尾（<see cref="ReplaySummary"/>），不整個讀進來。
    /// </summary>
    internal sealed class ReplayListForm : FormEx
    {
        private readonly string _directory;
        private readonly DataGridViewEx _grid;
        private readonly ButtonEx _btnReplay;
        private readonly Label _lblEmpty;
        private readonly List<(string Path, ReplaySummary Summary)> _rows = new List<(string, ReplaySummary)>();

        internal ReplayListForm(string directory, uint territory)
        {
            _directory = directory;
            Text = "重播";
            Icon = PluginWindowIcon;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            Size = new Size(1040, 520);
            MinimumSize = new Size(640, 300);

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
                TabIndex = 0
            };
            _grid.RowTemplate.Height = 27;
            AddColumn("開始時間", 130);
            AddColumn("預設", 190);
            AddColumn("職能", 50);
            AddColumn("模式", 50);
            AddColumn("種子", 95);
            AddColumn("結果", 230);
            AddColumn("長度", 60);
            AddColumn("插件版本", 110);
            _grid.CellDoubleClick += (sender, e) =>
            {
                if (e.RowIndex >= 0)
                    Accept();
            };
            _grid.SelectionChanged += (sender, e) => _btnReplay.Enabled = SelectedIndex >= 0;

            _lblEmpty = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = WorkbenchTheme.Muted,
                Visible = false
            };

            _btnReplay = new ButtonEx { Text = "重播", Tone = ButtonTone.Start, Width = 110, Height = 32, Enabled = false };
            _btnReplay.Click += (sender, e) => Accept();
            var btnFolder = new ButtonEx { Text = "開啟資料夾", Width = 110, Height = 32 };
            btnFolder.Click += (sender, e) => OpenFolder();
            var btnCancel = new ButtonEx { Text = "取消", Width = 90, Height = 32, DialogResult = DialogResult.Cancel };
            CancelButton = btnCancel;

            var hint = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                ForeColor = WorkbenchTheme.Muted,
                Font = WorkbenchTheme.SmallFont,
                Text = "重播會照紀錄的模式、選項與種子重跑那一場；你本人旁觀，替身照當時的走位。",
                Margin = new Padding(0, 8, 0, 0)
            };
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.RightToLeft,
                Height = 48,
                Padding = new Padding(8)
            };
            buttons.Controls.Add(btnCancel);
            buttons.Controls.Add(_btnReplay);
            buttons.Controls.Add(btnFolder);
            buttons.Controls.Add(hint);

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 8, 8, 0) };
            body.Controls.Add(_grid);
            body.Controls.Add(_lblEmpty);
            Controls.Add(body);
            Controls.Add(buttons);

            LoadRows(territory);
        }

        /// <summary>選中的重播檔路徑；按「重播」關閉後有值。</summary>
        internal string SelectedPath { get; private set; }
        internal ReplaySummary SelectedSummary { get; private set; }

        private int SelectedIndex => _grid.SelectedRows.Count == 1 ? _grid.SelectedRows[0].Index : -1;

        private void AddColumn(string header, int weight)
            => _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                FillWeight = weight,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });

        private void LoadRows(uint territory)
        {
            var files = Directory.Exists(_directory)
                ? Directory.GetFiles(_directory, "*" + SimReplayFiles.Extension)
                    .Where(path => string.Equals(Path.GetExtension(path), SimReplayFiles.Extension, StringComparison.OrdinalIgnoreCase))
                    // 檔名開頭是開始時間：新的在上。
                    .OrderByDescending(path => Path.GetFileName(path), StringComparer.Ordinal)
                    .ToArray()
                : new string[0];

            var unreadable = 0;
            foreach (var path in files)
            {
                ReplaySummary summary;
                try
                {
                    summary = ReplaySummary.Read(path);
                }
                catch (Exception)
                {
                    unreadable++;
                    continue;
                }

                if (summary.Get("territory") != territory.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    continue;

                var row = summary.Describe();
                _rows.Add((path, summary));
                _grid.Rows.Add(row.Started, row.Preset, row.Role, row.Mode, row.Seed, row.Result, row.Length, row.Plugin);
            }

            if (_rows.Count == 0)
            {
                _grid.Visible = false;
                _lblEmpty.Visible = true;
                _lblEmpty.Text = "這個區域還沒有重播檔。開始模擬時會自動記錄，存放在日誌資料夾的 " + SimReplayFiles.FolderName + " 裡。" +
                    (unreadable > 0 ? $"\n（另有 {unreadable} 個檔案讀不出來。）" : string.Empty);
            }
            else if (_grid.Rows.Count > 0)
                _grid.Rows[0].Selected = true;
        }

        private void Accept()
        {
            var index = SelectedIndex;
            if (index < 0 || index >= _rows.Count)
                return;

            SelectedPath = _rows[index].Path;
            SelectedSummary = _rows[index].Summary;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void OpenFolder()
        {
            try
            {
                Directory.CreateDirectory(_directory);
                Process.Start(new ProcessStartInfo { FileName = _directory, UseShellExecute = true });
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "無法開啟資料夾：" + error.Message, "重播", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
