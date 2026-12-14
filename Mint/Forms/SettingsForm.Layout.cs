using System;
using System.Drawing;
using System.Windows.Forms;

namespace Mint {
    internal sealed partial class SettingsForm {
        private Control BuildAppearancePage()
        {
            BufferedTableLayoutPanel page = CreatePageLayout(
                "Adjust Mint’s interface, accent color and display scaling.", 78F, 24F, 144F, 24F, 78F, 34F);

            page.Controls.Add(CreateAppearanceModeCard(), 0, 3);
            page.Controls.Add(CreateSectionHeading("Accent color"), 0, 4);

            BufferedTableLayoutPanel choices = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            for (int i = 0; i < 3; i++)
                choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3F));
            choices.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            choices.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            choices.Controls.Add(CreateThemeChoice(_amethystSwatch, "Amethyst"), 0, 0);
            choices.Controls.Add(CreateThemeChoice(_amberSwatch, "Amber"), 1, 0);
            choices.Controls.Add(CreateThemeChoice(_rubySwatch, "Ruby"), 2, 0);
            choices.Controls.Add(CreateThemeChoice(_jadeSwatch, "Jade"), 0, 1);
            choices.Controls.Add(CreateThemeChoice(_azuriteSwatch, "Azurite"), 1, 1);
            choices.Controls.Add(CreateThemeChoice(_silverSwatch, "Silver"), 2, 1);
            page.Controls.Add(choices, 0, 5);
            page.Controls.Add(CreateSectionHeading("Display scaling"), 0, 6);

            Control dpiCard = CreateSettingCard(
                "Per-Monitor V2 DPI", "Enables native per-monitor scaling. Requires a restart to apply.", _highDpiCheck);
            dpiCard.Margin = new Padding(0, 6, 0, 4);
            page.Controls.Add(dpiCard, 0, 7);
            _highDpiStatus.Margin = new Padding(2, 3, 0, 6);
            page.Controls.Add(_highDpiStatus, 0, 8);
            return page;
        }

        private Control CreateAppearanceModeCard()
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 6, 12, 6),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.SubtleCardRadius
            };

            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(CreateSectionHeading("Appearance mode"), 0, 0);

            BufferedTableLayoutPanel buttons = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            for (int i = 0; i < 3; i++)
                buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3F));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _darkAppearanceButton.Margin = new Padding(0, 0, 8, 0);
            _lightAppearanceButton.Margin = new Padding(0, 0, 8, 0);
            _systemAppearanceButton.Margin = Padding.Empty;
            buttons.Controls.Add(_darkAppearanceButton, 0, 0);
            buttons.Controls.Add(_lightAppearanceButton, 1, 0);
            buttons.Controls.Add(_systemAppearanceButton, 2, 0);
            layout.Controls.Add(buttons, 0, 1);
            card.Controls.Add(layout);
            return card;
        }

        private ModernButton CreateAppearanceModeButton(string text, AppearanceMode mode)
        {
            ModernButton button = new ModernButton
            {
                Text = text,
                Tag = mode,
                Variant = ButtonVariant.Secondary,
                Dock = DockStyle.Fill,
                Height = Fluent.Metrics.ButtonHeight,
                Margin = Padding.Empty,
                AccessibleName = text + " appearance",
                AccessibleDescription = mode == AppearanceMode.System
                    ? "Follow the Windows app appearance preference."
                    : "Always use Mint's " + text.ToLowerInvariant() + " appearance."
            };
            button.Click += appearanceModeButton_Click;
            return button;
        }

        private static FluentLabel CreateSectionHeading(string text)
        {
            return new FluentLabel
            {
                Text = text,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(10.25F),
                ForeColor = Fluent.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                Tag = "text"
            };
        }

        private Control BuildStartupAndLauncherPage()
        {
            BufferedTableLayoutPanel page = CreatePageLayout(
                "Choose how Mint starts and how the tray launcher responds.", 84F, 12F, 84F, 12F, 84F);
            page.Controls.Add(CreateSettingCard("Start with Windows", "Launch Mint automatically when you sign in.", _autoStartCheck), 0, 3);
            page.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent }, 0, 4);
            page.Controls.Add(CreateSettingCard("Start minimized", "Keep Mint in the notification area when started by Windows.", _startMinimizedCheck), 0, 5);
            page.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent }, 0, 6);
            page.Controls.Add(CreateSettingCard("Single-click launcher", "A single left-click opens the launcher menu; double-click opens Mint.", _singleClickCheck), 0, 7);
            return page;
        }

        private Control BuildBehaviorPage()
        {
            BufferedTableLayoutPanel page = CreatePageLayout(
                "Choose how Mint remembers its window, manages applications and displays tray sections.",
                76F, 8F, 76F, 8F, 76F, 10F, 48F, 5F, 48F, 5F, 68F);
            page.Controls.Add(CreateCompactSettingCard(
                "Remember window size and position",
                "Restore the last window size, screen position and maximized state when Mint starts.",
                _rememberWindowBoundsCheck), 0, 3);
            page.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent }, 0, 4);
            page.Controls.Add(CreateCompactSettingCard(
                "Keep Mint running in the tray",
                "Closing the main window hides it while Mint continues running in the notification area.",
                _closeToTrayCheck), 0, 5);
            page.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent }, 0, 6);
            page.Controls.Add(CreateCompactSettingCard(
                "Confirm before removing applications",
                "Ask for confirmation before removing one or all application entries.",
                _confirmRemovalCheck), 0, 7);
            page.Controls.Add(CreateCompactSettingCard("Show Recent apps", _showRecentAppsCheck), 0, 9);
            page.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent }, 0, 10);
            page.Controls.Add(CreateCompactSettingCard("Show Favorite apps", _showFavoriteAppsCheck), 0, 11);
            page.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent }, 0, 12);
            page.Controls.Add(CreateRecentAppsLimitCard(), 0, 13);
            return page;
        }

        private ModernButton CreateRecentAppsLimitButton(int limit)
        {
            ModernButton button = new ModernButton
            {
                Text = limit.ToString(),
                Tag = limit,
                Variant = ButtonVariant.Secondary,
                Dock = DockStyle.Fill,
                Size = new Size(44, 30),
                MinimumSize = new Size(44, 30),
                Padding = new Padding(4, 0, 4, 0),
                Margin = Padding.Empty,
                AccessibleName = "Show " + limit + " recent applications"
            };
            button.Click += recentAppsLimitButton_Click;
            return button;
        }

        private Control CreateRecentAppsLimitCard()
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 6, 14, 6),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.SubtleCardRadius
            };

            BufferedTableLayoutPanel row = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 144F));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            BufferedTableLayoutPanel labels = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            labels.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            labels.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            labels.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            labels.Controls.Add(new FluentLabel
            {
                Text = "Recent apps shown",
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(10.25F),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                Tag = "text"
            }, 0, 0);
            labels.Controls.Add(new FluentLabel
            {
                Text = "Choose how many recent applications appear in the tray submenu. Mint keeps up to 15 in history.",
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = Fluent.Ui(9.25F),
                TextAlign = ContentAlignment.TopLeft,
                Margin = Padding.Empty,
                Tag = "secondary"
            }, 0, 1);

            BufferedTableLayoutPanel choices = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.None,
                Anchor = AnchorStyles.Right,
                Size = new Size(144, 30),
                MinimumSize = new Size(144, 30),
                MaximumSize = new Size(144, 30),
                ColumnCount = 5,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44F));
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 6F));
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44F));
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 6F));
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44F));
            choices.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            _recentAppsFiveButton.Margin = Padding.Empty;
            _recentAppsTenButton.Margin = Padding.Empty;
            _recentAppsFifteenButton.Margin = Padding.Empty;
            choices.Controls.Add(_recentAppsFiveButton, 0, 0);
            choices.Controls.Add(_recentAppsTenButton, 2, 0);
            choices.Controls.Add(_recentAppsFifteenButton, 4, 0);

            row.Controls.Add(labels, 0, 0);
            row.Controls.Add(choices, 1, 0);
            card.Controls.Add(row);
            return card;
        }

        private Control BuildUpdatesPage()
        {
            BufferedTableLayoutPanel page = CreatePageLayout(
                "Control automatic release checks and how Mint reports available updates.",
                84F, 10F, 24F, 108F);
            page.Controls.Add(CreateSettingCard(
                "Check for updates automatically",
                "Check for a newer Mint release when the application starts. Manual checks remain available.",
                _automaticUpdateCheck), 0, 3);
            page.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent }, 0, 4);
            page.Controls.Add(CreateSectionHeading("Update notifications"), 0, 5);
            page.Controls.Add(CreateUpdateNotificationCard(), 0, 6);
            return page;
        }

        private Control CreateUpdateNotificationCard()
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 8, 12, 8),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.SubtleCardRadius
            };

            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.ButtonHeight + 2F));
            layout.Controls.Add(_updateNotificationDescription, 0, 0);

            BufferedTableLayoutPanel buttons = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            for (int i = 0; i < 3; i++)
                buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3F));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _smartUpdateNotificationsButton.Margin = new Padding(0, 0, 8, 0);
            _trayUpdateNotificationsButton.Margin = new Padding(0, 0, 8, 0);
            _silentUpdateNotificationsButton.Margin = Padding.Empty;
            buttons.Controls.Add(_smartUpdateNotificationsButton, 0, 0);
            buttons.Controls.Add(_trayUpdateNotificationsButton, 1, 0);
            buttons.Controls.Add(_silentUpdateNotificationsButton, 2, 0);
            layout.Controls.Add(buttons, 0, 1);
            card.Controls.Add(layout);
            return card;
        }

        private ModernButton CreateUpdateNotificationButton(string text, UpdateNotificationMode mode)
        {
            ModernButton button = new ModernButton
            {
                Text = text,
                Tag = mode,
                Variant = ButtonVariant.Secondary,
                Dock = DockStyle.Fill,
                Height = Math.Max(32, Fluent.Metrics.ButtonHeight - 2),
                Margin = Padding.Empty,
                AccessibleName = text + " update notifications"
            };
            button.Click += updateNotificationModeButton_Click;
            return button;
        }

        private BufferedTableLayoutPanel CreatePageLayout(string description, params float[] contentRowHeights)
        {
            BufferedTableLayoutPanel page = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3 + contentRowHeights.Length,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface,
                AutoScroll = false
            };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            // Keep the original row indexes used by the option pages while removing
            // the redundant page title from the right-hand content pane.
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
            page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 14F));
            foreach (float height in contentRowHeights)
                page.RowStyles.Add(new RowStyle(SizeType.Absolute, height));

            page.Controls.Add(CreateDescription(description), 0, 1);
            page.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent }, 0, 2);
            return page;
        }

        private Control CreateThemeChoice(ThemeSwatch swatch, string name)
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 8, 8),
                Radius = Fluent.Metrics.SubtleCardRadius,
                Cursor = Cursors.Hand
            };

            BufferedTableLayoutPanel row = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            swatch.Size = new Size(36, 36);
            swatch.MinimumSize = new Size(36, 36);
            swatch.Anchor = AnchorStyles.None;
            swatch.Margin = Padding.Empty;
            swatch.Click += themeSwatch_Click;

            FluentLabel label = new FluentLabel
            {
                Text = name,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(10.25F),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(8, 0, 0, 0),
                Tag = "text"
            };

            row.Controls.Add(swatch, 0, 0);
            row.Controls.Add(label, 1, 0);
            card.Controls.Add(row);
            card.Click += delegate { SelectTheme(swatch.ThemeValue); };
            label.Click += delegate { SelectTheme(swatch.ThemeValue); };
            return card;
        }

        private Control CreateSettingCard(string title, MoonCheck check)
        {
            return CreateSettingCard(title, null, check, false);
        }

        private Control CreateSettingCard(string title, string description, MoonCheck check)
        {
            return CreateSettingCard(title, description, check, false);
        }

        private Control CreateCompactSettingCard(string title, MoonCheck check)
        {
            return CreateSettingCard(title, null, check, true);
        }

        private Control CreateCompactSettingCard(string title, string description, MoonCheck check)
        {
            return CreateSettingCard(title, description, check, true);
        }

        private Control CreateSettingCard(string title, string description, MoonCheck check, bool compact)
        {
            bool hasDescription = !string.IsNullOrWhiteSpace(description);
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = hasDescription
                    ? (compact ? new Padding(14, 8, 14, 8) : new Padding(16, 10, 16, 10))
                    : (compact ? new Padding(14, 4, 14, 4) : new Padding(16, 6, 16, 6)),
                Margin = new Padding(0),
                Radius = Fluent.Metrics.SubtleCardRadius
            };

            BufferedTableLayoutPanel row = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            BufferedTableLayoutPanel labels = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = hasDescription ? 2 : 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            labels.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            labels.RowStyles.Add(new RowStyle(
                hasDescription ? SizeType.Absolute : SizeType.Percent,
                hasDescription ? (compact ? 22F : 24F) : 100F));
            labels.Controls.Add(new FluentLabel
            {
                Text = title,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(10.25F),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                Tag = "text"
            }, 0, 0);
            if (hasDescription)
            {
                labels.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                labels.Controls.Add(new FluentLabel
                {
                    Text = description,
                    AutoSize = false,
                    Dock = DockStyle.Fill,
                    Font = Fluent.Ui(9.25F),
                    TextAlign = ContentAlignment.TopLeft,
                    Margin = Padding.Empty,
                    Tag = "secondary"
                }, 0, 1);
            }

            check.Text = string.Empty;
            check.Style = CheckStyle.Switch;
            check.Size = compact ? new Size(44, 26) : new Size(48, 28);
            check.MinimumSize = compact ? new Size(44, 26) : new Size(48, 28);
            check.Anchor = AnchorStyles.None;
            check.Margin = Padding.Empty;
            check.AccessibleName = title;
            check.AccessibleRole = AccessibleRole.CheckButton;

            BufferedTableLayoutPanel switchCell = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            switchCell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            switchCell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            switchCell.Controls.Add(check, 0, 0);

            row.Controls.Add(labels, 0, 0);
            row.Controls.Add(switchCell, 1, 0);
            card.Controls.Add(row);
            return card;
        }

        private ModernButton CreateNavigationButton(string text, string glyph, SettingsPage page)
        {
            ModernButton button = new ModernButton
            {
                Text = text,
                Glyph = glyph,
                Variant = ButtonVariant.Subtle,
                Dock = DockStyle.Fill,
                Height = 34,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(4, 0, 4, 0),
                Margin = new Padding(2, 1, 2, 1),
                Radius = 7,
                AccessibleName = text
            };
            button.Click += delegate { ShowPage(page); };
            return button;
        }

        private static FluentLabel CreateDescription(string text)
        {
            return new FluentLabel
            {
                Text = text,
                AutoSize = true,
                Font = Fluent.Ui(9.25F),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                Margin = new Padding(0, 2, 0, 0),
                Padding = Padding.Empty,
                Tag = "secondary"
            };
        }

        private static MoonCheck CreateSwitch(string accessibleName)
        {
            return new MoonCheck
            {
                Style = CheckStyle.Switch,
                Text = string.Empty,
                Size = new Size(44, 26),
                MinimumSize = new Size(44, 26),
                Anchor = AnchorStyles.None,
                AccessibleName = accessibleName,
                AccessibleRole = AccessibleRole.CheckButton,
                Margin = Padding.Empty
            };
        }

        private static ThemeSwatch CreateSwatch(Theme theme, string name)
        {
            return new ThemeSwatch
            {
                ThemeValue = theme,
                AccessibleName = name + " accent color",
                Size = new Size(32, 32),
                MinimumSize = new Size(32, 32),
                Margin = Padding.Empty
            };
        }

        private void ShowPage(SettingsPage page)
        {
            if (_activePage == page && _activePageContent != null &&
                ReferenceEquals(_activePageContent.Parent, _pageHost))
                return;

            Control selected = GetPage(page);
            if (selected == null)
                throw new InvalidOperationException("The selected settings page could not be created.");

            if (_activePageContent != null && ReferenceEquals(_activePageContent.Parent, _pageHost))
                _pageScrollPositions[_activePage] = Math.Max(0, -_pageHost.AutoScrollPosition.Y);

            _pageHost.SuspendLayout();
            try
            {
                _pageHost.AutoScrollPosition = Point.Empty;
                if (!ReferenceEquals(selected.Parent, _pageHost))
                {
                    selected.Dock = DockStyle.Top;
                    selected.Margin = Padding.Empty;
                    selected.Visible = false;
                    _pageHost.Controls.Add(selected);
                }

                // Keep all cached pages attached to the form so theme changes reach
                // inactive pages too. A single AutoScroll viewport owns the native
                // scrollbar for every tab, instead of creating one per page.
                foreach (Control control in _pageHost.Controls)
                    control.Visible = ReferenceEquals(control, selected);

                selected.Visible = true;
                selected.BringToFront();
                selected.Width = Math.Max(0, _pageHost.ClientSize.Width - _pageHost.Padding.Horizontal);
                selected.PerformLayout();
            }
            finally
            {
                _pageHost.ResumeLayout(false);
            }

            // Recalculate the active page and its scroll extent once, rather than
            // recursively laying out every cached page on each tab transition.
            _pageHost.PerformLayout();

            int restorePosition;
            if (!_pageScrollPositions.TryGetValue(page, out restorePosition))
                restorePosition = 0;

            int maximumScroll = Math.Max(0, _pageHost.DisplayRectangle.Height - _pageHost.ClientSize.Height);
            restorePosition = Math.Max(0, Math.Min(maximumScroll, restorePosition));
            _pageHost.AutoScrollPosition = new Point(0, restorePosition);

            _activePage = page;
            _activePageContent = selected;
            _appearanceButton.Variant = page == SettingsPage.Appearance ? ButtonVariant.Tonal : ButtonVariant.Subtle;
            _startupLauncherButton.Variant = page == SettingsPage.StartupAndLauncher ? ButtonVariant.Tonal : ButtonVariant.Subtle;
            _behaviorButton.Variant = page == SettingsPage.Behavior ? ButtonVariant.Tonal : ButtonVariant.Subtle;
            _updatesButton.Variant = page == SettingsPage.Updates ? ButtonVariant.Tonal : ButtonVariant.Subtle;
            _dataBackupButton.Variant = page == SettingsPage.DataAndBackup ? ButtonVariant.Tonal : ButtonVariant.Subtle;
            if (page == SettingsPage.DataAndBackup)
                UpdateBackupStatus();
        }

        private Control GetPage(SettingsPage page)
        {
            switch (page)
            {
                case SettingsPage.Appearance:
                    return _appearancePage ?? (_appearancePage = BuildAppearancePage());
                case SettingsPage.StartupAndLauncher:
                    return _startupLauncherPage ?? (_startupLauncherPage = BuildStartupAndLauncherPage());
                case SettingsPage.Behavior:
                    return _behaviorPage ?? (_behaviorPage = BuildBehaviorPage());
                case SettingsPage.Updates:
                    return _updatesPage ?? (_updatesPage = BuildUpdatesPage());
                case SettingsPage.DataAndBackup:
                    return _dataBackupPage ?? (_dataBackupPage = BuildDataAndBackupPage());
                default:
                    return _appearancePage ?? (_appearancePage = BuildAppearancePage());
            }
        }

        private Control _appearancePage;
        private Control _startupLauncherPage;
        private Control _behaviorPage;
        private Control _updatesPage;
        private Control _dataBackupPage;

    }
}
