using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint
{
    // Flat, rounded-highlight renderer for context menus with a fixed icon column,
    // vertically centered icons/text and right-aligned shortcuts.
    internal sealed class MoonMenuRenderer : ToolStripProfessionalRenderer
    {
        internal bool Compact { get; private set; }

        internal MoonMenuRenderer() : this(false)
        {
        }

        internal MoonMenuRenderer(bool compact) : base(new MoonColors())
        {
            Compact = compact;
            RoundedEdges = false;
        }

        // Left edge of the icon column, relative to the item.
        internal static int IconLeft(ToolStripItem item) { return 11; }

        internal static int IconSize(ToolStripItem item) { return 18; }

        // Every item uses the same fixed icon gutter, including entries without an icon.
        internal static int TextLeft(ToolStripItem item)
        {
            return IconLeft(item) + IconSize(item) + 11;
        }

        static int ArrowWidth(ToolStripItem item) { return 22; }

        // Width an item needs with the fixed icon/text/shortcut/arrow columns used by this renderer.
        internal static int RequiredWidth(ToolStripMenuItem item)
        {
            Font font = item.Font;
            int width = TextLeft(item) + Fluent.MeasureText(item.Text ?? string.Empty, font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
            if (!string.IsNullOrEmpty(item.ShortcutKeyDisplayString))
            {
                width += 24 + Fluent.MeasureText(item.ShortcutKeyDisplayString, font, Size.Empty, TextFormatFlags.NoPadding).Width;
            }
            width += 14;
            if (HasSubmenu(item)) width += ArrowWidth(item);
            return width;
        }

        static bool HasSubmenu(ToolStripItem item)
        {
            ToolStripMenuItem mi = item as ToolStripMenuItem;
            return mi != null && mi.HasDropDownItems;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Fluent.Menu);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(Fluent.Border))
            {
                e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;

            int insetX = 3;
            int insetY = 1;
            RectangleF r = new RectangleF(insetX, insetY,
                Math.Max(0, e.Item.Width - insetX * 2), Math.Max(0, e.Item.Height - insetY * 2));
            if (r.Width <= 0 || r.Height <= 0) return;

            GraphicsState state = e.Graphics.Save();
            try
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Fluent.RoundedRect(r, 7))
                using (SolidBrush b = new SolidBrush(Fluent.Blend(Fluent.ControlHover, Fluent.Accent, 0.08f)))
                using (Pen outline = new Pen(Fluent.Blend(Fluent.Border, Fluent.Accent, 0.16f)))
                {
                    e.Graphics.FillPath(b, path);
                    e.Graphics.DrawPath(outline, path);
                }
            }
            finally
            {
                e.Graphics.Restore(state);
            }
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            Image img = e.Image ?? e.Item.Image;
            if (img == null) return;

            Rectangle imageArea = e.ImageRectangle;
            if (imageArea.Width <= 0 || imageArea.Height <= 0)
                imageArea = new Rectangle(IconLeft(e.Item), 0, IconSize(e.Item), e.Item.Height);

            int maxSize = Math.Min(IconSize(e.Item), Math.Min(imageArea.Width, imageArea.Height));
            float imageScale = Math.Min((float)maxSize / Math.Max(1, img.Width),
                (float)maxSize / Math.Max(1, img.Height));
            int width = Math.Max(1, (int)Math.Round(img.Width * imageScale));
            int height = Math.Max(1, (int)Math.Round(img.Height * imageScale));
            Rectangle r = new Rectangle(
                imageArea.Left + (imageArea.Width - width) / 2,
                imageArea.Top + (imageArea.Height - height) / 2,
                width, height);

            InterpolationMode previousInterpolation = e.Graphics.InterpolationMode;
            try
            {
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                // Application icons retain their original colors; Fluent glyphs are already rendered in theme colors.
                e.Graphics.DrawImage(img, r);
            }
            finally
            {
                e.Graphics.InterpolationMode = previousInterpolation;
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            ToolStripMenuItem item = e.Item as ToolStripMenuItem;
            if (item == null)
            {
                base.OnRenderItemText(e);
                return;
            }

            bool isShortcut = !string.IsNullOrEmpty(item.ShortcutKeyDisplayString) && e.Text == item.ShortcutKeyDisplayString;

            Color color;
            if (!item.Enabled) color = Fluent.TextDisabled;
            else if (isShortcut) color = Fluent.TextSecondary;
            else if (e.Item.Selected && item.ForeColor.ToArgb() == Fluent.AccentText.ToArgb()) color = Fluent.AccentHoverText;
            else color = item.ForeColor;

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

            int right = item.Width - 12 - (HasSubmenu(item) ? ArrowWidth(item) : 0);
            Rectangle bounds;

            if (isShortcut)
            {
                bounds = new Rectangle(TextLeft(item), 0, Math.Max(0, right - TextLeft(item)), item.Height);
                flags |= TextFormatFlags.Right;
            }
            else
            {
                int shortcut = string.IsNullOrEmpty(item.ShortcutKeyDisplayString) ? 0
                    : Fluent.MeasureText(item.ShortcutKeyDisplayString, e.TextFont, Size.Empty, TextFormatFlags.NoPadding).Width + 24;
                bounds = new Rectangle(TextLeft(item), 0, Math.Max(0, right - shortcut - TextLeft(item)), item.Height);
                flags |= TextFormatFlags.Left;
            }

            Fluent.DrawText(e.Graphics, e.Text, e.TextFont, bounds, color, flags);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            int inset = 8;
            using (Pen p = new Pen(Fluent.Border))
            {
                e.Graphics.DrawLine(p, inset, y, e.Item.Width - inset, y);
            }
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            ToolStripItem item = e.Item;
            if (item == null || !item.IsOnDropDown || !Fluent.HasIcons)
            {
                e.ArrowColor = Fluent.TextSecondary;
                base.OnRenderArrow(e);
                return;
            }

            Rectangle r = new Rectangle(item.Width - ArrowWidth(item) - 4, 0, ArrowWidth(item), item.Height);
            Fluent.DrawText(e.Graphics, "\uE76C", Fluent.IconFont(7.5f), r,
                item.Enabled ? Fluent.TextSecondary : Fluent.TextDisabled,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    internal sealed class MoonColors : ProfessionalColorTable
    {
        public override Color SeparatorLight { get { return Fluent.Border; } }
        public override Color SeparatorDark { get { return Fluent.Border; } }
        public override Color ToolStripDropDownBackground { get { return Fluent.Menu; } }
        public override Color ImageMarginGradientBegin { get { return Fluent.Menu; } }
        public override Color ImageMarginGradientMiddle { get { return Fluent.Menu; } }
        public override Color ImageMarginGradientEnd { get { return Fluent.Menu; } }
        public override Color ToolStripBorder { get { return Fluent.Border; } }
        public override Color MenuBorder { get { return Fluent.Border; } }
        public override Color MenuItemSelected { get { return Fluent.ControlHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Fluent.ControlHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Fluent.ControlHover; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
    }
}
