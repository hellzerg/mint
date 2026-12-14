using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {

    [DesignerCategory("Code")]
    public sealed class InputBox : Panel {
        Control _leading;
        TextBox _editor;
        readonly List<Control> _trailing = new List<Control>();
        bool _over;
        bool _layoutInProgress;

        public InputBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Opaque, true);
            Cursor = Cursors.IBeam;
            Padding = new Padding(12, 0, 6, 0);
        }

        public Color FillColor { get; set; } = Fluent.Control;

        public int Radius { get; set; } = 8;

        public TextBox Editor { get { return _editor; } }

        public void SetEditor(TextBox editor)
        {
            if (editor == null) throw new ArgumentNullException(nameof(editor));
            if (_editor == editor) return;

            if (_editor != null && Controls.Contains(_editor)) Controls.Remove(_editor);
            _editor = editor;
            editor.BorderStyle = BorderStyle.None;
            editor.BackColor = FillColor;
            editor.ForeColor = Fluent.Text;
            if (!Controls.Contains(editor)) Controls.Add(editor);
            PerformLayout();
            Invalidate();
        }

        internal void ApplyPalette()
        {
            FillColor = Fluent.Control;
            BackColor = FillColor;
            foreach (Control child in Controls)
            {
                if (child.BackColor != FillColor) child.BackColor = FillColor;

                TextBoxBase textBox = child as TextBoxBase;
                if (textBox != null) textBox.ForeColor = Fluent.Text;

                IconLabel icon = child as IconLabel;
                if (icon != null) icon.UpdateColor();
            }
            Invalidate();
        }

        public void SetLeading(Control c)
        {
            if (ReferenceEquals(_leading, c)) return;
            if (_leading != null && Controls.Contains(_leading)) Controls.Remove(_leading);

            _leading = c;
            if (c != null)
            {
                c.BackColor = FillColor;
                if (!Controls.Contains(c)) Controls.Add(c);
            }
            PerformLayout();
        }

        public void AddTrailing(Control c)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (_trailing.Contains(c)) return;

            _trailing.Add(c);
            c.BackColor = FillColor;
            if (!Controls.Contains(c)) Controls.Add(c);
            c.VisibleChanged += TrailingVisibleChanged;
            PerformLayout();
        }

        private void TrailingVisibleChanged(object sender, EventArgs e)
        {
            PerformLayout();
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            e.Control.GotFocus += ChildFocusChanged;
            e.Control.LostFocus += ChildFocusChanged;
            e.Control.MouseEnter += ChildMouseEnter;
            e.Control.MouseMove += ChildMouseMove;
            e.Control.MouseLeave += ChildMouseLeave;
            e.Control.EnabledChanged += ChildEnabledChanged;
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            e.Control.VisibleChanged -= TrailingVisibleChanged;
            _trailing.Remove(e.Control);
            if (ReferenceEquals(_leading, e.Control)) _leading = null;
            if (ReferenceEquals(_editor, e.Control)) _editor = null;
            e.Control.GotFocus -= ChildFocusChanged;
            e.Control.LostFocus -= ChildFocusChanged;
            e.Control.MouseEnter -= ChildMouseEnter;
            e.Control.MouseMove -= ChildMouseMove;
            e.Control.MouseLeave -= ChildMouseLeave;
            e.Control.EnabledChanged -= ChildEnabledChanged;
            base.OnControlRemoved(e);
            UpdateHover();
        }

        void ChildFocusChanged(object sender, EventArgs e)
        {
            Invalidate();
        }

        void ChildMouseEnter(object sender, EventArgs e)
        {
            UpdateHover();
        }

        void ChildMouseMove(object sender, MouseEventArgs e)
        {
            if (!_over) UpdateHover();
        }

        void ChildMouseLeave(object sender, EventArgs e)
        {
            UpdateHover();
        }

        void ChildEnabledChanged(object sender, EventArgs e)
        {
            UpdateHover();
            Invalidate();
        }

        bool IsPointerInside()
        {
            return Enabled && IsHandleCreated && RectangleToScreen(ClientRectangle).Contains(Cursor.Position);
        }

        void UpdateHover()
        {
            SetHover(IsPointerInside());
        }

        void SetHover(bool value)
        {
            value = value && Enabled;
            if (_over == value) return;
            _over = value;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            UpdateHover();
            Invalidate();
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            base.OnParentBackColorChanged(e);
            Invalidate();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            Invalidate();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            PerformLayout();
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            SetHover(true);
            base.OnMouseEnter(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!_over) UpdateHover();
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            UpdateHover();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_editor != null && _editor.Enabled) _editor.Focus();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            if (_layoutInProgress) return;
            _layoutInProgress = true;
            try
            {
                base.OnLayout(levent);
                if (_editor == null || IsDisposed) return;

                int left = Padding.Left;
                int right = Width - Padding.Right;
                int iconWidth = Math.Max(1, Height - 6);
                bool hasVisibleTrailing = false;

                if (_leading != null && _leading.Visible)
                {
                    int x = 4;
                    int y = (Height - iconWidth) / 2;
                    SetBoundsIfChanged(_leading, new Rectangle(x, y, iconWidth, iconWidth));
                    left = _leading.Right + 2;
                }

                for (int i = _trailing.Count - 1; i >= 0; i--)
                {
                    Control c = _trailing[i];
                    if (c == null || c.IsDisposed || !c.Visible) continue;

                    hasVisibleTrailing = true;
                    int width = c is Button ? c.Width : iconWidth;
                    int x = right - width;
                    int y = (Height - iconWidth) / 2;
                    SetBoundsIfChanged(c, new Rectangle(x, y, width, iconWidth));
                    right = c.Left - 2;
                }

                right -= hasVisibleTrailing ? 2 : 6;
                Rectangle editorBounds;
                if (_editor.Multiline)
                {
                    int pad = 7;
                    editorBounds = new Rectangle(left, pad, Math.Max(10, right - left),
                        Math.Max(10, Height - pad * 2));
                }
                else
                {
                    int editorHeight = _editor.Height;
                    editorBounds = new Rectangle(left, (Height - editorHeight) / 2,
                        Math.Max(10, right - left), editorHeight);
                }
                SetBoundsIfChanged(_editor, editorBounds);
            }
            finally
            {
                _layoutInProgress = false;
            }
        }

        private static void SetBoundsIfChanged(Control control, Rectangle bounds)
        {
            if (control != null && !control.IsDisposed && control.Bounds != bounds)
                control.SetBounds(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState state = g.Save();
            try
            {
                Color background = Fluent.EffectiveBackColor(Parent);
                using (SolidBrush brush = new SolidBrush(background))
                    g.FillRectangle(brush, e.ClipRectangle);

                if (Width <= 1 || Height <= 1) return;

                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Default;

                bool focused = ContainsFocus;
                bool enabled = Enabled && (_editor == null || _editor.Enabled);
                float borderWidth = Math.Max(1f, 1f);
                float borderInset = borderWidth / 2f + 0.5f;
                float radius = Radius;
                RectangleF fillBounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                RectangleF borderBounds = new RectangleF(borderInset, borderInset,
                    Width - borderInset * 2f, Height - borderInset * 2f);
                if (fillBounds.Width <= 0 || fillBounds.Height <= 0) return;

                using (GraphicsPath fillPath = Fluent.RoundedRect(fillBounds, radius))
                using (SolidBrush fill = new SolidBrush(FillColor))
                {
                    g.FillPath(fill, fillPath);

                    Color border = focused
                        ? Fluent.Blend(Fluent.Border, Fluent.Accent, 0.6f)
                        : (_over && enabled ? Fluent.BorderStrong : Fluent.Border);

                    if (borderBounds.Width > 1f && borderBounds.Height > 1f)
                    {
                        using (GraphicsPath borderPath = Fluent.RoundedRect(borderBounds, Math.Max(1f, radius - borderWidth / 2f)))
                        using (Pen pen = new Pen(border, borderWidth))
                        {
                            pen.LineJoin = LineJoin.Round;
                            g.DrawPath(pen, borderPath);
                        }
                    }

                    if (focused)
                    {
                        GraphicsState clipState = g.Save();
                        try
                        {
                            g.SetClip(fillPath, CombineMode.Intersect);
                            int line = 2;
                            using (SolidBrush accent = new SolidBrush(Fluent.Accent))
                                g.FillRectangle(accent, 0, Height - line, Width, line);
                        }
                        finally
                        {
                            g.Restore(clipState);
                        }
                    }
                }
            }
            finally
            {
                g.Restore(state);
            }
        }
    }
}
