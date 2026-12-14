using IWshRuntimeLibrary;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using File = System.IO.File;

namespace Mint
{
    public partial class MainForm : Form
    {
        private static readonly HttpClient UpdateClient = CreateUpdateClient();
        private const string LatestVersionUrl = "https://raw.githubusercontent.com/hellzerg/mint/master/version.txt";
        internal AppsStructure _AppsStructure;

        private CancellationTokenSource _updateCancellation;
        private bool _allowExit;
        private bool _updateChecking;
        private bool _startupAppsLaunched;
        private bool _launchUpdateCheckStarted;
        private string _availableUpdateVersion;
        private Icon _applicationIcon;
        private readonly bool _startedByWindows;
        private readonly Dictionary<string, List<ToolStripMenuItem>> _launcherMenuItemsByPath =
            new Dictionary<string, List<ToolStripMenuItem>>(StringComparer.OrdinalIgnoreCase);
        private readonly object _pendingIconUpdatesSync = new object();
        private readonly HashSet<string> _pendingIconUpdates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _iconUpdateDrainPosted;
        private readonly Dictionary<string, AvailabilityEntry> _availabilityCache =
            new Dictionary<string, AvailabilityEntry>(StringComparer.OrdinalIgnoreCase);
        private int _dragSourceIndex = -1;
        private Point _dragStartPoint;
        private ToolStripMenuItem _exitItem;
        private readonly System.Windows.Forms.Timer _launcherBuildTimer;
        private readonly System.Windows.Forms.Timer _searchRefreshTimer;
        private Dictionary<App, AppListEntry> _appListEntryCache = new Dictionary<App, AppListEntry>();
        private readonly List<ToolStripMenuItem> _launcherBuildGroupMenus = new List<ToolStripMenuItem>();
        private Dictionary<string, ToolStripMenuItem> _launcherBuildGroupItems;
        private List<App> _launcherBuildApps;
        private int _launcherBuildIndex;
        private bool _launcherMenuBuilding;
        private bool _bulkImportActive;

        public MainForm() : this(false)
        {
        }

        internal MainForm(bool startedByWindows)
        {
            _startedByWindows = startedByWindows;
            InitializeComponent();
            ResizeBegin += MainForm_ResizeBegin;
            ResizeEnd += MainForm_ResizeEnd;
            _launcherBuildTimer = new System.Windows.Forms.Timer { Interval = 1 };
            _launcherBuildTimer.Tick += LauncherBuildTimer_Tick;
            _searchRefreshTimer = new System.Windows.Forms.Timer { Interval = 110 };
            _searchRefreshTimer.Tick += delegate
            {
                _searchRefreshTimer.Stop();
                RefreshAppList(null);
            };
            launcherMenu.Opening += launcherMenu_Opening;
            launcherIcon.BalloonTipClicked += launcherIcon_BalloonTipClicked;
            AppIconCache.IconUpdated += AppIconCache_IconUpdated;
            Disposed += delegate
            {
                Fluent.IsInteractiveResize = false;
                AppIconCache.IconUpdated -= AppIconCache_IconUpdated;
                CancelPendingUpdate();
                _launcherBuildTimer.Stop();
                _launcherBuildTimer.Dispose();
                _searchRefreshTimer.Stop();
                _searchRefreshTimer.Dispose();
                _launcherMenuBuilding = false;
                launcherIcon.BalloonTipClicked -= launcherIcon_BalloonTipClicked;

                Image logo = pictureBox1.Image;
                pictureBox1.Image = null;
                if (logo != null)
                    logo.Dispose();

                Icon applicationIcon = _applicationIcon;
                _applicationIcon = null;
                if (applicationIcon != null)
                    applicationIcon.Dispose();
            };
            Options.ApplyTheme(this);

            _applicationIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (_applicationIcon == null)
                _applicationIcon = (Icon)SystemIcons.Application.Clone();
            Icon = _applicationIcon;
            launcherIcon.Icon = _applicationIcon;
            pictureBox1.Image = MintBranding.CreateLogoBitmap();
            launcherIcon.Visible = true;
            Fluent.StyleMenu(launcherMenu, true);
            Fluent.StyleMenu(helperMenu);
            Fluent.StyleToolTip(toolTip1);
            toolTip1.SetToolTip(pictureBox1, "About Mint");
            toolTip1.SetToolTip(btnUpdate, "Check for a newer Mint release");
            toolTip1.SetToolTip(btnOptions, "Open Mint options");
            toolTip1.SetToolTip(btnGroups, "Manage application groups");
            toolTip1.SetToolTip(btnSort, "Sort applications alphabetically");

            LoadAppsStructure();
            PopulateGroupPicker();
            RefreshAppList(null);
            BuildLauncherMenu();
            if (_startedByWindows && Options.CurrentOptions.StartMinimized)
            {
                ShowInTaskbar = false;
                WindowState = FormWindowState.Minimized;
            }
            lblversion.Text = "Version " + Program.GetCurrentVersionToString();
            UpdateActionButtons();
        }

        private static HttpClient CreateUpdateClient()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            return new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        }

        private void MainForm_ResizeBegin(object sender, EventArgs e)
        {
            Fluent.IsInteractiveResize = true;
        }

        private void MainForm_ResizeEnd(object sender, EventArgs e)
        {
            Fluent.IsInteractiveResize = false;
            foreach (ModernButton button in Utilities.GetSelfAndChildrenRecursive(this).OfType<ModernButton>())
                button.RefreshPointerState();
        }

        private void LoadAppsStructure()
        {
            string warning;
            _AppsStructure = AppDataStore.LoadAppsStructure(out warning);

            if (!string.IsNullOrEmpty(warning))
                FluentMessageBox.Show(this, warning, "Mint configuration", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private bool SaveAppsStructure()
        {
            try
            {
                AppDataStore.SaveAppsStructure(_AppsStructure);
                return true;
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, "Mint could not save the application list. No changes were written to disk.\n\n" + ex.Message,
                    "Unable to save", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }


        private void PopulateGroupPicker(string selectedGroup = null)
        {
            groupBox.BeginUpdate();
            try
            {
                groupBox.Items.Clear();
                HashSet<string> addedGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (_AppsStructure.Groups != null)
                {
                    foreach (string group in _AppsStructure.Groups)
                    {
                        string groupName = GroupPath.Normalize(group);
                        if (groupName.Length > 0 && addedGroups.Add(groupName))
                        {
                            int index = groupBox.Items.Add(groupName);
                            if (string.Equals(groupName, GroupPath.Normalize(selectedGroup), StringComparison.OrdinalIgnoreCase))
                                groupBox.SelectedIndex = index;
                        }
                    }
                }
                if (groupBox.SelectedIndex < 0)
                    groupBox.SelectedIndex = -1;
            }
            finally
            {
                groupBox.EndUpdate();
            }
        }

        private void RefreshAppList(App selectedApp)
        {
            _searchRefreshTimer.Stop();

            string filter = txtSearch.Text.Trim();
            int visibleCount = 0;
            int totalCount = 0;
            int selectedIndex = -1;
            List<App> apps = _AppsStructure.Apps;
            Dictionary<App, AppListEntry> nextCache = apps == null
                ? new Dictionary<App, AppListEntry>()
                : new Dictionary<App, AppListEntry>(apps.Count);

            listApps.BeginUpdate();
            try
            {
                listApps.Items.Clear();
                if (apps != null)
                {
                    foreach (App app in apps)
                    {
                        if (app == null)
                            continue;

                        totalCount++;
                        AppListEntry entry;
                        if (!_appListEntryCache.TryGetValue(app, out entry) || !entry.Matches(app))
                        {
                            string title = GetAppTitle(app);
                            string path = app.AppLink ?? string.Empty;
                            string group = GroupPath.Normalize(app.AppGroup);
                            string identity = AppIconCache.GetPathIdentity(path);
                            string iconCacheKey = AppIconCache.GetCacheKeyForIdentity(identity);
                            entry = new AppListEntry(app, title, path, group, identity, iconCacheKey,
                                IsApplicationAvailable(path, identity));
                        }
                        else
                        {
                            entry.SetAvailable(IsApplicationAvailable(entry.Subtitle, entry.PathIdentity));
                        }

                        if (!nextCache.ContainsKey(app))
                            nextCache.Add(app, entry);

                        if (filter.Length > 0 && !entry.MatchesFilter(filter))
                            continue;

                        if (entry.IsAvailable && entry.IconCacheKey.Length > 0)
                            AppIconCache.QueueRefreshByIdentity(entry.PathIdentity, entry.IconCacheKey);

                        int index = listApps.Items.Add(entry);
                        visibleCount++;
                        if (ReferenceEquals(app, selectedApp))
                            selectedIndex = index;
                    }
                }

                if (selectedIndex >= 0)
                    listApps.SelectedIndex = selectedIndex;
            }
            finally
            {
                listApps.EndUpdate();
                listApps.PrepareGroupBadgeMetrics();
                _appListEntryCache = nextCache;
            }

            label3.Text = string.Format("Applications ({0}{1})", visibleCount,
                filter.Length == 0 ? string.Empty : " / " + totalCount);

            bool empty = visibleCount == 0;
            lblNoApps.HintText = filter.Length == 0 ? "No applications yet" : "No matching applications";
            lblNoApps.Text = lblNoApps.HintText;
            lblNoApps.Subtitle = filter.Length == 0
                ? "Add an application or drop an executable or shortcut here."
                : "Try a different search term.";
            lblNoApps.Visible = empty;
            UpdateActionButtons();
        }

        private bool IsApplicationAvailable(string path)
        {
            return IsApplicationAvailable(path, AppIconCache.GetPathIdentity(path));
        }

        private bool IsApplicationAvailable(string path, string identity)
        {
            if (identity.Length == 0)
                return false;

            DateTime now = DateTime.UtcNow;
            AvailabilityEntry cached;
            if (_availabilityCache.TryGetValue(identity, out cached) &&
                now - cached.CheckedUtc < TimeSpan.FromSeconds(5))
                return cached.Exists;

            bool exists = File.Exists(path);
            if (_availabilityCache.Count > 8192)
                _availabilityCache.Clear();
            _availabilityCache[identity] = new AvailabilityEntry(exists, now);
            return exists;
        }

        private static bool ContainsText(string value, string search)
        {
            return !string.IsNullOrEmpty(value) && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string GetAppTitle(App app)
        {
            if (app == null)
                return "Untitled application";

            if (!string.IsNullOrWhiteSpace(app.AppTitle))
                return app.AppTitle.Trim();

            try
            {
                string fileName = string.IsNullOrWhiteSpace(app.AppLink) ? null : Path.GetFileNameWithoutExtension(app.AppLink);
                return string.IsNullOrWhiteSpace(fileName) ? "Untitled application" : fileName;
            }
            catch
            {
                return "Untitled application";
            }
        }

        private App GetSelectedApp()
        {
            AppListEntry entry = listApps.SelectedItem as AppListEntry;
            return entry == null ? null : entry.App;
        }

        private void UpdateActionButtons()
        {
            AppListEntry selectedEntry = listApps.SelectedItem as AppListEntry;
            bool selected = selectedEntry != null && selectedEntry.App != null;
            btnEdit.Enabled = selected;
            btnDelete.Enabled = selected;
            btnLaunch.Enabled = selected && selectedEntry.IsAvailable;
        }

        private void BuildLauncherMenu()
        {
            AbortLauncherMenuBuild();
            if (launcherMenu.Visible)
                launcherMenu.Close(ToolStripDropDownCloseReason.CloseCalled);

            Dictionary<string, ToolStripMenuItem> groupItems =
                new Dictionary<string, ToolStripMenuItem>(StringComparer.OrdinalIgnoreCase);
            _launcherBuildGroupItems = groupItems;
            _launcherBuildApps = _AppsStructure.Apps == null
                ? new List<App>()
                : _AppsStructure.Apps.Where(delegate(App app) { return app != null; }).ToList();
            _launcherBuildIndex = 0;

            _launcherMenuBuilding = true;
            launcherMenu.SuspendLayout();
            try
            {
                ClearLauncherMenuItems();

                ToolStripMenuItem openItem = new ToolStripMenuItem("Open Mint");
                Fluent.SetMenuGlyph(openItem, Fluent.Glyphs.Home, 16);
                openItem.Click += delegate { ShowMainWindow(); };
                launcherMenu.Items.Add(openItem);
                launcherMenu.Items.Add(new ToolStripSeparator());

                HashSet<string> requiredGroupPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (App app in _launcherBuildApps)
                {
                    string appPath = GroupPath.Normalize(app.AppGroup);
                    if (appPath.Length == 0) continue;

                    string currentPath = string.Empty;
                    foreach (string segment in appPath.Split('/'))
                    {
                        currentPath = currentPath.Length == 0 ? segment : currentPath + "/" + segment;
                        requiredGroupPaths.Add(currentPath);
                    }
                }

                // Preserve the order configured in Manage Groups while creating required parent levels.
                if (_AppsStructure.Groups != null)
                {
                    foreach (string group in _AppsStructure.Groups)
                    {
                        string groupPath = GroupPath.Normalize(group);
                        if (groupPath.Length == 0 || !requiredGroupPaths.Contains(groupPath))
                            continue;

                        GetOrCreateGroupMenu(groupPath, groupItems);
                    }
                }

                // Create any referenced groups missing from the explicit group list before adding apps.
                foreach (App app in _launcherBuildApps)
                {
                    string groupPath = GroupPath.Normalize(app.AppGroup);
                    if (groupPath.Length > 0)
                        GetOrCreateGroupMenu(groupPath, groupItems);
                }

                if (_launcherBuildApps.Count == 0)
                    launcherMenu.Items.Add(new ToolStripMenuItem("No applications configured") { Enabled = false });

                if (_launcherBuildApps.Count == 0)
                    CompleteLauncherMenuBuild();
                else
                    _launcherBuildTimer.Start();
            }
            catch
            {
                AbortLauncherMenuBuild();
                throw;
            }
        }

        private void LauncherBuildTimer_Tick(object sender, EventArgs e)
        {
            if (!_launcherMenuBuilding || _launcherBuildApps == null)
            {
                _launcherBuildTimer.Stop();
                return;
            }

            Stopwatch elapsed = Stopwatch.StartNew();
            int processed = 0;
            const int maximumItemsPerTick = 64;
            const int maximumMillisecondsPerTick = 8;

            try
            {
                while (_launcherBuildIndex < _launcherBuildApps.Count &&
                    processed < maximumItemsPerTick && (processed == 0 || elapsed.ElapsedMilliseconds < maximumMillisecondsPerTick))
                {
                    App app = _launcherBuildApps[_launcherBuildIndex++];
                    ToolStripMenuItem appItem = CreateLauncherItem(app);
                    string groupPath = GroupPath.Normalize(app.AppGroup);
                    ToolStripMenuItem groupItem = groupPath.Length == 0
                        ? null
                        : GetOrCreateGroupMenu(groupPath, _launcherBuildGroupItems);

                    if (groupItem != null)
                        groupItem.DropDownItems.Add(appItem);
                    else
                        launcherMenu.Items.Add(appItem);

                    processed++;
                }

                if (_launcherBuildIndex >= _launcherBuildApps.Count)
                    CompleteLauncherMenuBuild();
            }
            catch
            {
                AbortLauncherMenuBuild();
                launcherMenu.Items.Add(new ToolStripMenuItem("Some launcher entries could not be displayed") { Enabled = false });
                Fluent.StyleMenuItems(launcherMenu, true);
            }
        }

        private void CompleteLauncherMenuBuild()
        {
            _launcherBuildTimer.Stop();

            launcherMenu.Items.Add(new ToolStripSeparator());
            _exitItem = new ToolStripMenuItem("Exit Mint");
            Fluent.SetMenuGlyph(_exitItem, Fluent.Glyphs.Cancel, 20);
            _exitItem.Click += delegate { ExitApplication(); };
            launcherMenu.Items.Add(_exitItem);

            // Lay out child menus before the root so parent preferred widths include their children.
            for (int i = _launcherBuildGroupMenus.Count - 1; i >= 0; i--)
                _launcherBuildGroupMenus[i].DropDown.ResumeLayout(true);

            launcherMenu.ResumeLayout(true);
            Fluent.StyleMenuItems(launcherMenu, true);
            _launcherMenuBuilding = false;

            _launcherBuildApps = null;
            _launcherBuildGroupItems = null;
            _launcherBuildGroupMenus.Clear();
        }

        private void AbortLauncherMenuBuild()
        {
            _launcherBuildTimer.Stop();
            if (_launcherMenuBuilding)
            {
                for (int i = _launcherBuildGroupMenus.Count - 1; i >= 0; i--)
                {
                    try { _launcherBuildGroupMenus[i].DropDown.ResumeLayout(true); }
                    catch { }
                }
                try { launcherMenu.ResumeLayout(true); }
                catch { }
            }

            _launcherMenuBuilding = false;
            _launcherBuildApps = null;
            _launcherBuildGroupItems = null;
            _launcherBuildIndex = 0;
            _launcherBuildGroupMenus.Clear();
        }

        private void launcherMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_launcherMenuBuilding)
                e.Cancel = true;
        }

        private ToolStripMenuItem GetOrCreateGroupMenu(string groupPath, Dictionary<string, ToolStripMenuItem> groupItems)
        {
            string normalizedPath = GroupPath.Normalize(groupPath);
            if (normalizedPath.Length == 0)
                return null;

            string[] segments = normalizedPath.Split('/');
            string currentPath = string.Empty;
            ToolStripMenuItem parent = null;

            foreach (string segment in segments)
            {
                currentPath = currentPath.Length == 0 ? segment : currentPath + "/" + segment;
                ToolStripMenuItem current;
                if (!groupItems.TryGetValue(currentPath, out current))
                {
                    current = new ToolStripMenuItem(segment);
                    current.DropDown.SuspendLayout();
                    _launcherBuildGroupMenus.Add(current);
                    Fluent.SetMenuGlyph(current, Fluent.Glyphs.Tag);
                    groupItems.Add(currentPath, current);

                    if (parent == null)
                        launcherMenu.Items.Add(current);
                    else
                        parent.DropDownItems.Add(current);
                }

                parent = current;
            }

            return parent;
        }

        private void ClearLauncherMenuItems()
        {
            _launcherMenuItemsByPath.Clear();
            for (int i = launcherMenu.Items.Count - 1; i >= 0; i--)
            {
                ToolStripItem item = launcherMenu.Items[i];
                launcherMenu.Items.RemoveAt(i);
                DisposeMenuItemImages(item);
                item.Dispose();
            }
            _exitItem = null;
        }

        private static void DisposeMenuItemImages(ToolStripItem item)
        {
            ToolStripMenuItem menuItem = item as ToolStripMenuItem;
            if (menuItem != null)
            {
                for (int i = 0; i < menuItem.DropDownItems.Count; i++)
                    DisposeMenuItemImages(menuItem.DropDownItems[i]);
            }

            Image image = item.Image;
            if (image != null)
            {
                item.Image = null;
                image.Dispose();
            }
        }

        private ToolStripMenuItem CreateLauncherItem(App app)
        {
            string pathIdentity = AppIconCache.GetPathIdentity(app.AppLink);
            bool available = IsApplicationAvailable(app.AppLink, pathIdentity);
            Image image = null;

            if (available && pathIdentity.Length > 0)
            {
                // Cached images are loaded from Mint's icon cache. Shell extraction is queued once
                // per executable and is never performed on the UI thread.
                image = AppIconCache.GetCachedIconByIdentity(pathIdentity);
                AppIconCache.QueueRefreshByIdentity(pathIdentity);
            }

            ToolStripMenuItem item = new ToolStripMenuItem(GetAppTitle(app), image);
            item.ImageScaling = ToolStripItemImageScaling.SizeToFit;
            item.Tag = app;
            item.Enabled = available;
            // Do not expose local executable paths when hovering launcher menu items.
            item.ToolTipText = string.Empty;
            item.Click += launcherApp_Click;

            if (pathIdentity.Length > 0)
            {
                List<ToolStripMenuItem> pathItems;
                if (!_launcherMenuItemsByPath.TryGetValue(pathIdentity, out pathItems))
                {
                    pathItems = new List<ToolStripMenuItem>();
                    _launcherMenuItemsByPath.Add(pathIdentity, pathItems);
                }
                pathItems.Add(item);
            }

            return item;
        }

        private void AppIconCache_IconUpdated(string executablePath)
        {
            string identity = AppIconCache.GetPathIdentity(executablePath);
            if (identity.Length == 0 || _allowExit || IsDisposed)
                return;

            bool postDrain = false;
            lock (_pendingIconUpdatesSync)
            {
                _pendingIconUpdates.Add(identity);
                if (IsHandleCreated && !_iconUpdateDrainPosted)
                {
                    _iconUpdateDrainPosted = true;
                    postDrain = true;
                }
            }

            if (postDrain)
                PostIconUpdateDrain();
        }

        private void FlushPendingIconUpdates()
        {
            bool postDrain = false;
            lock (_pendingIconUpdatesSync)
            {
                if (_pendingIconUpdates.Count > 0 && IsHandleCreated && !_iconUpdateDrainPosted)
                {
                    _iconUpdateDrainPosted = true;
                    postDrain = true;
                }
            }

            if (postDrain)
                PostIconUpdateDrain();
        }

        private void PostIconUpdateDrain()
        {
            try
            {
                BeginInvoke((MethodInvoker)DrainPendingIconUpdates);
            }
            catch (ObjectDisposedException)
            {
                lock (_pendingIconUpdatesSync) _iconUpdateDrainPosted = false;
            }
            catch (InvalidOperationException)
            {
                lock (_pendingIconUpdatesSync) _iconUpdateDrainPosted = false;
            }
        }

        private void DrainPendingIconUpdates()
        {
            const int batchSize = 64;
            List<string> batch = new List<string>(batchSize);
            bool hasMore;

            lock (_pendingIconUpdatesSync)
            {
                foreach (string identity in _pendingIconUpdates)
                {
                    batch.Add(identity);
                    if (batch.Count >= batchSize)
                        break;
                }

                foreach (string identity in batch)
                    _pendingIconUpdates.Remove(identity);

                hasMore = _pendingIconUpdates.Count > 0;
                if (!hasMore)
                    _iconUpdateDrainPosted = false;
            }

            try { UpdateLauncherItemIcons(batch); }
            catch
            {
                // Icon rendering is best-effort; a corrupt image must not take down the launcher.
            }

            if (!listApps.IsDisposed)
                listApps.Invalidate();

            if (hasMore)
                PostIconUpdateDrain();
        }

        private void UpdateLauncherItemIcons(IList<string> pathIdentities)
        {
            if (_allowExit || IsDisposed || pathIdentities == null || pathIdentities.Count == 0)
                return;

            List<IconMenuUpdate> updates = new List<IconMenuUpdate>();
            HashSet<ToolStrip> owners = new HashSet<ToolStrip>();
            try
            {
                foreach (string pathIdentity in pathIdentities)
                {
                    List<ToolStripMenuItem> items;
                    if (!_launcherMenuItemsByPath.TryGetValue(pathIdentity, out items) || items.Count == 0)
                        continue;

                    App firstApp = items[0].Tag as App;
                    if (firstApp == null)
                        continue;

                    using (Bitmap cached = AppIconCache.GetCachedIconByIdentity(pathIdentity))
                    {
                        if (cached == null)
                            continue;

                        foreach (ToolStripMenuItem item in items)
                        {
                            ToolStrip owner = item.Owner;
                            if (owner == null)
                                continue;

                            owners.Add(owner);
                            updates.Add(new IconMenuUpdate(item, new Bitmap(cached)));
                        }
                    }
                }

                List<ToolStrip> suspendedOwners = new List<ToolStrip>(owners.Count);
                foreach (ToolStrip owner in owners)
                {
                    try
                    {
                        if (owner.IsDisposed) continue;
                        owner.SuspendLayout();
                        suspendedOwners.Add(owner);
                    }
                    catch (ObjectDisposedException) { }
                }

                try
                {
                    foreach (IconMenuUpdate update in updates)
                    {
                        if (update.Item.Owner == null)
                            continue;

                        Image previous = update.Item.Image;
                        update.Item.Image = update.Image;
                        update.Image = null;
                        if (previous != null)
                            previous.Dispose();
                    }
                }
                finally
                {
                    foreach (ToolStrip owner in suspendedOwners)
                    {
                        try { if (!owner.IsDisposed) owner.ResumeLayout(true); }
                        catch (ObjectDisposedException) { }
                    }
                }
            }
            finally
            {
                foreach (IconMenuUpdate update in updates)
                {
                    if (update.Image != null)
                        update.Image.Dispose();
                }
            }
        }

        private void launcherApp_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;
            if (item != null)
            {
                bool requestElevation = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
                LaunchApp(item.Tag as App, requestElevation);
            }
        }

        private async Task CheckForUpdateAsync(bool automatic)
        {
            if (_updateChecking || _allowExit || IsDisposed)
                return;

            _updateChecking = true;
            CancellationTokenSource cancellation = new CancellationTokenSource();
            _updateCancellation = cancellation;
            CancellationToken cancellationToken = cancellation.Token;
            btnUpdate.Enabled = false;
            btnUpdate.Text = "Checking…";

            try
            {
                string latestVersionText = !automatic ? _availableUpdateVersion : null;
                if (string.IsNullOrWhiteSpace(latestVersionText))
                {
                    using (HttpResponseMessage response = await UpdateClient.GetAsync(
                        LatestVersionUrl, HttpCompletionOption.ResponseContentRead, cancellationToken))
                    {
                        response.EnsureSuccessStatusCode();
                        latestVersionText = (await response.Content.ReadAsStringAsync()).Trim();
                    }
                }
                cancellationToken.ThrowIfCancellationRequested();

                Version latestVersion;
                if (!Version.TryParse(latestVersionText, out latestVersion))
                {
                    _availableUpdateVersion = null;
                    if (!automatic)
                        FluentMessageBox.Show(this, "The update service returned an invalid version number.", "Update check failed",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int comparison = latestVersion.CompareTo(Program.CurrentVersion);
                if (comparison <= 0)
                {
                    _availableUpdateVersion = null;
                    if (!automatic)
                    {
                        string message = comparison == 0
                            ? "You already have the latest version."
                            : "You are using a version newer than the latest published release.";
                        FluentMessageBox.Show(this, message, "No update available",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return;
                }

                _availableUpdateVersion = latestVersionText;
                if (automatic && (!Visible || WindowState == FormWindowState.Minimized))
                {
                    launcherIcon.BalloonTipTitle = "Mint update available";
                    launcherIcon.BalloonTipText = string.Format("Version {0} is available. Click here to review the update.", latestVersionText);
                    launcherIcon.ShowBalloonTip(5000);
                    return;
                }

                string messageText = string.Format(
                    "A new version is available.\n\nLatest version: {0}\nCurrent version: {1}\n\nDownload and install it now?",
                    latestVersionText, Program.GetCurrentVersionToString());
                if (FluentMessageBox.Show(this, messageText, "Update available", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                cancellationToken.ThrowIfCancellationRequested();
                await InstallUpdateAsync(latestVersionText, cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                if (!automatic && !cancellationToken.IsCancellationRequested && !IsDisposed)
                    FluentMessageBox.Show(this, "Mint could not contact the update service.\n\n" + ex.Message, "Update check failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (OperationCanceledException)
            {
                if (!automatic && !cancellationToken.IsCancellationRequested && !IsDisposed)
                    FluentMessageBox.Show(this, "The update request timed out. Check your connection and try again.", "Update check failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                // A background startup check should stay silent on service/metadata failures.
                // Once an update version is known, installation failures remain actionable.
                if ((!automatic || !string.IsNullOrEmpty(_availableUpdateVersion)) &&
                    !cancellationToken.IsCancellationRequested && !IsDisposed)
                    FluentMessageBox.Show(this, "The update could not be installed. Your current version has been kept.\n\n" + ex.Message,
                        "Update failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _updateChecking = false;
                if (ReferenceEquals(_updateCancellation, cancellation))
                    _updateCancellation = null;
                cancellation.Dispose();
                if (!_allowExit && !IsDisposed && IsHandleCreated)
                {
                    btnUpdate.Enabled = true;
                    btnUpdate.Text = string.IsNullOrEmpty(_availableUpdateVersion) ? "Check for updates" : "Update available";
                }
            }
        }

        private async Task InstallUpdateAsync(string version, CancellationToken cancellationToken)
        {
            string executablePath = Application.ExecutablePath;
            string directory = Path.GetDirectoryName(executablePath);
            string temporaryPath = Path.Combine(directory, "Mint-update.tmp");
            string backupPath = executablePath + ".old";

            try
            {
                Exception lastDownloadError = null;
                bool downloaded = false;
                foreach (string downloadUrl in UpdateDownloadLinks(version))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        if (File.Exists(temporaryPath))
                            File.Delete(temporaryPath);

                        using (HttpResponseMessage response = await UpdateClient.GetAsync(
                            downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
                        {
                            if (response.StatusCode == HttpStatusCode.NotFound)
                            {
                                lastDownloadError = new FileNotFoundException("Release asset was not found: " + downloadUrl);
                                continue;
                            }

                            response.EnsureSuccessStatusCode();
                            using (Stream source = await response.Content.ReadAsStreamAsync())
                            using (FileStream destination = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write,
                                FileShare.None, 81920, true))
                            {
                                await source.CopyToAsync(destination, 81920, cancellationToken);
                                await destination.FlushAsync(cancellationToken);
                                destination.Flush(true);
                            }
                        }

                        cancellationToken.ThrowIfCancellationRequested();
                        if (!IsValidExecutable(temporaryPath))
                        {
                            lastDownloadError = new InvalidDataException("Release asset was not a valid Windows executable: " + downloadUrl);
                            File.Delete(temporaryPath);
                            continue;
                        }

                        downloaded = true;
                        break;
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (HttpRequestException ex)
                    {
                        lastDownloadError = ex;
                        try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                }

                if (!downloaded)
                    throw new InvalidDataException("Mint could not download a valid update from either Mint.exe or the version-specific installer.", lastDownloadError);

                cancellationToken.ThrowIfCancellationRequested();

                if (File.Exists(backupPath))
                    File.Delete(backupPath);

                File.Replace(temporaryPath, executablePath, backupPath, true);
                _allowExit = true;
                launcherIcon.Visible = false;
                Program.ReleaseSingleInstanceMutex();
                Application.Restart();
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath))
                        File.Delete(temporaryPath);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static bool IsValidExecutable(string path)
        {
            if (!File.Exists(path) || new FileInfo(path).Length < 0x40)
                return false;

            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt16() != 0x5A4D) // MZ
                    return false;

                stream.Position = 0x3C;
                int peOffset = reader.ReadInt32();
                if (peOffset < 0x40 || peOffset > stream.Length - 4)
                    return false;

                stream.Position = peOffset;
                return reader.ReadUInt32() == 0x00004550; // PE\0\0
            }
        }

        private static IEnumerable<string> UpdateDownloadLinks(string version)
        {
            string releaseUrl = "https://github.com/hellzerg/mint/releases/download/" + Uri.EscapeDataString(version) + "/";
            yield return releaseUrl + "Mint.exe";
            yield return releaseUrl + "Mint-" + Uri.EscapeDataString(version) + ".exe";
        }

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

            if (_AppsStructure.Apps.Any(delegate(App app) { return app != null && PathsEqual(app.AppLink, appPath); }))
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
            if (!SaveAppsStructure())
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
            return TryResolveApplicationCore(selectedPath, null, true, out applicationPath, ref parameters);
        }

        private bool TryResolveApplicationCore(string selectedPath, WshShell sharedShell, bool showErrors,
            out string applicationPath, ref string parameters)
        {
            applicationPath = selectedPath;
            if (string.IsNullOrWhiteSpace(selectedPath))
                return false;

            if (!string.Equals(Path.GetExtension(selectedPath), ".lnk", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    applicationPath = Path.GetFullPath(selectedPath);
                    return true;
                }
                catch (Exception ex)
                {
                    if (showErrors)
                        FluentMessageBox.Show(this, "The selected application path is invalid.\n\n" + ex.Message,
                            "Invalid application", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }

            bool ownsShell = sharedShell == null;
            WshShell shell = sharedShell;
            IWshShortcut shortcut = null;
            try
            {
                if (shell == null)
                    shell = new WshShell();

                shortcut = (IWshShortcut)shell.CreateShortcut(selectedPath);
                applicationPath = shortcut.TargetPath;
                if (!string.IsNullOrWhiteSpace(shortcut.Arguments))
                    parameters = shortcut.Arguments;

                if (string.IsNullOrWhiteSpace(applicationPath) || !File.Exists(applicationPath))
                {
                    if (showErrors)
                        FluentMessageBox.Show(this, "The shortcut target could not be found. Update the shortcut or choose another application.",
                            "Invalid shortcut", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                applicationPath = Path.GetFullPath(applicationPath);
                return true;
            }
            catch (Exception ex)
            {
                if (showErrors)
                    FluentMessageBox.Show(this, "Mint could not read the selected shortcut.\n\n" + ex.Message, "Shortcut error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally
            {
                ReleaseComObject(shortcut);
                if (ownsShell)
                    ReleaseComObject(shell);
            }
        }

        private Task<BatchImportResult> ResolveDroppedApplicationsAsync(string[] files,
            HashSet<string> existingTitles, HashSet<string> existingPaths)
        {
            TaskCompletionSource<BatchImportResult> completion = new TaskCompletionSource<BatchImportResult>();
            Thread worker = new Thread(new ThreadStart(delegate
            {
                WshShell shell = null;
                bool shortcutShellUnavailable = false;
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
                            if (isShortcut && shortcutShellUnavailable)
                            {
                                result.InvalidShortcuts++;
                                continue;
                            }

                            if (isShortcut && shell == null)
                            {
                                try { shell = new WshShell(); }
                                catch (OutOfMemoryException) { throw; }
                                catch (Exception)
                                {
                                    shortcutShellUnavailable = true;
                                    result.InvalidShortcuts++;
                                    continue;
                                }
                            }

                            string applicationPath = file;
                            string parameters = string.Empty;
                            if (!TryResolveApplicationCore(file, shell, false, out applicationPath, ref parameters))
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
                    ReleaseComObject(shell);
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

        private static void ReleaseComObject(object instance)
        {
            if (instance == null || !Marshal.IsComObject(instance))
                return;

            try { Marshal.FinalReleaseComObject(instance); }
            catch { }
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

        private void DeleteAppItem(App app)
        {
            if (app == null)
                return;

            string title = GetAppTitle(app);
            if (FluentMessageBox.Show(this, "Remove this application from Mint?\n\n" + title, "Confirm removal",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            int index = _AppsStructure.Apps.IndexOf(app);
            if (index < 0)
                return;

            _AppsStructure.Apps.RemoveAt(index);
            if (!SaveAppsStructure())
            {
                _AppsStructure.Apps.Insert(index, app);
                return;
            }

            RefreshAppList(null);
            BuildLauncherMenu();
        }

        private void DeleteAllAppItems()
        {
            if (_AppsStructure.Apps.Count == 0)
                return;

            if (FluentMessageBox.Show(this, "Remove all applications from Mint?", "Confirm removal",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            List<App> previous = _AppsStructure.Apps.ToList();
            _AppsStructure.Apps.Clear();
            if (!SaveAppsStructure())
            {
                _AppsStructure.Apps.AddRange(previous);
                return;
            }

            RefreshAppList(null);
            BuildLauncherMenu();
        }

        private void LaunchApp(App app, bool forceAdministrator = false)
        {
            string error;
            if (!TryLaunchApp(app, out error, forceAdministrator) && !string.IsNullOrEmpty(error))
            {
                FluentMessageBox.Show(this, error, "Launch failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool TryLaunchApp(App app, out string error, bool forceAdministrator = false)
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
                error = "The application file for '" + GetAppTitle(app) + "' could not be found. Edit the entry and select its new location.";
                return false;
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = app.AppLink,
                    Arguments = app.AppParams ?? string.Empty,
                    WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(app.AppLink)),
                    UseShellExecute = true
                };
                if (app.RunAsAdministrator || forceAdministrator)
                    startInfo.Verb = "runas";

                Process process = Process.Start(startInfo);
                if (process != null)
                    process.Dispose();
                return true;
            }
            catch (Exception ex)
            {
                error = "Mint could not start " + GetAppTitle(app) + ".\n\n" + ex.Message;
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
                if (!TryLaunchApp(app, out error) && !string.IsNullOrEmpty(error))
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
            return _AppsStructure.Apps.Any(delegate(App app)
            {
                return app != null && !ReferenceEquals(app, currentApp) &&
                    string.Equals(GetAppTitle(app).Trim(), (title ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase);
            });
        }

        internal bool IsDuplicateAppPath(string path, App currentApp)
        {
            return _AppsStructure.Apps.Any(delegate(App app)
            {
                return app != null && !ReferenceEquals(app, currentApp) && PathsEqual(app.AppLink, path);
            });
        }

        private void EditSelectedApp()
        {
            App app = GetSelectedApp();
            if (app == null)
                return;

            App original = new App
            {
                AppTitle = app.AppTitle,
                AppLink = app.AppLink,
                AppGroup = app.AppGroup,
                AppParams = app.AppParams,
                RunAsAdministrator = app.RunAsAdministrator,
                RunOnMintStartup = app.RunOnMintStartup
            };

            using (ModifyForm form = new ModifyForm(app, this))
            {
                if (form.ShowDialog(this) != DialogResult.OK)
                    return;
            }

            if (!SaveAppsStructure())
            {
                app.AppTitle = original.AppTitle;
                app.AppLink = original.AppLink;
                app.AppGroup = original.AppGroup;
                app.AppParams = original.AppParams;
                app.RunAsAdministrator = original.RunAsAdministrator;
                app.RunOnMintStartup = original.RunOnMintStartup;
                return;
            }

            PopulateGroupPicker(app.AppGroup);
            RefreshAppList(app);
            BuildLauncherMenu();
        }

        private void SortByAZ()
        {
            List<App> previous = _AppsStructure.Apps.ToList();
            _AppsStructure.Apps = _AppsStructure.Apps
                .OrderBy(delegate(App app) { return GetAppTitle(app); }, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (!SaveAppsStructure())
            {
                _AppsStructure.Apps = previous;
                return;
            }

            RefreshAppList(GetSelectedApp());
            BuildLauncherMenu();
        }

        private void ShowMainWindow()
        {
            ShowInTaskbar = true;
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            if (!Visible)
                Show();

            BringToFront();
            Activate();
            Focus();
        }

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

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            CheckForUpdateAsync(false);
        }

        private void launcherIcon_BalloonTipClicked(object sender, EventArgs e)
        {
            ShowMainWindow();
            if (!string.IsNullOrWhiteSpace(_availableUpdateVersion))
                CheckForUpdateAsync(false);
        }

        private void btnLaunch_Click(object sender, EventArgs e)
        {
            bool requestElevation = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
            LaunchApp(GetSelectedApp(), requestElevation);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            DeleteAppItem(GetSelectedApp());
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            using (AboutForm form = new AboutForm())
                form.ShowDialog(this);
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            EditSelectedApp();
        }

        private void btnSort_Click(object sender, EventArgs e)
        {
            SortByAZ();
        }

        private void listApps_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            int index = listApps.IndexFromPoint(e.Location);
            if (index < 0)
                return;

            listApps.SelectedIndex = index;
            if ((Control.ModifierKeys & Keys.Shift) == Keys.Shift)
                LaunchApp(GetSelectedApp(), true);
            else
                EditSelectedApp();
        }

        private void btnGroups_Click(object sender, EventArgs e)
        {
            string selectedGroup = groupBox.SelectedItem as string;
            using (GroupsForm form = new GroupsForm(_AppsStructure))
                form.ShowDialog(this);

            PopulateGroupPicker(selectedGroup);
            RefreshAppList(GetSelectedApp());
            BuildLauncherMenu();
        }

        private void btnOptions_Click(object sender, EventArgs e)
        {
            bool restartRequested;
            using (SettingsForm form = new SettingsForm(this))
            {
                form.ShowDialog(this);
                restartRequested = form.RestartRequested;
            }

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
                BeginInvoke((MethodInvoker)delegate { CheckForUpdateAsync(true); });
            }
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
                if (SaveAppsStructure())
                {
                    importedCount = result.Apps.Count;
                    DateTime checkedUtc = DateTime.UtcNow;
                    foreach (App app in result.Apps)
                    {
                        string identity = AppIconCache.GetPathIdentity(app.AppLink);
                        if (identity.Length > 0)
                            _availabilityCache[identity] = new AvailabilityEntry(true, checkedUtc);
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

        private void listApps_MouseDown(object sender, MouseEventArgs e)
        {
            int index = listApps.IndexFromPoint(e.Location);
            if (e.Button == MouseButtons.Right)
            {
                listApps.SelectedIndex = index;
                _dragSourceIndex = -1;
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                _dragSourceIndex = index;
                _dragStartPoint = e.Location;
                if (index >= 0)
                    listApps.SelectedIndex = index;
            }
        }

        private void listApps_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || _dragSourceIndex < 0 || _dragSourceIndex >= listApps.Items.Count)
                return;

            Rectangle dragBounds = new Rectangle(
                _dragStartPoint.X - SystemInformation.DragSize.Width / 2,
                _dragStartPoint.Y - SystemInformation.DragSize.Height / 2,
                SystemInformation.DragSize.Width,
                SystemInformation.DragSize.Height);
            if (dragBounds.Contains(e.Location))
                return;

            AppListEntry entry = listApps.Items[_dragSourceIndex] as AppListEntry;
            _dragSourceIndex = -1;
            if (entry != null && entry.App != null)
                listApps.DoDragDrop(entry.App, DragDropEffects.Move);
        }

        private void listApps_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = e.Data != null && e.Data.GetDataPresent(typeof(App))
                    ? DragDropEffects.Move : DragDropEffects.None;
        }

        private void listApps_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
                return;
            }

            if (e.Data == null || !e.Data.GetDataPresent(typeof(App)))
            {
                e.Effect = DragDropEffects.None;
                return;
            }

            e.Effect = DragDropEffects.Move;
            Point location = listApps.PointToClient(new Point(e.X, e.Y));
            int index = listApps.IndexFromPoint(location);
            if (index >= 0 && listApps.SelectedIndex != index)
                listApps.SelectedIndex = index;
        }

        private void listApps_DragDrop(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                MainForm_DragDrop(sender, e);
                return;
            }

            App sourceApp = e.Data == null ? null : e.Data.GetData(typeof(App)) as App;
            if (sourceApp == null)
                return;

            Point location = listApps.PointToClient(new Point(e.X, e.Y));
            int targetListIndex = listApps.IndexFromPoint(location);
            App targetApp = null;
            bool insertAfter = false;

            if (targetListIndex >= 0 && targetListIndex < listApps.Items.Count)
            {
                AppListEntry targetEntry = listApps.Items[targetListIndex] as AppListEntry;
                targetApp = targetEntry == null ? null : targetEntry.App;
                Rectangle row = listApps.GetItemRectangle(targetListIndex);
                insertAfter = row.Height > 0 && location.Y >= row.Top + row.Height / 2;
            }

            int sourceIndex = _AppsStructure.Apps.IndexOf(sourceApp);
            if (sourceIndex < 0 || ReferenceEquals(sourceApp, targetApp))
                return;

            List<App> previous = _AppsStructure.Apps.ToList();
            _AppsStructure.Apps.RemoveAt(sourceIndex);

            int insertIndex = targetApp == null
                ? _AppsStructure.Apps.Count
                : _AppsStructure.Apps.IndexOf(targetApp) + (insertAfter ? 1 : 0);
            insertIndex = Math.Max(0, Math.Min(_AppsStructure.Apps.Count, insertIndex));
            _AppsStructure.Apps.Insert(insertIndex, sourceApp);

            if (!SaveAppsStructure())
            {
                _AppsStructure.Apps = previous;
                RefreshAppList(sourceApp);
                return;
            }

            RefreshAppList(sourceApp);
            BuildLauncherMenu();
        }

        private void listApps_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateActionButtons();
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            _searchRefreshTimer.Stop();
            _searchRefreshTimer.Start();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                CancelPendingUpdate();
                e.Cancel = true;
                Hide();
                return;
            }

            CancelPendingUpdate();
            // Allow Windows shutdown and logoff to close the tray application.
            launcherIcon.Visible = false;
        }

        private void launcherIcon_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                ShowMainWindow();
        }

        private void launcherIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            if (Options.CurrentOptions.OpenMenuOnSingleClick && launcherMenu != null)
                launcherMenu.Show(Cursor.Position);
            else
                ShowMainWindow();
        }

        private void helperMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            App selected = GetSelectedApp();
            bool hasSelection = selected != null;
            e.Cancel = !hasSelection;
            launchToolStripMenuItem.Enabled = hasSelection && btnLaunch.Enabled;
            editToolStripMenuItem.Enabled = hasSelection;
            locateFileToolStripMenuItem.Enabled = hasSelection && File.Exists(selected.AppLink);
            deleteToolStripMenuItem.Enabled = hasSelection;
        }

        private void deleteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DeleteAppItem(GetSelectedApp());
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

        private sealed class IconMenuUpdate
        {
            internal readonly ToolStripMenuItem Item;
            internal Bitmap Image;

            internal IconMenuUpdate(ToolStripMenuItem item, Bitmap image)
            {
                Item = item;
                Image = image;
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

        private sealed class AvailabilityEntry
        {
            internal readonly bool Exists;
            internal readonly DateTime CheckedUtc;

            internal AvailabilityEntry(bool exists, DateTime checkedUtc)
            {
                Exists = exists;
                CheckedUtc = checkedUtc;
            }
        }

        private sealed class AppListEntry : IMoonListItem, IMoonListGroupedRow
        {
            private readonly string _rawTitle;
            private readonly string _rawPath;
            private readonly string _rawGroup;

            internal App App { get; private set; }
            public string Title { get; private set; }
            public string Subtitle { get; private set; }
            public string Glyph { get { return Fluent.Glyphs.AppFile; } }
            public string IconCacheKey { get; private set; }
            public string GroupBadgeLabel { get; private set; }
            internal string SearchGroup { get; private set; }
            internal string PathIdentity { get; private set; }
            public bool IsAvailable { get; private set; }

            internal AppListEntry(App app, string title, string path, string group,
                string pathIdentity, string iconCacheKey, bool isAvailable)
            {
                App = app;
                _rawTitle = app == null ? string.Empty : app.AppTitle ?? string.Empty;
                _rawPath = app == null ? string.Empty : app.AppLink ?? string.Empty;
                _rawGroup = app == null ? string.Empty : app.AppGroup ?? string.Empty;
                Title = title ?? string.Empty;
                Subtitle = path ?? string.Empty;
                SearchGroup = group ?? string.Empty;
                GroupBadgeLabel = CreateGroupBadgeLabel(SearchGroup);
                PathIdentity = pathIdentity ?? string.Empty;
                IconCacheKey = iconCacheKey ?? string.Empty;
                IsAvailable = app != null && isAvailable;
            }

            private static string CreateGroupBadgeLabel(string groupPath)
            {
                string normalized = GroupPath.Normalize(groupPath);
                if (normalized.Length == 0)
                    return string.Empty;

                int separator = normalized.LastIndexOf('/');
                if (separator < 0)
                    return normalized;

                string leaf = normalized.Substring(separator + 1).Trim();
                return leaf.Length == 0 ? normalized : "… / " + leaf;
            }

            internal bool Matches(App app)
            {
                return app != null &&
                    string.Equals(_rawTitle, app.AppTitle ?? string.Empty, StringComparison.Ordinal) &&
                    string.Equals(_rawPath, app.AppLink ?? string.Empty, StringComparison.Ordinal) &&
                    string.Equals(_rawGroup, app.AppGroup ?? string.Empty, StringComparison.Ordinal);
            }

            internal bool MatchesFilter(string filter)
            {
                return ContainsText(Title, filter) ||
                    ContainsText(Subtitle, filter) ||
                    ContainsText(SearchGroup, filter);
            }

            internal void SetAvailable(bool available)
            {
                IsAvailable = App != null && available;
            }

            public override string ToString()
            {
                return Title;
            }
        }
    }
}
