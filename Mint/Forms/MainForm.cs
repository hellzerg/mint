using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Mint.Services;

namespace Mint
{
    public partial class MainForm : Form
    {
        internal AppsStructure _AppsStructure;

        private CancellationTokenSource _updateCancellation;
        private bool _allowExit;
        private bool _restoreWindowMaximized;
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
        private readonly AppLookupIndex _appLookupIndex = new AppLookupIndex(
            delegate(App app) { return GetAppTitle(app); }, PathComparisonKey);
        private readonly List<ToolStripMenuItem> _launcherBuildGroupMenus = new List<ToolStripMenuItem>();
        private Dictionary<string, ToolStripMenuItem> _launcherBuildGroupItems;
        private List<App> _launcherBuildApps;
        private int _launcherBuildIndex;
        private bool _launcherMenuBuilding;
        private bool _bulkImportActive;
        private bool _updatingAppFilters;
        private ToolStripMenuItem _recentAppsMenuItem;
        private ToolStripMenuItem _favoriteAppsMenuItem;
        private ToolStripSeparator _bulkFavoriteSeparator;
        private ToolStripMenuItem _addSelectedFavoritesMenuItem;
        private ToolStripMenuItem _removeSelectedFavoritesMenuItem;
        private ShortcutResolver _availabilityShortcutResolver;

        public MainForm() : this(false)
        {
        }

        internal MainForm(bool startedByWindows)
        {
            _startedByWindows = startedByWindows;
            InitializeComponent();
            InitializeBulkActionsMenu();
            RestoreWindowPlacement();
            Resize += MainForm_SizeChanged;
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
                _shortcutAvailabilityScanStopping = true;
                AppIconCache.IconUpdated -= AppIconCache_IconUpdated;
                CancelPendingUpdate();
                _launcherBuildTimer.Stop();
                _launcherBuildTimer.Dispose();
                _searchRefreshTimer.Stop();
                _searchRefreshTimer.Dispose();
                _launcherMenuBuilding = false;
                if (_availabilityShortcutResolver != null)
                {
                    _availabilityShortcutResolver.Dispose();
                    _availabilityShortcutResolver = null;
                }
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
            toolTip1.SetToolTip(btnFindDuplicates, "Find duplicate application entries and display names");
            toolTip1.SetToolTip(groupFilter, "Show applications assigned to a specific group");
            toolTip1.SetToolTip(listApps, "Use Ctrl or Shift to select multiple applications; right-click for bulk actions.");
            toolTip1.SetToolTip(availabilityFilter, "Show all applications or only entries with missing files or broken shortcut targets");
            toolTip1.SetToolTip(favoriteFilter, "Show all applications or only favorites");
            toolTip1.SetToolTip(btnRemoveOrphans, "Remove applications with missing files or broken shortcut targets");

            LoadAppsStructure();
            PopulateGroupPicker();
            PopulateAppGroupFilter();
            App restoredSelectedApp = RestoreAppListState();
            RefreshAppList(restoredSelectedApp);
            if (_startedByWindows && Options.CurrentOptions.StartMinimized)
            {
                ShowInTaskbar = false;
                WindowState = FormWindowState.Minimized;
            }
            lblversion.Text = "Version " + Program.GetCurrentVersionToString();
            UpdateActionButtons();
        }

        private void LoadAppsStructure()
        {
            string warning;
            _AppsStructure = AppDataStore.LoadAppsStructure(out warning);
            _appLookupIndex.Rebuild(_AppsStructure == null ? null : _AppsStructure.Apps);

            if (!string.IsNullOrEmpty(warning))
                FluentMessageBox.Show(this, warning, "Mint configuration", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private bool SaveAppsStructure(bool rebuildAppLookupIndex = false)
        {
            try
            {
                AppDataStore.SaveAppsStructure(_AppsStructure);
                if (rebuildAppLookupIndex)
                    _appLookupIndex.Rebuild(_AppsStructure == null ? null : _AppsStructure.Apps);
                return true;
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, "Mint could not save the application list. No changes were written to disk.\n\n" + ex.Message,
                    "Unable to save", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }


        private bool IsApplicationAvailable(string path, string identity)
        {
            if (string.IsNullOrEmpty(identity))
                return false;

            DateTime now = DateTime.UtcNow;
            AvailabilityEntry cached;
            bool isShortcut = IsShortcutPath(path);
            if (isShortcut)
            {
                if (_availabilityCache.TryGetValue(identity, out cached))
                {
                    TimeSpan age = now - cached.CheckedUtc;
                    if (cached.ShortcutTargetValidated && age < TimeSpan.FromSeconds(5))
                        return cached.Exists;

                    if (!cached.ShortcutTargetValidated && age < TimeSpan.FromSeconds(30))
                        return cached.Exists;

                    // Keep the last known state while refreshing it off the UI thread.
                    _availabilityCache[identity] = new AvailabilityEntry(cached.Exists, now, false);
                }
                else
                {
                    // Shortcut existence and COM target resolution are checked on an
                    // STA worker so startup never performs shell/shortcut I/O on the UI thread.
                    _availabilityCache[identity] = new AvailabilityEntry(true, now, false);
                }

                _shortcutAvailabilityScanRequested = true;
                return _availabilityCache[identity].Exists;
            }

            if (_availabilityCache.TryGetValue(identity, out cached) &&
                cached.ShortcutTargetValidated && now - cached.CheckedUtc < TimeSpan.FromSeconds(5))
                return cached.Exists;

            bool exists = File.Exists(path);
            _availabilityCache[identity] = new AvailabilityEntry(exists, now, true);
            if (_availabilityCache.Count > 8192)
                _availabilityCache.Clear();
            return exists;
        }

        private bool IsApplicationAvailableNow(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return false;

            if (!IsShortcutPath(path))
                return true;

            string targetPath;
            string shortcutError;
            bool resolved = TryResolveShortcutTarget(path, out targetPath, out shortcutError);
            return resolved
                ? File.Exists(targetPath)
                : shortcutError == null || !shortcutError.StartsWith(
                    "The shortcut target could not be found.", StringComparison.Ordinal);
        }

        private static bool IsShortcutPath(string path)
        {
            try
            {
                return string.Equals(Path.GetExtension(path), ".lnk", StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        private bool TryResolveShortcutTarget(string shortcutPath, out string targetPath, out string error)
        {
            targetPath = shortcutPath;
            error = null;
            if (string.IsNullOrWhiteSpace(shortcutPath) || !File.Exists(shortcutPath))
            {
                error = "The shortcut file could not be found.";
                return false;
            }

            if (!string.Equals(Path.GetExtension(shortcutPath), ".lnk", StringComparison.OrdinalIgnoreCase))
            {
                targetPath = shortcutPath;
                return true;
            }

            try
            {
                if (_availabilityShortcutResolver == null)
                    _availabilityShortcutResolver = new ShortcutResolver();
                string parameters = string.Empty;
                return _availabilityShortcutResolver.TryResolve(shortcutPath, ref parameters, out targetPath, out error);
            }
            catch (OutOfMemoryException)
            {
                throw;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

    }
}
