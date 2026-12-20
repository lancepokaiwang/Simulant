using Simulant.Game.Data;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Simulant.UI
{
    // 繁中服分支：整個主面板共用一張副本圖，各控制項只畫自己所在的區域。
    public partial class SimulantUI
    {
        private readonly DutyArtwork _dutyArtwork = new DutyArtwork();

        private void BindDutyBackground()
        {
            BindSurface(frame);
            SizeChanged += (_, __) => RefreshDutyBackground();
            Disposed += (_, __) => _dutyArtwork.Dispose();

            void BindSurface(Control control)
            {
                if (control is Label)
                {
                    control.BackColor = Color.Transparent;
                    return;
                }
                if (!(control is Panel || control is SplitContainer || control is PresetControl ||
                    control is LogView || control is SimulantMark))
                    return;

                // 連續練習與種子欄有自己的外框（含指定種子的黃色提醒），不可蓋掉。
                if (!presetControl.IsPracticeField(control))
                    control.Paint += PaintDutySurface;
                if (control is SplitContainer split)
                    split.SplitterMoved += (_, __) => RefreshDutyBackground();
                if (control is ScrollPanelEx)
                    return;

                foreach (Control child in control.Controls)
                    BindSurface(child);
            }
        }

        private void UpdateDutyBackground(uint imageId)
        {
            var previous = _dutyArtwork.ImageId;
            try
            {
                _dutyArtwork.Select(imageId, id => GameIcon.Load(GameDataService.Instance, id));
            }
            catch (Exception error)
            {
                _host?.LogWarning("讀取副本背景失敗：" + error.Message);
            }
            if (previous != _dutyArtwork.ImageId)
            {
                presetControl.SetDutyBackground(_dutyArtwork.ImageId != 0);
                frame.Invalidate(true);
            }
        }

        private void RefreshDutyBackground()
        {
            if (_dutyArtwork.ImageId != 0)
                frame.Invalidate(true);
        }

        private void PaintDutySurface(object sender, PaintEventArgs e)
        {
            var control = (Control)sender;
            if (!DrawDutyBackground(control, e.Graphics))
                return;

            if (control is PanelEx && control.Width > 1 && control.Height > 1)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = WorkbenchTheme.RoundedRect(new RectangleF(0.5F, 0.5F, control.Width - 1, control.Height - 1), 12))
                using (var border = new Pen(Color.FromArgb(65, 162, 186, 219)))
                    e.Graphics.DrawPath(border, path);
            }
        }

        internal static bool DrawDutyBackground(Control control, Graphics graphics)
        {
            var tile = control.ClientRectangle;
            for (var node = control; node != null; node = node.Parent)
            {
                if (node is SimulantUI ui)
                {
                    if (ui._dutyArtwork.ImageId == 0)
                        return false;
                    ui._dutyArtwork.Draw(graphics, ui.ClientSize, tile);
                    return true;
                }
                tile.Offset(node.Location);
            }
            return false;
        }
    }

    public partial class PresetControl
    {
        internal bool IsPracticeField(Control control)
            => control == _numRepeat.Parent || control == _txtSeed.Parent;

        // 引數內容只透出固定的捲動視窗；不可把副本圖片畫進移動的表格。
        internal void SetDutyBackground(bool active)
        {
            _numRepeat.Parent.BackColor = _txtSeed.Parent.BackColor = active ? Color.Transparent : WorkbenchTheme.Field;
            optionsScroll.FixedBackdrop = active;
            optionsContent.BackColor = tableOptions.BackColor = active ? Color.Transparent : Color.Empty;
            rtbInfo.ShowBackdrop = active;
            rtbInfo.ForeColor = active ? WorkbenchTheme.Text : WorkbenchTheme.Muted;
        }
    }
}
