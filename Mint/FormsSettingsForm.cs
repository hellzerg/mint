using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Mint
{
    internal sealed class SettingsForm : Form
    {
        private enum SettingsPage
        {
            Appearance,
            StartupAndLauncher
        }

        private readonly MainForm _mainForm;
        private readonly ToolTip _toolTip = new ToolTip();
        private readonly Panel _pageHost;
        private readonly ModernButton _appearanceButton;
        private readonly ModernButton _startupLauncherButton;
        private readonly ThemeSwatch _amethystSwatch;
        private readonly ThemeSwatch _amberSwatch;
        private readonly ThemeSwatch _rubySwatch;
        private readonly ThemeSwatch _jadeSwatch;
        private readonly ThemeSwatch _azuriteSwatch;
        private readonly ThemeSwatch _silverSwatch;
        private readonly MoonCheck _autoStartCheck;
        private readonly MoonCheck _startMinimizedCheck;
        private readonly MoonCheck _singleClickCheck;
        private readonly MoonCheck _highDpiCheck;
        private readonly FluentLabel _highDpiStatus;
        private bool _loading;
        private bool _layoutPageInProgress;
        private SettingsPage _activePage;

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

            _autoStartCheck = CreateSwitch("Start with Windows");
            _startMinimizedCheck = CreateSwitch("Start minimized");
            _singleClickCheck = CreateSwitch("Single-click launcher");
            _highDpiCheck = CreateSwitch("Per-Monitor V2 DPI");
            _highDpiStatus = CreateDescription("Requires a restart to apply.");

            _appearanceButton = CreateNavigationButton("Appearance", Fluent.Glyphs.Settings, SettingsPage.Appearance);
            _startupLauncherButton = CreateNavigationButton("Startup & launcher", Fluent.Glyphs.Play, SettingsPage.StartupAndLauncher);

            _pageHost = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Fluent.Surface,
                AutoScroll = true,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };
            _pageHost.SizeChanged += pageHost_SizeChanged;

            InitializeWindow();
            Fluent.StyleToolTip(_toolTip);
            LoadOptions();
            LoadDpiAwarenessOption();
            Options.ApplyTheme(this);
            ShowPage(SettingsPage.Appearance);
        }

        private void InitializeWindow()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Fluent.Background;
            ForeColor = Fluent.Text;
            ClientSize = new Size(900, 640);
            MinimumSize = new Size(760, 560);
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
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            BufferedPanel header = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Fluent.Surface,
                Padding = new Padding(24, 12, 24, 12),
                Margin = Padding.Empty
            };

            BufferedTableLayoutPanel headerLayout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
            headerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            BufferedTableLayoutPanel titleBlock = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            titleBlock.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            titleBlock.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            titleBlock.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            titleBlock.Controls.Add(new FluentLabel
            {
                Text = "Options",
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = Fluent.Display(19F),
                ForeColor = Fluent.AccentText,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                Tag = Options.ThemeFlag
            }, 0, 0);
            titleBlock.Controls.Add(CreateDescription("Configure Mint’s appearance, startup and launcher behavior."), 0, 1);

            ModernButton doneButton = new ModernButton
            {
                Name = "doneButton",
                Text = "Done",
                Variant = ButtonVariant.Secondary,
                Size = new Size(78, 36),
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                DialogResult = DialogResult.Cancel
            };

            headerLayout.Controls.Add(titleBlock, 0, 0);
            headerLayout.Controls.Add(doneButton, 1, 0);
            header.Controls.Add(headerLayout);

            BufferedTableLayoutPanel body = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(18),
                Margin = Padding.Empty,
                BackColor = Fluent.Background
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Card navigation = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 14, 0),
                Radius = 9
            };

            BufferedTableLayoutPanel navigationLayout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            navigationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            navigationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            navigationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            navigationLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            navigationLayout.Controls.Add(_appearanceButton, 0, 0);
            navigationLayout.Controls.Add(_startupLauncherButton, 0, 1);
            navigation.Controls.Add(navigationLayout);

            Card content = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(22),
                Margin = Padding.Empty,
                Radius = 9
            };
            content.Controls.Add(_pageHost);

            body.Controls.Add(navigation, 0, 0);
            body.Controls.Add(content, 1, 0);
            root.Controls.Add(header, 0, 0);
            root.Controls.Add(body, 0, 1);
            Controls.Add(root);
            AcceptButton = doneButton;
            CancelButton = doneButton;
        }

        private Control BuildAppearancePage()
        {
            BufferedTableLayoutPanel page = CreatePageLayout(
                "Appearance", "Choose Mint’s accent color and configure display scaling.");

            BufferedTableLayoutPanel choices = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            for (int i = 0; i < 3; i++)
                choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3F));
            choices.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            choices.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            choices.Controls.Add(CreateThemeChoice(_amethystSwatch, "Amethyst"), 0, 0);
            choices.Controls.Add(CreateThemeChoice(_amberSwatch, "Amber"), 1, 0);
            choices.Controls.Add(CreateThemeChoice(_rubySwatch, "Ruby"), 2, 0);
            choices.Controls.Add(CreateThemeChoice(_jadeSwatch, "Jade"), 0, 1);
            choices.Controls.Add(CreateThemeChoice(_azuriteSwatch, "Azurite"), 1, 1);
            choices.Controls.Add(CreateThemeChoice(_silverSwatch, "Silver"), 2, 1);

            AddPageRow(page, choices, new Padding(0, 0, 0, 8));
            AddPageRow(page,
                CreateDescription("Your selection is saved automatically and applied immediately."),
                new Padding(0, 0, 0, 8));

            FluentLabel displayHeading = new FluentLabel
            {
                Text = "Display scaling",
                AutoSize = false,
                AutoEllipsis = true,
                Height = 24,
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(10F),
                ForeColor = Fluent.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                UseMnemonic = false,
                Tag = "text"
            };
            AddPageRow(page, displayHeading, new Padding(0, 2, 0, 6));
            AddPageRow(page, CreateSettingCard("Per-Monitor V2 DPI",
                "Enables native per-monitor scaling. Requires a restart to apply.", _highDpiCheck),
                new Padding(0, 0, 0, 4));
            _highDpiStatus.Margin = new Padding(2, 1, 0, 0);
            AddPageRow(page, _highDpiStatus, Padding.Empty);
            return page;
        }

        private Control BuildStartupAndLauncherPage()
        {
            BufferedTableLayoutPanel page = CreatePageLayout(
                "Startup & launcher", "Choose how Mint starts and how the tray launcher responds.");
            AddPageRow(page, CreateSettingCard("Start with Windows",
                "Launch Mint automatically when you sign in.", _autoStartCheck),
                new Padding(0, 0, 0, 8));
            AddPageRow(page, CreateSettingCard("Start minimized",
                "Keep Mint in the notification area when started by Windows.", _startMinimizedCheck),
                new Padding(0, 0, 0, 8));
            AddPageRow(page, CreateSettingCard("Single-click launcher",
                "A single left-click opens the launcher menu; double-click opens Mint.", _singleClickCheck),
                Padding.Empty);
            return page;
        }

        private BufferedTableLayoutPanel CreatePageLayout(string title, string description)
        {
            BufferedTableLayoutPanel page = new BufferedTableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                ColumnCount = 1,
                RowCount = 0,
                GrowStyle = TableLayoutPanelGrowStyle.AddRows,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            FluentLabel heading = new FluentLabel
            {
                Text = title,
                AutoSize = false,
                AutoEllipsis = true,
                Height = 30,
                Dock = DockStyle.Fill,
                Font = Fluent.Display(16F),
                ForeColor = Fluent.AccentText,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                UseMnemonic = false,
                Tag = Options.ThemeFlag
            };
            AddPageRow(page, heading, new Padding(0, 0, 0, 3));
            AddPageRow(page, CreateDescription(description), new Padding(0, 0, 0, 12));
            return page;
        }

        private static void AddPageRow(BufferedTableLayoutPanel page, Control control, Padding margin)
        {
            int row = page.RowCount++;
            page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            control.Margin = margin;
            control.Dock = DockStyle.Fill;
            page.Controls.Add(control, 0, row);
        }

        private static void AddPageRow(BufferedTableLayoutPanel page, Control control)
        {
            AddPageRow(page, control, Padding.Empty);
        }

        private Control CreateSettingCard(string title, string description, MoonCheck check)
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Height = 78,
                MinimumSize = new Size(0, 78),
                Padding = new Padding(14, 10, 14, 10),
                Margin = Padding.Empty,
                Radius = 9
            };

            BufferedTableLayoutPanel content = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            BufferedTableLayoutPanel text = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            text.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            text.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            text.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            FluentLabel titleLabel = new FluentLabel
            {
                Text = title,
                AutoSize = false,
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(10F),
                ForeColor = Fluent.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                BackColor = Color.Transparent,
                Tag = "text"
            };
            FluentLabel descriptionLabel = new FluentLabel
            {
                Text = description,
                AutoSize = false,
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Font = Fluent.Ui(8.8F),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                BackColor = Color.Transparent,
                Tag = "secondary"
            };

            check.Text = string.Empty;
            check.Style = CheckStyle.Switch;
            check.AutoSize = false;
            check.Size = new Size(44, 26);
            check.MinimumSize = new Size(44, 26);
            check.AccessibleName = title;
            check.AccessibleRole = AccessibleRole.CheckButton;
            check.Anchor = AnchorStyles.Right;
            check.Margin = new Padding(12, 0, 0, 0);

            text.Controls.Add(titleLabel, 0, 0);
            text.Controls.Add(descriptionLabel, 0, 1);
            content.Controls.Add(text, 0, 0);
            content.Controls.Add(check, 1, 0);
            card.Controls.Add(content);
            return card;
        }

        private Control CreateThemeChoice(ThemeSwatch swatch, string name)
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Height = 82,
                MinimumSize = new Size(0, 82),
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 10, 10),
                Radius = 8,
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
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            swatch.Size = new Size(32, 32);
            swatch.MinimumSize = new Size(32, 32);
            swatch.Anchor = AnchorStyles.None;
            swatch.Margin = Padding.Empty;
            swatch.Click += themeSwatch_Click;

            FluentLabel label = new FluentLabel
            {
                Text = name,
                AutoSize = false,
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(10F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = Padding.Empty,
                Margin = new Padding(8, 0, 0, 0),
                UseMnemonic = false,
                Tag = "text"
            };

            row.Controls.Add(swatch, 0, 0);
            row.Controls.Add(label, 1, 0);
            card.Controls.Add(row);
            card.Click += delegate { SelectTheme(swatch.ThemeValue); };
            label.Click += delegate { SelectTheme(swatch.ThemeValue); };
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
                Height = 42,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 8, 0),
                Margin = new Padding(0, 0, 0, 4),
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
                AutoSize = false,
                AutoEllipsis = true,
                Height = 22,
                Dock = DockStyle.Fill,
                Font = Fluent.Ui(9F),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                UseMnemonic = false,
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
                AutoSize = false,
                Anchor = AnchorStyles.Right,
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
            if (_activePage == page && _pageHost.Controls.Count > 0)
                return;

            _activePage = page;
            _pageHost.SuspendLayout();
            try
            {
                foreach (Control control in _pageHost.Controls)
                    control.Visible = false;

                Control selected = GetPage(page);
                if (selected.Parent != _pageHost)
                {
                    selected.SizeChanged += activePage_SizeChanged;
                    _pageHost.Controls.Add(selected);
                }
                selected.Visible = true;
                selected.BringToFront();
                _pageHost.AutoScrollPosition = Point.Empty;
                LayoutActivePage();
            }
            finally
            {
                _pageHost.ResumeLayout(true);
            }

            _appearanceButton.Variant = page == SettingsPage.Appearance ? ButtonVariant.Tonal : ButtonVariant.Subtle;
            _startupLauncherButton.Variant = page == SettingsPage.StartupAndLauncher ? ButtonVariant.Tonal : ButtonVariant.Subtle;
        }

        private void pageHost_SizeChanged(object sender, EventArgs e)
        {
            LayoutActivePage();
        }

        private void activePage_SizeChanged(object sender, EventArgs e)
        {
            if (_layoutPageInProgress)
                return;

            Control page = sender as Control;
            if (page != null && page.Visible)
                _pageHost.AutoScrollMinSize = new Size(0, page.Height);
        }

        private void LayoutActivePage()
        {
            if (_layoutPageInProgress || _pageHost == null || _pageHost.Controls.Count == 0)
                return;

            Control selected = null;
            foreach (Control control in _pageHost.Controls)
            {
                if (control.Visible)
                {
                    selected = control;
                    break;
                }
            }
            if (selected == null)
                return;

            _layoutPageInProgress = true;
            try
            {
                // The page is docked to the top of an AutoScroll host: WinForms keeps its
                // width aligned with the visible viewport (including scrollbar width), while
                // AutoSize lets its content determine the required vertical extent.
                selected.PerformLayout();
                _pageHost.AutoScrollMinSize = new Size(0, selected.Height);
                _pageHost.PerformLayout();
                selected.PerformLayout();
                _pageHost.AutoScrollMinSize = new Size(0, selected.Height);
            }
            finally
            {
                _layoutPageInProgress = false;
            }
        }

        private Control GetPage(SettingsPage page)
        {
            switch (page)
            {
                case SettingsPage.Appearance:
                    return _appearancePage ?? (_appearancePage = BuildAppearancePage());
                default:
                    return _startupLauncherPage ?? (_startupLauncherPage = BuildStartupAndLauncherPage());
            }
        }

        private Control _appearancePage;
        private Control _startupLauncherPage;

        private void LoadOptions()
        {
            _loading = true;
            try
            {
                _autoStartCheck.Checked = Options.CurrentOptions.AutoStart;
                _startMinimizedCheck.Checked = Options.CurrentOptions.StartMinimized;
                _startMinimizedCheck.Enabled = _autoStartCheck.Checked;
                _singleClickCheck.Checked = Options.CurrentOptions.OpenMenuOnSingleClick;
                UpdateThemeSwatches();
            }
            finally
            {
                _loading = false;
            }

            _autoStartCheck.CheckedChanged += autoStartCheck_CheckedChanged;
            _startMinimizedCheck.CheckedChanged += startMinimizedCheck_CheckedChanged;
            _singleClickCheck.CheckedChanged += singleClickCheck_CheckedChanged;
            _highDpiCheck.CheckedChanged += highDpiCheck_CheckedChanged;
        }

        private void LoadDpiAwarenessOption()
        {
            bool enabled;
            string error;
            _loading = true;
            try
            {
                if (DpiAwarenessConfiguration.TryGetEnabled(out enabled, out error))
                {
                    _highDpiCheck.Enabled = true;
                    _highDpiCheck.Checked = enabled;
                    _highDpiStatus.Text = "The setting is stored in " + Path.GetFileName(Application.ExecutablePath) + ".config.";
                    _toolTip.SetToolTip(_highDpiCheck,
                        "Restart Mint after changing this setting for the new DPI mode to take effect.");
                }
                else
                {
                    _highDpiCheck.Checked = false;
                    _highDpiCheck.Enabled = false;
                    _highDpiStatus.Text = "Unable to read the executable configuration. Hover for details.";
                    _toolTip.SetToolTip(_highDpiCheck, error);
                }
            }
            finally
            {
                _loading = false;
            }
        }

        private void UpdateThemeSwatches()
        {
            Theme selected = Options.CurrentOptions.Theme;
            _amethystSwatch.Selected = selected == Theme.Amethyst;
            _amberSwatch.Selected = selected == Theme.Amber;
            _rubySwatch.Selected = selected == Theme.Ruby;
            _jadeSwatch.Selected = selected == Theme.Jade;
            _azuriteSwatch.Selected = selected == Theme.Azurite;
            _silverSwatch.Selected = selected == Theme.Silver;
        }

        private void themeSwatch_Click(object sender, EventArgs e)
        {
            ThemeSwatch swatch = sender as ThemeSwatch;
            if (swatch != null)
                SelectTheme(swatch.ThemeValue);
        }

        private void SelectTheme(Theme theme)
        {
            if (theme == Options.CurrentOptions.Theme)
                return;

            Theme previous = Options.CurrentOptions.Theme;
            Options.CurrentOptions.Theme = theme;
            try
            {
                Options.SaveSettings();
            }
            catch (Exception ex)
            {
                Options.CurrentOptions.Theme = previous;
                UpdateThemeSwatches();
                FluentMessageBox.Show(this, "Mint could not save its appearance preference.\n\n" + ex.Message,
                    "Settings could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Fluent.RefreshPalette();
            try
            {
                if (_mainForm != null)
                    _mainForm.ApplySettingsTheme();
                Options.ApplyTheme(this);
                UpdateThemeSwatches();
            }
            finally
            {
                Fluent.CompletePaletteChange();
            }
        }

        private void autoStartCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.AutoStart;
            bool requested = _autoStartCheck.Checked;
            string error;
            if (!Utilities.RegisterAutoStart(requested, out error))
            {
                RestoreCheck(_autoStartCheck, previous);
                _startMinimizedCheck.Enabled = previous;
                FluentMessageBox.Show(this, "Mint could not update the Windows startup setting.\n\n" + error,
                    "Startup setting failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Options.CurrentOptions.AutoStart = requested;
            try
            {
                Options.SaveSettings();
            }
            catch (Exception ex)
            {
                string rollbackError;
                bool rolledBack = Utilities.RegisterAutoStart(previous, out rollbackError);
                Options.CurrentOptions.AutoStart = previous;
                RestoreCheck(_autoStartCheck, previous);
                if (!rolledBack)
                    error = ex.Message + "\n\nThe previous Windows startup entry could not be restored: " + rollbackError;
                else
                    error = ex.Message;

                FluentMessageBox.Show(this, "Mint could not save the startup preference.\n\n" + error,
                    "Settings could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            _startMinimizedCheck.Enabled = Options.CurrentOptions.AutoStart;
        }

        private void startMinimizedCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.StartMinimized;
            Options.CurrentOptions.StartMinimized = _startMinimizedCheck.Checked;
            if (TrySaveSettings())
                return;

            Options.CurrentOptions.StartMinimized = previous;
            RestoreCheck(_startMinimizedCheck, previous);
        }

        private void singleClickCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.OpenMenuOnSingleClick;
            Options.CurrentOptions.OpenMenuOnSingleClick = _singleClickCheck.Checked;
            if (TrySaveSettings())
                return;

            Options.CurrentOptions.OpenMenuOnSingleClick = previous;
            RestoreCheck(_singleClickCheck, previous);
        }

        private void highDpiCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous;
            string error;
            if (!DpiAwarenessConfiguration.TryGetEnabled(out previous, out error))
            {
                RestoreCheck(_highDpiCheck, false);
                FluentMessageBox.Show(this, "Mint could not read " + Path.GetFileName(Application.ExecutablePath) + ".config. The DPI setting was not changed.\n\n" + error,
                    "DPI setting failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool requested = _highDpiCheck.Checked;
            bool changed;
            if (!DpiAwarenessConfiguration.TrySetEnabled(requested, out changed, out error))
            {
                RestoreCheck(_highDpiCheck, previous);
                FluentMessageBox.Show(this,
                    "Mint could not update the executable configuration file. No configuration changes were committed.\n\n" + error,
                    "DPI setting failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!changed)
                return;

            DialogResult result = FluentMessageBox.Show(this,
                "The Per-Monitor V2 DPI setting has been saved to:\n\n" + Application.ExecutablePath + ".config\n\n" +
                "Mint must restart for this change to take effect. Restart now?",
                "Restart required", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                RestartRequested = true;
                Close();
            }
        }

        private bool TrySaveSettings()
        {
            try
            {
                Options.SaveSettings();
                return true;
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, "Mint could not save its preferences.\n\n" + ex.Message,
                    "Settings could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void RestoreCheck(MoonCheck check, bool value)
        {
            _loading = true;
            try { check.Checked = value; }
            finally { _loading = false; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip.Dispose();
                Icon ownedIcon = Icon;
                Icon = null;
                if (ownedIcon != null)
                    ownedIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
