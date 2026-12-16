using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Mint
{
    public partial class MainForm
    {
        private const int WmSettingChange = 0x001A;
        private const int WmSysCommand = 0x0112;
        private const int ScRestore = 0xF120;
        private const int SwRestore = 9;
        private const int SwShowMaximized = 3;
        private static readonly object WindowActivationLogSync = new object();

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int command);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool FlashWindow(IntPtr hWnd, bool invert);

        protected override void WndProc(ref Message message)
        {
            bool taskbarRestoreRequested = message.Msg == WmSysCommand &&
                (message.WParam.ToInt64() & 0xFFF0L) == ScRestore;

            base.WndProc(ref message);

            if (taskbarRestoreRequested && !IsDisposed && !Disposing)
            {
                LogWindowActivation("taskbar", "SC_RESTORE received");
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!IsDisposed && !Disposing)
                            RestoreAndActivateMainWindow("taskbar");
                    });
                }
                catch (InvalidOperationException) { }
            }

            if (message.Msg != WmSettingChange ||
                Options.CurrentOptions.AppearanceMode != AppearanceMode.System ||
                message.LParam == IntPtr.Zero)
                return;

            string section = Marshal.PtrToStringUni(message.LParam);
            if (!string.Equals(section, "ImmersiveColorSet", StringComparison.OrdinalIgnoreCase))
                return;

            Fluent.RefreshPalette();
            try
            {
                foreach (Form form in Application.OpenForms)
                {
                    MainForm mainForm = form as MainForm;
                    if (mainForm != null)
                        mainForm.ApplySettingsTheme();
                    else
                        Options.ApplyTheme(form);
                }
            }
            finally
            {
                Fluent.CompletePaletteChange();
            }
        }

        private void MainForm_ResizeBegin(object sender, EventArgs e)
        {
            Fluent.IsInteractiveResize = true;
        }

        private void MainForm_SizeChanged(object sender, EventArgs e)
        {
            if (WindowState != FormWindowState.Minimized)
                _restoreWindowMaximized = WindowState == FormWindowState.Maximized;
        }

        private void MainForm_ResizeEnd(object sender, EventArgs e)
        {
            Fluent.IsInteractiveResize = false;
            foreach (ModernButton button in Utilities.GetSelfAndChildrenRecursive(this).OfType<ModernButton>())
                button.RefreshPointerState();
        }

        private void ShowMainWindow()
        {
            RestoreAndActivateMainWindow("tray");
        }

        private void RestoreAndActivateMainWindow(string source)
        {
            if (IsDisposed || Disposing)
                return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke((MethodInvoker)delegate { RestoreAndActivateMainWindow(source); });
                }
                catch (InvalidOperationException) { }
                return;
            }

            bool restoreMaximized = _restoreWindowMaximized;
            LogWindowActivation(source, "restore requested");

            try
            {
                // A visible modal child is the real activation target while its owner is
                // disabled. Bring that dialog forward instead of silently activating a
                // disabled MainForm behind it.
                if (!Enabled)
                {
                    Form modalForm = Application.OpenForms.Cast<Form>().FirstOrDefault(delegate(Form form)
                    {
                        return !ReferenceEquals(form, this) && form.Modal && form.Visible;
                    });

                    if (modalForm != null)
                    {
                        modalForm.BringToFront();
                        modalForm.Activate();
                        SetForegroundWindow(modalForm.Handle);
                        LogWindowActivation(source, "main form disabled; activated modal " + modalForm.GetType().Name);
                        return;
                    }

                    // If no visible modal form owns the disabled state, recover it rather
                    // than leaving the launcher permanently inaccessible.
                    Enabled = true;
                    LogWindowActivation(source, "re-enabled main form; no visible modal dialog");
                }
                // Show the hidden form before changing WindowState. Changing WindowState
                // while hidden can leave a hidden/minimized native window on some WinForms
                // taskbar/NotifyIcon restore paths.
                if (!ShowInTaskbar)
                    ShowInTaskbar = true;

                if (!Visible)
                    Show();

                IntPtr windowHandle = Handle;
                if (WindowState == FormWindowState.Minimized || IsIconic(windowHandle))
                    ShowWindow(windowHandle, SwRestore);

                WindowState = restoreMaximized
                    ? FormWindowState.Maximized
                    : FormWindowState.Normal;
                ShowWindow(windowHandle, restoreMaximized ? SwShowMaximized : SwRestore);

                BringToFront();
                Activate();
                bool foreground = SetForegroundWindow(windowHandle);
                if (!foreground)
                    FlashWindow(windowHandle, true);

                LogWindowActivation(source, "restore applied; foreground=" + foreground);

                // NotifyIcon and taskbar activation can be delivered while Windows is
                // still completing the previous hide/minimize transition. Verify the
                // native state once the current message has finished processing.
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (IsDisposed || Disposing)
                            return;

                        try
                        {
                            if (!ShowInTaskbar)
                                ShowInTaskbar = true;
                            if (!Visible)
                                Show();

                            IntPtr currentHandle = Handle;
                            if (WindowState == FormWindowState.Minimized || IsIconic(currentHandle))
                                ShowWindow(currentHandle, SwRestore);

                            WindowState = restoreMaximized
                                ? FormWindowState.Maximized
                                : FormWindowState.Normal;
                            ShowWindow(currentHandle, restoreMaximized ? SwShowMaximized : SwRestore);
                            BringToFront();
                            Activate();
                            bool retryForeground = SetForegroundWindow(currentHandle);
                            if (!retryForeground)
                                FlashWindow(currentHandle, true);

                            LogWindowActivation(source, "deferred verification; foreground=" + retryForeground);
                        }
                        catch (Exception ex)
                        {
                            LogWindowActivation(source, "deferred restore failed: " + ex);
                        }
                    });
                }
                catch (InvalidOperationException) { }
            }
            catch (Exception ex)
            {
                LogWindowActivation(source, "restore failed: " + ex);
            }
        }

        private void LogWindowActivation(string source, string action)
        {
            try
            {
                IntPtr windowHandle = IsHandleCreated ? Handle : IntPtr.Zero;
                bool nativeVisible = windowHandle != IntPtr.Zero && IsWindowVisible(windowHandle);
                bool nativeMinimized = windowHandle != IntPtr.Zero && IsIconic(windowHandle);
                Form activeForm = Form.ActiveForm;
                string openForms = string.Join(";", Application.OpenForms.Cast<Form>().Select(delegate(Form form)
                {
                    return form.GetType().Name + "(visible=" + form.Visible + ",enabled=" +
                        form.Enabled + ",modal=" + form.Modal + ")";
                }));
                string line = string.Format(
                    "{0:O}	{1}	{2}	hwnd=0x{3:X}	visible={4}	nativeVisible={5}	state={6}	nativeMinimized={7}	enabled={8}	showInTaskbar={9}	active={10}	openForms={11}",
                    DateTime.UtcNow, source, action, windowHandle.ToInt64(), Visible, nativeVisible,
                    WindowState, nativeMinimized, Enabled, ShowInTaskbar,
                    activeForm == null ? "(none)" : activeForm.GetType().Name,
                    openForms);

                string logDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Mint", "Logs");
                lock (WindowActivationLogSync)
                {
                    Directory.CreateDirectory(logDirectory);
                    File.AppendAllText(Path.Combine(logDirectory, "WindowActivation.log"), line + Environment.NewLine);
                }
            }
            catch
            {
                // Diagnostics must never interfere with window activation.
            }
        }

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        private void ExitApplication()
        {
            _allowExit = true;
            CancelPendingUpdate();
            launcherIcon.Visible = false;
            Close();
        }

        private void CancelPendingUpdate()
        {
            CancellationTokenSource cancellation = _updateCancellation;
            if (cancellation == null || cancellation.IsCancellationRequested)
                return;

            try { cancellation.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            CheckForUpdateAsync(false);
        }

        private void launcherIcon_BalloonTipClicked(object sender, EventArgs e)
        {
            RestoreAndActivateMainWindow("update balloon");
            if (!string.IsNullOrWhiteSpace(_availableUpdateVersion))
                CheckForUpdateAsync(false);
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            using (AboutForm form = new AboutForm())
                form.ShowDialog(this);
        }

        private void btnGroups_Click(object sender, EventArgs e)
        {
            string selectedGroup = groupBox.SelectedItem as string;
            using (GroupsForm form = new GroupsForm(_AppsStructure))
                form.ShowDialog(this);

            PopulateGroupPicker(selectedGroup);
            PopulateAppGroupFilter();
            RefreshAppList(GetSelectedApp());
            BuildLauncherMenu();
        }

        private void btnOptions_Click(object sender, EventArgs e)
        {
            bool restartRequested;
            bool showRecentApps = Options.CurrentOptions.ShowRecentAppsInTray;
            bool showFavoriteApps = Options.CurrentOptions.ShowFavoriteAppsInTray;
            int recentAppsLimit = Options.CurrentOptions.RecentAppsLimit;
            using (SettingsForm form = new SettingsForm(this))
            {
                form.ShowDialog(this);
                restartRequested = form.RestartRequested;
            }

            if (!restartRequested &&
                (showRecentApps != Options.CurrentOptions.ShowRecentAppsInTray ||
                 showFavoriteApps != Options.CurrentOptions.ShowFavoriteAppsInTray ||
                 recentAppsLimit != Options.CurrentOptions.RecentAppsLimit))
                BuildLauncherMenu();

            if (!restartRequested)
                return;

            Program.RestartRequested = true;
            _allowExit = true;
            CancelPendingUpdate();
            launcherIcon.Visible = false;
            Close();
        }

        internal void ApplySettingsTheme()
        {
            Options.ApplyTheme(this);
            Fluent.StyleMenu(launcherMenu, true);
            Fluent.StyleMenu(helperMenu);
            listApps.Invalidate();
        }

        private void MainForm_Shown(object sender, EventArgs e)
        {
            FlushPendingIconUpdates();
            Fluent.SetPlaceholder(txtSearch, "Search by name, path or group");

            BeginInvoke((MethodInvoker)delegate
            {
                if (IsDisposed)
                    return;

                _startupUiReady = true;
                QueueVisibleAppIcons();
                BuildLauncherMenu();
                QueueShortcutAvailabilityScan();
            });

            if (_startedByWindows && Options.CurrentOptions.StartMinimized)
            {
                WindowState = FormWindowState.Minimized;
                Hide();
            }

            if (!_startupAppsLaunched)
            {
                _startupAppsLaunched = true;
                BeginInvoke((MethodInvoker)delegate { LaunchAppsOnMintStartup(); });
            }

            if (!_launchUpdateCheckStarted)
            {
                _launchUpdateCheckStarted = true;
                if (Options.CurrentOptions.CheckForUpdatesAutomatically)
                    BeginInvoke((MethodInvoker)delegate { CheckForUpdateAsync(true); });
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            bool userClosing = e.CloseReason == CloseReason.UserClosing;
            string placementError = SaveWindowPlacement();
            if (userClosing && !string.IsNullOrEmpty(placementError))
            {
                FluentMessageBox.Show(this,
                    "Mint could not save the window and Apps view preferences. Your existing settings were preserved.\n\n" + placementError,
                    "Window preferences could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (!_allowExit && userClosing && Options.CurrentOptions.CloseToTray)
            {
                CancelPendingUpdate();
                e.Cancel = true;
                if (WindowState != FormWindowState.Minimized)
                    _restoreWindowMaximized = WindowState == FormWindowState.Maximized;
                WindowState = FormWindowState.Minimized;
                Hide();
                ShowInTaskbar = false;
                LogWindowActivation("close-to-tray", "main window hidden");
                return;
            }

            CancelPendingUpdate();
            // Allow Windows shutdown and logoff to close the tray application.
            launcherIcon.Visible = false;
        }

        private void launcherIcon_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            LogWindowActivation("tray icon", "mouse double-click");
            if (launcherMenu != null && launcherMenu.Visible)
                launcherMenu.Close(ToolStripDropDownCloseReason.CloseCalled);

            RestoreAndActivateMainWindow("tray double-click");
        }

        private void launcherIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            LogWindowActivation("tray icon", "mouse click; clicks=" + e.Clicks);
            if (e.Clicks > 1)
                return;

            if (Options.CurrentOptions.OpenMenuOnSingleClick && launcherMenu != null)
                launcherMenu.Show(Cursor.Position);
            else
                RestoreAndActivateMainWindow("tray click");
        }

        private void InitializeBulkActionsMenu()
        {
            _bulkFavoriteSeparator = new ToolStripSeparator();
            _addSelectedFavoritesMenuItem = new ToolStripMenuItem("Star selected");
            _removeSelectedFavoritesMenuItem = new ToolStripMenuItem("Unstar selected");
            _addSelectedFavoritesMenuItem.Click += delegate { SetSelectedAppsFavorite(true); };
            _removeSelectedFavoritesMenuItem.Click += delegate { SetSelectedAppsFavorite(false); };

            int insertIndex = helperMenu.Items.IndexOf(locateFileToolStripMenuItem);
            if (insertIndex < 0)
                insertIndex = helperMenu.Items.Count - 1;
            helperMenu.Items.Insert(insertIndex, _bulkFavoriteSeparator);
            helperMenu.Items.Insert(insertIndex + 1, _addSelectedFavoritesMenuItem);
            helperMenu.Items.Insert(insertIndex + 2, _removeSelectedFavoritesMenuItem);
        }

        private void helperMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            List<App> selected = GetSelectedApps();
            if (selected.Count == 0)
            {
                e.Cancel = true;
                return;
            }

            bool multiple = selected.Count > 1;
            App app = selected[0];
            launchToolStripMenuItem.Visible = !multiple;
            launchAsAdministratorToolStripMenuItem.Visible = !multiple;
            editToolStripMenuItem.Visible = !multiple;
            favoriteAppToolStripMenuItem.Visible = !multiple;
            locateFileToolStripMenuItem.Visible = !multiple;
            _bulkFavoriteSeparator.Visible = multiple;
            toolStripSeparator1.Visible = !multiple;
            _addSelectedFavoritesMenuItem.Visible = multiple;
            _removeSelectedFavoritesMenuItem.Visible = multiple;

            launchToolStripMenuItem.Enabled = !multiple && btnLaunch.Enabled;
            launchAsAdministratorToolStripMenuItem.Enabled = !multiple && btnLaunch.Enabled;
            editToolStripMenuItem.Enabled = !multiple;
            moveToGroupToolStripMenuItem.Enabled = true;
            moveToGroupToolStripMenuItem.Text = multiple ? "Move selected to group (" + selected.Count.ToString("N0") + ")" : "Group";
            favoriteAppToolStripMenuItem.Enabled = !multiple;
            favoriteAppToolStripMenuItem.Text = app.IsFavorite ? "Unstar" : "Star";
            locateFileToolStripMenuItem.Enabled = !multiple && File.Exists(app.AppLink);
            deleteToolStripMenuItem.Enabled = true;
            deleteToolStripMenuItem.Text = multiple ? "Remove selected (" + selected.Count.ToString("N0") + ")" : "Remove";

            bool hasNonFavorites = false;
            bool hasFavorites = false;
            foreach (App selectedApp in selected)
            {
                hasNonFavorites |= !selectedApp.IsFavorite;
                hasFavorites |= selectedApp.IsFavorite;
                if (hasNonFavorites && hasFavorites)
                    break;
            }
            _addSelectedFavoritesMenuItem.Enabled = hasNonFavorites;
            _removeSelectedFavoritesMenuItem.Enabled = hasFavorites;
            RebuildMoveToGroupMenu(selected);
        }

        private void launchAsAdministratorToolStripMenuItem_Click(object sender, EventArgs e)
        {
            LaunchApp(GetSelectedApp(), true);
        }

        private void favoriteAppToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ToggleSelectedAppFavorite();
        }

        private void RebuildMoveToGroupMenu(List<App> apps)
        {
            ToolStripItem[] oldItems = moveToGroupToolStripMenuItem.DropDownItems
                .Cast<ToolStripItem>().ToArray();
            moveToGroupToolStripMenuItem.DropDownItems.Clear();
            foreach (ToolStripItem oldItem in oldItems)
                oldItem.Dispose();

            List<string> selectedGroups = apps.Select(app => GroupPath.Normalize(app.AppGroup)).ToList();
            var groups = (_AppsStructure.Groups ?? new System.Collections.Generic.List<string>())
                .Select(GroupPath.Normalize)
                .Concat(selectedGroups)
                .Where(group => group.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string commonGroup = selectedGroups.Count == 0 ? string.Empty : selectedGroups[0];
            bool allSelectedShareGroup = selectedGroups.All(value =>
                string.Equals(value, commonGroup, StringComparison.OrdinalIgnoreCase));
            bool noGroupIsCurrent = allSelectedShareGroup && commonGroup.Length == 0;
            moveToGroupToolStripMenuItem.DropDownItems.Add(CreateMoveToGroupItem(
                "No group", string.Empty, noGroupIsCurrent));

            if (groups.Count > 0)
            {
                moveToGroupToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
                foreach (string group in groups)
                {
                    bool isCurrent = allSelectedShareGroup &&
                        string.Equals(commonGroup, group, StringComparison.OrdinalIgnoreCase);
                    moveToGroupToolStripMenuItem.DropDownItems.Add(CreateMoveToGroupItem(group, group, isCurrent));
                }
            }

            Fluent.StyleMenu(moveToGroupToolStripMenuItem.DropDown);
            ToolStripDropDownMenu groupMenu = moveToGroupToolStripMenuItem.DropDown as ToolStripDropDownMenu;
            if (groupMenu != null)
                groupMenu.ShowCheckMargin = false;
            Fluent.StyleMenuItems(moveToGroupToolStripMenuItem.DropDown);
        }

        private ToolStripMenuItem CreateMoveToGroupItem(string text, string groupPath, bool isCurrent)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text)
            {
                Tag = groupPath,
                CheckOnClick = false
            };
            if (isCurrent)
                Fluent.SetMenuGlyph(item, Fluent.Glyphs.Checkmark);
            item.Click += moveToGroupItem_Click;
            return item;
        }

        private void moveToGroupItem_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;
            if (item != null)
                MoveSelectedAppsToGroup(item.Tag as string);
        }

        private void MoveSelectedAppsToGroup(string requestedGroup)
        {
            List<App> selected = GetSelectedApps();
            if (selected.Count == 0)
                return;

            string group = string.IsNullOrWhiteSpace(requestedGroup)
                ? string.Empty
                : GroupPath.Normalize(requestedGroup);
            if (!string.IsNullOrWhiteSpace(requestedGroup) && group.Length == 0)
                return;

            Dictionary<App, string> previous = selected.ToDictionary(app => app, app => app.AppGroup);
            if (selected.All(app => string.Equals(GroupPath.Normalize(app.AppGroup), group, StringComparison.OrdinalIgnoreCase)))
                return;

            foreach (App app in selected)
                app.AppGroup = group;
            if (!SaveAppsStructure())
            {
                foreach (KeyValuePair<App, string> item in previous)
                    item.Key.AppGroup = item.Value;
                return;
            }

            PopulateAppGroupFilter();
            RefreshAppList(selected[0]);
            BuildLauncherMenu();
        }

        private void deleteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DeleteSelectedApps();
        }

        private void editToolStripMenuItem_Click(object sender, EventArgs e)
        {
            EditSelectedApp();
        }

        private void locateFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            App app = GetSelectedApp();
            if (app == null || !File.Exists(app.AppLink))
                return;

            try
            {
                Process process = Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + app.AppLink + "\"")
                {
                    UseShellExecute = true
                });
                if (process != null)
                    process.Dispose();
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, "Mint could not open the file location.\n\n" + ex.Message,
                    "Unable to locate file", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
