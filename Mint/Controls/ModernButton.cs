using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {

    public enum ButtonVariant {
        Primary,
        Secondary,
        Subtle,
        Danger,
        Tonal
    }

    [DesignerCategory("Code")]
    public sealed class ModernButton : Button {
        readonly Timer _animation = new Timer { Interval = 15 };
        float _hover;
        bool _over;
        bool _pressed;

        ButtonVariant _variant = ButtonVariant.Secondary;
        string _glyph = string.Empty;

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Opaque, true);

            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            Font = Fluent.Ui(10f);
            Padding = new Padding(14, 0, 14, 0);

            _animation.Tick += (s, e) =>
            {
                if (Fluent.IsInteractiveResize)
                {
                    _hover = _over ? 1f : 0f;
                    _animation.Stop();
                    Invalidate();
                    return;
                }

                float previous = _hover;
                float target = _over ? 1f : 0f;
                _hover += Math.Sign(target - _hover) * 0.2f;
                if (Math.Abs(target - _hover) < 0.2f)
                {
                    _hover = target;
                    _animation.Stop();
                }
                if (Math.Abs(previous - _hover) > 0.001f)
                    Invalidate();
            };
        }

        [DefaultValue(ButtonVariant.Secondary)]
        public ButtonVariant Variant
        {
            get { return _variant; }
            set { _variant = value; Invalidate(); }
        }

        [DefaultValue("")]
        public string Glyph
        {
            get { return _glyph; }
            set { _glyph = value ?? string.Empty; Invalidate(); }
        }

        [DefaultValue(6)]
        public int Radius { get; set; } = 8;

        protected override void Dispose(bool disposing)
        {
            if (disposing) _animation.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _over = Enabled;
            if (Fluent.IsInteractiveResize)
            {
                _hover = _over ? 1f : 0f;
                _animation.Stop();
                Invalidate();
            }
            else if (Enabled && Visible && IsHandleCreated)
            {
                _animation.Start();
            }
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _over = false;
            _pressed = false;
            if (Fluent.IsInteractiveResize)
            {
                _hover = 0f;
                _animation.Stop();
                Invalidate();
            }
            else if (Enabled && Visible && IsHandleCreated)
            {
                _animation.Start();
            }
            else
            {
                _animation.Stop();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                _over = false;
                _pressed = false;
                _hover = 0f;
                _animation.Stop();
            }
            else
            {
                UpdatePointerState();
            }
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                _over = false;
                _pressed = false;
                _hover = 0f;
                _animation.Stop();
                Invalidate();
            }
            else
            {
                UpdatePointerState();
            }
        }

        internal void RefreshPointerState()
        {
            UpdatePointerState();
        }

        private void UpdatePointerState()
        {
            if (!Enabled || !Visible || !IsHandleCreated)
            {
                _over = false;
                _animation.Stop();
                return;
            }

            Point cursor = PointToClient(Cursor.Position);
            _over = ClientRectangle.Contains(cursor);
            if (_over && !Fluent.IsInteractiveResize) _animation.Start();
            else
            {
                _hover = _over ? 1f : 0f;
                _animation.Stop();
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture && _pressed)
            {
                _pressed = false;
                Invalidate();
            }
            base.OnMouseCaptureChanged(e);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdatePointerState();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            _animation.Stop();
            base.OnHandleDestroyed(e);
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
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

        bool ShowGlyph { get { return _glyph.Length > 0 && Fluent.HasIcons; } }

        Font GlyphFont { get { return Fluent.IconFont((float)Math.Round(Font.SizeInPoints * 1.1f, 1)); } }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = string.IsNullOrEmpty(Text) ? Size.Empty : Fluent.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            Size glyph = ShowGlyph ? Fluent.MeasureText(_glyph, GlyphFont, Size.Empty, TextFormatFlags.NoPadding) : Size.Empty;
            int gap = (text.Width > 0 && glyph.Width > 0) ? Font.Height / 2 : 0;
            int height = Font.Height + 14;

            if (text.Width == 0) return new Size(height, height);
            return new Size(glyph.Width + gap + text.Width + Padding.Horizontal, height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 1 || Height <= 1) return;

            Graphics g = e.Graphics;
            GraphicsState state = g.Save();
            try
            {
                Color back = Fluent.EffectiveBackColor(Parent);
                using (SolidBrush background = new SolidBrush(back))
                    g.FillRectangle(background, e.ClipRectangle);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.SetClip(ClientRectangle, CombineMode.Intersect);

                Color accent = Fluent.Accent;
                Color fill = back;
                Color border = Color.Empty;
                Color fore = Fluent.Text;
                Color primaryTop = Color.Empty;
                Color primaryBottom = Color.Empty;
                bool primaryGradient = false;
                ButtonVariant variant = _variant;
                string tag = Convert.ToString(Tag);
                if (string.Equals(tag, "primary", StringComparison.OrdinalIgnoreCase)) variant = ButtonVariant.Primary;
                else if (string.Equals(tag, "danger", StringComparison.OrdinalIgnoreCase)) variant = ButtonVariant.Danger;

                switch (variant)
                {
                    case ButtonVariant.Primary:
                        if (Enabled)
                        {
                            Color baseAccent = _pressed
                                ? Fluent.Blend(accent, Color.Black, 0.15f)
                                : accent;
                            primaryTop = Fluent.Blend(baseAccent, Color.White, 0.13f + _hover * 0.07f);
                            primaryBottom = Fluent.Blend(baseAccent, Color.Black, 0.12f - _hover * 0.04f);
                            fill = baseAccent;
                            primaryGradient = true;
                        }
                        else
                        {
                            fill = Fluent.Control;
                        }
                        fore = Enabled ? Fluent.OnAccent : Fluent.TextDisabled;
                        break;
                    case ButtonVariant.Secondary:
                        fill = Fluent.Blend(Fluent.Control, Fluent.ControlHover, _hover);
                        if (_pressed && Enabled) fill = Fluent.ControlPressed;
                        border = Fluent.Border;
                        break;
                    case ButtonVariant.Subtle:
                        fill = Fluent.Blend(back, Fluent.ControlHover, _hover);
                        if (_pressed && Enabled) fill = Fluent.Control;
                        break;
                    case ButtonVariant.Danger:
                        fill = Fluent.Blend(back, Fluent.Blend(back, Fluent.Danger, 0.22f), _hover);
                        if (_pressed && Enabled) fill = Fluent.Blend(back, Fluent.Danger, 0.12f);
                        fore = Fluent.Danger;
                        break;
                    case ButtonVariant.Tonal:
                        fill = Fluent.Blend(back, accent, _pressed && Enabled ? 0.24f : 0.15f + _hover * 0.07f);
                        border = Fluent.Blend(back, accent, 0.32f);
                        fore = Fluent.AccentTextOn(fill);
                        break;
                }

                if (!Enabled) fore = Fluent.TextDisabled;
                Color glyphColor = Enabled && variant == ButtonVariant.Subtle && Text.Length > 0
                    ? Fluent.TextSecondary
                    : fore;

                int radius = Math.Max(1, Radius);
                RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                using (GraphicsPath path = Fluent.RoundedRect(rect, radius))
                {
                    if (fill != back)
                    {
                        if (primaryGradient)
                        {
                            using (LinearGradientBrush brush = new LinearGradientBrush(
                                rect, primaryTop, primaryBottom, LinearGradientMode.Vertical))
                                g.FillPath(brush, path);
                        }
                        else
                        {
                            using (SolidBrush brush = new SolidBrush(fill)) g.FillPath(brush, path);
                        }
                    }
                }

                // Keep outlines inside the client rectangle so their strokes are not clipped.
                float borderWidth = Math.Max(1f, 1f);
                if (!border.IsEmpty)
                {
                    float borderInset = borderWidth / 2f + 0.5f;
                    RectangleF borderRect = new RectangleF(borderInset, borderInset,
                        Width - borderInset * 2f, Height - borderInset * 2f);
                    if (borderRect.Width > 1f && borderRect.Height > 1f)
                    {
                        using (GraphicsPath borderPath = Fluent.RoundedRect(borderRect, Math.Max(1f, radius - borderWidth / 2f)))
                        using (Pen pen = new Pen(border, borderWidth))
                        {
                            pen.LineJoin = LineJoin.Round;
                            g.DrawPath(pen, borderPath);
                        }
                    }
                }

                if (Focused && ShowFocusCues && Width > 8 && Height > 8)
                {
                    float focusWidth = Math.Max(1f, 1.25f);
                    float focusInset = 2.5f;
                    RectangleF focusRect = new RectangleF(focusInset, focusInset,
                        Width - focusInset * 2f, Height - focusInset * 2f);
                    if (focusRect.Width > focusWidth && focusRect.Height > focusWidth)
                    {
                        using (GraphicsPath focus = Fluent.RoundedRect(focusRect, Math.Max(1f, radius - focusInset)))
                        using (Pen pen = new Pen(Fluent.Text, focusWidth))
                        {
                            pen.LineJoin = LineJoin.Round;
                            g.DrawPath(pen, focus);
                        }
                    }
                }

                TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
                if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;

                Size textSize = string.IsNullOrEmpty(Text) ? Size.Empty : Fluent.MeasureText(g, Text, Font, Size.Empty, flags);
                Size glyphSize = ShowGlyph ? Fluent.MeasureText(g, _glyph, GlyphFont, Size.Empty, TextFormatFlags.NoPadding) : Size.Empty;
                int gap = textSize.Width > 0 && glyphSize.Width > 0 ? Font.Height / 2 : 0;
                bool leftAligned = TextAlign == ContentAlignment.TopLeft ||
                    TextAlign == ContentAlignment.MiddleLeft || TextAlign == ContentAlignment.BottomLeft;
                bool rightAligned = TextAlign == ContentAlignment.TopRight ||
                    TextAlign == ContentAlignment.MiddleRight || TextAlign == ContentAlignment.BottomRight;

                // Left-aligned buttons reserve a consistent icon column so navigation
                // labels start at the same x-coordinate even when glyph widths differ.
                int glyphSlotWidth = glyphSize.Width;
                if (leftAligned && glyphSize.Width > 0 && textSize.Width > 0)
                    glyphSlotWidth = Math.Max(glyphSize.Width, Font.Height + 2);

                int contentWidth = glyphSlotWidth + gap + textSize.Width;
                int x = leftAligned
                    ? Padding.Left
                    : rightAligned
                        ? Math.Max(Padding.Left, Width - Padding.Right - contentWidth)
                        : (Width - contentWidth) / 2;

                if (glyphSize.Width > 0)
                {
                    int glyphX = leftAligned ? x + (glyphSlotWidth - glyphSize.Width) / 2 : x;
                    Rectangle glyphBounds = new Rectangle(glyphX, 0, glyphSize.Width, Height);
                    if (primaryGradient)
                        Fluent.DrawText(g, _glyph, GlyphFont, glyphBounds, glyphColor,
                            TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
                    else
                        Fluent.DrawText(g, _glyph, GlyphFont, glyphBounds, glyphColor, fill,
                            TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
                    x += glyphSlotWidth + gap;
                }
                if (textSize.Width > 0)
                {
                    Rectangle textBounds = new Rectangle(x, 0, textSize.Width + 2, Height);
                    if (primaryGradient)
                        Fluent.DrawText(g, Text, Font, textBounds, fore, flags);
                    else
                        Fluent.DrawText(g, Text, Font, textBounds, fore, fill, flags);
                }
            }
            finally
            {
                g.Restore(state);
            }
        }
    }
}
