using Simulant.Core.Entity;
using Simulant.Game.FFCS.Client.Game.Character;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>手动生成玩家时只选择常用属性，其余外观由当前玩家提供。</summary>
    internal sealed class NetworkPlayerForm : FormEx
    {
        private static readonly string[] JobNames =
        {
            "冒險者",
            "劍術師",
            "格鬥家",
            "斧術師",
            "槍術師",
            "弓箭手",
            "幻術師",
            "咒術師",
            "刻木匠",
            "鍛鐵匠",
            "鑄甲匠",
            "雕金匠",
            "製革匠",
            "裁衣匠",
            "鍊金術士",
            "烹調師",
            "採礦工",
            "園藝工",
            "捕魚人",
            "騎士",
            "武僧",
            "戰士",
            "龍騎士",
            "吟遊詩人",
            "白魔法師",
            "黑魔法師",
            "秘術師",
            "召喚師",
            "學者",
            "雙劍師",
            "忍者",
            "機工士",
            "暗黑騎士",
            "占星術士",
            "武士",
            "赤魔法師",
            "青魔法師",
            "絕槍戰士",
            "舞者",
            "釤鐮客",
            "賢者",
            "蝰蛇劍士",
            "繪靈法師"
        };

        private readonly ComboBox _job = new ComboBoxEx
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill
        };
        private readonly NumericTextBoxEx _level = new NumericTextBoxEx
        {
            Minimum = 1,
            Maximum = 255,
            Width = 90
        };
        private readonly TextBox _name = new TextBoxEx
        {
            Dock = DockStyle.Fill
        };
        private readonly CheckBox _jobEquipment = new CheckBoxEx
        {
            Text = "優先使用職業預設裝備",
            Checked = true,
            AutoSize = true
        };
        private readonly Label _equipmentHint = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(420, 0)
        };

        internal NetworkPlayerForm(Job initialJob, byte initialLevel, NetworkPlayerSpawnSpec previous)
        {
            Text = "生成網路玩家";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Font;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(14);

            var layout = new TableLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                ColumnCount = 2
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
            var introduction = new Label
            {
                Text = "角色將在你面前生成並保留，直到手動清理或退出模擬。\n外貌和飾品複製自身，裝備可選擇職業套裝。",
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 12)
            };
            layout.Controls.Add(introduction, 0, 0);
            layout.SetColumnSpan(introduction, 2);
            AddField(layout, 1, "職業", _job);
            AddField(layout, 2, "等級", _level);
            AddField(layout, 3, "名字", _name);
            var nameHint = new Label
            {
                Text = "名字留空時使用“模擬 + 職業名”。",
                AutoSize = true
            };
            layout.Controls.Add(nameHint, 1, 4);
            layout.Controls.Add(_jobEquipment, 0, 5);
            layout.SetColumnSpan(_jobEquipment, 2);
            layout.Controls.Add(_equipmentHint, 0, 6);
            layout.SetColumnSpan(_equipmentHint, 2);

            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 14, 0, 0)
            };
            var cancel = new ButtonEx
            {
                Text = "取消",
                AutoSize = true,
                DialogResult = DialogResult.Cancel
            };
            var create = new ButtonEx
            {
                Text = "生成",
                Tone = ButtonTone.Primary,
                AutoSize = true,
                DialogResult = DialogResult.OK
            };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(create);
            layout.Controls.Add(buttons, 0, 7);
            layout.SetColumnSpan(buttons, 2);
            Controls.Add(layout);
            AcceptButton = create;
            CancelButton = cancel;

            for (var i = 1; i < JobNames.Length; i++)
                _job.Items.Add($"{JobNames[i]}（{(Job)i}）");

            var selectedJob = (int)(previous?.Job ?? initialJob);
            _job.SelectedIndex = selectedJob > 0 && selectedJob < JobNames.Length ? selectedJob - 1 : (int)Job.PLD - 1;
            _level.Value = Math.Max(1, (int)(previous?.Level ?? initialLevel));
            _name.Text = previous?.Name ?? string.Empty;
            _jobEquipment.Checked = previous?.UseJobEquipment ?? true;
            _job.SelectedIndexChanged += (_, __) => UpdateEquipmentHint();
            _jobEquipment.CheckedChanged += (_, __) => UpdateEquipmentHint();
            UpdateEquipmentHint();
        }

        internal NetworkPlayerSpawnSpec GetSpec()
        {
            var job = (Job)(_job.SelectedIndex + 1);
            return new NetworkPlayerSpawnSpec
            {
                Job = job,
                Level = (byte)_level.Value,
                Name = string.IsNullOrWhiteSpace(_name.Text) ? "模擬" + JobNames[(int)job] : _name.Text.Trim(),
                UseJobEquipment = _jobEquipment.Checked
            };
        }

        private void UpdateEquipmentHint()
        {
            var job = (Job)(_job.SelectedIndex + 1);
            _equipmentHint.Text = _jobEquipment.Checked && JobEquipment.Sets.ContainsKey(job)
                ? "使用該職業的幻境·秘影武器與 99 級左側藍裝護甲。"
                : "複製自身全部裝備；武器外觀可能與所選職業不同。";
        }

        private static void AddField(TableLayoutPanel layout, int row, string title, Control input)
        {
            layout.Controls.Add(new Label
            {
                Text = title,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 12, 6)
            }, 0, row);
            input.Margin = new Padding(0, 4, 0, 4);
            layout.Controls.Add(input, 1, row);
        }
    }
}
