using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Mint
{
    internal static partial class Fluent
    {
        sealed class MenuGlyph
        {
            internal readonly string Value;
            internal readonly int LogicalSize;

            internal MenuGlyph(string value, int logicalSize)
            {
                Value = value;
                LogicalSize = logicalSize;
            }
        }

        sealed class MenuMetrics
        {
            internal readonly int Width;
            internal MenuMetrics(int width) { Width = width; }
        }

        sealed class OwnedMenuImage
        {
            internal readonly Image Image;
            internal OwnedMenuImage(Image image) { Image = image; }
        }

        static readonly ConditionalWeakTable<ToolStripItem, MenuGlyph> MenuGlyphs = new ConditionalWeakTable<ToolStripItem, MenuGlyph>();
        static readonly ConditionalWeakTable<ToolStripItem, OwnedMenuImage> OwnedMenuImages =
            new ConditionalWeakTable<ToolStripItem, OwnedMenuImage>();
        static readonly ConditionalWeakTable<ToolStripItem, object> MenuImageDisposeHooks =
            new ConditionalWeakTable<ToolStripItem, object>();
        static readonly ConditionalWeakTable<ToolStripDropDown, MenuMetrics> MenuMetricsCache =
            new ConditionalWeakTable<ToolStripDropDown, MenuMetrics>();

        private static void SetOwnedMenuImage(ToolStripItem item, Image image)
        {
            Image previous = item.Image;
            OwnedMenuImage ownedPrevious;
            if (OwnedMenuImages.TryGetValue(item, out ownedPrevious))
            {
                previous = ownedPrevious.Image;
                OwnedMenuImages.Remove(item);
            }

            item.Image = image;
            OwnedMenuImages.Add(item, new OwnedMenuImage(image));

            object hook;
            if (!MenuImageDisposeHooks.TryGetValue(item, out hook))
            {
                item.Disposed += MenuGlyphItem_Disposed;
                MenuImageDisposeHooks.Add(item, new object());
            }

            if (previous != null && !ReferenceEquals(previous, image))
                previous.Dispose();
        }

        private static void MenuGlyphItem_Disposed(object sender, EventArgs e)
        {
            ToolStripItem item = sender as ToolStripItem;
            if (item != null)
                ReleaseMenuGlyphImage(item);
        }

        internal static bool ReleaseMenuGlyphImage(ToolStripItem item)
        {
            if (item == null)
                return false;

            OwnedMenuImage owned;
            if (!OwnedMenuImages.TryGetValue(item, out owned))
                return false;

            OwnedMenuImages.Remove(item);
            if (ReferenceEquals(item.Image, owned.Image))
                item.Image = null;
            owned.Image.Dispose();
            return true;
        }


        internal static void StyleMenu(ToolStripDropDown menu)
        {
            StyleMenu(menu, false);
        }

        // Compact mode is reserved for the launcher menu, where large lists should remain scannable
        // without consuming as much vertical space as ordinary context menus.
        internal static void StyleMenu(ToolStripDropDown menu, bool compact)
        {
            MoonMenuRenderer currentRenderer = menu.Renderer as MoonMenuRenderer;
            bool initialize = currentRenderer == null;
            if (initialize || currentRenderer.Compact != compact)
                menu.Renderer = new MoonMenuRenderer(compact);

            menu.Font = Ui(compact ? 9.5f : 10f);
            menu.BackColor = Menu;
            menu.ForeColor = Text;
            int horizontalPadding = compact ? 5 : 6;
            int verticalPadding = compact ? 4 : 5;
            menu.Padding = new Padding(horizontalPadding, verticalPadding,
                horizontalPadding, verticalPadding);

            ToolStripDropDownMenu dropDown = menu as ToolStripDropDownMenu;
            if (dropDown != null)
            {
                dropDown.ShowImageMargin = true;
                dropDown.ShowCheckMargin = false;
                int imageSize = compact ? 16 : 18;
                dropDown.ImageScalingSize = new Size(imageSize, imageSize);
            }

            StyleMenuItems(menu, compact);

            if (initialize)
            {
                menu.Opening += (s, e) => FitMenuWidth(menu);
                menu.LayoutCompleted += (s, e) => StretchMenuItems(menu);
                WhenHandleReady(menu, c =>
                {
                    try
                    {
                        int round = 3;
                        DwmSetWindowAttribute(c.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, 4);
                    }
                    catch { }
                });
            }
        }

        // Applies the menu font, colors and row height to the items; call again after adding items to a styled menu.
        internal static void StyleMenuItems(ToolStripDropDown menu)
        {
            StyleMenuItems(menu, false);
        }

        internal static void StyleMenuItems(ToolStripDropDown menu, bool compact)
        {
            // Reserve enough image-margin width for explicitly larger launcher Open/Exit glyphs.
            // Without this, ToolStrip scales a high-resolution image back into the old 14/16 px slot.
            ToolStripDropDownMenu imageMenu = menu as ToolStripDropDownMenu;
            if (imageMenu != null)
            {
                int maximumLogicalIconSize = compact ? 14 : 16;
                foreach (ToolStripItem candidate in menu.Items)
                {
                    MenuGlyph candidateGlyph;
                    if (MenuGlyphs.TryGetValue(candidate, out candidateGlyph))
                    {
                        int candidateSize = candidateGlyph.LogicalSize > 0
                            ? candidateGlyph.LogicalSize
                            : (compact ? 14 : 16);
                        maximumLogicalIconSize = Math.Max(maximumLogicalIconSize, candidateSize);
                    }
                }
                imageMenu.ImageScalingSize = new Size(maximumLogicalIconSize, maximumLogicalIconSize);
            }

            int requiredWidth = 0;
            foreach (ToolStripItem item in menu.Items)
            {
                ToolStripSeparator separator = item as ToolStripSeparator;
                if (separator != null)
                {
                    separator.Margin = new Padding(compact ? 7 : 9, compact ? 2 : 3,
                        compact ? 7 : 9, compact ? 2 : 3);
                    separator.Padding = Padding.Empty;
                    separator.AutoSize = false;
                    separator.Height = compact ? 7 : 9;
                    continue;
                }

                Color itemColor = MapThemeColor(item.ForeColor, _previousPalette, CurrentPalette);
                bool accentItem = itemColor.ToArgb() == Accent.ToArgb() || itemColor.ToArgb() == AccentText.ToArgb();
                if (!accentItem && _previousPalette != null)
                    accentItem = item.ForeColor.ToArgb() == AccessibleAccentText(Accent, _previousPalette.Control).ToArgb();
                item.ForeColor = itemColor == Danger ? Danger : accentItem ? AccentText : Text;
                item.Font = menu.Font;

                MenuGlyph glyph;
                if (MenuGlyphs.TryGetValue(item, out glyph))
                {
                    int logicalSize = glyph.LogicalSize > 0 ? glyph.LogicalSize : (compact ? 14 : 16);
                    int iconSize = logicalSize;
                    SetOwnedMenuImage(item, GlyphImage(glyph.Value, TextSecondary, iconSize));
                }

                ToolStripMenuItem mi = item as ToolStripMenuItem;
                if (mi == null) continue;

                mi.ImageScaling = ToolStripItemImageScaling.SizeToFit;
                mi.Margin = new Padding(3, compact ? 1 : 2, 3, compact ? 1 : 2);
                mi.Padding = compact
                    ? new Padding(7, 4, 8, 4)
                    : new Padding(9, 7, 10, 7);
                requiredWidth = Math.Max(requiredWidth, MoonMenuRenderer.RequiredWidth(mi));
                if (mi.HasDropDownItems) StyleMenu(mi.DropDown, compact);
            }

            MenuMetricsCache.Remove(menu);
            MenuMetricsCache.Add(menu, new MenuMetrics(requiredWidth + menu.Padding.Horizontal + 2));
        }

        // Sizes the menu so the renderer's fixed icon/text/shortcut/arrow columns always fit;
        // the dropdown otherwise keeps a stale width after its items were restyled.
        static void FitMenuWidth(ToolStripDropDown menu)
        {
            MenuMetrics metrics;
            if (!MenuMetricsCache.TryGetValue(menu, out metrics))
            {
                int requiredWidth = 0;
                foreach (ToolStripItem item in menu.Items)
                {
                    ToolStripMenuItem mi = item as ToolStripMenuItem;
                    if (mi != null && item.Available)
                        requiredWidth = Math.Max(requiredWidth, MoonMenuRenderer.RequiredWidth(mi));
                }

                metrics = new MenuMetrics(requiredWidth + menu.Padding.Horizontal + 2);
                MenuMetricsCache.Add(menu, metrics);
            }

            int total = metrics.Width;
            if (menu.MinimumSize.Width != total) menu.MinimumSize = new Size(total, 0);
            if (menu.Width < total) menu.Width = total;
            menu.PerformLayout();
        }

        // The dropdown layout sizes items to their own preferred width. Stretch them to the
        // same inner width while preserving both outer margins; otherwise submenu highlights
        // sit too close to the right edge and look less rounded than the left edge.
        static void StretchMenuItems(ToolStripDropDown menu)
        {
            Rectangle display = menu.DisplayRectangle;
            foreach (ToolStripItem item in menu.Items)
            {
                if (!item.Available) continue;

                int right = display.Right - item.Margin.Right;
                int width = right - item.Bounds.X;
                if (width > 0 && item.Width != width)
                    item.Width = width;
            }
        }

        internal static bool IsMenuGlyph(ToolStripItem item)
        {
            MenuGlyph glyph;
            return item != null && MenuGlyphs.TryGetValue(item, out glyph);
        }

        internal static int MenuGlyphLogicalSize(ToolStripItem item)
        {
            MenuGlyph glyph;
            return item != null && MenuGlyphs.TryGetValue(item, out glyph) ? glyph.LogicalSize : 0;
        }

        internal static void SetMenuGlyph(ToolStripItem item, string glyph)
        {
            SetMenuGlyph(item, glyph, 0);
        }

        internal static void SetMenuGlyph(ToolStripItem item, string glyph, int logicalSize)
        {
            if (item == null || (!HasIcons && !string.Equals(glyph, Glyphs.Checkmark, StringComparison.Ordinal)))
                return;

            logicalSize = logicalSize <= 0 ? 0 : Math.Max(12, Math.Min(24, logicalSize));
            int renderSize = logicalSize > 0 ? logicalSize : 16;
            item.ImageScaling = ToolStripItemImageScaling.None;
            MenuGlyphs.Remove(item);
            MenuGlyphs.Add(item, new MenuGlyph(glyph ?? string.Empty, logicalSize));
            SetOwnedMenuImage(item, GlyphImage(glyph, TextSecondary, renderSize));
        }

        // Theme-aware, padded tooltips.
        internal static void StyleToolTip(ToolTip tip)
        {
            tip.OwnerDraw = true;
            tip.BackColor = Menu;
            tip.ForeColor = Text;
            tip.InitialDelay = 400;
            tip.ReshowDelay = 100;

            Font font = Ui(9.5f);

            tip.Popup += (s, e) =>
            {
                Size text = Fluent.MeasureText(tip.GetToolTip(e.AssociatedControl), font);
                e.ToolTipSize = new Size(text.Width + 20, text.Height + 12);
            };

            tip.Draw += (s, e) =>
            {
                e.Graphics.Clear(Menu);
                using (Pen p = new Pen(Border))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
                }
                Fluent.DrawText(e.Graphics, e.ToolTipText, font, e.Bounds, Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            };
        }
    }
}
