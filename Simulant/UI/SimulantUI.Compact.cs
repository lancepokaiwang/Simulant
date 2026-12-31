using System;
using System.Drawing;
using System.Windows.Forms;

namespace Simulant.UI
{
    // 繁中服分支（2026-12-13）：使用者覺得主視窗按鈕太多、太大。在原作者的版面建好之後調整，不改 Designer：
    // - 上方：「重試連線」併進連線狀態（點狀態文字就重試），防火牆改成小開關，按鈕高 28。
    // - 左側：「選擇區域」併進區域卡片（點卡片就選），按鈕高 28。區域 ID 欄位保留（可以直接輸入編號）。
    // 原本的按鈕物件（btnInitPlugin、btnSelectTerritory）仍然存在、只是隱藏，啟用條件照原本的程式計算，這裡沿用。
    public partial class SimulantUI
    {
        private const string ConnectionTip = "點一下重試連線。外掛會自動連線遊戲；需要重試時，請先關閉防火牆並完成清理。";
        private float? _connectionWidth; // 欄寬加大前的值；null 表示沒有加大。
        private LabelEx _lblChooseTerritory;
        private ToolTip _compactToolTip;

        private void ApplyCompactLayout()
        {
            _compactToolTip = new ToolTip(components);

            // ── 上方 ──
            frame.RowStyles[0] = new RowStyle(SizeType.Absolute, 62F);
            headerCard.Padding = new Padding(14, 8, 14, 8);
            headerRow.ColumnStyles[0] = new ColumnStyle(SizeType.Absolute, 44F);
            headerRow.ColumnStyles[2] = new ColumnStyle(SizeType.Absolute, 132F);
            headerRow.ColumnStyles[3] = new ColumnStyle(SizeType.Absolute, 0F);
            headerRow.ColumnStyles[4] = new ColumnStyle(SizeType.Absolute, 142F);
            headerRow.ColumnStyles[5] = new ColumnStyle(SizeType.Absolute, 80F);
            headerRow.ColumnStyles[6] = new ColumnStyle(SizeType.Absolute, 56F);
            btnInitPlugin.Visible = false;
            lblConnection.Margin = new Padding(0, 0, 10, 0);
            lblConnection.AccessibleName = "連線狀態（點一下重試連線）";
            lblConnection.Click += (sender, e) =>
            {
                if (_host != null && btnInitPlugin.Enabled)
                    btnInitPlugin_Click(sender, e);
            };
            _compactToolTip.SetToolTip(lblConnection, ConnectionTip);

            chkToggleFirewall.Style = CheckBoxStyle.Switch;
            chkToggleFirewall.Appearance = Appearance.Normal;
            chkToggleFirewall.TextAlign = ContentAlignment.MiddleLeft;
            chkToggleFirewall.Margin = new Padding(0, 3, 8, 3);
            _compactToolTip.SetToolTip(chkToggleFirewall, "開啟後才能載入區域與開始模擬；關閉時會清理模擬的實體與場地。");
            btnResetPlayerConditions.Margin = new Padding(0, 3, 8, 3);
            btnMenu.Margin = new Padding(0, 3, 0, 3);
            _compactToolTip.SetToolTip(btnResetPlayerConditions, "角色卡住不能動時，重設遊戲裡角色的狀態。");

            // ── 左側：區域卡片 ──
            btnSelectTerritory.Visible = false;
            mapPicker.ColumnStyles[1] = new ColumnStyle(SizeType.Absolute, 0F);
            _lblChooseTerritory = new LabelEx
            {
                Text = "選擇 ›",
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                Tone = LabelTone.Muted
            };
            mapText.ColumnCount = 2;
            mapText.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            mapText.Controls.Add(_lblChooseTerritory, 1, 0);
            foreach (var part in new Control[] { mapDetails, mapText, lblZoneName, lblTerritory, _lblChooseTerritory })
            {
                part.Click += (sender, e) =>
                {
                    if (btnSelectTerritory.Enabled)
                        btnSelectTerritory_Click(sender, e);
                };
                _compactToolTip.SetToolTip(part, "點一下選擇區域");
            }
            btnSelectTerritory.EnabledChanged += (sender, e) => UpdateRegionCard();
            UpdateRegionCard();

            // ── 左側：按鈕高 28 ──
            sidebar.RowStyles[3] = new RowStyle(SizeType.Absolute, 28F);
            sidebar.RowStyles[7] = new RowStyle(SizeType.Absolute, 28F);
            spawnPicker.RowStyles[0] = new RowStyle(SizeType.Absolute, 28F);
        }

        /// <summary>連線狀態：前面一個圓點，可以重試時後面加「↻」並顯示手形游標。</summary>
        private void UpdateConnectionChip(string state)
        {
            var canRetry = btnInitPlugin.Enabled;
            lblConnection.Text = "● " + state + (canRetry ? "  ↻" : string.Empty);
            lblConnection.Cursor = canRetry ? Cursors.Hand : Cursors.Default;

            // 同時開著兩個以上遊戲時文字比較長，欄寬跟著文字加大，滑鼠停在上面看得到是哪一個、怎麼切換。
            var notice = _host.GameClientNoticeText;
            var column = headerRow.ColumnStyles[2];
            if (notice != null)
            {
                // 原本的欄寬可能已經依 DPI 縮放過，記下來還原，不寫死 132。
                // 用標籤自己的 GetPreferredSize 量：TextRenderer 和標籤的繪字方式不同，量出來偏窄會換行。
                if (!_connectionWidth.HasValue)
                    _connectionWidth = column.Width;
                column.Width = Math.Max(_connectionWidth.Value,
                    lblConnection.GetPreferredSize(Size.Empty).Width + lblConnection.Margin.Horizontal + 6);
            }
            else if (_connectionWidth.HasValue)
            {
                column.Width = _connectionWidth.Value;
                _connectionWidth = null;
            }

            var tip = notice == null ? ConnectionTip : notice + Environment.NewLine + Environment.NewLine + ConnectionTip;
            if (_compactToolTip.GetToolTip(lblConnection) != tip)
            {
                // 預設 5 秒就消失，同時開著兩個遊戲的提示來不及看完。
                _compactToolTip.AutoPopDelay = notice == null ? 5000 : 30000;
                _compactToolTip.SetToolTip(lblConnection, tip);
            }
        }

        private void UpdateRegionCard()
        {
            var enabled = btnSelectTerritory.Enabled;
            var cursor = enabled ? Cursors.Hand : Cursors.Default;
            mapDetails.Cursor = cursor;
            mapText.Cursor = cursor;
            lblZoneName.Cursor = cursor;
            lblTerritory.Cursor = cursor;
            _lblChooseTerritory.Cursor = cursor;
            _lblChooseTerritory.Visible = enabled;
        }
    }
}
