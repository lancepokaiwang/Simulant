using Simulant.SimReplay;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.UI
{
    internal sealed partial class ReplayControlForm
    {
        private static readonly double[] Rates = { 0.25, 0.5, 1, 2 };
        private readonly ComboBoxEx _rates = Selector("播放速度");
        private readonly ComboBoxEx _roles = Selector("追蹤隊員");
        private readonly ComboBoxEx _events = Selector("重播事件");
        private readonly Panel _map = new DoubleBufferedPanel { Dock = DockStyle.Right, Width = 158, Visible = false };
        private readonly Stopwatch _preview = new Stopwatch();
        private bool _previewActive;

        private void EndPreview()
        {
            _previewActive = false;
            _preview.Reset();
        }

        private ButtonEx _death;
        private ReplayMarker[] _deaths;
        private double _previewFrom, _previewTo, _previewElapsed, _speed = 1;
        private int Slot => _roles.SelectedIndex - 1;

        private static ComboBoxEx Selector(string label) => new ComboBoxEx
        {
            DropDownStyle = ComboBoxStyle.DropDownList, IgnoreWheelWhenClosed = true,
            Dock = DockStyle.Fill, Margin = new Padding(0, 1, 6, 0), Font = WorkbenchTheme.SmallFont,
            IntegralHeight = false, MaxDropDownItems = 15, AccessibleName = label
        };

        private void ProtectList(ComboBoxEx box)
        {
            box.DropDown += (sender, e) =>
            {
                BeginInvoke((Action)(() =>
                {
                    if (!IsDisposed && !box.IsDisposed && box.DroppedDown)
                        ScrollBarTheme.RaiseComboList(box.Handle);
                }));
            };
        }

        private Control BuildReviewControls(Action<double> setRate)
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 32, ColumnCount = 4, RowCount = 1 };
            foreach (var width in new[] { 90, 112, 135 })
                panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, width));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _rates.Items.AddRange(new object[] { "0.25×", "0.5×", "1×", "2×" });
            _rates.SelectedIndex = 2;
            _rates.SelectionChangeCommitted += (sender, e) =>
            {
                if (_rates.SelectedIndex < 0) return;
                if (_previewActive)
                {
                    _previewElapsed += _preview.Elapsed.TotalSeconds * _speed;
                    _preview.Reset();
                    if (!_state.Paused) _preview.Start();
                }
                _speed = Rates[_rates.SelectedIndex];
                setRate?.Invoke(_speed);
            };
            _roles.Items.Add("追蹤隊員");
            var size = _model.Track?.PartySize ?? 0;
            for (var i = 0; i < size; i++)
                _roles.Items.Add(ReplayRoles.Slot(i, size));
            _roles.SelectedIndex = 0;
            _roles.Enabled = size > 0;
            _roles.SelectionChangeCommitted += (sender, e) =>
            {
                EndPreview();
                _map.Visible = Slot >= 0;
                UpdateReview();
            };
            _map.Paint += DrawParty;
            _events.Items.Add("事件  ·  陣亡／失誤／技能");
            _events.Items.AddRange(_model.RecordedMarkers.Cast<object>().ToArray());
            _events.SelectedIndex = 0;
            _events.Enabled = _events.Items.Count > 1;
            _events.DropDownWidth = 440;
            _events.SelectionChangeCommitted += (sender, e) =>
            {
                if (!(_events.SelectedItem is ReplayMarker item)) return;
                if (item.Picture != null)
                {
                    ShowPicture(item);
                    return;
                }
                if (item.DeathSlot >= 0) ReviewDeath(item);
                else
                {
                    EndPreview();
                    _syncedChapter = null;
                    _seek?.Invoke(item.T, ReplaySeek.ChapterPauseLead, item.Text, false);
                }
            };
            _deaths = _model.RecordedMarkers.Where(m => m.DeathSlot >= 0).OrderBy(m => m.T).ToArray();
            _death = MakeButton("死亡前 10 秒", ButtonTone.Repeat, (sender, e) =>
            {
                var item = DeathAtCursor();
                if (item != null) ReviewDeath(item);
            });
            _death.Enabled = _deaths.Length > 0;
            _toolTip.SetToolTip(_rates, "調整重播時間軸速度");
            _toolTip.SetToolTip(_roles, "選擇隊員查看位置、面向與最近三秒的軌跡。選回第一列關閉。");
            _toolTip.SetToolTip(_death, "回看追蹤對象最近一次陣亡。尚未陣亡時選下一次，也可從事件清單指定。");
            _toolTip.SetToolTip(_map, "上北下南，亮點為追蹤對象，灰點為其他隊員。走位回看使用原始紀錄。");
            panel.Controls.Add(_rates, 0, 0);
            panel.Controls.Add(_roles, 1, 0);
            panel.Controls.Add(_death, 2, 0);
            panel.Controls.Add(_events, 3, 0);
            return panel;
        }

        private Form _pictureWindow;

        private void ShowPicture(ReplayMarker item)
        {
            try
            {
                var file = new System.IO.FileInfo(item.Picture);
                if (!file.Exists || file.Length > 64 * 1024 * 1024 ||
                    !ReplayPictures.Plain(file.DirectoryName) || !ReplayPictures.Plain(file.FullName))
                    throw new System.IO.IOException("截圖已移動或無法讀取。");
                using (var source = Image.FromFile(file.FullName))
                {
                    if ((long)source.Width * source.Height > 34000000)
                        throw new System.IO.IOException("截圖尺寸過大。");
                    var area = Screen.FromControl(this).WorkingArea;
                    var scale = Math.Min(1.0, Math.Min(area.Width * 0.8 / source.Width, area.Height * 0.75 / source.Height));
                    _pictureWindow?.Dispose();
                    var view = new FormEx
                    {
                        Text = item.ToString(), StartPosition = FormStartPosition.CenterScreen,
                        ClientSize = new Size((int)(source.Width * scale), (int)(source.Height * scale)),
                        ShowInTaskbar = false, KeyPreview = true, TopMost = true
                    };
                    _pictureWindow = view;
                    var copy = new Bitmap(source);
                    view.Disposed += (s, e) => copy.Dispose();
                    view.Controls.Add(new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = copy });
                    view.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) view.Close(); };
                    view.Show(this);
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "無法開啟失誤截圖", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private ReplayMarker DeathAtCursor()
        {
            var eligible = _deaths.Where(m => Slot < 0 || m.DeathSlot == Slot);
            return eligible.LastOrDefault(m => m.T <= CursorT) ?? eligible.FirstOrDefault();
        }

        private void ReviewDeath(ReplayMarker item)
        {
            _previewFrom = ReplayReview.BeforeDeath(item.T);
            _previewTo = item.T;
            _previewElapsed = 0;
            EndPreview();
            if (item.DeathSlot + 1 < _roles.Items.Count)
            {
                _roles.SelectedIndex = item.DeathSlot + 1;
                _map.Visible = true;
                _previewActive = true;
                _preview.Restart();
            }
            _syncedChapter = null;
            _seek?.Invoke(_previewFrom, 0, item.Text + "前回看", true);
        }

        private void UpdateReview()
        {
            _death.Enabled = DeathAtCursor() != null;
            if (_previewActive)
            {
                if (_state.Paused) _preview.Stop();
                else _preview.Start();
                if (_previewElapsed + _preview.Elapsed.TotalSeconds * _speed > _previewTo - _previewFrom + 1)
                    EndPreview();
            }
            if (_map.Visible) _map.Invalidate();
        }

        private void DrawParty(object sender, PaintEventArgs e)
        {
            var track = _model.Track;
            var slot = Slot;
            if (track == null || slot < 0) return;
            var preview = _previewActive;
            var time = preview ? Math.Min(_previewTo, _previewFrom + _previewElapsed + _preview.Elapsed.TotalSeconds * _speed) : CursorT;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var w = _map.ClientSize.Width;
            var h = _map.ClientSize.Height;
            var radius = Math.Min(w - 12, h - 40) / 2f;
            if (radius <= 0 || !track.TryParty(slot, time, out var focus)) return;
            var midX = w / 2f;
            var midY = h / 2f;
            PointF Map(TrackPoint point) => new PointF(midX + (point.Position.X - 100) * radius / 20,
                midY + (point.Position.Y - 100) * radius / 20);
            using (var grid = new Pen(WorkbenchTheme.Stroke))
            {
                g.DrawEllipse(grid, midX - radius, midY - radius, 2 * radius, 2 * radius);
                g.DrawLine(grid, midX - radius, midY, midX + radius, midY);
                g.DrawLine(grid, midX, midY - radius, midX, midY + radius);
            }
            using (var path = new Pen(WorkbenchTheme.Mint, 2))
            {
                var prev = focus;
                for (var i = 1; i <= 30; i++)
                {
                    if (!track.TryParty(slot, time - i * 0.1, out var old)) break;
                    if (System.Numerics.Vector3.Distance(prev.Position, old.Position) > 6) break;
                    g.DrawLine(path, Map(prev), Map(old));
                    prev = old;
                }
            }
            for (var i = 0; i < track.PartySize; i++)
            {
                if (i == slot || !track.TryParty(i, time, out var other)) continue;
                var p = Map(other);
                g.FillEllipse(other.Flag ? Brushes.Silver : Brushes.IndianRed, p.X - 3, p.Y - 3, 6, 6);
            }
            var at = Map(focus);
            var color = focus.Flag ? WorkbenchTheme.Mint : WorkbenchTheme.PaleRed;
            using (var brush = new SolidBrush(color))
            using (var pen = new Pen(color, 2))
            {
                g.FillEllipse(brush, at.X - 5, at.Y - 5, 10, 10);
                g.DrawLine(pen, at.X, at.Y, at.X + 11 * (float)Math.Sin(focus.Heading), at.Y + 11 * (float)Math.Cos(focus.Heading));
            }
            var hp = focus.Flag ? focus.Hp + " / " + focus.MaxHp : "陣亡";
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, (preview ? "走位回看 " : "追蹤 ") + ReplaySummary.LengthText(time), WorkbenchTheme.SmallFont,
                new Rectangle(0, 0, w, 19), WorkbenchTheme.Text, flags);
            TextRenderer.DrawText(g, ReplayRoles.Slot(slot, track.PartySize) + "  " + hp, WorkbenchTheme.SmallFont,
                new Rectangle(0, h - 20, w, 20), color, flags);
        }
    }
}
