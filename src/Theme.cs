using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FrpsDeployer
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(10, 14, 18);
        public static readonly Color Sidebar = Color.FromArgb(15, 21, 27);
        public static readonly Color Card = Color.FromArgb(21, 29, 36);
        public static readonly Color CardAlt = Color.FromArgb(25, 35, 43);
        public static readonly Color Input = Color.FromArgb(13, 19, 24);
        public static readonly Color Border = Color.FromArgb(42, 57, 67);
        public static readonly Color BorderSoft = Color.FromArgb(31, 43, 51);
        public static readonly Color Text = Color.FromArgb(232, 241, 244);
        public static readonly Color Muted = Color.FromArgb(139, 158, 168);
        public static readonly Color Faint = Color.FromArgb(92, 111, 121);
        public static readonly Color Accent = Color.FromArgb(52, 211, 178);
        public static readonly Color AccentDark = Color.FromArgb(24, 140, 118);
        public static readonly Color AccentSoft = Color.FromArgb(22, 61, 56);
        public static readonly Color Warning = Color.FromArgb(245, 184, 82);
        public static readonly Color Danger = Color.FromArgb(239, 104, 104);
        public static readonly Color Success = Color.FromArgb(72, 211, 154);

        public static Font Font(float size)
        {
            return new Font("Microsoft YaHei UI", size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font FontBold(float size)
        {
            return new Font("Microsoft YaHei UI", size, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static GraphicsPath RoundRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class RoundedPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }
        public int BorderWidth { get; set; }

        public RoundedPanel()
        {
            CornerRadius = 12;
            FillColor = Theme.Card;
            BorderColor = Theme.BorderSoft;
            BorderWidth = 1;
            BackColor = FillColor;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = Theme.RoundRect(new Rectangle(0, 0, Width, Height), CornerRadius))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundRect(r, CornerRadius))
            {
                using (SolidBrush b = new SolidBrush(FillColor)) e.Graphics.FillPath(b, path);
                if (BorderWidth > 0)
                {
                    using (Pen p = new Pen(BorderColor, BorderWidth)) e.Graphics.DrawPath(p, path);
                }
            }
        }
    }

    public class DarkButton : Button
    {
        public bool Primary { get; set; }
        public bool Quiet { get; set; }
        private bool _hover;
        private bool _down;

        public DarkButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Color.Transparent;
            ForeColor = Theme.Text;
            Font = Theme.FontBold(9.2f);
            Height = 38;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { _down = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { _down = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color back = Parent != null ? Parent.BackColor : Theme.Card;
            if (back == Color.Transparent && Parent != null && Parent.Parent != null) back = Parent.Parent.BackColor;
            using (SolidBrush b = new SolidBrush(back)) e.Graphics.FillRectangle(b, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color clear = Parent != null ? Parent.BackColor : Theme.Card;
            if (clear == Color.Transparent && Parent != null && Parent.Parent != null) clear = Parent.Parent.BackColor;
            using (SolidBrush clearBrush = new SolidBrush(clear)) pevent.Graphics.FillRectangle(clearBrush, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill;
            Color border;
            Color text;
            if (!Enabled)
            {
                fill = Theme.CardAlt;
                border = Theme.BorderSoft;
                text = Theme.Faint;
            }
            else if (Primary)
            {
                fill = _down ? Theme.AccentDark : (_hover ? Color.FromArgb(64, 229, 193) : Theme.Accent);
                border = fill;
                text = Color.FromArgb(7, 27, 24);
            }
            else if (Quiet)
            {
                fill = _hover ? Theme.CardAlt : Color.Transparent;
                border = Color.Transparent;
                text = _hover ? Theme.Text : Theme.Muted;
            }
            else
            {
                fill = _down ? Color.FromArgb(18, 50, 47) : (_hover ? Theme.AccentSoft : Theme.CardAlt);
                border = _hover ? Theme.AccentDark : Theme.Border;
                text = _hover ? Theme.Text : Theme.Text;
            }

            using (GraphicsPath path = Theme.RoundRect(r, 8))
            {
                if (fill != Color.Transparent)
                {
                    using (SolidBrush b = new SolidBrush(fill)) pevent.Graphics.FillPath(b, path);
                }
                if (border != Color.Transparent)
                {
                    using (Pen p = new Pen(border, 1)) pevent.Graphics.DrawPath(p, path);
                }
            }
            TextRenderer.DrawText(pevent.Graphics, Text, Font, r, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues)
            {
                Rectangle f = new Rectangle(4, 4, Width - 9, Height - 9);
                ControlPaint.DrawFocusRectangle(pevent.Graphics, f, text, fill);
            }
        }
    }

    public class StepBar : Control
    {
        private int _step;
        public string[] Labels = new string[] { "连接服务器", "服务配置", "执行部署" };

        public int Step
        {
            get { return _step; }
            set { _step = value; Invalidate(); }
        }

        public StepBar()
        {
            Height = 58;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int count = Labels.Length;
            int seg = Width / count;
            for (int i = 0; i < count; i++)
            {
                int cx = seg * i + 22;
                int cy = 18;
                bool active = i == _step;
                bool done = i < _step;
                Color ring = active ? Theme.Accent : (done ? Theme.AccentDark : Theme.Border);
                Color fill = active ? Theme.Accent : (done ? Theme.AccentSoft : Theme.Card);
                using (SolidBrush b = new SolidBrush(fill)) e.Graphics.FillEllipse(b, cx - 10, cy - 10, 20, 20);
                using (Pen p = new Pen(ring, 1.5f)) e.Graphics.DrawEllipse(p, cx - 10, cy - 10, 20, 20);
                string num = done ? "✓" : (i + 1).ToString();
                TextRenderer.DrawText(e.Graphics, num, Theme.FontBold(8.5f), new Rectangle(cx - 10, cy - 9, 20, 18),
                    active ? Color.FromArgb(8, 30, 25) : (done ? Theme.Accent : Theme.Muted),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                Rectangle textRect = new Rectangle(cx + 18, cy - 10, seg - 44, 22);
                TextRenderer.DrawText(e.Graphics, Labels[i], Theme.FontBold(9.2f), textRect,
                    active ? Theme.Text : Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                if (i < count - 1)
                {
                    int x1 = cx + 12;
                    int x2 = seg * (i + 1) + 8;
                    using (Pen p = new Pen(i < _step ? Theme.AccentDark : Theme.BorderSoft, 1))
                    {
                        e.Graphics.DrawLine(p, x1, cy, x2, cy);
                    }
                }
            }
        }
    }

    public class RoundedProgress : Control
    {
        private int _value;
        public int Value
        {
            get { return _value; }
            set { _value = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        public RoundedProgress()
        {
            Height = 8;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Theme.RoundRect(r, Height / 2))
            using (SolidBrush b = new SolidBrush(Theme.Input)) e.Graphics.FillPath(b, p);
            if (_value > 0)
            {
                int w = Math.Max(Height, Width * _value / 100);
                Rectangle f = new Rectangle(0, 0, w, Height - 1);
                using (GraphicsPath p = Theme.RoundRect(f, Height / 2))
                using (SolidBrush b = new SolidBrush(Theme.Accent)) e.Graphics.FillPath(b, p);
            }
        }
    }

    public class DarkCombo : ComboBox
    {
        public DarkCombo()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.Input;
            ForeColor = Theme.Text;
            Font = Theme.Font(9.2f);
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 26;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color back = selected ? Theme.AccentSoft : Theme.Input;
            using (SolidBrush b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, e.Bounds,
                selected ? Theme.Text : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}
