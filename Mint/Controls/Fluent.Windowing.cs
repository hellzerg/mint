using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Mint {
    internal static partial class Fluent {
        #region Native

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        const int DWMWA_BORDER_COLOR = 34;
        const int DWMWA_CAPTION_COLOR = 35;
        const int EM_SETCUEBANNER = 0x1501;

        static int ToColorRef(Color c)
        {
            return c.R | (c.G << 8) | (c.B << 16);
        }

        #endregion

        static void WhenHandleReady(Control c, Action<Control> action)
        {
            if (c.IsHandleCreated) action(c);
            c.HandleCreated += (s, e) => action((Control)s);
        }

        // Theme-aware title bar, matching caption color and rounded corners (Windows 10 1809+ / 11).
        internal static void StyleWindow(Form f)
        {
            WhenHandleReady(f, c =>
            {
                try
                {
                    int dark = IsDark ? 1 : 0;
                    if (DwmSetWindowAttribute(c.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, 4) != 0)
                    {
                        DwmSetWindowAttribute(c.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref dark, 4);
                    }

                    int caption = ToColorRef(c.BackColor);
                    DwmSetWindowAttribute(c.Handle, DWMWA_CAPTION_COLOR, ref caption, 4);

                    int border = ToColorRef(Border);
                    DwmSetWindowAttribute(c.Handle, DWMWA_BORDER_COLOR, ref border, 4);

                    int round = 2;
                    DwmSetWindowAttribute(c.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, 4);
                }
                catch { }
            });
        }

        internal static void ThemeScrollBars(Control c)
        {
            WhenHandleReady(c, x =>
            {
                try { SetWindowTheme(x.Handle, IsDark ? "DarkMode_Explorer" : "Explorer", null); } catch { }
            });
        }

        internal static void SetPlaceholder(TextBox tb, string text)
        {
            WhenHandleReady(tb, x =>
            {
                try { SendMessage(x.Handle, EM_SETCUEBANNER, (IntPtr)1, text); } catch { }
            });
        }

        static void ApplyUiFont(Control control)
        {
            if (control.Font == null || control is IconLabel) return;
            string family = control.Font.FontFamily.Name;
            if (string.Equals(family, IconFamily, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(family, MonoFont, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(family, DisplayFont, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(control.Font.Name, DisplayFont, StringComparison.OrdinalIgnoreCase)) return;

            float size = (float)Math.Round(control.Font.SizeInPoints, 1);
            bool semibold = control.Font.Bold || family.IndexOf("Semibold", StringComparison.OrdinalIgnoreCase) >= 0;
            string expected = semibold ? UiFontSemibold : UiFont;
            if (string.Equals(control.Font.Name, expected, StringComparison.OrdinalIgnoreCase)) return;
            control.Font = semibold ? UiSemibold(size) : Ui(size);
        }

        // Applies the active palette and shared Mint typography to a form and all its children.
        internal static void Apply(Form f)
        {
            if (f == null) return;

            // Designer-created controls use the default dark palette constants. Map those
            // initial values when a saved preference starts Mint in another appearance mode.
            Palette previous = _previousPalette ?? new Palette(true, Options.CurrentOptions.Theme);
            Palette current = CurrentPalette;

            f.BackColor = current.Background;
            f.ForeColor = current.Text;

            StyleWindow(f);

            foreach (Control c in Utilities.GetSelfAndChildrenRecursive(f).Reverse())
            {
                if (!(c is Form))
                {
                    c.BackColor = MapThemeColor(c.BackColor, previous, current);
                    c.ForeColor = MapThemeColor(c.ForeColor, previous, current);
                }

                Card card = c as Card;
                if (card != null)
                {
                    card.BackColor = current.Surface;
                    card.BorderColor = current.Border;
                }

                FooterPanel footer = c as FooterPanel;
                if (footer != null) footer.BackColor = current.Surface;

                FluentGrid grid = c as FluentGrid;
                if (grid != null) grid.ApplyColors(null, null);

                DataGridView dataGrid = c as DataGridView;
                if (dataGrid != null) MapGridColors(dataGrid, previous, current);

                IconLabel icon = c as IconLabel;
                if (icon != null && icon.GlyphColor.HasValue)
                {
                    icon.GlyphColor = MapThemeColor(icon.GlyphColor.Value, previous, current);
                    icon.UpdateColor();
                }

                if (c is Label && !(c is IconLabel))
                {
                    string role = Convert.ToString(c.Tag);
                    if (role == Options.ThemeFlag) c.ForeColor = AccentText;
                    else if (role == "secondary" || c.Name == "lblversion" || c.Name == "lblNoMatch") c.ForeColor = TextSecondary;
                    else c.ForeColor = Text;
                    if (c.BackColor.IsEmpty || c.BackColor == SystemColors.Control) c.BackColor = Color.Transparent;
                }

                LinkLabel link = c as LinkLabel;
                if (link != null)
                {
                    link.LinkColor = AccentText;
                    link.ActiveLinkColor = Text;
                    link.VisitedLinkColor = TextSecondary;
                    link.DisabledLinkColor = TextDisabled;
                    link.LinkBehavior = LinkBehavior.HoverUnderline;
                }

                if (c is MoonList)
                {
                    c.BackColor = current.Surface;
                    c.ForeColor = current.Text;
                }

                MoonSelect selector = c as MoonSelect;
                if (selector != null)
                {
                    selector.BackColor = current.Control;
                    selector.ForeColor = current.Text;
                }

                if (c is TextBoxBase && !(c.Parent is InputBox))
                {
                    c.BackColor = current.Control;
                    c.ForeColor = current.Text;
                }
                else if (c is ComboBox)
                {
                    c.BackColor = current.Control;
                    c.ForeColor = current.Text;
                    ((ComboBox)c).FlatStyle = FlatStyle.Flat;
                }
                else if (c is Panel && !(c is Card) && !(c is FooterPanel) && !(c is InputBox) &&
                         (c.BackColor.IsEmpty || c.BackColor == SystemColors.Control))
                {
                    c.BackColor = c.Parent == null ? current.Background : c.Parent.BackColor;
                }

                if (c is ModernButton || c is Label || c is TextBoxBase || c is ComboBox ||
                    c is MoonCheck || c is MoonList || c is MoonSelect)
                    ApplyUiFont(c);

                if (c is TextBoxBase && ((TextBoxBase)c).Multiline) ThemeScrollBars(c);
                if (c is DataGridView)
                {
                    foreach (Control child in c.Controls)
                    {
                        if (child is ScrollBar) ThemeScrollBars(child);
                    }
                }
                if (c.ContextMenuStrip != null) StyleMenu(c.ContextMenuStrip);
            }

            foreach (InputBox input in Utilities.GetSelfAndChildrenRecursive(f).OfType<InputBox>())
                input.ApplyPalette();

            foreach (Control control in Utilities.GetSelfAndChildrenRecursive(f))
            {
                if (!control.IsDisposed)
                    control.Invalidate();
            }
        }

        // Theme-aware base styling for dialogs.
        internal static void StyleDialog(Form f)
        {
            f.BackColor = Background;
            f.ForeColor = Text;
            Apply(f);
        }

        internal static void SetEye(IconLabel eye, bool passwordVisible)
        {
            eye.Fallback = passwordVisible ? "\u25CB" : "\u25CF";
            eye.Glyph = passwordVisible ? Glyphs.Hide : Glyphs.View;
            eye.Active = passwordVisible;
        }

    }
}
