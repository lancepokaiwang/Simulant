using Simulant.Core.Changelog;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.UI
{
    /// <summary>更新說明用的網頁元件：顯示 <see cref="ChangelogHtml"/> 轉好的網頁，點連結用預設瀏覽器開（繁中服分支新增，版本更新說明）。</summary>
    internal static class ChangelogBrowser
    {
        internal static WebBrowser Create()
        {
            var browser = new WebBrowser
            {
                Dock = DockStyle.Fill,
                ScriptErrorsSuppressed = true,
                IsWebBrowserContextMenuEnabled = false,
                AllowWebBrowserDrop = false,
                WebBrowserShortcutsEnabled = true
            };
            browser.Navigating += (sender, e) =>
            {
                // DocumentText 會導到 about:blank；其他（點連結）都交給預設瀏覽器。
                if (e.Url == null || string.Equals(e.Url.Scheme, "about", StringComparison.OrdinalIgnoreCase))
                    return;
                e.Cancel = true;
                try
                {
                    Process.Start(new ProcessStartInfo(e.Url.AbsoluteUri) { UseShellExecute = true });
                }
                catch (Exception)
                {
                    // 沒有預設瀏覽器之類的情況：不做事，網頁本身不受影響。
                }
            };
            return browser;
        }

        internal static void Show(WebBrowser browser, string title, string markdown)
            => browser.DocumentText = ChangelogHtml.ToPage(title, markdown, ChangelogStyle.Default);
    }

    /// <summary>
    /// 第一次使用新版時跳出的更新說明（繁中服分支新增）：只有這一版的段落，下方「完整更新紀錄…」與「關閉」。非強制回應視窗。
    /// </summary>
    internal sealed class WhatsNewForm : FormEx
    {
        internal WhatsNewForm(string label, ChangelogSection section, Action openChangelog)
        {
            if (section == null)
                throw new ArgumentNullException(nameof(section));

            Text = "仿生石繁中版 " + label + " 更新說明";
            Icon = PluginWindowIcon;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            Size = new Size(760, 620);
            MinimumSize = new Size(480, 360);

            var heading = new Label
            {
                Text = "仿生石繁中版 " + label + (section.Date == null ? string.Empty : "（" + section.Date + "）") + " 的更新內容",
                Dock = DockStyle.Fill,
                AutoSize = true,
                Font = WorkbenchTheme.SectionFont,
                ForeColor = WorkbenchTheme.Text,
                Padding = new Padding(10, 10, 10, 6)
            };

            var browser = ChangelogBrowser.Create();
            ChangelogBrowser.Show(browser, Text, section.Body);

            var full = new ButtonEx { Text = "完整更新紀錄…", Tone = ButtonTone.Default, AutoSize = true, Font = WorkbenchTheme.SmallFont, Margin = new Padding(4) };
            // 打開更新紀錄頁面也算看過，這個視窗一起關掉。
            full.Click += (sender, e) =>
            {
                openChangelog?.Invoke();
                Close();
            };
            var close = new ButtonEx { Text = "關閉", Tone = ButtonTone.Primary, AutoSize = true, Font = WorkbenchTheme.SmallFont, Margin = new Padding(4) };
            close.Click += (sender, e) => Close();
            AcceptButton = close;
            CancelButton = close;

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(6)
            };
            buttons.Controls.Add(close);
            buttons.Controls.Add(full);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(browser, 0, 1);
            layout.Controls.Add(buttons, 0, 2);
            Controls.Add(layout);
        }
    }

    /// <summary>更新紀錄頁面（繁中服分支新增）：左邊版本清單（新的在上），右邊選到那一版的內容。主選單「更新 → 更新紀錄…」。</summary>
    internal sealed class ChangelogForm : FormEx
    {
        private readonly ChangelogDocument _document;
        private readonly WebBrowser _browser;
        private readonly ListBox _versions;

        internal ChangelogForm(ChangelogDocument document, string currentLabel)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));

            Text = "仿生石繁中版 更新紀錄";
            Icon = PluginWindowIcon;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(980, 660);
            MinimumSize = new Size(640, 400);

            _versions = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = WorkbenchTheme.Surface,
                ForeColor = WorkbenchTheme.Text,
                Font = WorkbenchTheme.BodyFont,
                IntegralHeight = false
            };
            foreach (var section in _document.Sections)
                _versions.Items.Add(section.Date == null ? section.Label : section.Label + "（" + section.Date + "）");
            _versions.SelectedIndexChanged += (sender, e) => ShowSelected();

            _browser = ChangelogBrowser.Create();

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(6) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.Controls.Add(_versions, 0, 0);
            layout.Controls.Add(_browser, 1, 0);
            Controls.Add(layout);

            var index = _document.Sections.ToList().FindIndex(section => string.Equals(section.Label, currentLabel, StringComparison.Ordinal));
            if (_versions.Items.Count != 0)
                _versions.SelectedIndex = index < 0 ? 0 : index;
        }

        private void ShowSelected()
        {
            var index = _versions.SelectedIndex;
            if (index < 0 || index >= _document.Sections.Count)
                return;
            // 版本名稱在左邊的清單；右邊只放內容（「### 新增」等小節）。
            ChangelogBrowser.Show(_browser, Text, _document.Sections[index].Body);
        }
    }
}
