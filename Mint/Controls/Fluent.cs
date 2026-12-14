using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Mint
{
    // Shared palette, typography and drawing helpers for Mint’s Fluent-inspired UI.
    internal static partial class Fluent
    {
        // Shared logical layout tokens. WinForms AutoScaleMode.Dpi scales these values;
        // application code deliberately does not apply its own DeviceDpi multiplier.
        internal static class Metrics
        {
            internal const int WindowPadding = 22;
            internal const int CardPadding = 18;
            internal const int CardRadius = 12;
            internal const int SubtleCardRadius = 10;
            internal const int SectionSpacing = 18;
            internal const int FieldHeight = 42;
            internal const int ButtonHeight = 40;
            internal const int FieldLabelHeight = 22;
            internal const int FieldSpacing = 12;
            internal const int ListItemHeight = 60;
            internal const int AppListItemHeight = 56;
            internal const int DialogHeaderHeight = 52;
        }

        sealed class Palette
        {
            internal readonly Color Background;
            internal readonly Color Surface;
            internal readonly Color Control;
            internal readonly Color ControlHover;
            internal readonly Color ControlPressed;
            internal readonly Color Border;
            internal readonly Color BorderStrong;
            internal readonly Color Menu;
            internal readonly Color Text;
            internal readonly Color TextSecondary;
            internal readonly Color TextDisabled;
            internal readonly Color Danger;
            internal readonly Color Success;
            internal readonly Color Warning;
            internal readonly Color Caution;
            internal readonly Color Favorite;
            internal readonly Color Accent;

            internal Palette(bool dark, Theme theme)
            {
                Accent = ThemeAccent(theme);
                if (dark)
                {
                    Background = Color.FromArgb(30, 31, 34);
                    Surface = Color.FromArgb(39, 41, 45);
                    Control = Color.FromArgb(47, 50, 55);
                    ControlHover = Color.FromArgb(57, 61, 67);
                    ControlPressed = Color.FromArgb(34, 36, 40);
                    Border = Color.FromArgb(59, 63, 70);
                    BorderStrong = Color.FromArgb(85, 91, 100);
                    Menu = Color.FromArgb(39, 41, 45);
                    Text = Color.FromArgb(243, 244, 246);
                    TextSecondary = Color.FromArgb(177, 183, 192);
                    TextDisabled = Color.FromArgb(130, 137, 147);
                    Danger = Color.FromArgb(255, 112, 112);
                    Success = Color.FromArgb(105, 197, 125);
                    Warning = Color.FromArgb(245, 190, 82);
                    Caution = Color.FromArgb(244, 151, 91);
                    Favorite = Color.FromArgb(245, 200, 91);
                }
                else
                {
                    Background = Color.FromArgb(244, 245, 247);
                    Surface = Color.FromArgb(255, 255, 255);
                    Control = Color.FromArgb(248, 249, 251);
                    ControlHover = Color.FromArgb(235, 238, 242);
                    ControlPressed = Color.FromArgb(224, 228, 233);
                    Border = Color.FromArgb(218, 222, 228);
                    BorderStrong = Color.FromArgb(181, 188, 198);
                    Menu = Color.FromArgb(255, 255, 255);
                    Text = Color.FromArgb(31, 35, 40);
                    TextSecondary = Color.FromArgb(91, 100, 112);
                    TextDisabled = Color.FromArgb(133, 142, 153);
                    Danger = Color.FromArgb(190, 45, 54);
                    Success = Color.FromArgb(20, 125, 70);
                    Warning = Color.FromArgb(153, 94, 0);
                    Caution = Color.FromArgb(184, 82, 30);
                    Favorite = Color.FromArgb(146, 98, 0);
                }
            }
        }

        static Palette _palette;
        static Palette _previousPalette;

        // Interactive sizing suppresses transient hover animation repaints until the user releases the edge.
        internal static bool IsInteractiveResize { get; set; }

        static Palette CurrentPalette
        {
            get
            {
                if (_palette == null) _palette = CreatePalette();
                return _palette;
            }
        }

        static Palette CreatePalette()
        {
            bool dark;
            switch (Options.CurrentOptions.AppearanceMode)
            {
                case AppearanceMode.Light:
                    dark = false;
                    break;
                case AppearanceMode.System:
                    dark = !SystemUsesLightTheme();
                    break;
                default:
                    dark = true;
                    break;
            }

            return new Palette(dark, Options.CurrentOptions.Theme);
        }

        internal static Color ThemeAccent(Theme theme)
        {
            switch (theme)
            {
                case Theme.Amber: return Color.FromArgb(216, 188, 112);
                case Theme.Jade: return Color.FromArgb(134, 185, 154);
                case Theme.Ruby: return Color.FromArgb(217, 146, 154);
                case Theme.Silver: return Color.FromArgb(178, 178, 178);
                case Theme.Azurite: return Color.FromArgb(141, 182, 217);
                case Theme.Amethyst: return Color.FromArgb(185, 161, 212);
                default: return Color.FromArgb(178, 178, 178);
            }
        }

        static bool SystemUsesLightTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    return value == null || Convert.ToInt32(value) != 0;
                }
            }
            catch
            {
                return true;
            }
        }

        internal static bool IsDark { get { return CurrentPalette.Background.R < 128; } }

        internal static Color Background { get { return CurrentPalette.Background; } }
        internal static Color Surface { get { return CurrentPalette.Surface; } }
        internal static Color Control { get { return CurrentPalette.Control; } }
        internal static Color ControlHover { get { return CurrentPalette.ControlHover; } }
        internal static Color ControlPressed { get { return CurrentPalette.ControlPressed; } }
        internal static Color Border { get { return CurrentPalette.Border; } }
        internal static Color BorderStrong { get { return CurrentPalette.BorderStrong; } }
        internal static Color Menu { get { return CurrentPalette.Menu; } }
        internal static Color Text { get { return CurrentPalette.Text; } }
        internal static Color TextSecondary { get { return CurrentPalette.TextSecondary; } }
        internal static Color TextDisabled { get { return CurrentPalette.TextDisabled; } }
        internal static Color Danger { get { return CurrentPalette.Danger; } }
        internal static Color Success { get { return CurrentPalette.Success; } }
        internal static Color Warning { get { return CurrentPalette.Warning; } }
        internal static Color Caution { get { return CurrentPalette.Caution; } }
        internal static Color Favorite { get { return CurrentPalette.Favorite; } }

        internal static void RefreshPalette()
        {
            _previousPalette = CurrentPalette;
            _palette = CreatePalette();
        }

        internal static void CompletePaletteChange()
        {
            _previousPalette = null;
        }

        internal static Color Accent { get { return CurrentPalette.Accent; } }
        internal static Color AccentText { get { return AccentTextOn(Control); } }
        internal static Color AccentHoverText { get { return AccentTextOn(ControlHover); } }
        internal static Color AccentTextOn(Color background) { return AccessibleAccentText(Accent, background); }
        internal static Color OnAccent { get { return OnColor(Accent); } }

        private static Color AccessibleAccentText(Color accent, Color background)
        {
            if (ContrastRatio(accent, background) >= 4.5)
                return accent;

            Color target = OnColor(background);
            float low = 0f;
            float high = 1f;

            for (int i = 0; i < 18; i++)
            {
                float middle = (low + high) / 2f;
                Color candidate = Blend(accent, target, middle);
                if (ContrastRatio(candidate, background) >= 4.5)
                    high = middle;
                else
                    low = middle;
            }

            return Blend(accent, target, high);
        }

        private static double ContrastRatio(Color foreground, Color background)
        {
            double foregroundLuminance = Luminance(foreground);
            double backgroundLuminance = Luminance(background);
            double lighter = Math.Max(foregroundLuminance, backgroundLuminance);
            double darker = Math.Min(foregroundLuminance, backgroundLuminance);
            return (lighter + 0.05) / (darker + 0.05);
        }

        // Windows 11 ships Segoe UI Variable (optical sizes, hinted for ClearType); Windows 10 falls back to Segoe UI.
        // GDI+ truncates family names to 31 chars, hence "Display Semib".
        internal static readonly string UiFont = ResolveFamily("Segoe UI Variable Text", "Segoe UI");
        internal static readonly string UiFontSemibold = ResolveFamily("Segoe UI Variable Text Semibold", "Segoe UI Semibold");
        internal static readonly string DisplayFont = ResolveFamily("Segoe UI Variable Display Semib", "Segoe UI Semibold");
        internal static readonly string MonoFont = ResolveFamily("Cascadia Mono SemiLight", "Cascadia Mono", "Consolas");

        static HashSet<string> _installedFamilies;

        static string ResolveFamily(params string[] candidates)
        {
            if (_installedFamilies == null)
            {
                _installedFamilies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    using (InstalledFontCollection fonts = new InstalledFontCollection())
                    {
                        foreach (FontFamily f in fonts.Families) _installedFamilies.Add(f.Name);
                    }
                }
                catch { }
            }

            foreach (string name in candidates)
            {
                if (_installedFamilies.Contains(name)) return name;
            }
            return candidates[candidates.Length - 1];
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        sealed class LogFont
        {
            public int lfHeight;
            public int lfWidth;
            public int lfEscapement;
            public int lfOrientation;
            public int lfWeight;
            public byte lfItalic;
            public byte lfUnderline;
            public byte lfStrikeOut;
            public byte lfCharSet;
            public byte lfOutPrecision;
            public byte lfClipPrecision;
            public byte lfQuality;
            public byte lfPitchAndFamily;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string lfFaceName = string.Empty;
        }

        static readonly object FontCacheSync = new object();
        static readonly Dictionary<string, Font> _fontCache = new Dictionary<string, Font>(StringComparer.Ordinal);

        static Font CachedFont(string key, Func<Font> factory)
        {
            lock (FontCacheSync)
            {
                Font font;
                if (!_fontCache.TryGetValue(key, out font))
                {
                    font = factory();
                    _fontCache.Add(key, font);
                }
                return font;
            }
        }

        // The shared fonts remain alive for the lifetime of the UI message loop. Release
        // their GDI handles once every form and menu has been disposed at application exit.
        internal static void ReleaseCachedFonts()
        {
            lock (FontCacheSync)
            {
                foreach (Font font in _fontCache.Values)
                    font.Dispose();
                _fontCache.Clear();

                foreach (Font font in _iconFonts.Values)
                    font.Dispose();
                _iconFonts.Clear();
            }
        }

        internal static Font Ui(float points)
        {
            string key = "ui:" + points.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return CachedFont(key, () =>
            {
                using (Font regular = new Font(UiFont, points))
                {
                    try
                    {
                        LogFont logFont = new LogFont();
                        regular.ToLogFont(logFont);
                        logFont.lfWeight = 500;
                        return Font.FromLogFont(logFont);
                    }
                    catch
                    {
                        return new Font(UiFontSemibold, points);
                    }
                }
            });
        }

        internal static Font UiSemibold(float points)
        {
            string key = "semibold:" + points.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return CachedFont(key, () => new Font(UiFontSemibold, points));
        }

        internal static Font Display(float points)
        {
            string key = "display:" + points.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return CachedFont(key, () => new Font(DisplayFont, points));
        }

        internal static Font Mono(float points)
        {
            string key = "mono:" + points.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return CachedFont(key, () => new Font(MonoFont, points));
        }

        #region Text

        // Central text helpers: crisp GDI ClearType text that follows the system ClearType settings.
        internal static void DrawText(Graphics g, string text, Font font, Rectangle bounds, Color color, Color backColor, TextFormatFlags flags)
        {
            if (string.IsNullOrEmpty(text) || bounds.Width <= 0 || bounds.Height <= 0) return;
            TextRenderer.DrawText(g, text, font, bounds, color, backColor, flags);
        }

        internal static void DrawText(Graphics g, string text, Font font, Rectangle bounds, Color color, TextFormatFlags flags)
        {
            if (string.IsNullOrEmpty(text) || bounds.Width <= 0 || bounds.Height <= 0) return;
            TextRenderer.DrawText(g, text, font, bounds, color, flags);
        }

        internal static Size MeasureText(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font);
        }

        internal static Size MeasureText(Graphics g, string text, Font font, Size proposedSize, TextFormatFlags flags)
        {
            return TextRenderer.MeasureText(g, text, font, proposedSize, flags);
        }

        internal static Size MeasureText(string text, Font font, Size proposedSize, TextFormatFlags flags)
        {
            return TextRenderer.MeasureText(text, font, proposedSize, flags);
        }

        internal static TextFormatFlags AlignmentFlags(ContentAlignment align)
        {
            TextFormatFlags f = TextFormatFlags.Default;
            switch (align)
            {
                case ContentAlignment.TopCenter: f = TextFormatFlags.HorizontalCenter; break;
                case ContentAlignment.TopRight: f = TextFormatFlags.Right; break;
                case ContentAlignment.MiddleLeft: f = TextFormatFlags.VerticalCenter; break;
                case ContentAlignment.MiddleCenter: f = TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter; break;
                case ContentAlignment.MiddleRight: f = TextFormatFlags.VerticalCenter | TextFormatFlags.Right; break;
                case ContentAlignment.BottomLeft: f = TextFormatFlags.Bottom; break;
                case ContentAlignment.BottomCenter: f = TextFormatFlags.Bottom | TextFormatFlags.HorizontalCenter; break;
                case ContentAlignment.BottomRight: f = TextFormatFlags.Bottom | TextFormatFlags.Right; break;
            }
            return f;
        }

        internal static TextFormatFlags AlignmentFlags(DataGridViewContentAlignment align)
        {
            switch (align)
            {
                case DataGridViewContentAlignment.TopLeft: return AlignmentFlags(ContentAlignment.TopLeft);
                case DataGridViewContentAlignment.TopCenter: return AlignmentFlags(ContentAlignment.TopCenter);
                case DataGridViewContentAlignment.TopRight: return AlignmentFlags(ContentAlignment.TopRight);
                case DataGridViewContentAlignment.MiddleCenter: return AlignmentFlags(ContentAlignment.MiddleCenter);
                case DataGridViewContentAlignment.MiddleRight: return AlignmentFlags(ContentAlignment.MiddleRight);
                case DataGridViewContentAlignment.BottomLeft: return AlignmentFlags(ContentAlignment.BottomLeft);
                case DataGridViewContentAlignment.BottomCenter: return AlignmentFlags(ContentAlignment.BottomCenter);
                case DataGridViewContentAlignment.BottomRight: return AlignmentFlags(ContentAlignment.BottomRight);
                default: return AlignmentFlags(ContentAlignment.MiddleLeft);
            }
        }

        #endregion

        internal static class Glyphs
        {
            internal const string Add = "\uE710";
            internal const string Edit = "\uE70F";
            internal const string Delete = "\uE74D";
            internal const string Copy = "\uE8C8";
            internal const string Contact = "\uE77B";
            internal const string AppFile = "\uE8A5";
            internal const string DisplayName = "\uE8D2";
            internal const string Folder = "\uE8B7";
            internal const string Home = "\uE80F";
            internal const string SignOut = "\uE8AC";
            internal const string Key = "\uE8D7";
            internal const string Link = "\uE71B";
            internal const string Lock = "\uE72E";
            internal const string Settings = "\uE713";
            internal const string More = "\uE712";
            internal const string Search = "\uE721";
            internal const string Cancel = "\uE711";
            internal const string Info = "\uE946";
            internal const string Download = "\uE896";
            internal const string Shield = "\uEA18";
            internal const string View = "\uE7B3";
            internal const string Hide = "\uED1A";
            internal const string Refresh = "\uE72C";
            internal const string ChevronDown = "\uE70D";
            internal const string ChevronUp = "\uE70E";
            internal const string Checkmark = "\uE73E";
            internal const string Warning = "\uE7BA";
            internal const string Clear = "\uE894";
            internal const string Star = "\uE734";
            internal const string StarFill = "\uE735";
            internal const string Tag = "\uE8EC";
            internal const string Partial = "\uE738";
            internal const string Filter = "\uE71C";
            internal const string Sort = "\uE8CB";
            internal const string Play = "\uE768";
            internal const string History = "\uE81C";
        }

        static string _iconFamily;
        internal static string IconFamily
        {
            get
            {
                if (_iconFamily == null)
                {
                    try
                    {
                        using (InstalledFontCollection fonts = new InstalledFontCollection())
                        {
                            bool hasFluentIcons = false;
                            bool hasMdl2Assets = false;
                            foreach (FontFamily family in fonts.Families)
                            {
                                if (string.Equals(family.Name, "Segoe Fluent Icons", StringComparison.OrdinalIgnoreCase))
                                    hasFluentIcons = true;
                                else if (string.Equals(family.Name, "Segoe MDL2 Assets", StringComparison.OrdinalIgnoreCase))
                                    hasMdl2Assets = true;

                                if (hasFluentIcons) break;
                            }

                            _iconFamily = hasFluentIcons ? "Segoe Fluent Icons" : hasMdl2Assets ? "Segoe MDL2 Assets" : string.Empty;
                        }
                    }
                    catch
                    {
                        _iconFamily = string.Empty;
                    }
                }
                return _iconFamily;
            }
        }

        internal static bool HasIcons { get { return IconFamily.Length > 0; } }

        static readonly Dictionary<float, Font> _iconFonts = new Dictionary<float, Font>();
        internal static Font IconFont(float points)
        {
            lock (FontCacheSync)
            {
                Font font;
                if (!_iconFonts.TryGetValue(points, out font))
                {
                    font = new Font(HasIcons ? IconFamily : UiFont, points, FontStyle.Regular, GraphicsUnit.Point);
                    _iconFonts[points] = font;
                }
                return font;
            }
        }

        internal static Color Blend(Color from, Color to, float amount)
        {
            amount = Math.Max(0f, Math.Min(1f, amount));
            return Color.FromArgb(
                (int)(from.A + (to.A - from.A) * amount),
                (int)(from.R + (to.R - from.R) * amount),
                (int)(from.G + (to.G - from.G) * amount),
                (int)(from.B + (to.B - from.B) * amount));
        }

        internal static double Luminance(Color c)
        {
            double r = c.R / 255.0;
            double g = c.G / 255.0;
            double b = c.B / 255.0;

            r = r <= 0.04045 ? r / 12.92 : Math.Pow((r + 0.055) / 1.055, 2.4);
            g = g <= 0.04045 ? g / 12.92 : Math.Pow((g + 0.055) / 1.055, 2.4);
            b = b <= 0.04045 ? b / 12.92 : Math.Pow((b + 0.055) / 1.055, 2.4);

            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        internal static Color OnColor(Color color)
        {
            double luminance = Luminance(color);
            double whiteContrast = 1.05 / (luminance + 0.05);
            double blackContrast = (luminance + 0.05) / 0.05;
            return blackContrast >= whiteContrast ? Color.Black : Color.White;
        }

        static Color MapThemeColor(Color color, Palette from, Palette to)
        {
            if (from == null || to == null || color.IsEmpty || color.A != 255) return color;

            if (color.ToArgb() == from.Background.ToArgb()) return to.Background;
            if (color.ToArgb() == from.Surface.ToArgb()) return to.Surface;
            if (color.ToArgb() == from.Control.ToArgb()) return to.Control;
            if (color.ToArgb() == from.ControlHover.ToArgb()) return to.ControlHover;
            if (color.ToArgb() == from.ControlPressed.ToArgb()) return to.ControlPressed;
            if (color.ToArgb() == from.Border.ToArgb()) return to.Border;
            if (color.ToArgb() == from.BorderStrong.ToArgb()) return to.BorderStrong;
            if (color.ToArgb() == from.Menu.ToArgb()) return to.Menu;
            if (color.ToArgb() == from.Text.ToArgb()) return to.Text;
            if (color.ToArgb() == from.TextSecondary.ToArgb()) return to.TextSecondary;
            if (color.ToArgb() == from.TextDisabled.ToArgb()) return to.TextDisabled;
            if (color.ToArgb() == from.Danger.ToArgb()) return to.Danger;
            if (color.ToArgb() == from.Success.ToArgb()) return to.Success;
            if (color.ToArgb() == from.Warning.ToArgb()) return to.Warning;
            if (color.ToArgb() == from.Caution.ToArgb()) return to.Caution;
            if (color.ToArgb() == from.Favorite.ToArgb()) return to.Favorite;
            if (color.ToArgb() == from.Accent.ToArgb()) return to.Accent;

            return color;
        }

        static void MapCellStyle(DataGridViewCellStyle style, Palette from, Palette to)
        {
            if (style == null) return;

            Color color = MapThemeColor(style.BackColor, from, to);
            if (color != style.BackColor) style.BackColor = color;

            color = MapThemeColor(style.ForeColor, from, to);
            if (color != style.ForeColor) style.ForeColor = color;

            color = MapThemeColor(style.SelectionBackColor, from, to);
            if (color != style.SelectionBackColor) style.SelectionBackColor = color;

            color = MapThemeColor(style.SelectionForeColor, from, to);
            if (color != style.SelectionForeColor) style.SelectionForeColor = color;
        }

        static void MapGridColors(DataGridView grid, Palette from, Palette to)
        {
            MapCellStyle(grid.DefaultCellStyle, from, to);
            MapCellStyle(grid.AlternatingRowsDefaultCellStyle, from, to);
            MapCellStyle(grid.RowsDefaultCellStyle, from, to);
            MapCellStyle(grid.ColumnHeadersDefaultCellStyle, from, to);
            MapCellStyle(grid.RowHeadersDefaultCellStyle, from, to);

            foreach (DataGridViewColumn column in grid.Columns)
            {
                MapCellStyle(column.DefaultCellStyle, from, to);
                MapCellStyle(column.HeaderCell.Style, from, to);
            }

            foreach (DataGridViewRow row in grid.Rows)
            {
                MapCellStyle(row.DefaultCellStyle, from, to);
                foreach (DataGridViewCell cell in row.Cells)
                {
                    MapCellStyle(cell.Style, from, to);
                }
            }
        }

        internal static Color SelectionColor
        {
            get { return Blend(Surface, Accent, 0.32f); }
        }

        internal static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static Color EffectiveBackColor(Control c)
        {
            while (c != null)
            {
                if (c.BackColor.A == 255) return c.BackColor;
                c = c.Parent;
            }
            return Background;
        }

        // Renders an icon glyph centered on its actual outline (not the font's line box),
        // so every icon sits optically centered in its square.
        internal static Bitmap GlyphImage(string glyph, Color color, int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            if (!HasIcons)
            {
                // The active-group marker must remain visible even on systems without Segoe Fluent Icons.
                if (string.Equals(glyph, Glyphs.Checkmark, StringComparison.Ordinal))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        TextRenderer.DrawText(g, "\u2713", Ui(9f), new Rectangle(0, 0, size, size), color,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                    }
                }
                return bmp;
            }

            using (Graphics g = Graphics.FromImage(bmp))
            using (FontFamily family = new FontFamily(IconFamily))
            using (GraphicsPath path = new GraphicsPath())
            using (SolidBrush b = new SolidBrush(color))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                path.AddString(glyph, family, (int)FontStyle.Regular, size, PointF.Empty, StringFormat.GenericTypographic);
                RectangleF bounds = path.GetBounds();
                if (bounds.Width <= 0 || bounds.Height <= 0) return bmp;

                float max = size * 0.94f;
                float scale = Math.Min(1f, max / Math.Max(bounds.Width, bounds.Height));

                using (Matrix m = new Matrix())
                {
                    m.Translate(size / 2f, size / 2f);
                    m.Scale(scale, scale);
                    m.Translate(-(bounds.X + bounds.Width / 2f), -(bounds.Y + bounds.Height / 2f));
                    path.Transform(m);
                }
                g.FillPath(b, path);
            }
            return bmp;
        }

    }

}
