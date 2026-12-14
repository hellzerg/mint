using Mint.Services;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Mint {
    internal sealed partial class SettingsForm {
        private ModernButton _exportConfigurationButton;
        private ModernButton _importConfigurationButton;
        private ModernButton _restoreBackupButton;
        private ModernButton _openBackupFolderButton;
        private FluentLabel _backupStatusLabel;

        private void InitializeConfigurationControls()
        {
            _exportConfigurationButton = CreateConfigurationActionButton("Export JSON", Fluent.Glyphs.Download, ButtonVariant.Primary);
            _importConfigurationButton = CreateConfigurationActionButton("Import JSON", Fluent.Glyphs.Folder, ButtonVariant.Secondary);
            _restoreBackupButton = CreateConfigurationActionButton("Restore backup", Fluent.Glyphs.History, ButtonVariant.Secondary);
            _openBackupFolderButton = CreateConfigurationActionButton("Open backup folder", Fluent.Glyphs.Folder, ButtonVariant.Subtle);

            _exportConfigurationButton.Click += exportConfigurationButton_Click;
            _importConfigurationButton.Click += importConfigurationButton_Click;
            _restoreBackupButton.Click += restoreBackupButton_Click;
            _openBackupFolderButton.Click += openBackupFolderButton_Click;

            _backupStatusLabel = CreateDescription("Automatic backups are created before saved configuration changes.");
            _backupStatusLabel.AutoSize = false;
            _backupStatusLabel.Dock = DockStyle.Fill;
            _backupStatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            _backupStatusLabel.Tag = "secondary";
        }

        private static ModernButton CreateConfigurationActionButton(string text, string glyph, ButtonVariant variant)
        {
            return new ModernButton
            {
                Text = text,
                Glyph = glyph,
                Variant = variant,
                Dock = DockStyle.Fill,
                Height = Fluent.Metrics.ButtonHeight,
                MinimumSize = new System.Drawing.Size(110, Fluent.Metrics.ButtonHeight),
                Margin = Padding.Empty,
                AccessibleName = text
            };
        }

        private Control BuildDataAndBackupPage()
        {
            BufferedTableLayoutPanel page = CreatePageLayout(
                "Move your Mint setup to another PC or recover it from an automatic restore point.",
                154F, 14F, 154F);

            page.Controls.Add(CreateConfigurationExportCard(), 0, 3);
            page.Controls.Add(new BufferedPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = System.Drawing.Color.Transparent }, 0, 4);
            page.Controls.Add(CreateAutomaticBackupsCard(), 0, 5);
            return page;
        }

        private Control CreateConfigurationExportCard()
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 12),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.SubtleCardRadius
            };

            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.ButtonHeight + 2F));

            FluentLabel title = CreateSectionHeading("Portable configuration");
            FluentLabel description = CreateDescription(
                "Export applications, groups, favorites, recent items, custom metadata and Mint preferences into one JSON file. Executable files are not copied; relink paths that moved to another PC.");
            description.AutoSize = false;
            description.Dock = DockStyle.Fill;
            description.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            BufferedTableLayoutPanel buttons = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _exportConfigurationButton.Margin = new Padding(0, 0, 6, 0);
            _importConfigurationButton.Margin = new Padding(6, 0, 0, 0);
            buttons.Controls.Add(_exportConfigurationButton, 0, 0);
            buttons.Controls.Add(_importConfigurationButton, 1, 0);

            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(description, 0, 1);
            layout.Controls.Add(buttons, 0, 2);
            card.Controls.Add(layout);
            return card;
        }

        private Control CreateAutomaticBackupsCard()
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 12),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.SubtleCardRadius
            };

            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.ButtonHeight + 2F));

            FluentLabel title = CreateSectionHeading("Automatic restore points");
            FluentLabel description = CreateDescription(
                "Mint keeps timestamped local restore points before saved changes. The 30 most recent are retained; use Export JSON to move your setup to another PC.");
            description.AutoSize = false;
            description.Dock = DockStyle.Fill;
            description.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            BufferedTableLayoutPanel buttons = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _restoreBackupButton.Margin = new Padding(0, 0, 6, 0);
            _openBackupFolderButton.Margin = new Padding(6, 0, 0, 0);
            buttons.Controls.Add(_restoreBackupButton, 0, 0);
            buttons.Controls.Add(_openBackupFolderButton, 1, 0);

            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(description, 0, 1);
            layout.Controls.Add(_backupStatusLabel, 0, 2);
            layout.Controls.Add(buttons, 0, 3);
            card.Controls.Add(layout);
            return card;
        }

        private void UpdateBackupStatus()
        {
            if (_backupStatusLabel == null)
                return;

            try
            {
                System.Collections.Generic.IList<ConfigurationBackupInfo> backups = ConfigurationBackupStore.GetBackups();
                int count = backups.Count;
                if (count == 0)
                {
                    _backupStatusLabel.Text = "No backup files yet. Mint creates the first restore point before its next saved configuration change.";
                }
                else
                {
                    _backupStatusLabel.Text = count.ToString(CultureInfo.CurrentCulture) +
                        (count == 1 ? " backup file" : " backup files") + " found  ·  Latest: " +
                        backups[0].CreatedAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
                }
                _restoreBackupButton.Enabled = count > 0;
                _openBackupFolderButton.Enabled = true;
            }
            catch (Exception ex)
            {
                _backupStatusLabel.Text = "Automatic backup status is unavailable: " + ex.Message;
                _restoreBackupButton.Enabled = false;
            }
        }

        private static string BuildImportConflictDetails(ConfigurationImportPlan plan)
        {
            if (plan == null || plan.ExistingApplicationConflictNames == null || plan.ExistingApplicationConflictNames.Count == 0)
                return string.Empty;

            const int maximumNames = 5;
            System.Text.StringBuilder details = new System.Text.StringBuilder();
            details.Append("Metadata conflicts (the current entry wins when merging):\n");
            int displayed = Math.Min(plan.ExistingApplicationConflictNames.Count, maximumNames);
            for (int i = 0; i < displayed; i++)
                details.Append("  • ").Append(plan.ExistingApplicationConflictNames[i]).Append("\n");
            if (plan.ExistingApplicationConflictNames.Count > displayed)
                details.Append("  • and ").Append(plan.ExistingApplicationConflictNames.Count - displayed).Append(" more\n");
            return details.ToString();
        }

        private void exportConfigurationButton_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Export Mint configuration",
                Filter = "Mint configuration (*.json)|*.json",
                DefaultExt = "json",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = "Mint-Configuration-" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".json"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    _mainForm.CaptureCurrentConfigurationStateForExport();
                    bool dpiEnabled;
                    string error;
                    if (!DpiAwarenessConfiguration.TryGetEnabled(out dpiEnabled, out error))
                        throw new InvalidOperationException("Mint could not read the current DPI preference.", new IOException(error));

                    ConfigurationTransferService.Export(dialog.FileName, _mainForm._AppsStructure, Options.CurrentOptions, dpiEnabled);
                    FluentMessageBox.Show(this,
                        "Your Mint configuration was exported successfully. Keep this JSON file somewhere safe or use it to move your setup to another PC.",
                        "Configuration exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(this, "Mint could not export the configuration. No application data was changed.\n\n" + ex.Message,
                        "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void importConfigurationButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Import Mint configuration",
                Filter = "Mint configuration (*.json)|*.json|JSON files (*.json)|*.json",
                CheckFileExists = true,
                Multiselect = false
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    ConfigurationImportPlan plan = ConfigurationTransferService.ReadImport(dialog.FileName, _mainForm._AppsStructure);
                    string summary = "The configuration passed validation. No changes have been made yet.\n\n" +
                        "Applications in file: " + plan.ImportedApplicationCount + "\n" +
                        "New applications: " + plan.NewApplicationCount + "\n" +
                        "Already present: " + plan.ExistingApplicationMatchCount +
                        (plan.ExistingApplicationConflictCount > 0 ? " (" + plan.ExistingApplicationConflictCount + " with different metadata)" : string.Empty) + "\n" +
                        (plan.ExistingApplicationConflictCount > 0 ? BuildImportConflictDetails(plan) : string.Empty) +
                        "Groups in file: " + plan.ImportedGroupCount + "\n" +
                        "New groups: " + plan.NewGroupCount + "\n" +
                        (plan.IdenticalDuplicateCount > 0 ? "Identical duplicate entries to skip: " + plan.IdenticalDuplicateCount + "\n" : string.Empty) +
                        (plan.AddedReferencedGroupCount > 0 ? "Missing group paths will be reconstructed: " + plan.AddedReferencedGroupCount + "\n" : string.Empty) +
                        "\nDPI awareness in file: " + (plan.PerMonitorV2DpiEnabled ? "Per-Monitor V2" : "Default") + "\n\n" +
                        "Yes: Merge applications, groups and recent history; keep this PC's preferences and existing entries.\n" +
                        "No: Replace the current configuration and preferences with the imported setup.\n" +
                        "Cancel: Leave Mint unchanged.\n\n" +
                        "Application files are not included. Paths that differ on this PC may need to be relinked.";

                    DialogResult choice = FluentMessageBox.Show(this, summary, "Import configuration",
                        MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                    if (choice == DialogResult.Cancel || choice == DialogResult.None)
                        return;

                    bool merge = choice == DialogResult.Yes;
                    _mainForm.CaptureCurrentConfigurationStateForExport();
                    Options.SaveSettings();

                    bool currentDpi;
                    string dpiError;
                    if (!DpiAwarenessConfiguration.TryGetEnabled(out currentDpi, out dpiError))
                        throw new InvalidOperationException("Mint could not read the current DPI preference. Import was cancelled.", new IOException(dpiError));

                    ConfigurationImportResult result = ConfigurationTransferService.ApplyImport(
                        plan, _mainForm._AppsStructure, Options.CurrentOptions, currentDpi, merge);

                    Options.CurrentOptions = result.Settings;
                    _mainForm.ApplyImportedConfiguration(result.Apps, result.Settings);
                    LoadOptions();
                    LoadDpiAwarenessOption();
                    Options.ApplyTheme(this);
                    UpdateBackupStatus();

                    string completion = result.Merged
                        ? "Merged " + result.AddedApplications + " new applications and " + result.AddedGroups + " new groups. This PC's preferences and existing application entries were retained."
                        : "Replaced the current Mint configuration with " + result.Apps.Apps.Count + " applications, " + result.Apps.Groups.Count + " groups and the imported preferences.";
                    if (result.ExistingConflictsKept > 0)
                        completion += "\n\n" + result.ExistingConflictsKept + " existing application entries were kept because their launch identity matched but their metadata differed.";
                    FluentMessageBox.Show(this, completion, "Configuration imported", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    if (result.PerMonitorV2DpiChanged)
                    {
                        DialogResult restart = FluentMessageBox.Show(this,
                            "The imported DPI preference was saved. Mint must restart for this setting to take effect. Restart now?",
                            "Restart required", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (restart == DialogResult.Yes)
                        {
                            RestartRequested = true;
                            Close();
                        }
                    }
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(this, "Mint could not complete the import. Any safety restore point created remains in the Backups folder.\n\n" + ex.Message,
                        "Import failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    UpdateBackupStatus();
                }
            }
        }

        private void restoreBackupButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Restore a Mint backup",
                InitialDirectory = ConfigurationBackupStore.BackupDirectory,
                Filter = "Mint automatic backups (*.mintbackup.json)|*.mintbackup.json",
                CheckFileExists = true,
                Multiselect = false
            })
            {
                System.Collections.Generic.IList<ConfigurationBackupInfo> backups = ConfigurationBackupStore.GetBackups();
                if (backups.Count > 0)
                    dialog.FileName = Path.GetFileName(backups[0].Path);

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    if (!ConfigurationBackupStore.IsAutomaticBackup(dialog.FileName))
                        throw new InvalidDataException("The selected file is not a valid Mint automatic backup.");

                    DialogResult confirm = FluentMessageBox.Show(this,
                        "Restore this Mint backup?\n\n" + Path.GetFileName(dialog.FileName) +
                        "\n\nMint will first create a safety restore point of the current configuration.",
                        "Restore configuration", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (confirm != DialogResult.Yes)
                        return;

                    _mainForm.CaptureCurrentConfigurationStateForExport();
                    Options.SaveSettings();

                    bool previousDpi;
                    string dpiError;
                    if (!DpiAwarenessConfiguration.TryGetEnabled(out previousDpi, out dpiError))
                        throw new InvalidOperationException("Mint could not read the current DPI preference. Restore was cancelled.", new IOException(dpiError));

                    ConfigurationBackupStore.RestoreAutomaticBackup(dialog.FileName);
                    Options.LoadSettings(out string settingsWarning);
                    string appWarning;
                    AppsStructure restoredApps = AppDataStore.LoadAppsStructure(out appWarning);

                    string startupError;
                    if (!StartupRegistration.TrySetEnabled(Options.CurrentOptions.AutoStart, out startupError))
                        FluentMessageBox.Show(this, "The configuration was restored, but Mint could not synchronize the Windows startup registration. It can be corrected from Options.\n\n" + startupError,
                            "Startup setting warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    _mainForm.ApplyImportedConfiguration(restoredApps, Options.CurrentOptions);
                    LoadOptions();
                    LoadDpiAwarenessOption();
                    Options.ApplyTheme(this);
                    UpdateBackupStatus();

                    if (!string.IsNullOrEmpty(settingsWarning) || !string.IsNullOrEmpty(appWarning))
                    {
                        string warning = string.Join("\n\n", new[] { settingsWarning, appWarning }.Where(delegate (string value) { return !string.IsNullOrEmpty(value); }));
                        FluentMessageBox.Show(this, warning, "Configuration restored with a warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }

                    bool restoredDpi;
                    if (!DpiAwarenessConfiguration.TryGetEnabled(out restoredDpi, out dpiError))
                        throw new InvalidOperationException("The configuration was restored, but Mint could not verify the restored DPI preference.", new IOException(dpiError));

                    FluentMessageBox.Show(this, "The selected configuration backup was restored successfully. A safety backup of the previous configuration is also available.",
                        "Configuration restored", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    if (previousDpi != restoredDpi)
                    {
                        DialogResult restart = FluentMessageBox.Show(this,
                            "The restored DPI preference requires a restart. Restart Mint now?",
                            "Restart required", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (restart == DialogResult.Yes)
                        {
                            RestartRequested = true;
                            Close();
                        }
                    }
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(this, "Mint could not restore the selected backup. See the error details for whether rollback was required.\n\n" + ex.Message,
                        "Restore failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    UpdateBackupStatus();
                }
            }
        }

        private void openBackupFolderButton_Click(object sender, EventArgs e)
        {
            try
            {
                Directory.CreateDirectory(ConfigurationBackupStore.BackupDirectory);
                Process.Start(new ProcessStartInfo
                {
                    FileName = ConfigurationBackupStore.BackupDirectory,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, "Mint could not open the automatic backup folder.\n\n" + ex.Message,
                    "Backup folder unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
