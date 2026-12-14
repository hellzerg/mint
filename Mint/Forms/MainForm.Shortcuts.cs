using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Mint.Services;

namespace Mint
{
    public partial class MainForm
    {
        private void AddApp()
        {
            string selectedPath = txtAppLink.Text.Trim();
            string title = Utilities.FormatDisplayName(txtAppTitle.Text);
            txtAppTitle.Text = title;
            if (string.IsNullOrWhiteSpace(selectedPath) || string.IsNullOrWhiteSpace(title))
            {
                FluentMessageBox.Show(this, "Enter an application file and a display name.", "Missing information",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!File.Exists(selectedPath))
            {
                FluentMessageBox.Show(this, "The selected application file does not exist.", "Invalid application",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string appPath;
            string appParams = txtParams.Text;
            if (!TryResolveApplication(selectedPath, out appPath, ref appParams))
                return;

            if (IsDuplicateAppTitle(title, null))
            {
                FluentMessageBox.Show(this, "An application with this display name already exists.", "Duplicate application",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (IsDuplicateAppPath(appPath, null))
            {
                FluentMessageBox.Show(this, "This application is already in the list.", "Duplicate application",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            App newApp = new App
            {
                AppLink = appPath,
                AppTitle = title,
                AppParams = appParams,
                AppGroup = groupBox.SelectedItem == null ? string.Empty : GroupPath.Normalize(groupBox.SelectedItem.ToString())
            };

            _AppsStructure.Apps.Add(newApp);
            if (!SaveAppsStructure(true))
            {
                _AppsStructure.Apps.Remove(newApp);
                return;
            }

            RefreshAppList(newApp);
            BuildLauncherMenu();
            txtAppLink.Clear();
            txtAppTitle.Clear();
            txtParams.Clear();
            groupBox.SelectedIndex = -1;
            txtAppLink.Focus();
        }

        internal bool TryResolveApplication(string selectedPath, out string applicationPath, ref string parameters)
        {
            using (ShortcutResolver resolver = new ShortcutResolver())
                return TryResolveApplicationCore(selectedPath, resolver, true, out applicationPath, ref parameters);
        }

        private bool TryResolveApplicationCore(string selectedPath, ShortcutResolver resolver, bool showErrors,
            out string applicationPath, ref string parameters)
        {
            applicationPath = selectedPath;
            string error;
            if (resolver.TryResolve(selectedPath, ref parameters, out applicationPath, out error))
                return true;

            if (showErrors)
            {
                bool isShortcut = string.Equals(Path.GetExtension(selectedPath), ".lnk", StringComparison.OrdinalIgnoreCase);
                string message;
                string title;
                if (!isShortcut)
                {
                    message = "The selected application path is invalid.\n\n" + error;
                    title = "Invalid application";
                }
                else if (error != null && error.StartsWith("The shortcut target could not be found.", StringComparison.Ordinal))
                {
                    message = error;
                    title = "Invalid shortcut";
                }
                else
                {
                    message = "Mint could not read the selected shortcut.\n\n" + error;
                    title = "Shortcut error";
                }

                FluentMessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            return false;
        }

        private Task<BatchImportResult> ResolveDroppedApplicationsAsync(string[] files,
            HashSet<string> existingTitles, HashSet<string> existingPaths)
        {
            TaskCompletionSource<BatchImportResult> completion = new TaskCompletionSource<BatchImportResult>();
            Thread worker = new Thread(new ThreadStart(delegate
            {
                ShortcutResolver resolver = new ShortcutResolver();
                BatchImportResult result = new BatchImportResult();
                try
                {
                    foreach (string file in files)
                    {
                        bool isShortcut = false;
                        try
                        {
                            if (string.IsNullOrWhiteSpace(file) || !File.Exists(file))
                            {
                                result.MissingFiles++;
                                continue;
                            }

                            isShortcut = string.Equals(Path.GetExtension(file), ".lnk", StringComparison.OrdinalIgnoreCase);
                            string applicationPath = file;
                            string parameters = string.Empty;
                            if (!TryResolveApplicationCore(file, resolver, false, out applicationPath, ref parameters))
                            {
                                if (isShortcut) result.InvalidShortcuts++;
                                else result.InvalidFiles++;
                                continue;
                            }

                            string title = Utilities.FormatDisplayName(Path.GetFileNameWithoutExtension(applicationPath));
                            string pathKey = PathComparisonKey(applicationPath);
                            string titleKey = title;
                            if (titleKey.Length == 0 || pathKey.Length == 0 ||
                                existingTitles.Contains(titleKey) || existingPaths.Contains(pathKey))
                            {
                                result.Duplicates++;
                                continue;
                            }

                            existingTitles.Add(titleKey);
                            existingPaths.Add(pathKey);
                            result.Apps.Add(new App
                            {
                                AppTitle = titleKey,
                                AppLink = applicationPath,
                                AppParams = parameters,
                                AppGroup = string.Empty
                            });
                        }
                        catch (OutOfMemoryException)
                        {
                            throw;
                        }
                        catch (Exception)
                        {
                            if (isShortcut) result.InvalidShortcuts++;
                            else result.InvalidFiles++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    result.Error = ex;
                }
                finally
                {
                    resolver.Dispose();
                }

                completion.TrySetResult(result);
            }))
            {
                IsBackground = true,
                Name = "Mint application import"
            };

            try
            {
                worker.SetApartmentState(ApartmentState.STA);
                worker.Start();
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }

            return completion.Task;
        }

        private static string PathComparisonKey(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            try
            {
                return Path.GetFullPath(path);
            }
            catch (ArgumentException)
            {
                return path.Trim();
            }
            catch (NotSupportedException)
            {
                return path.Trim();
            }
            catch (IOException)
            {
                return path.Trim();
            }
            catch (System.Security.SecurityException)
            {
                return path.Trim();
            }
        }

        private static bool PathsEqual(string first, string second)
        {
            string firstKey = PathComparisonKey(first);
            string secondKey = PathComparisonKey(second);
            return firstKey.Length > 0 && secondKey.Length > 0 &&
                string.Equals(firstKey, secondKey, StringComparison.OrdinalIgnoreCase);
        }

        private void LoadFile(string file)
        {
            if (string.IsNullOrWhiteSpace(file) || !File.Exists(file))
                return;

            string applicationPath = file;
            string parameters = string.Empty;
            if (!TryResolveApplication(file, out applicationPath, ref parameters))
                return;

            txtAppLink.Text = applicationPath;
            txtAppTitle.Text = Utilities.FormatDisplayName(Path.GetFileNameWithoutExtension(applicationPath));
            txtParams.Text = parameters;
        }

        private void btnLocate_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Select an application";
                dialog.Filter = "Applications and shortcuts|*.exe;*.lnk|All files|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (File.Exists(txtAppLink.Text))
                    dialog.FileName = txtAppLink.Text;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                    LoadFile(dialog.FileName);
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            AddApp();
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private async void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = e.Data == null ? null : e.Data.GetData(DataFormats.FileDrop, false) as string[];
            if (files == null || files.Length == 0 || _bulkImportActive)
                return;

            if (files.Length == 1)
            {
                LoadFile(files[0]);
                return;
            }

            HashSet<string> existingTitles = new HashSet<string>(
                _AppsStructure.Apps.Where(delegate(App app) { return app != null; })
                    .Select(GetAppTitle), StringComparer.OrdinalIgnoreCase);
            HashSet<string> existingPaths = new HashSet<string>(
                _AppsStructure.Apps.Where(delegate(App app) { return app != null; })
                    .Select(delegate(App app) { return PathComparisonKey(app.AppLink); })
                    .Where(delegate(string path) { return path.Length > 0; }), StringComparer.OrdinalIgnoreCase);

            string previousCountText = label3.Text;
            _bulkImportActive = true;
            label3.Text = "Importing " + files.Length.ToString("N0") + " items...";
            UseWaitCursor = true;
            panelApps.Enabled = false;
            panelAddApp.Enabled = false;

            BatchImportResult result;
            try
            {
                result = await ResolveDroppedApplicationsAsync(files, existingTitles, existingPaths);
            }
            catch (Exception ex)
            {
                result = new BatchImportResult { Error = ex };
            }
            finally
            {
                if (!IsDisposed)
                {
                    panelApps.Enabled = true;
                    panelAddApp.Enabled = true;
                    UseWaitCursor = false;
                    _bulkImportActive = false;
                }
            }

            if (IsDisposed || _allowExit)
                return;

            if (result.Error != null)
            {
                label3.Text = previousCountText;
                FluentMessageBox.Show(this, "Mint could not complete the import.\n\n" + result.Error.Message,
                    "Import failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int importedCount = 0;
            if (result.Apps.Count > 0)
            {
                _AppsStructure.Apps.AddRange(result.Apps);
                if (SaveAppsStructure(true))
                {
                    importedCount = result.Apps.Count;
                    DateTime checkedUtc = DateTime.UtcNow;
                    foreach (App app in result.Apps)
                    {
                        string identity = AppIconCache.GetPathIdentity(app.AppLink);
                        if (identity.Length > 0)
                            _availabilityCache[identity] = new AvailabilityEntry(true, checkedUtc, !IsShortcutPath(app.AppLink));
                    }

                    RefreshAppList(null);
                    BuildLauncherMenu();
                }
                else
                {
                    foreach (App app in result.Apps)
                        _AppsStructure.Apps.Remove(app);
                    RefreshAppList(GetSelectedApp());
                }
            }
            else
            {
                RefreshAppList(GetSelectedApp());
            }

            int skipped = result.MissingFiles + result.InvalidShortcuts + result.InvalidFiles + result.Duplicates;
            if (skipped > 0)
            {
                string message = string.Format(
                    "Imported {0:N0} application(s).\n\nSkipped: {1:N0} missing file(s), {2:N0} invalid shortcut(s), {3:N0} invalid file(s), and {4:N0} duplicate(s).",
                    importedCount, result.MissingFiles, result.InvalidShortcuts, result.InvalidFiles, result.Duplicates);
                FluentMessageBox.Show(this, message, "Import completed", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private sealed class BatchImportResult
        {
            internal readonly List<App> Apps = new List<App>();
            internal int MissingFiles;
            internal int InvalidShortcuts;
            internal int InvalidFiles;
            internal int Duplicates;
            internal Exception Error;
        }
    }
}
