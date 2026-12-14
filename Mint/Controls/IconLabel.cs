using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Mint {

    [DesignerCategory("Code")]
    public sealed class IconLabel : Label {
        string _glyph = string.Empty;
        string _fallback = string.Empty;
        bool _active;
        bool _over;

        public IconLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            AutoSize = false;
            TextAlign = ContentAlignment.MiddleCenter;
            ForeColor = Fluent.TextSecondary;
            IconSize = 11f;
        }

        public string Glyph
        {
            get { return _glyph; }
            set { _glyph = value ?? string.Empty; UpdateText(); }
        }

        public string Fallback
        {
            get { return _fallback; }
            set { _fallback = value ?? string.Empty; UpdateText(); }
        }

        float _iconSize;
        public float IconSize
        {
            get { return _iconSize; }
            set { _iconSize = value; UpdateText(); }
        }

        public bool Clickable { get; set; }

        public bool Active
        {
            get { return _active; }
            set { _active = value; UpdateColor(); }
        }

        public Color? GlyphColor { get; set; }

        void UpdateText()
        {
            if (Fluent.HasIcons)
            {
                Font = Fluent.IconFont(_iconSize);
                Text = _glyph;
            }
            else
            {
                Font = Fluent.Ui(Math.Max(8f, _iconSize * 0.8f));
                Text = _fallback;
            }
            UpdateColor();
        }

        internal void UpdateColor()
        {
            if (GlyphColor.HasValue) ForeColor = GlyphColor.Value;
            else if (_active) ForeColor = Fluent.AccentText;
            else if (Clickable && _over) ForeColor = Fluent.Text;
            else ForeColor = Fluent.TextSecondary;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _over = true;
            if (Clickable) Cursor = Cursors.Hand;
            UpdateColor();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _over = false;
            UpdateColor();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = new Rectangle(Padding.Left, Padding.Top, ClientSize.Width - Padding.Horizontal, ClientSize.Height - Padding.Vertical);
            Fluent.DrawText(e.Graphics, Text, Font, r, Enabled ? ForeColor : Fluent.TextDisabled,
                Fluent.AlignmentFlags(TextAlign) | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }
}
