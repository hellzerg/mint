using System;
using System.Drawing;
using System.Windows.Forms;

namespace Mint {
    public partial class MainForm {
        private void RestoreWindowPlacement()
        {
            if (!Options.CurrentOptions.RememberWindowBounds)
                return;

            WindowPlacementSettings placement = Options.CurrentOptions.WindowPlacement;
            if (placement == null || placement.Width < MinimumSize.Width ||
                placement.Height < MinimumSize.Height || placement.Width > 20000 ||
                placement.Height > 20000 || Math.Abs((long)placement.Left) > 1000000L ||
                Math.Abs((long)placement.Top) > 1000000L)
                return;

            Rectangle savedBounds = new Rectangle(
                placement.Left, placement.Top, placement.Width, placement.Height);
            Screen targetScreen = null;

            foreach (Screen screen in Screen.AllScreens)
            {
                Rectangle intersection = Rectangle.Intersect(savedBounds, screen.WorkingArea);
                if (intersection.Width >= Math.Min(64, savedBounds.Width) &&
                    intersection.Height >= Math.Min(48, savedBounds.Height))
                {
                    targetScreen = screen;
                    break;
                }
            }

            // Keep the normal centered startup behavior when the saved monitor is no longer available.
            if (targetScreen == null)
                return;

            Rectangle workArea = targetScreen.WorkingArea;
            int width = Math.Max(MinimumSize.Width, Math.Min(savedBounds.Width, workArea.Width));
            int height = Math.Max(MinimumSize.Height, Math.Min(savedBounds.Height, workArea.Height));
            int left = width > workArea.Width
                ? workArea.Left
                : Math.Max(workArea.Left, Math.Min(savedBounds.Left, workArea.Right - width));
            int top = height > workArea.Height
                ? workArea.Top
                : Math.Max(workArea.Top, Math.Min(savedBounds.Top, workArea.Bottom - height));

            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(left, top, width, height);
            _restoreWindowMaximized = placement.IsMaximized;
            if (placement.IsMaximized)
                WindowState = FormWindowState.Maximized;
        }

        private string SaveWindowPlacement()
        {
            try
            {
                SaveAppListUiState();

                if (Options.CurrentOptions.RememberWindowBounds)
                {
                    Rectangle normalBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                    if (normalBounds.Width >= MinimumSize.Width && normalBounds.Height >= MinimumSize.Height)
                    {
                        WindowPlacementSettings placement = Options.CurrentOptions.WindowPlacement;
                        if (placement == null)
                            placement = Options.CurrentOptions.WindowPlacement = new WindowPlacementSettings();

                        placement.Left = normalBounds.Left;
                        placement.Top = normalBounds.Top;
                        placement.Width = normalBounds.Width;
                        placement.Height = normalBounds.Height;
                        placement.IsMaximized = WindowState == FormWindowState.Minimized
                            ? _restoreWindowMaximized
                            : WindowState == FormWindowState.Maximized;
                    }
                }

                Options.SaveSettings();
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }
    }
}
