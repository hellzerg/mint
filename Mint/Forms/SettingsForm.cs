using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Mint {
    internal sealed partial class SettingsForm : Form, IMessageFilter {
        private enum SettingsPage {
            Appearance,
            StartupAndLauncher,
            Behavior,
            Updates,
            DataAndBackup
        }

        private readonly MainForm _mainForm;
        private readonly ToolTip _toolTip = new ToolTip();
        private readonly SettingsPageViewport _pageHost;
        private readonly ModernButton _appearanceButton;
        private readonly ModernButton _startupLauncherButton;
        private readonly ModernButton _behaviorButton;
        private readonly ModernButton _updatesButton;
        private readonly ModernButton _dataBackupButton;
        private readonly ThemeSwatch _amethystSwatch;
        private readonly ThemeSwatch _amberSwatch;
        private readonly ThemeSwatch _rubySwatch;
        private readonly ThemeSwatch _jadeSwatch;
        private readonly ThemeSwatch _azuriteSwatch;
        private readonly ThemeSwatch _silverSwatch;
        private readonly ModernButton _darkAppearanceButton;
        private readonly ModernButton _lightAppearanceButton;
        private readonly ModernButton _systemAppearanceButton;
        private readonly MoonCheck _autoStartCheck;
        private readonly MoonCheck _startMinimizedCheck;
        private readonly MoonCheck _singleClickCheck;
        private readonly MoonCheck _highDpiCheck;
        private readonly MoonCheck _rememberWindowBoundsCheck;
        private readonly MoonCheck _closeToTrayCheck;
        private readonly MoonCheck _confirmRemovalCheck;
        private readonly MoonCheck _showRecentAppsCheck;
        private readonly MoonCheck _showFavoriteAppsCheck;
        private readonly ModernButton _recentAppsFiveButton;
        private readonly ModernButton _recentAppsTenButton;
        private readonly ModernButton _recentAppsFifteenButton;
        private readonly MoonCheck _automaticUpdateCheck;
        private readonly FluentLabel _highDpiStatus;
        private readonly FluentLabel _updateNotificationDescription;
        private readonly ModernButton _smartUpdateNotificationsButton;
        private readonly ModernButton _trayUpdateNotificationsButton;
        private readonly ModernButton _silentUpdateNotificationsButton;
        private bool _loading;
        private bool _handlersAttached;
        private bool _messageFilterRegistered;
        private SettingsPage _activePage;
        private Control _activePageContent;
        private readonly Dictionary<SettingsPage, int> _pageScrollPositions = new Dictionary<SettingsPage, int>();

        internal bool RestartRequested { get; private set; }

        internal SettingsForm(MainForm mainForm)
        {
            _mainForm = mainForm;

            _amethystSwatch = CreateSwatch(Theme.Amethyst, "Amethyst");
            _amberSwatch = CreateSwatch(Theme.Amber, "Amber");
            _rubySwatch = CreateSwatch(Theme.Ruby, "Ruby");
            _jadeSwatch = CreateSwatch(Theme.Jade, "Jade");
            _azuriteSwatch = CreateSwatch(Theme.Azurite, "Azurite");
            _silverSwatch = CreateSwatch(Theme.Silver, "Silver");
            _darkAppearanceButton = CreateAppearanceModeButton("Dark", AppearanceMode.Dark);
            _lightAppearanceButton = CreateAppearanceModeButton("Light", AppearanceMode.Light);
            _systemAppearanceButton = CreateAppearanceModeButton("System", AppearanceMode.System);

            _autoStartCheck = CreateSwitch("Start with Windows");
            _startMinimizedCheck = CreateSwitch("Start minimized");
            _singleClickCheck = CreateSwitch("Single-click launcher");
            _highDpiCheck = CreateSwitch("Per-Monitor V2 DPI");
            _rememberWindowBoundsCheck = CreateSwitch("Remember window size and position");
            _closeToTrayCheck = CreateSwitch("Keep Mint running in the tray");
            _confirmRemovalCheck = CreateSwitch("Confirm before removing applications");
            _showRecentAppsCheck = CreateSwitch("Show Recent apps in tray menu");
            _showFavoriteAppsCheck = CreateSwitch("Show Favorite apps in tray menu");
            _recentAppsFiveButton = CreateRecentAppsLimitButton(5);
            _recentAppsTenButton = CreateRecentAppsLimitButton(10);
            _recentAppsFifteenButton = CreateRecentAppsLimitButton(15);
            _automaticUpdateCheck = CreateSwitch("Check for updates automatically");
            _highDpiStatus = CreateDescription("Requires a restart to apply.");
            _highDpiStatus.AutoSize = false;
            _highDpiStatus.Dock = DockStyle.Fill;
            _highDpiStatus.AutoEllipsis = false;
            _highDpiStatus.TextAlign = ContentAlignment.TopLeft;
            _updateNotificationDescription = CreateDescription(string.Empty);
            _updateNotificationDescription.AutoSize = false;
            _updateNotificationDescription.Dock = DockStyle.Fill;
            _updateNotificationDescription.TextAlign = ContentAlignment.MiddleLeft;
            _smartUpdateNotificationsButton = CreateUpdateNotificationButton("Smart", UpdateNotificationMode.Smart);
            _trayUpdateNotificationsButton = CreateUpdateNotificationButton("Tray", UpdateNotificationMode.Tray);
            _silentUpdateNotificationsButton = CreateUpdateNotificationButton("Silent", UpdateNotificationMode.Silent);

            _appearanceButton = CreateNavigationButton("Appearance", Fluent.Glyphs.Settings, SettingsPage.Appearance);
            _startupLauncherButton = CreateNavigationButton("Startup", Fluent.Glyphs.Play, SettingsPage.StartupAndLauncher);
            _behaviorButton = CreateNavigationButton("Behavior", Fluent.Glyphs.View, SettingsPage.Behavior);
            _updatesButton = CreateNavigationButton("Updates", Fluent.Glyphs.Refresh, SettingsPage.Updates);
            _dataBackupButton = CreateNavigationButton("Data & Backup", Fluent.Glyphs.Folder, SettingsPage.DataAndBackup);
            InitializeConfigurationControls();

            _pageHost = new SettingsPageViewport
            {
                Dock = DockStyle.Fill,
                BackColor = Fluent.Surface,
                Padding = new Padding(22),
                Margin = Padding.Empty
            };

            InitializeWindow();
            Application.AddMessageFilter(this);
            _messageFilterRegistered = true;
            Fluent.StyleToolTip(_toolTip);
            _toolTip.SetToolTip(_darkAppearanceButton, "Always use Mint's dark appearance.");
            _toolTip.SetToolTip(_lightAppearanceButton, "Always use Mint's light appearance.");
            _toolTip.SetToolTip(_systemAppearanceButton, "Follow the Windows app appearance preference.");
            _toolTip.SetToolTip(_rememberWindowBoundsCheck,
                "Restore Mint's last window size, position and maximized state. Positions on disconnected monitors are ignored.");
            _toolTip.SetToolTip(_closeToTrayCheck,
                "Closing the main window hides it while Mint continues running in the notification area.");
            _toolTip.SetToolTip(_confirmRemovalCheck,
                "Show a confirmation before removing one or all applications from Mint.");
            _toolTip.SetToolTip(_showRecentAppsCheck,
                "Show or hide the Recent apps submenu in Mint's notification-area menu. Recent history continues to update while hidden.");
            _toolTip.SetToolTip(_showFavoriteAppsCheck,
                "Show or hide the Favorite apps submenu in Mint's notification-area menu. Favorite assignments are retained while hidden.");
            _toolTip.SetToolTip(_recentAppsFiveButton, "Show up to five recent applications in the tray menu.");
            _toolTip.SetToolTip(_recentAppsTenButton, "Show up to ten recent applications in the tray menu.");
            _toolTip.SetToolTip(_recentAppsFifteenButton, "Show up to fifteen recent applications in the tray menu.");
            _toolTip.SetToolTip(_automaticUpdateCheck,
                "Check for a newer Mint release when the application starts. Manual checks remain available.");
            _toolTip.SetToolTip(_smartUpdateNotificationsButton,
                "Use an in-app prompt while Mint is visible and a tray notification while it is hidden.");
            _toolTip.SetToolTip(_trayUpdateNotificationsButton,
                "Always notify through the Windows notification area.");
            _toolTip.SetToolTip(_silentUpdateNotificationsButton,
                "Check in the background without showing a notification. The update button still indicates availability.");
            LoadOptions();
            LoadDpiAwarenessOption();
            Options.ApplyTheme(this);
            ShowPage(SettingsPage.Appearance);
        }

        public bool PreFilterMessage(ref Message m)
        {
            const int WmMouseWheel = 0x020A;
            SettingsPageViewport viewport = _pageHost;
            if (m.Msg != WmMouseWheel || !ContainsFocus || viewport == null || viewport.IsDisposed || !viewport.Visible)
                return false;

            // WinForms normally routes WM_MOUSEWHEEL to the focused control. Route it to
            // the settings viewport under the pointer instead, so labels, cards and
            // switches do not prevent the page from scrolling.
            Rectangle viewportBounds = viewport.RectangleToScreen(viewport.ClientRectangle);
            if (!viewportBounds.Contains(Cursor.Position))
                return false;

            int delta = unchecked((short)((m.WParam.ToInt64() >> 16) & 0xFFFF));
            return viewport.ScrollByWheel(delta);
        }

        private void InitializeWindow()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Fluent.Background;
            ForeColor = Fluent.Text;
            ClientSize = new Size(1000, 720);
            MinimumSize = new Size(780, 580);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Mint Options";
            if (_mainForm != null && _mainForm.Icon != null)
                Icon = (Icon)_mainForm.Icon.Clone();

            BufferedTableLayoutPanel root = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Background
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            BufferedPanel header = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Fluent.Surface,
                Padding = new Padding(Fluent.Metrics.WindowPadding, 5, Fluent.Metrics.WindowPadding, 5),
                Margin = Padding.Empty
            };

            BufferedTableLayoutPanel headerLayout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104F));
            headerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            FluentLabel title = new FluentLabel
            {
                Text = "Options",
                AutoSize = true,
                Font = Fluent.Display(18F),
                ForeColor = Fluent.AccentText,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                Margin = new Padding(0, 0, 8, 0),
                Padding = Padding.Empty,
                Anchor = AnchorStyles.Left,
                Tag = Options.ThemeFlag
            };

            BufferedTableLayoutPanel navigationLayout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                Margin = new Padding(3, 0, 3, 0),
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            for (int i = 0; i < 5; i++)
                navigationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            navigationLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            navigationLayout.Controls.Add(_appearanceButton, 0, 0);
            navigationLayout.Controls.Add(_startupLauncherButton, 1, 0);
            navigationLayout.Controls.Add(_behaviorButton, 2, 0);
            navigationLayout.Controls.Add(_updatesButton, 3, 0);
            navigationLayout.Controls.Add(_dataBackupButton, 4, 0);

            ModernButton doneButton = new ModernButton
            {
                Name = "doneButton",
                Text = "Done",
                Glyph = Fluent.Glyphs.Checkmark,
                Variant = ButtonVariant.Primary,
                Size = new Size(92, 34),
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                DialogResult = DialogResult.Cancel
            };

            headerLayout.Controls.Add(title, 0, 0);
            headerLayout.Controls.Add(navigationLayout, 1, 0);
            headerLayout.Controls.Add(doneButton, 2, 0);
            header.Controls.Add(headerLayout);

            BufferedTableLayoutPanel body = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1,
                Padding = new Padding(Fluent.Metrics.SectionSpacing),
                Margin = Padding.Empty,
                BackColor = Fluent.Background
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Card content = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Fluent.Metrics.CardPadding),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.CardRadius
            };
            content.Controls.Add(_pageHost);
            body.Controls.Add(content, 0, 0);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(body, 0, 1);
            Controls.Add(root);
            AcceptButton = doneButton;
            CancelButton = doneButton;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_messageFilterRegistered)
                {
                    Application.RemoveMessageFilter(this);
                    _messageFilterRegistered = false;
                }

                _activePageContent = null;
                _toolTip.Dispose();
                Icon ownedIcon = Icon;
                Icon = null;
                if (ownedIcon != null)
                    ownedIcon.Dispose();
            }
            base.Dispose(disposing);
        }

        private sealed class SettingsPageViewport : Panel {
            private int _wheelDeltaRemainder;

            internal SettingsPageViewport()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                AutoScroll = true;
                AutoScrollMargin = Size.Empty;
                TabStop = true;
            }

            internal bool ScrollByWheel(int delta)
            {
                if (delta == 0 || DisplayRectangle.Height <= ClientSize.Height)
                    return false;

                int lines = SystemInformation.MouseWheelScrollLines;
                if (lines == 0)
                    return true;

                _wheelDeltaRemainder += delta;
                int detents = _wheelDeltaRemainder / 120;
                if (detents == 0)
                    return true;

                _wheelDeltaRemainder %= 120;
                int lineHeight = Math.Max(1, Font.Height);
                int scrollAmount = lines < 0
                    ? Math.Max(1, ClientSize.Height)
                    : Math.Max(1, lines) * lineHeight;

                Point current = AutoScrollPosition;
                int currentX = -current.X;
                int currentY = -current.Y;
                int maximumY = Math.Max(0, DisplayRectangle.Height - ClientSize.Height);
                long requestedY = (long)currentY - ((long)detents * scrollAmount);
                int nextY = (int)Math.Max(0L, Math.Min((long)maximumY, requestedY));

                AutoScrollPosition = new Point(currentX, nextY);
                return true;
            }
        }
    }
}
