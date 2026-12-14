using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {

    [DesignerCategory("Code")]
    public sealed class ThemeSwatch : Control {
        private Theme _theme = Theme.Amethyst;
        private bool _selected;
        private bool _hovered;

        public Theme ThemeValue
        {
            get { return _theme; }
            set { _theme = value; Invalidate(); }
        }

        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; Invalidate(); }
        }

        public ThemeSwatch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(26, 26);
            MinimumSize = new Size(22, 22);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Space || key == Keys.Enter) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            GraphicsState state = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color accent = Fluent.ThemeAccent(_theme);
                int padding = 4;
                Rectangle bounds = new Rectangle(padding, padding,
                    Math.Max(1, Width - padding * 2 - 1), Math.Max(1, Height - padding * 2 - 1));
                using (SolidBrush fill = new SolidBrush(accent))
                    g.FillEllipse(fill, bounds);

                using (Pen outline = new Pen(_selected ? Fluent.Text : Fluent.BorderStrong,
                    Math.Max(1F, _selected ? 2 : 1)))
                    g.DrawEllipse(outline, bounds);

                if (_selected)
                {
                    Color mark = Fluent.OnColor(accent);
                    float width = Math.Max(1.5F, 2);
                    using (Pen check = new Pen(mark, width))
                    {
                        check.StartCap = LineCap.Round;
                        check.EndCap = LineCap.Round;
                        check.LineJoin = LineJoin.Round;
                        float x = bounds.Left + bounds.Width * 0.27F;
                        float y = bounds.Top + bounds.Height * 0.53F;
                        g.DrawLines(check, new[]
                        {
                            new PointF(x, y),
                            new PointF(x + bounds.Width * 0.17F, y + bounds.Height * 0.17F),
                            new PointF(x + bounds.Width * 0.48F, y - bounds.Height * 0.20F)
                        });
                    }
                }

                if (_hovered || Focused)
                {
                    Rectangle focus = Rectangle.Inflate(bounds, 2, 2);
                    using (Pen pen = new Pen(_selected ? Fluent.Accent : Fluent.BorderStrong,
                        Math.Max(1F, 1)))
                        g.DrawEllipse(pen, focus);
                }
            }
            finally
            {
                g.Restore(state);
            }
        }
    }
}
