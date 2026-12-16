using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Mint
{
    public partial class MainForm
    {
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
                Fluent.SetMenuGlyph(openItem, Fluent.Glyphs.Home, 20);
                openItem.ImageScaling = ToolStripItemImageScaling.SizeToFit;
                openItem.Click += delegate { RestoreAndActivateMainWindow("tray Open Mint menu"); };
                launcherMenu.Items.Add(openItem);
                launcherMenu.Items.Add(new ToolStripSeparator());

                bool showFavoriteApps = Options.CurrentOptions.ShowFavoriteAppsInTray;
                bool showRecentApps = Options.CurrentOptions.ShowRecentAppsInTray;

                if (showFavoriteApps)
                {
                    _favoriteAppsMenuItem = new ToolStripMenuItem("Favorite apps");
                    Fluent.SetMenuGlyph(_favoriteAppsMenuItem, Fluent.Glyphs.StarFill, 20);
                    ToolStripDropDownMenu favoriteDropDown = _favoriteAppsMenuItem.DropDown as ToolStripDropDownMenu;
                    if (favoriteDropDown != null)
                        favoriteDropDown.ShowImageMargin = true;
                    launcherMenu.Items.Add(_favoriteAppsMenuItem);
                    RefreshFavoriteAppsMenu();
                }

                if (showRecentApps)
                {
                    _recentAppsMenuItem = new ToolStripMenuItem("Recent apps");
                    Fluent.SetMenuGlyph(_recentAppsMenuItem, Fluent.Glyphs.History, 20);
                    ToolStripDropDownMenu recentDropDown = _recentAppsMenuItem.DropDown as ToolStripDropDownMenu;
                    if (recentDropDown != null)
                        recentDropDown.ShowImageMargin = true;
                    launcherMenu.Items.Add(_recentAppsMenuItem);
                    RefreshRecentAppsMenu();
                }

                if (showFavoriteApps || showRecentApps)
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
            _recentAppsMenuItem = null;
            _favoriteAppsMenuItem = null;
        }

        private static void DisposeMenuItemImages(ToolStripItem item)
        {
            ToolStripMenuItem menuItem = item as ToolStripMenuItem;
            if (menuItem != null)
            {
                for (int i = 0; i < menuItem.DropDownItems.Count; i++)
                    DisposeMenuItemImages(menuItem.DropDownItems[i]);
            }

            if (Fluent.ReleaseMenuGlyphImage(item))
                return;

            Image image = item.Image;
            if (image != null)
            {
                item.Image = null;
                image.Dispose();
            }
        }

        private const int MaximumStoredRecentApps = 15;

        private static int GetRecentAppsLimit()
        {
            int configured = Options.CurrentOptions.RecentAppsLimit;
            return configured == 5 || configured == 15 ? configured : 10;
        }

        private void RecordRecentApp(App app)
        {
            if (app == null || _AppsStructure == null || _AppsStructure.Apps == null ||
                !_appLookupIndex.Contains(app))
                return;

            string path = PathComparisonKey(app.AppLink);
            if (path.Length == 0)
                return;

            List<string> previous = _AppsStructure.RecentApps == null
                ? new List<string>()
                : _AppsStructure.RecentApps.ToList();
            if (_AppsStructure.RecentApps == null)
                _AppsStructure.RecentApps = new List<string>();

            _AppsStructure.RecentApps.RemoveAll(delegate(string existing)
            {
                return PathsEqual(existing, path);
            });
            _AppsStructure.RecentApps.Insert(0, path);
            if (_AppsStructure.RecentApps.Count > MaximumStoredRecentApps)
                _AppsStructure.RecentApps.RemoveRange(MaximumStoredRecentApps,
                    _AppsStructure.RecentApps.Count - MaximumStoredRecentApps);

            try
            {
                AppDataStore.SaveAppsStructure(_AppsStructure);
            }
            catch
            {
                _AppsStructure.RecentApps = previous;
                return;
            }

            if (IsHandleCreated && !IsDisposed)
            {
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!IsDisposed)
                            RefreshRecentAppsMenu();
                    });
                }
                catch (InvalidOperationException) { }
            }
        }

        private void RemoveRecentAppReference(string path)
        {
            if (_AppsStructure == null || _AppsStructure.RecentApps == null || string.IsNullOrWhiteSpace(path))
                return;

            _AppsStructure.RecentApps.RemoveAll(delegate(string recentPath)
            {
                return PathsEqual(recentPath, path);
            });
        }

        private void RefreshFavoriteAppsMenu()
        {
            ToolStripMenuItem menu = _favoriteAppsMenuItem;
            if (menu == null || !ReferenceEquals(menu, _favoriteAppsMenuItem) ||
                launcherMenu == null || launcherMenu.IsDisposed || _AppsStructure == null)
                return;

            ToolStripItem[] previousItems = menu.DropDownItems.Cast<ToolStripItem>().ToArray();
            menu.DropDownItems.Clear();
            foreach (ToolStripItem oldItem in previousItems)
            {
                UnregisterLauncherMenuItem(oldItem);
                DisposeMenuItemImages(oldItem);
                oldItem.Dispose();
            }

            menu.DropDown.SuspendLayout();
            try
            {
                int favoriteCount = 0;
                if (_AppsStructure.Apps != null)
                {
                    foreach (App app in _AppsStructure.Apps)
                    {
                        if (app == null || !app.IsFavorite || string.IsNullOrWhiteSpace(app.AppLink))
                            continue;

                        string pathIdentity = AppIconCache.GetPathIdentity(app.AppLink);
                        if (!IsApplicationAvailable(app.AppLink, pathIdentity))
                            continue;

                        menu.DropDownItems.Add(CreateLauncherItem(app, pathIdentity, true));
                        favoriteCount++;
                    }
                }

                if (favoriteCount == 0)
                    menu.DropDownItems.Add(new ToolStripMenuItem("No favorite applications") { Enabled = false });
            }
            finally
            {
                menu.DropDown.ResumeLayout(true);
            }

            Fluent.StyleMenu(menu.DropDown);
            Fluent.StyleMenuItems(menu.DropDown);
        }

        private void RefreshRecentAppsMenu()
        {
            ToolStripMenuItem menu = _recentAppsMenuItem;
            if (menu == null || !ReferenceEquals(menu, _recentAppsMenuItem) ||
                launcherMenu == null || launcherMenu.IsDisposed || _AppsStructure == null)
                return;

            ToolStripItem[] previousItems = menu.DropDownItems.Cast<ToolStripItem>().ToArray();
            menu.DropDownItems.Clear();
            foreach (ToolStripItem oldItem in previousItems)
            {
                UnregisterLauncherMenuItem(oldItem);
                DisposeMenuItemImages(oldItem);
                oldItem.Dispose();
            }

            int recentAppsLimit = GetRecentAppsLimit();
            HashSet<string> seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            menu.DropDown.SuspendLayout();
            try
            {
                int recentAppsAdded = 0;
                if (_AppsStructure.RecentApps != null && _AppsStructure.Apps != null)
                {
                    foreach (string recentPath in _AppsStructure.RecentApps)
                    {
                        if (string.IsNullOrWhiteSpace(recentPath))
                            continue;

                        string pathKey = PathComparisonKey(recentPath);
                        if (pathKey.Length == 0 || !seenPaths.Add(pathKey))
                            continue;

                        App app = _appLookupIndex.FindByPath(pathKey);
                        if (app == null)
                            continue;

                        string pathIdentity = AppIconCache.GetPathIdentity(app.AppLink);
                        if (!IsApplicationAvailable(app.AppLink, pathIdentity))
                            continue;

                        menu.DropDownItems.Add(CreateLauncherItem(app, pathIdentity, true));
                        recentAppsAdded++;
                        if (recentAppsAdded >= recentAppsLimit)
                            break;
                    }
                }

                if (recentAppsAdded == 0)
                    menu.DropDownItems.Add(new ToolStripMenuItem("No recent applications") { Enabled = false });
            }
            finally
            {
                menu.DropDown.ResumeLayout(true);
            }

            Fluent.StyleMenu(menu.DropDown);
            Fluent.StyleMenuItems(menu.DropDown);
        }

        private void UnregisterLauncherMenuItem(ToolStripItem item)
        {
            ToolStripMenuItem menuItem = item as ToolStripMenuItem;
            App app = menuItem == null ? null : menuItem.Tag as App;
            if (app == null)
                return;

            string pathIdentity = AppIconCache.GetPathIdentity(app.AppLink);
            List<ToolStripMenuItem> pathItems;
            if (pathIdentity.Length > 0 && _launcherMenuItemsByPath.TryGetValue(pathIdentity, out pathItems))
            {
                pathItems.Remove(menuItem);
                if (pathItems.Count == 0)
                    _launcherMenuItemsByPath.Remove(pathIdentity);
            }
        }

        private ToolStripMenuItem CreateLauncherItem(App app)
        {
            string pathIdentity = AppIconCache.GetPathIdentity(app.AppLink);
            bool available = IsApplicationAvailable(app.AppLink, pathIdentity);
            return CreateLauncherItem(app, pathIdentity, available);
        }

        private ToolStripMenuItem CreateLauncherItem(App app, string pathIdentity, bool available)
        {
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

            InvalidateUpdatedAppRows(batch);

            if (hasMore)
                PostIconUpdateDrain();
        }

        private void InvalidateUpdatedAppRows(IList<string> pathIdentities)
        {
            if (listApps.IsDisposed || !listApps.IsHandleCreated || pathIdentities == null || pathIdentities.Count == 0)
                return;

            HashSet<string> updatedPaths = new HashSet<string>(pathIdentities, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < listApps.Items.Count; i++)
            {
                AppListEntry entry = listApps.Items[i] as AppListEntry;
                if (entry == null || !updatedPaths.Contains(entry.PathIdentity))
                    continue;

                Rectangle bounds = Rectangle.Intersect(listApps.GetItemRectangle(i), listApps.ClientRectangle);
                if (!bounds.IsEmpty)
                    listApps.Invalidate(bounds, false);
            }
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
    }
}
