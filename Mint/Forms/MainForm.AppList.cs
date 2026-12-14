using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Mint
{
    public partial class MainForm
    {

        private void PopulateGroupPicker(string selectedGroup = null)
        {
            groupBox.BeginUpdate();
            try
            {
                groupBox.Items.Clear();
                HashSet<string> addedGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string selectedGroupPath = GroupPath.Normalize(selectedGroup);
                if (_AppsStructure.Groups != null)
                {
                    foreach (string group in _AppsStructure.Groups)
                    {
                        string groupName = GroupPath.Normalize(group);
                        if (groupName.Length > 0 && addedGroups.Add(groupName))
                        {
                            int index = groupBox.Items.Add(groupName);
                            if (string.Equals(groupName, selectedGroupPath, StringComparison.OrdinalIgnoreCase))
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

        private void PopulateAppGroupFilter()
        {
            if (groupFilter == null || _AppsStructure == null)
                return;

            GroupFilterOption previous = groupFilter.SelectedItem as GroupFilterOption;
            bool keepAll = previous == null || previous.IsAll;
            string previousGroup = previous == null ? string.Empty : previous.GroupPath;
            List<string> groups = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (_AppsStructure.Groups != null)
            {
                foreach (string value in _AppsStructure.Groups)
                {
                    string group = GroupPath.Normalize(value);
                    if (group.Length > 0 && seen.Add(group))
                        groups.Add(group);
                }
            }

            if (_AppsStructure.Apps != null)
            {
                foreach (App app in _AppsStructure.Apps)
                {
                    string group = app == null ? string.Empty : GroupPath.Normalize(app.AppGroup);
                    if (group.Length > 0 && seen.Add(group))
                        groups.Add(group);
                }
            }

            _updatingAppFilters = true;
            groupFilter.BeginUpdate();
            try
            {
                groupFilter.Items.Clear();
                groupFilter.Items.Add(new GroupFilterOption("All groups", string.Empty, true));
                groupFilter.Items.Add(new GroupFilterOption("No group", string.Empty, false));
                foreach (string group in groups)
                    groupFilter.Items.Add(new GroupFilterOption(group, group, false));

                int selectedIndex = 0;
                if (!keepAll)
                {
                    for (int i = 1; i < groupFilter.Items.Count; i++)
                    {
                        GroupFilterOption option = groupFilter.Items[i] as GroupFilterOption;
                        if (option != null && string.Equals(option.GroupPath, previousGroup, StringComparison.OrdinalIgnoreCase))
                        {
                            selectedIndex = i;
                            break;
                        }
                    }
                }
                groupFilter.SelectedIndex = selectedIndex;
            }
            finally
            {
                groupFilter.EndUpdate();
                _updatingAppFilters = false;
            }
        }

        private void appFilters_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_updatingAppFilters)
                return;

            if (ReferenceEquals(sender, availabilityFilter))
                _availabilityCache.Clear();

            RefreshAppList(GetSelectedApp());
        }

        private void RefreshAppList(App selectedApp)
        {
            _searchRefreshTimer.Stop();

            string filter = txtSearch.Text.Trim();
            GroupFilterOption groupOption = groupFilter == null ? null : groupFilter.SelectedItem as GroupFilterOption;
            bool groupFilterActive = groupOption != null && !groupOption.IsAll;
            string selectedGroup = groupOption == null ? string.Empty : groupOption.GroupPath;
            bool missingOnly = availabilityFilter != null && availabilityFilter.SelectedIndex == 1;
            bool favoritesOnly = favoriteFilter != null && favoriteFilter.SelectedIndex == 1;
            int visibleCount = 0;
            int totalCount = 0;
            int missingCount = 0;
            HashSet<App> selectedApps = new HashSet<App>(GetSelectedApps());
            if (selectedApp != null)
                selectedApps.Add(selectedApp);
            List<int> selectedIndices = new List<int>();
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
                        totalCount++;
                        if (app == null)
                        {
                            missingCount++;
                            continue;
                        }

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

                        if (!entry.IsAvailable)
                            missingCount++;

                        if (groupFilterActive && !string.Equals(
                            entry.SearchGroup, selectedGroup, StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (missingOnly && entry.IsAvailable)
                            continue;

                        if (favoritesOnly && !entry.IsFavorite)
                            continue;

                        if (filter.Length > 0 && !entry.MatchesFilter(filter))
                            continue;

                        if (_startupUiReady && entry.IsAvailable && entry.IconCacheKey.Length > 0)
                            AppIconCache.QueueRefreshByIdentity(entry.PathIdentity, entry.IconCacheKey);

                        int index = listApps.Items.Add(entry);
                        visibleCount++;
                        if (selectedApps.Contains(app))
                            selectedIndices.Add(index);
                    }
                }

                foreach (int selectedIndex in selectedIndices)
                    listApps.SetSelected(selectedIndex, true);
            }
            finally
            {
                listApps.EndUpdate();
                listApps.PrepareGroupBadgeMetrics();
                _appListEntryCache = nextCache;
            }

            label3.Text = string.Format("Apps ({0})", visibleCount);
            btnRemoveOrphans.Text = missingCount > 0
                ? "Remove broken items (" + missingCount.ToString("N0") + ")"
                : "Remove broken items";
            btnRemoveOrphans.Enabled = missingCount > 0;
            btnRemoveOrphans.Variant = missingCount > 0 ? ButtonVariant.Danger : ButtonVariant.Subtle;
            btnRemoveOrphans.Width = btnRemoveOrphans.GetPreferredSize(Size.Empty).Width;
            btnFindDuplicates.Enabled = totalCount > 1;

            bool empty = visibleCount == 0;
            if (totalCount == 0)
            {
                lblNoApps.HintText = "No applications yet";
                lblNoApps.Subtitle = "Add an application or drop an executable or shortcut here.";
            }
            else if (missingOnly && favoritesOnly)
            {
                lblNoApps.HintText = "No broken favorites";
                lblNoApps.Subtitle = "No favorite applications have missing files or broken shortcut targets.";
            }
            else if (missingOnly)
            {
                lblNoApps.HintText = "No broken items";
                lblNoApps.Subtitle = "All configured application files and shortcut targets are available.";
            }
            else if (favoritesOnly)
            {
                lblNoApps.HintText = "No matching favorite applications";
                lblNoApps.Subtitle = "Try another search or star an application from its context menu.";
            }
            else if (groupFilterActive)
            {
                lblNoApps.HintText = "No applications in this group";
                lblNoApps.Subtitle = "Choose another group or select All groups.";
            }
            else
            {
                lblNoApps.HintText = "No matching applications";
                lblNoApps.Subtitle = "Try a different search term or filter.";
            }
            lblNoApps.Text = lblNoApps.HintText;
            lblNoApps.Visible = empty;
            UpdateActionButtons();
            if (_startupUiReady)
                QueueShortcutAvailabilityScan();
        }

        private void btnRemoveOrphans_Click(object sender, EventArgs e)
        {
            RemoveOrphanItems();
        }

        private void RemoveOrphanItems()
        {
            if (_AppsStructure.Apps == null)
                _AppsStructure.Apps = new List<App>();

            List<App> apps = _AppsStructure.Apps;
            // Availability may have changed since the last filtered view was rendered.
            _availabilityCache.Clear();
            List<App> orphanedApps = apps.Where(delegate(App app)
            {
                return app == null || string.IsNullOrWhiteSpace(app.AppLink) || !IsApplicationAvailableNow(app.AppLink);
            }).ToList();

            if (orphanedApps.Count == 0)
            {
                RefreshAppList(GetSelectedApp());
                return;
            }

            if (Options.CurrentOptions.ConfirmBeforeRemovingApps &&
                FluentMessageBox.Show(this,
                    "Remove " + orphanedApps.Count.ToString("N0") + " application(s) with missing files or broken shortcuts?\n\n" +
                    string.Join("\n", orphanedApps.Take(6).Select(GetAppTitle)) +
                    (orphanedApps.Count > 6 ? "\n…" : string.Empty),
                    "Remove broken items", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            List<App> previousApps = apps.ToList();
            List<string> previousRecentApps = _AppsStructure.RecentApps == null
                ? new List<string>()
                : _AppsStructure.RecentApps.ToList();
            HashSet<string> removedPaths = new HashSet<string>(
                orphanedApps.Where(app => app != null)
                    .Select(app => PathComparisonKey(app.AppLink))
                    .Where(path => path.Length > 0),
                StringComparer.OrdinalIgnoreCase);
            HashSet<App> orphanedSet = new HashSet<App>(orphanedApps);

            _AppsStructure.Apps.RemoveAll(delegate(App app) { return orphanedSet.Contains(app); });
            if (_AppsStructure.RecentApps != null)
                _AppsStructure.RecentApps.RemoveAll(delegate(string path)
                {
                    return removedPaths.Contains(PathComparisonKey(path));
                });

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

        private bool IsApplicationAvailable(string path)
        {
            return IsApplicationAvailable(path, AppIconCache.GetPathIdentity(path));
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

        private List<App> GetSelectedApps()
        {
            List<App> selected = new List<App>();
            HashSet<App> seen = new HashSet<App>();
            foreach (object item in listApps.SelectedItems)
            {
                AppListEntry entry = item as AppListEntry;
                if (entry != null && entry.App != null && seen.Add(entry.App))
                    selected.Add(entry.App);
            }
            return selected;
        }

        private App RestoreAppListState()
        {
            SettingsJson settings = Options.CurrentOptions;
            _updatingAppFilters = true;
            try
            {
                txtSearch.Text = settings.AppsSearchText ?? string.Empty;
                int groupIndex = 0;
                if (settings.AppsGroupFilterPath != null)
                {
                    groupIndex = 1;
                    if (settings.AppsGroupFilterPath.Length > 0)
                    {
                        groupIndex = 0;
                        for (int i = 2; i < groupFilter.Items.Count; i++)
                        {
                            GroupFilterOption option = groupFilter.Items[i] as GroupFilterOption;
                            if (option != null && string.Equals(option.GroupPath, settings.AppsGroupFilterPath,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                groupIndex = i;
                                break;
                            }
                        }
                    }
                }
                if (groupFilter.Items.Count > 0)
                    groupFilter.SelectedIndex = Math.Min(groupIndex, groupFilter.Items.Count - 1);
                availabilityFilter.SelectedIndex = settings.AppsShowUnavailableOnly ? 1 : 0;
                favoriteFilter.SelectedIndex = settings.AppsShowFavoritesOnly ? 1 : 0;
            }
            finally
            {
                _updatingAppFilters = false;
                _searchRefreshTimer.Stop();
            }

            if (string.IsNullOrWhiteSpace(settings.AppsSelectedPath) || _AppsStructure.Apps == null)
                return null;
            return _appLookupIndex.FindByPath(settings.AppsSelectedPath);
        }

        internal void CaptureCurrentConfigurationStateForExport()
        {
            SaveAppListUiState();

            if (Options.CurrentOptions != null && Options.CurrentOptions.RememberWindowBounds)
            {
                Rectangle normalBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                if (normalBounds.Width >= MinimumSize.Width && normalBounds.Height >= MinimumSize.Height)
                {
                    WindowPlacementSettings placement = Options.CurrentOptions.WindowPlacement;
                    if (placement == null)
                        placement = Options.CurrentOptions.WindowPlacement = new WindowPlacementSettings();

                    placement.Left = normalBounds.Left;
                    placement.Top = normalBounds.Top;
                    placement.Width = normalBounds.Width;
                    placement.Height = normalBounds.Height;
                    placement.IsMaximized = WindowState == FormWindowState.Minimized
                        ? _restoreWindowMaximized
                        : WindowState == FormWindowState.Maximized;
                }
            }
        }

        internal void ApplyImportedConfiguration(AppsStructure structure, SettingsJson settings)
        {
            if (structure == null)
                structure = new AppsStructure();
            if (settings == null)
                settings = new SettingsJson();

            _AppsStructure = structure;
            _appLookupIndex.Rebuild(_AppsStructure.Apps);
            Options.CurrentOptions = settings;
            _availabilityCache.Clear();
            _appListEntryCache.Clear();

            PopulateGroupPicker();
            PopulateAppGroupFilter();
            App restoredSelectedApp = RestoreAppListState();
            RefreshAppList(restoredSelectedApp);
            BuildLauncherMenu();
            ApplySettingsTheme();
            UpdateActionButtons();
        }

        private void SaveAppListUiState()
        {
            if (Options.CurrentOptions == null || listApps == null)
                return;

            SettingsJson settings = Options.CurrentOptions;
            settings.AppsSearchText = txtSearch.Text ?? string.Empty;
            GroupFilterOption group = groupFilter.SelectedItem as GroupFilterOption;
            settings.AppsGroupFilterPath = group == null || group.IsAll
                ? null
                : group.GroupPath ?? string.Empty;
            settings.AppsShowUnavailableOnly = availabilityFilter.SelectedIndex == 1;
            settings.AppsShowFavoritesOnly = favoriteFilter.SelectedIndex == 1;
            List<App> selected = GetSelectedApps();
            settings.AppsSelectedPath = selected.Count == 0 ? null : selected[0].AppLink;
        }

        private void UpdateActionButtons()
        {
            List<App> selected = GetSelectedApps();
            AppListEntry selectedEntry = listApps.SelectedItem as AppListEntry;
            bool oneSelected = selected.Count == 1 && selectedEntry != null && selectedEntry.App != null;
            btnEdit.Enabled = oneSelected;
            btnDelete.Enabled = selected.Count > 0;
            btnLaunch.Enabled = oneSelected && selectedEntry.IsAvailable;
        }

        private bool TryGetAppListItemIndex(Point clientPoint, out int index)
        {
            index = -1;
            if (listApps == null || !listApps.ClientRectangle.Contains(clientPoint))
                return false;

            int hitIndex = listApps.IndexFromPoint(clientPoint);
            if (hitIndex < 0 || hitIndex >= listApps.Items.Count)
                return false;

            // ListBox.IndexFromPoint can report the final item for pixels below its actual
            // bounds when the viewport ends between rows. Do not treat that blank strip as
            // another clickable copy of the last application.
            Rectangle itemBounds = listApps.GetItemRectangle(hitIndex);
            if (itemBounds.IsEmpty || !itemBounds.Contains(clientPoint))
                return false;

            index = hitIndex;
            return true;
        }

        private void listApps_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            int index;
            if (e.Button != MouseButtons.Left || GetSelectedApps().Count != 1 ||
                !TryGetAppListItemIndex(e.Location, out index))
                return;

            if ((Control.ModifierKeys & Keys.Shift) == Keys.Shift)
                LaunchApp(GetSelectedApp(), true);
            else
                EditSelectedApp();
        }

        private void listApps_MouseDown(object sender, MouseEventArgs e)
        {
            int index;
            bool hitItem = TryGetAppListItemIndex(e.Location, out index);
            if (e.Button == MouseButtons.Right)
            {
                if (hitItem && !listApps.GetSelected(index))
                {
                    listApps.ClearSelected();
                    listApps.SetSelected(index, true);
                }
                _dragSourceIndex = -1;
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                _dragSourceIndex = hitItem ? index : -1;
                _dragStartPoint = e.Location;
            }
        }

        private void listApps_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.A)
            {
                for (int i = 0; i < listApps.Items.Count; i++)
                    listApps.SetSelected(i, true);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                DeleteSelectedApps();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Enter && GetSelectedApps().Count == 1)
            {
                LaunchApp(GetSelectedApp(), e.Shift);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape && listApps.SelectedItems.Count > 0)
            {
                listApps.ClearSelected();
                e.Handled = true;
            }
        }

        private void listApps_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || listApps.SelectedItems.Count != 1 ||
                _dragSourceIndex < 0 || _dragSourceIndex >= listApps.Items.Count)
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
            int index;
            if (TryGetAppListItemIndex(location, out index) &&
                listApps.SelectedIndex != index && listApps.SelectedItems.Count <= 1)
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
            int targetListIndex;
            if (!TryGetAppListItemIndex(location, out targetListIndex))
                targetListIndex = -1;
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

            int insertIndex;
            if (targetApp != null)
            {
                insertIndex = _AppsStructure.Apps.IndexOf(targetApp) + (insertAfter ? 1 : 0);
            }
            else
            {
                GroupFilterOption selectedGroupFilter = groupFilter.SelectedItem as GroupFilterOption;
                if (selectedGroupFilter != null && !selectedGroupFilter.IsAll)
                {
                    int lastMatchingIndex = _AppsStructure.Apps.FindLastIndex(delegate(App app)
                    {
                        return app != null && string.Equals(GroupPath.Normalize(app.AppGroup),
                            selectedGroupFilter.GroupPath, StringComparison.OrdinalIgnoreCase);
                    });
                    insertIndex = lastMatchingIndex >= 0 ? lastMatchingIndex + 1 : _AppsStructure.Apps.Count;
                }
                else
                {
                    insertIndex = _AppsStructure.Apps.Count;
                }
            }
            insertIndex = Math.Max(0, Math.Min(_AppsStructure.Apps.Count, insertIndex));
            _AppsStructure.Apps.Insert(insertIndex, sourceApp);

            if (!SaveAppsStructure(true))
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

        private sealed class GroupFilterOption
        {
            internal readonly string GroupPath;
            internal readonly bool IsAll;
            private readonly string _displayName;

            internal GroupFilterOption(string displayName, string groupPath, bool isAll)
            {
                _displayName = displayName ?? string.Empty;
                GroupPath = groupPath ?? string.Empty;
                IsAll = isAll;
            }

            public override string ToString()
            {
                return _displayName;
            }
        }

        private sealed class AvailabilityEntry
        {
            internal readonly bool Exists;
            internal readonly DateTime CheckedUtc;
            internal readonly bool ShortcutTargetValidated;

            internal AvailabilityEntry(bool exists, DateTime checkedUtc, bool shortcutTargetValidated)
            {
                Exists = exists;
                CheckedUtc = checkedUtc;
                ShortcutTargetValidated = shortcutTargetValidated;
            }
        }

        private sealed class AppListEntry : IMoonListItem, IMoonListGroupedRow, IMoonListFavoriteRow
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
            public bool IsFavorite { get { return App != null && App.IsFavorite; } }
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

            private static string CreateGroupBadgeLabel(string normalizedGroupPath)
            {
                if (string.IsNullOrEmpty(normalizedGroupPath))
                    return string.Empty;

                int separator = normalizedGroupPath.LastIndexOf('/');
                if (separator < 0)
                    return normalizedGroupPath;

                string leaf = normalizedGroupPath.Substring(separator + 1).Trim();
                return leaf.Length == 0 ? normalizedGroupPath : "… / " + leaf;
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
