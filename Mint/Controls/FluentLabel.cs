using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {

    [DesignerCategory("Code")]
    public class FluentLabel : Label {
        public FluentLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        }

        TextFormatFlags Flags()
        {
            TextFormatFlags flags = Fluent.AlignmentFlags(TextAlign) | TextFormatFlags.WordBreak;
            if (AutoEllipsis) flags |= TextFormatFlags.EndEllipsis;
            if (!UseMnemonic) flags |= TextFormatFlags.NoPrefix;
            else if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            return flags;
        }

        // auto-size with the same measurement used for drawing, so the text never wraps unexpectedly
        public override Size GetPreferredSize(Size proposedSize)
        {
            if (!AutoSize || string.IsNullOrEmpty(Text)) return base.GetPreferredSize(proposedSize);
            Size text = Fluent.MeasureText(Text, Font, Size.Empty, Flags() & ~TextFormatFlags.WordBreak);
            Size size = new Size(text.Width + Padding.Horizontal + 1, text.Height + Padding.Vertical);
            Size baseSize = base.GetPreferredSize(proposedSize);
            return new Size(Math.Max(size.Width, baseSize.Width), Math.Max(size.Height, baseSize.Height));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = new Rectangle(Padding.Left, Padding.Top, ClientSize.Width - Padding.Horizontal, ClientSize.Height - Padding.Vertical);
            if (Image != null) DrawImage(e.Graphics, Image, r, ImageAlign);

            Fluent.DrawText(e.Graphics, Text, Font, r, Enabled ? ForeColor : Fluent.TextDisabled, Flags());
        }
    }

    [DesignerCategory("Code")]
    public sealed class DropHintLabel : FluentLabel {
        private string _hintText;
        private string _subtitle;

        public string HintText
        {
            get { return _hintText; }
            set
            {
                if (string.Equals(_hintText, value, StringComparison.Ordinal)) return;
                _hintText = value;
                Invalidate();
            }
        }

        public string Subtitle
        {
            get { return _subtitle; }
            set
            {
                if (string.Equals(_subtitle, value, StringComparison.Ordinal)) return;
                _subtitle = value;
                Invalidate();
            }
        }

        private int ScaleLogical(int value)
        {
            int dpi = DeviceDpi > 0 ? DeviceDpi : 96;
            return Math.Max(1, (int)Math.Round(value * dpi / 96d, MidpointRounding.AwayFromZero));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (string.IsNullOrEmpty(_hintText) || !string.Equals(Text, _hintText, StringComparison.Ordinal))
            {
                base.OnPaint(e);
                return;
            }

            Rectangle bounds = new Rectangle(Padding.Left, Padding.Top,
                ClientSize.Width - Padding.Horizontal, ClientSize.Height - Padding.Vertical);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            int scaledIconSize = ScaleLogical(64);
            int gapAfterIcon = ScaleLogical(14);
            int gapAfterTitle = ScaleLogical(5);
            int titleHeight = ScaleLogical(30);
            int subtitleHeight = ScaleLogical(42);
            int totalHeight = scaledIconSize + gapAfterIcon + titleHeight + gapAfterTitle + subtitleHeight;
            int top = bounds.Top + Math.Max(0, (bounds.Height - totalHeight) / 2);
            int center = bounds.Left + bounds.Width / 2;
            int iconLeft = center - scaledIconSize / 2;
            int iconTop = top;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush iconBackground = new SolidBrush(Fluent.Blend(Fluent.Accent, Fluent.Surface, 0.88f)))
                e.Graphics.FillEllipse(iconBackground, new Rectangle(iconLeft, iconTop, scaledIconSize, scaledIconSize));

            string glyph = Fluent.HasIcons ? Fluent.Glyphs.Add : "+";
            Font glyphFont = Fluent.HasIcons ? Fluent.IconFont(27f) : Fluent.UiSemibold(27f);
            Rectangle glyphBounds = new Rectangle(iconLeft, iconTop, scaledIconSize, scaledIconSize);
            Fluent.DrawText(e.Graphics, glyph, glyphFont, glyphBounds, Fluent.AccentTextOn(Fluent.Blend(Fluent.Accent, Fluent.Surface, 0.88f)),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            int titleTop = iconTop + scaledIconSize + gapAfterIcon;
            int titleHorizontalPadding = ScaleLogical(12);
            Rectangle titleBounds = new Rectangle(bounds.Left + titleHorizontalPadding, titleTop,
                bounds.Width - titleHorizontalPadding * 2, titleHeight);
            Fluent.DrawText(e.Graphics, Text, Fluent.UiSemibold(14f), titleBounds, Fluent.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            if (!string.IsNullOrWhiteSpace(_subtitle))
            {
                int subtitleTop = titleBounds.Bottom + gapAfterTitle;
                int subtitleHorizontalPadding = ScaleLogical(20);
                Rectangle subtitleBounds = new Rectangle(bounds.Left + subtitleHorizontalPadding, subtitleTop,
                    bounds.Width - subtitleHorizontalPadding * 2, subtitleHeight);
                Fluent.DrawText(e.Graphics, _subtitle, Fluent.Ui(9.5f), subtitleBounds, Fluent.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
        }
    }

    [DesignerCategory("Code")]
    public sealed class FluentTextBox : TextBox {
    }
}
