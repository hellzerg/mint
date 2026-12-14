using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Mint {
    public partial class MainForm {
        private void ToggleSelectedAppFavorite()
        {
            App app = GetSelectedApp();
            if (app == null)
                return;

            bool previous = app.IsFavorite;
            app.IsFavorite = !previous;
            if (!SaveAppsStructure())
            {
                app.IsFavorite = previous;
                return;
            }

            RefreshAppList(app);
            BuildLauncherMenu();
        }

        private void DeleteAppItem(App app)
        {
            if (app == null)
                return;

            string title = GetAppTitle(app);
            if (Options.CurrentOptions.ConfirmBeforeRemovingApps &&
                FluentMessageBox.Show(this, "Remove this application from Mint?\n\n" + title, "Confirm removal",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            int index = _AppsStructure.Apps.IndexOf(app);
            if (index < 0)
                return;

            List<string> previousRecentApps = _AppsStructure.RecentApps == null
                ? new List<string>()
                : _AppsStructure.RecentApps.ToList();
            _AppsStructure.Apps.RemoveAt(index);
            RemoveRecentAppReference(app.AppLink);
            if (!SaveAppsStructure(true))
            {
                _AppsStructure.Apps.Insert(index, app);
                _AppsStructure.RecentApps = previousRecentApps;
                return;
            }

            PopulateAppGroupFilter();
            RefreshAppList(null);
            BuildLauncherMenu();
        }

        private void DeleteSelectedApps()
        {
            List<App> selected = GetSelectedApps();
            if (selected.Count == 0)
                return;
            if (selected.Count == 1)
            {
                DeleteAppItem(selected[0]);
                return;
            }

            string summary = string.Join("\n", selected.Take(8).Select(GetAppTitle)) +
                (selected.Count > 8 ? "\n…" : string.Empty);
            if (Options.CurrentOptions.ConfirmBeforeRemovingApps &&
                FluentMessageBox.Show(this,
                    "Remove " + selected.Count.ToString("N0") + " selected applications from Mint?\n\n" + summary,
                    "Confirm removal", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            List<App> previousApps = _AppsStructure.Apps.ToList();
            List<string> previousRecentApps = _AppsStructure.RecentApps == null
                ? new List<string>()
                : _AppsStructure.RecentApps.ToList();
            HashSet<App> selectedSet = new HashSet<App>(selected);
            HashSet<string> removedPaths = new HashSet<string>(selected
                .Select(app => PathComparisonKey(app.AppLink))
                .Where(path => path.Length > 0), StringComparer.OrdinalIgnoreCase);

            _AppsStructure.Apps.RemoveAll(app => selectedSet.Contains(app));
            if (_AppsStructure.RecentApps != null)
                _AppsStructure.RecentApps.RemoveAll(path => removedPaths.Contains(PathComparisonKey(path)));

            if (!SaveAppsStructure(true))
            {
                _AppsStructure.Apps = previousApps;
                _AppsStructure.RecentApps = previousRecentApps;
                return;
            }

            foreach (string path in removedPaths)
            {
                string identity = AppIconCache.GetPathIdentity(path);
                if (identity.Length > 0)
                    _availabilityCache.Remove(identity);
            }

            PopulateAppGroupFilter();
            RefreshAppList(null);
            BuildLauncherMenu();
        }

        private void SetSelectedAppsFavorite(bool isFavorite)
        {
            List<App> selected = GetSelectedApps();
            if (selected.Count == 0)
                return;

            Dictionary<App, bool> previous = selected.ToDictionary(app => app, app => app.IsFavorite);
            bool changed = false;
            foreach (App app in selected)
            {
                if (app.IsFavorite != isFavorite)
                {
                    app.IsFavorite = isFavorite;
                    changed = true;
                }
            }
            if (!changed)
                return;

            if (!SaveAppsStructure())
            {
                foreach (KeyValuePair<App, bool> item in previous)
                    item.Key.IsFavorite = item.Value;
                return;
            }

            RefreshAppList(GetSelectedApp());
            BuildLauncherMenu();
        }

        private void FindDuplicateApps()
        {
            List<App> apps = (_AppsStructure.Apps ?? new List<App>()).Where(app => app != null).ToList();
            Dictionary<string, List<App>> byTarget = new Dictionary<string, List<App>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, List<App>> byTitle = new Dictionary<string, List<App>>(StringComparer.OrdinalIgnoreCase);

            foreach (App app in apps)
            {
                string target = app.AppLink ?? string.Empty;
                if (IsShortcutPath(target))
                {
                    string resolved;
                    string shortcutError;
                    if (TryResolveShortcutTarget(target, out resolved, out shortcutError))
                        target = resolved;
                }

                string pathKey = PathComparisonKey(target);
                if (pathKey.Length > 0)
                {
                    List<App> pathMatches;
                    if (!byTarget.TryGetValue(pathKey, out pathMatches))
                        byTarget.Add(pathKey, pathMatches = new List<App>());
                    pathMatches.Add(app);
                }

                string title = GetAppTitle(app).Trim();
                if (title.Length > 0)
                {
                    List<App> titleMatches;
                    if (!byTitle.TryGetValue(title, out titleMatches))
                        byTitle.Add(title, titleMatches = new List<App>());
                    titleMatches.Add(app);
                }
            }

            List<List<App>> exactDuplicates = byTarget.Values
                .SelectMany(group => group.GroupBy(app => app.AppParams ?? string.Empty, StringComparer.Ordinal)
                    .Where(parameterGroup => parameterGroup.Count() > 1)
                    .Select(parameterGroup => parameterGroup.ToList()))
                .ToList();
            List<List<App>> sameTargetDifferentParameters = byTarget.Values
                .Where(group => group.Count > 1 &&
                    group.Select(app => app.AppParams ?? string.Empty).Distinct(StringComparer.Ordinal).Count() > 1)
                .ToList();
            List<List<App>> titleDuplicates = byTitle.Values.Where(group => group.Count > 1 &&
                group.Select(app => PathComparisonKey(app.AppLink)).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1).ToList();
            if (exactDuplicates.Count == 0 && sameTargetDifferentParameters.Count == 0 && titleDuplicates.Count == 0)
            {
                FluentMessageBox.Show(this, "No duplicate application entries or display names were found.",
                    "Duplicate detection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            System.Text.StringBuilder report = new System.Text.StringBuilder();
            if (exactDuplicates.Count > 0)
            {
                report.AppendLine("Same executable or shortcut target and launch parameters:");
                AppendDuplicateGroups(report, exactDuplicates);
            }
            if (sameTargetDifferentParameters.Count > 0)
            {
                if (report.Length > 0) report.AppendLine();
                report.AppendLine("Same executable or shortcut target with different launch parameters (review manually):");
                AppendDuplicateGroups(report, sameTargetDifferentParameters);
            }
            if (titleDuplicates.Count > 0)
            {
                if (report.Length > 0) report.AppendLine();
                report.AppendLine("Same display name, different paths (review manually):");
                AppendDuplicateGroups(report, titleDuplicates);
            }
            FluentMessageBox.Show(this, report.ToString().TrimEnd(), "Duplicate detection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void AppendDuplicateGroups(System.Text.StringBuilder report, List<List<App>> groups)
        {
            foreach (List<App> group in groups.Take(8))
            {
                report.AppendLine();
                foreach (App app in group.Take(6))
                    report.AppendLine("  • " + GetAppTitle(app) + " — " + (app.AppLink ?? string.Empty));
                if (group.Count > 6)
                    report.AppendLine("  … and " + (group.Count - 6).ToString("N0") + " more");
            }
            if (groups.Count > 8)
                report.AppendLine("… and " + (groups.Count - 8).ToString("N0") + " more duplicate groups");
        }

        private void btnFindDuplicates_Click(object sender, EventArgs e)
        {
            FindDuplicateApps();
        }

        private void DeleteAllAppItems()
        {
            if (_AppsStructure.Apps.Count == 0)
                return;

            if (Options.CurrentOptions.ConfirmBeforeRemovingApps &&
                FluentMessageBox.Show(this, "Remove all applications from Mint?", "Confirm removal",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            List<App> previous = _AppsStructure.Apps.ToList();
            List<string> previousRecentApps = _AppsStructure.RecentApps == null
                ? new List<string>()
                : _AppsStructure.RecentApps.ToList();
            _AppsStructure.Apps.Clear();
            if (_AppsStructure.RecentApps != null)
                _AppsStructure.RecentApps.Clear();
            if (!SaveAppsStructure(true))
            {
                _AppsStructure.Apps.AddRange(previous);
                _AppsStructure.RecentApps = previousRecentApps;
                return;
            }

            PopulateAppGroupFilter();
            RefreshAppList(null);
            BuildLauncherMenu();
        }

        private void LaunchApp(App app, bool forceAdministrator = false)
        {
            string error;
            if (!TryLaunchApp(app, out error, forceAdministrator) && !string.IsNullOrEmpty(error))
            {
                FluentMessageBox.Show(this, error, "Run failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool TryLaunchApp(App app, out string error, bool forceAdministrator = false, bool recordRecent = true)
        {
            error = null;
            if (app == null)
            {
                error = "The application entry is invalid.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(app.AppLink))
            {
                error = "The application file for '" + GetAppTitle(app) + "' has no configured path.";
                return false;
            }

            if (!File.Exists(app.AppLink))
            {
                error = "The application file for '" + GetAppTitle(app) + "' could not be found. Edit the entry and select its new location.\n\n" + app.AppLink;
                return false;
            }

            bool isShortcut = IsShortcutPath(app.AppLink);
            if (isShortcut)
            {
                string targetPath;
                string shortcutError;
                if (!TryResolveShortcutTarget(app.AppLink, out targetPath, out shortcutError) &&
                    shortcutError != null && shortcutError.StartsWith(
                        "The shortcut target could not be found.", StringComparison.Ordinal))
                {
                    error = "The shortcut for '" + GetAppTitle(app) + "' is broken. Edit the entry and select a valid target.\n\n" +
                        shortcutError;
                    return false;
                }
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = app.AppLink,
                    Arguments = app.AppParams ?? string.Empty,
                    UseShellExecute = true
                };
                // Let ShellExecute honor a .lnk file's own Start in directory.
                if (!isShortcut)
                    startInfo.WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(app.AppLink));
                if (app.RunAsAdministrator || forceAdministrator)
                    startInfo.Verb = "runas";

                Process process = Process.Start(startInfo);
                if (process != null)
                    process.Dispose();
                if (recordRecent)
                    RecordRecentApp(app);
                return true;
            }
            catch (Win32Exception ex)
            {
                // UAC cancellation is an intentional user decision, not a launch failure.
                if (ex.NativeErrorCode == 1223)
                    return false;

                if (ex.NativeErrorCode == 740)
                    error = "Windows requires elevation to start '" + GetAppTitle(app) + "'. Use Run as admin.";
                else if (ex.NativeErrorCode == 2 || ex.NativeErrorCode == 3)
                    error = "Windows could not find the application or its working directory. Edit the entry and verify its path.\n\n" + app.AppLink;
                else
                    error = "Mint could not start '" + GetAppTitle(app) + "'.\n\nPath: " + app.AppLink + "\n\n" + ex.Message;
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                error = "Windows denied access to '" + GetAppTitle(app) + "'. Try Run as admin or verify the file permissions.\n\n" + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = "Mint could not start '" + GetAppTitle(app) + "'.\n\nPath: " + app.AppLink + "\n\n" + ex.Message;
                return false;
            }
        }

        private void LaunchAppsOnMintStartup()
        {
            List<string> failures = new List<string>();
            foreach (App app in _AppsStructure.Apps.ToList())
            {
                if (app == null || !app.RunOnMintStartup)
                    continue;

                string error;
                if (!TryLaunchApp(app, out error, false, false) && !string.IsNullOrEmpty(error))
                    failures.Add(error);
            }

            if (failures.Count > 0 && !IsDisposed)
            {
                FluentMessageBox.Show(this,
                    "Mint could not start the following configured applications:\n\n" + string.Join("\n\n", failures),
                    "Startup applications", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        internal bool IsDuplicateAppTitle(string title, App currentApp)
        {
            return _appLookupIndex.HasDuplicateTitle(title, currentApp);
        }

        internal bool IsDuplicateAppPath(string path, App currentApp)
        {
            return _appLookupIndex.HasDuplicatePath(path, currentApp);
        }

        private void EditSelectedApp()
        {
            App app = GetSelectedApp();
            if (app == null || GetSelectedApps().Count != 1)
                return;

            App original = new App
            {
                AppTitle = app.AppTitle,
                AppLink = app.AppLink,
                AppGroup = app.AppGroup,
                AppParams = app.AppParams,
                RunAsAdministrator = app.RunAsAdministrator,
                RunOnMintStartup = app.RunOnMintStartup,
                IsFavorite = app.IsFavorite
            };

            using (ModifyForm form = new ModifyForm(app, this))
            {
                if (form.ShowDialog(this) != DialogResult.OK)
                    return;
            }

            List<string> previousRecentApps = _AppsStructure.RecentApps == null
                ? new List<string>()
                : _AppsStructure.RecentApps.ToList();
            if (!PathsEqual(original.AppLink, app.AppLink))
                RemoveRecentAppReference(original.AppLink);

            if (!SaveAppsStructure(true))
            {
                app.AppTitle = original.AppTitle;
                app.AppLink = original.AppLink;
                app.AppGroup = original.AppGroup;
                app.AppParams = original.AppParams;
                app.RunAsAdministrator = original.RunAsAdministrator;
                app.RunOnMintStartup = original.RunOnMintStartup;
                app.IsFavorite = original.IsFavorite;
                _AppsStructure.RecentApps = previousRecentApps;
                return;
            }

            PopulateGroupPicker(app.AppGroup);
            PopulateAppGroupFilter();
            RefreshAppList(app);
            BuildLauncherMenu();
        }

        private void SortByAZ()
        {
            List<App> previous = _AppsStructure.Apps.ToList();
            _AppsStructure.Apps = _AppsStructure.Apps
                .OrderBy(delegate (App app) { return GetAppTitle(app); }, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (!SaveAppsStructure(true))
            {
                _AppsStructure.Apps = previous;
                return;
            }

            RefreshAppList(GetSelectedApp());
            BuildLauncherMenu();
        }

        private void btnLaunch_Click(object sender, EventArgs e)
        {
            if (GetSelectedApps().Count != 1)
                return;
            bool requestElevation = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
            LaunchApp(GetSelectedApp(), requestElevation);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            DeleteSelectedApps();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            EditSelectedApp();
        }

        private void btnSort_Click(object sender, EventArgs e)
        {
            SortByAZ();
        }
    }
}
