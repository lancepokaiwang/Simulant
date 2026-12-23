using System;
using System.Drawing;
using System.Windows.Forms;

namespace Simulant.UI
{
    public class RichTextBoxEx : RichTextBox
    {
        // 繁中服分支：副本說明使用 RichEdit 的透明視窗，保留文字選取、複製和捲軸。
        private bool _showBackdrop;

        internal bool ShowBackdrop
        {
            set
            {
                if (_showBackdrop == value)
                    return;
                _showBackdrop = value;
                if (IsHandleCreated)
                    RecreateHandle();
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                if (_showBackdrop)
                    parameters.ExStyle |= 0x20; // WS_EX_TRANSPARENT
                return parameters;
            }
        }

        protected override void OnVScroll(EventArgs e)
        {
            base.OnVScroll(e);
            // RichEdit 會先捲動既有像素，只重畫新露出的文字。副本圖固定在視窗上，必須整塊重新合成。
            if (_showBackdrop)
                Invalidate();
        }

        private const int WmPaint = 0x000F, WmEraseBackground = 0x0014, WmPrintClient = 0x0318;
        private bool _paintingBackdrop;

        protected override void WndProc(ref Message m)
        {
            if (_showBackdrop && !_paintingBackdrop)
            {
                if (m.Msg == WmEraseBackground)
                {
                    m.Result = (IntPtr)1;
                    return;
                }
                if (m.Msg == WmPaint && m.WParam == IntPtr.Zero)
                {
                    var dc = NativeControlPaint.BeginPaint(m.HWnd, out var paint);
                    try
                    {
                        PaintDescription(dc);
                    }
                    finally
                    {
                        NativeControlPaint.EndPaint(m.HWnd, ref paint);
                    }
                    return;
                }
                if (m.Msg == WmPrintClient && m.WParam != IntPtr.Zero)
                {
                    PaintDescription(m.WParam);
                    return;
                }
            }

            base.WndProc(ref m);
        }

        private void PaintDescription(IntPtr dc)
        {
            if (dc == IntPtr.Zero || ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            _paintingBackdrop = true;
            try
            {
                using (var target = Graphics.FromHdc(dc))
                using (var buffer = BufferedGraphicsManager.Current.Allocate(target, ClientRectangle))
                {
                    var graphics = buffer.Graphics;
                    if (!SimulantUI.DrawDutyBackground(this, graphics))
                        graphics.Clear(BackColor);

                    // 原生 RichEdit 在同一張緩衝區繪製目前可見的文字與選取範圍，再一次顯示。
                    var textDc = graphics.GetHdc();
                    try
                    {
                        var print = Message.Create(Handle, WmPrintClient, textDc, (IntPtr)4); // PRF_CLIENT
                        base.WndProc(ref print);
                    }
                    finally
                    {
                        graphics.ReleaseHdc(textDc);
                    }
                    buffer.Render(target);
                }
            }
            finally
            {
                _paintingBackdrop = false;
            }
        }

        public RichTextBoxEx()
        {
            BackColor = WorkbenchTheme.Surface;
            ForeColor = WorkbenchTheme.Muted;
            BorderStyle = BorderStyle.None;
            ScrollBarTheme.Attach(this);
        }
    }

    public class ListBoxEx : ListBox
    {
        public ListBoxEx()
        {
            BackColor = WorkbenchTheme.Field;
            ForeColor = WorkbenchTheme.Text;
            BorderStyle = BorderStyle.FixedSingle;
            ScrollBarTheme.Attach(this);
        }
    }

    public class TabPageEx : TabPage
    {
        public TabPageEx()
        {
            UseVisualStyleBackColor = false;
            BackColor = WorkbenchTheme.Surface;
            ForeColor = WorkbenchTheme.Text;
            ScrollBarTheme.Attach(this);
        }
    }

    public class TabControlEx : TabControl
    {
        public TabControlEx()
        {
            DrawMode = TabDrawMode.OwnerDrawFixed;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        // 自绘时 WinForms 会跳过原生字体同步，测量标签前需让原生选项卡收到当前字体。
        protected override void OnHandleCreated(EventArgs e)
        {
            SetStyle(ControlStyles.UserPaint, false);
            base.OnHandleCreated(e);
            SetStyle(ControlStyles.UserPaint, true);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            SetStyle(ControlStyles.UserPaint, false);
            base.OnFontChanged(e);
            SetStyle(ControlStyles.UserPaint, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(WorkbenchTheme.Canvas);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var page = DisplayRectangle;
            if (TabCount > 0 && page.Width > 0 && page.Height > 0)
            {
                page.Inflate(1, 1);
                using (var border = new Pen(WorkbenchTheme.Stroke))
                    e.Graphics.DrawRectangle(border, page);
            }

            for (var i = 0; i < TabCount; i++)
            {
                var state = i == SelectedIndex ? DrawItemState.Selected : DrawItemState.None;
                OnDrawItem(new DrawItemEventArgs(e.Graphics, Font, GetTabRect(i), i, state));
            }

            base.OnPaint(e);
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index >= 0 && e.Index < TabCount)
            {
                var selected = (e.State & DrawItemState.Selected) != 0;
                var page = TabPages[e.Index];
                var background = e.Bounds;
                if (selected && Alignment == TabAlignment.Top)
                    background.Height = Math.Max(background.Height, DisplayRectangle.Top - background.Top);

                using (var fill = new SolidBrush(selected ? page.BackColor : WorkbenchTheme.Canvas))
                    e.Graphics.FillRectangle(fill, background);

                TextRenderer.DrawText(e.Graphics, page.Text, Font, e.Bounds,
                    selected ? WorkbenchTheme.Text : WorkbenchTheme.InactiveTabText, TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
            base.OnDrawItem(e);
        }
    }
}
