using Mint.Services;
using System;
using System.IO;
using System.Windows.Forms;

namespace Mint {
    internal sealed partial class SettingsForm {
        private void LoadOptions()
        {
            _loading = true;
            try
            {
                _autoStartCheck.Checked = Options.CurrentOptions.AutoStart;
                _startMinimizedCheck.Checked = Options.CurrentOptions.StartMinimized;
                _startMinimizedCheck.Enabled = _autoStartCheck.Checked;
                _singleClickCheck.Checked = Options.CurrentOptions.OpenMenuOnSingleClick;
                _rememberWindowBoundsCheck.Checked = Options.CurrentOptions.RememberWindowBounds;
                _closeToTrayCheck.Checked = Options.CurrentOptions.CloseToTray;
                _confirmRemovalCheck.Checked = Options.CurrentOptions.ConfirmBeforeRemovingApps;
                _showRecentAppsCheck.Checked = Options.CurrentOptions.ShowRecentAppsInTray;
                _showFavoriteAppsCheck.Checked = Options.CurrentOptions.ShowFavoriteAppsInTray;
                _automaticUpdateCheck.Checked = Options.CurrentOptions.CheckForUpdatesAutomatically;
                UpdateThemeSwatches();
                UpdateAppearanceModeButtons();
                UpdateRecentAppsLimitButtons();
                UpdateUpdateNotificationButtons();
            }
            finally
            {
                _loading = false;
            }

            if (!_handlersAttached)
            {
                _autoStartCheck.CheckedChanged += autoStartCheck_CheckedChanged;
                _startMinimizedCheck.CheckedChanged += startMinimizedCheck_CheckedChanged;
                _singleClickCheck.CheckedChanged += singleClickCheck_CheckedChanged;
                _highDpiCheck.CheckedChanged += highDpiCheck_CheckedChanged;
                _rememberWindowBoundsCheck.CheckedChanged += rememberWindowBoundsCheck_CheckedChanged;
                _closeToTrayCheck.CheckedChanged += closeToTrayCheck_CheckedChanged;
                _confirmRemovalCheck.CheckedChanged += confirmRemovalCheck_CheckedChanged;
                _showRecentAppsCheck.CheckedChanged += showRecentAppsCheck_CheckedChanged;
                _showFavoriteAppsCheck.CheckedChanged += showFavoriteAppsCheck_CheckedChanged;
                _automaticUpdateCheck.CheckedChanged += automaticUpdateCheck_CheckedChanged;
                _handlersAttached = true;
            }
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

        private void appearanceModeButton_Click(object sender, EventArgs e)
        {
            ModernButton button = sender as ModernButton;
            if (button == null || !(button.Tag is AppearanceMode))
                return;

            SelectAppearanceMode((AppearanceMode)button.Tag);
        }

        private void SelectAppearanceMode(AppearanceMode mode)
        {
            if (!Enum.IsDefined(typeof(AppearanceMode), mode) || mode == Options.CurrentOptions.AppearanceMode)
                return;

            AppearanceMode previous = Options.CurrentOptions.AppearanceMode;
            Options.CurrentOptions.AppearanceMode = mode;
            if (!TrySaveAppearancePreference("appearance mode"))
            {
                Options.CurrentOptions.AppearanceMode = previous;
                UpdateAppearanceModeButtons();
                return;
            }

            ApplyAppearanceChanges();
        }

        private void SelectTheme(Theme theme)
        {
            if (theme == Options.CurrentOptions.Theme)
                return;

            Theme previous = Options.CurrentOptions.Theme;
            Options.CurrentOptions.Theme = theme;
            if (!TrySaveAppearancePreference("accent color"))
            {
                Options.CurrentOptions.Theme = previous;
                UpdateThemeSwatches();
                return;
            }

            ApplyAppearanceChanges();
        }

        private bool TrySaveAppearancePreference(string preferenceName)
        {
            try
            {
                Options.SaveSettings();
                return true;
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this,
                    "Mint could not save its " + preferenceName + " preference.\n\n" + ex.Message,
                    "Settings could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void ApplyAppearanceChanges()
        {
            Fluent.RefreshPalette();
            try
            {
                if (_mainForm != null)
                    _mainForm.ApplySettingsTheme();
                Options.ApplyTheme(this);
                UpdateThemeSwatches();
                UpdateAppearanceModeButtons();
            }
            finally
            {
                Fluent.CompletePaletteChange();
            }
        }

        private void UpdateAppearanceModeButtons()
        {
            AppearanceMode selected = Options.CurrentOptions.AppearanceMode;
            _darkAppearanceButton.Variant = selected == AppearanceMode.Dark ? ButtonVariant.Tonal : ButtonVariant.Secondary;
            _lightAppearanceButton.Variant = selected == AppearanceMode.Light ? ButtonVariant.Tonal : ButtonVariant.Secondary;
            _systemAppearanceButton.Variant = selected == AppearanceMode.System ? ButtonVariant.Tonal : ButtonVariant.Secondary;
        }

        private void autoStartCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.AutoStart;
            bool requested = _autoStartCheck.Checked;
            string error;
            if (!StartupRegistration.TrySetEnabled(requested, out error))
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
                bool rolledBack = StartupRegistration.TrySetEnabled(previous, out rollbackError);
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

        private void rememberWindowBoundsCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.RememberWindowBounds;
            WindowPlacementSettings previousPlacement = Options.CurrentOptions.WindowPlacement;
            bool requested = _rememberWindowBoundsCheck.Checked;
            Options.CurrentOptions.RememberWindowBounds = requested;
            if (!requested)
                Options.CurrentOptions.WindowPlacement = null;

            if (TrySaveSettings())
                return;

            Options.CurrentOptions.RememberWindowBounds = previous;
            Options.CurrentOptions.WindowPlacement = previousPlacement;
            RestoreCheck(_rememberWindowBoundsCheck, previous);
        }

        private void closeToTrayCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.CloseToTray;
            Options.CurrentOptions.CloseToTray = _closeToTrayCheck.Checked;
            if (TrySaveSettings())
                return;

            Options.CurrentOptions.CloseToTray = previous;
            RestoreCheck(_closeToTrayCheck, previous);
        }

        private void confirmRemovalCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.ConfirmBeforeRemovingApps;
            Options.CurrentOptions.ConfirmBeforeRemovingApps = _confirmRemovalCheck.Checked;
            if (TrySaveSettings())
                return;

            Options.CurrentOptions.ConfirmBeforeRemovingApps = previous;
            RestoreCheck(_confirmRemovalCheck, previous);
        }

        private void showRecentAppsCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.ShowRecentAppsInTray;
            Options.CurrentOptions.ShowRecentAppsInTray = _showRecentAppsCheck.Checked;
            if (TrySaveSettings())
                return;

            Options.CurrentOptions.ShowRecentAppsInTray = previous;
            RestoreCheck(_showRecentAppsCheck, previous);
        }

        private void showFavoriteAppsCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.ShowFavoriteAppsInTray;
            Options.CurrentOptions.ShowFavoriteAppsInTray = _showFavoriteAppsCheck.Checked;
            if (TrySaveSettings())
                return;

            Options.CurrentOptions.ShowFavoriteAppsInTray = previous;
            RestoreCheck(_showFavoriteAppsCheck, previous);
        }

        private void recentAppsLimitButton_Click(object sender, EventArgs e)
        {
            if (_loading)
                return;

            ModernButton button = sender as ModernButton;
            if (button == null || !(button.Tag is int))
                return;

            int requested = (int)button.Tag;
            if (requested != 5 && requested != 10 && requested != 15)
                return;

            int previous = Options.CurrentOptions.RecentAppsLimit;
            if (requested == previous)
                return;

            Options.CurrentOptions.RecentAppsLimit = requested;
            if (!TrySaveSettings())
                Options.CurrentOptions.RecentAppsLimit = previous;

            UpdateRecentAppsLimitButtons();
        }

        private void UpdateRecentAppsLimitButtons()
        {
            int selected = Options.CurrentOptions.RecentAppsLimit;
            _recentAppsFiveButton.Variant = selected == 5 ? ButtonVariant.Tonal : ButtonVariant.Secondary;
            _recentAppsTenButton.Variant = selected == 10 ? ButtonVariant.Tonal : ButtonVariant.Secondary;
            _recentAppsFifteenButton.Variant = selected == 15 ? ButtonVariant.Tonal : ButtonVariant.Secondary;
        }

        private void automaticUpdateCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;

            bool previous = Options.CurrentOptions.CheckForUpdatesAutomatically;
            Options.CurrentOptions.CheckForUpdatesAutomatically = _automaticUpdateCheck.Checked;
            if (TrySaveSettings())
                return;

            Options.CurrentOptions.CheckForUpdatesAutomatically = previous;
            RestoreCheck(_automaticUpdateCheck, previous);
        }

        private void updateNotificationModeButton_Click(object sender, EventArgs e)
        {
            ModernButton button = sender as ModernButton;
            if (button == null || !(button.Tag is UpdateNotificationMode))
                return;

            UpdateNotificationMode requested = (UpdateNotificationMode)button.Tag;
            UpdateNotificationMode previous = Options.CurrentOptions.UpdateNotificationMode;
            if (requested == previous)
                return;

            Options.CurrentOptions.UpdateNotificationMode = requested;
            if (!TrySaveSettings())
                Options.CurrentOptions.UpdateNotificationMode = previous;

            UpdateUpdateNotificationButtons();
        }

        private void UpdateUpdateNotificationButtons()
        {
            UpdateNotificationMode selected = Options.CurrentOptions.UpdateNotificationMode;
            _smartUpdateNotificationsButton.Variant = selected == UpdateNotificationMode.Smart
                ? ButtonVariant.Tonal : ButtonVariant.Secondary;
            _trayUpdateNotificationsButton.Variant = selected == UpdateNotificationMode.Tray
                ? ButtonVariant.Tonal : ButtonVariant.Secondary;
            _silentUpdateNotificationsButton.Variant = selected == UpdateNotificationMode.Silent
                ? ButtonVariant.Tonal : ButtonVariant.Secondary;

            switch (selected)
            {
                case UpdateNotificationMode.Tray:
                    _updateNotificationDescription.Text =
                        "For automatic checks, always show a notification in the Windows notification area. Manual checks always show their result.";
                    break;
                case UpdateNotificationMode.Silent:
                    _updateNotificationDescription.Text =
                        "Automatic checks stay silent; the update button indicates when a release is available. Manual checks always show their result.";
                    break;
                default:
                    _updateNotificationDescription.Text =
                        "For automatic checks, show an in-app prompt while Mint is open or a tray notification while hidden. Manual checks always show their result.";
                    break;
            }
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
            if (requested == previous)
                return;

            try
            {
                ConfigurationBackupStore.CreateAutomaticBackup("Before changing the DPI preference");
            }
            catch (Exception backupException)
            {
                RestoreCheck(_highDpiCheck, previous);
                FluentMessageBox.Show(this,
                    "Mint could not create a safety backup. The DPI preference was not changed.\n\n" + backupException.Message,
                    "Backup required", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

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

    }
}
