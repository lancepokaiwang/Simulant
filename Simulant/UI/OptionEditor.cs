using Simulant.Simulation;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>为预设和全局配置共用的 Option 列表生成、排列与清理控件。</summary>
    public sealed class OptionEditor
    {
        internal TableLayoutPanel Table { get; }

        private readonly ToolTip _toolTip;
        private bool _updating;
        internal event Action ValueChanged;

        public OptionEditor(TableLayoutPanel table, ToolTip toolTip)
        {
            Table = table ?? throw new ArgumentNullException(nameof(table));
            _toolTip = toolTip;
            Table.Dock = DockStyle.Top;
            Table.AutoSize = true;
            Table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Table.ColumnCount = 2;
            Table.ColumnStyles.Clear();
            Table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        }

        internal void Build(IEnumerable<SimOptionBase> options, Action<SimOptionBase> restore = null)
        {
            _updating = true;
            Table.SuspendLayout();

            try
            {
                Clear();

                var pages = options.Where(o => o?.Page != null).Select(o => o.Page).Distinct().ToArray();
                var pageRows = new List<(Control Control, string Page)>();
                ComboBoxEx picker = null;
                string section = null;
                foreach (var option in options)
                {
                    if (option == null || option.LegacyOnly)
                        continue;

                    if (option.Page != null && picker == null)
                    {
                        var label = new Label { Text = "機制設定 · 各層同步", UseMnemonic = false };
                        ApplyStyle(label);
                        picker = new ComboBoxEx { AccessibleName = "顯示哪個階段的機制設定", DropDownStyle = ComboBoxStyle.DropDownList };
                        ApplyStyle(picker);
                        foreach (var page in pages) picker.Items.Add($"顯示 {page} 設定");
                        Table.RowCount++;
                        Table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        Table.Controls.Add(label, 0, Table.RowCount - 1);
                        Table.Controls.Add(picker, 1, Table.RowCount - 1);
                    }
                    if (option.Section != null && section != option.Section)
                    {
                        section = option.Section;
                        var heading = new Label
                        {
                            Text = section, AutoSize = true, ForeColor = WorkbenchTheme.Accent,
                            Font = WorkbenchTheme.BodyFont, Margin = new Padding(0, 12, 0, 4),
                            BackColor = Color.Transparent, UseMnemonic = false
                        };
                        Table.RowCount++;
                        Table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        Table.Controls.Add(heading, 0, Table.RowCount - 1);
                        Table.SetColumnSpan(heading, 2);
                        if (option.Page != null) pageRows.Add((heading, option.Page));
                        _toolTip?.SetToolTip(heading, "同一機制的設定會同步到單一機制、完整階段與全程練習。");
                    }
                    option.CreateUI(this, _toolTip);
                    restore?.Invoke(option);
                    ObserveChanges(option.Control);
                    if (option.Page != null)
                    {
                        pageRows.Add((option.Label, option.Page));
                        if (option.Control != null) pageRows.Add((option.Control, option.Page));
                    }
                }
                if (picker != null)
                {
                    picker.SelectedIndexChanged += (_, __) =>
                    {
                        if (picker.SelectedIndex < 0 || Table.IsDisposed) return;
                        Table.SuspendLayout();
                        try
                        {
                            foreach (var row in pageRows)
                                row.Control.Visible = row.Page == pages[picker.SelectedIndex];
                        }
                        finally { Table.ResumeLayout(true); }
                    };
                    var start = options.FirstOrDefault(o => o.PropertyName == "StartPhase")?.Control as ComboBox;
                    picker.SelectedIndex = Math.Max(0, Math.Min(pages.Length - 1, start?.SelectedIndex ?? 0));
                }

                // 繁中服分支新增：依另一個選項鎖定的選項，在那個選項改變時更新。
                foreach (var option in options)
                {
                    var controller = option?.LockController?.Control;
                    if (controller == null)
                        continue;
                    var locked = option;
                    WhenChanged(controller, locked.ApplyLock);
                    locked.ApplyLock();
                }
            }
            finally
            {
                Table.ResumeLayout(true);
                _updating = false;
            }
        }

        internal void Clear()
        {
            var wasUpdating = _updating;
            _updating = true;
            try
            {
                var controls = new Control[Table.Controls.Count];
                Table.Controls.CopyTo(controls, 0);
                Table.Controls.Clear();

                foreach (var control in controls)
                {
                    // 多个选项卡可能共用提示组件，只移除当前编辑器的提示。
                    _toolTip?.SetToolTip(control, null);
                    control.Dispose();
                }

                Table.RowStyles.Clear();
                Table.RowCount = 1;
                Table.RowStyles.Add(new RowStyle(SizeType.Absolute, Table.LogicalToDeviceUnits(5)));
            }
            finally
            {
                _updating = wasUpdating;
            }
        }

        private void ObserveChanges(Control control)
        {
            if (control == null)
                return;

            if (control is ComboBox combo)
                combo.SelectedIndexChanged += OnValueChanged;
            else if (control is CheckBox check)
                check.CheckedChanged += OnValueChanged;
            else if (control is NumericTextBoxEx number)
                number.ValueChanged += OnValueChanged;
            else if (control is TextBox text)
                text.TextChanged += OnValueChanged;
            else
                foreach (Control child in control.Controls)
                    ObserveChanges(child);
        }

        private static void WhenChanged(Control control, Action action)
        {
            if (control is ComboBox combo)
                combo.SelectedIndexChanged += (sender, e) => action();
            else if (control is CheckBox check)
                check.CheckedChanged += (sender, e) => action();
        }

        private void OnValueChanged(object sender, EventArgs e)
        {
            if (!_updating)
                ValueChanged?.Invoke();
        }

        /// <summary>沿用预设选项的标签、间距和输入控件样式。</summary>
        internal void ApplyStyle(Control control)
        {
            if (control is Label)
            {
                control.Anchor = AnchorStyles.Left;
                control.AutoSize = true;
                control.Margin = Padding.Empty;
                control.BackColor = Table.BackColor == Color.Transparent ? Color.Transparent : Color.Empty;
                control.ForeColor = WorkbenchTheme.Muted;
                var padding = Table.LogicalToDeviceUnits(8);
                control.Padding = new Padding(0, padding, Table.LogicalToDeviceUnits(12), padding);
                return;
            }

            control.Dock = DockStyle.Fill;
            var margin = Table.LogicalToDeviceUnits(3);
            control.Margin = new Padding(0, margin, 0, margin);

            if (control is CheckBoxEx checkBox)
            {
                checkBox.Style = CheckBoxStyle.Switch;
                checkBox.Dock = DockStyle.None;
                checkBox.Anchor = AnchorStyles.Left;
                checkBox.AutoSize = true;
            }

            if (control is ComboBox comboBox)
            {
                comboBox.MaxDropDownItems = 8;
                comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
                comboBox.FormattingEnabled = true;
            }
        }
    }
}
