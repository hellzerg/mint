using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mint {
    public partial class GroupsForm : Form {
        private readonly AppsStructure _structure;
        private Point _groupDragStartPoint;
        private int _groupDragSourceIndex = -1;
        private int _groupDropBoundaryIndex = -1;
        private bool _groupDragging;

        public GroupsForm(AppsStructure appsstruct)
        {
            InitializeComponent();
            Options.ApplyTheme(this);

            _structure = appsstruct ?? new AppsStructure();
            if (_structure.Groups == null)
                _structure.Groups = new List<string>();
            if (_structure.Apps == null)
                _structure.Apps = new List<App>();

            RefreshGroups();
        }

        private void RefreshGroups(string selectedGroup = null)
        {
            Dictionary<string, int> groupCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (App app in _structure.Apps)
            {
                if (app == null) continue;
                string path = GroupPath.Normalize(app.AppGroup);
                if (path.Length == 0) continue;

                string[] segments = path.Split('/');
                string parentPath = string.Empty;
                foreach (string segment in segments)
                {
                    parentPath = parentPath.Length == 0 ? segment : parentPath + "/" + segment;
                    int currentCount;
                    groupCounts.TryGetValue(parentPath, out currentCount);
                    groupCounts[parentPath] = currentCount + 1;
                }
            }

            groupBox.DropIndicatorIndex = -1;
            groupBox.BeginUpdate();
            try
            {
                groupBox.Items.Clear();
                HashSet<string> addedGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string group in _structure.Groups)
                {
                    string groupName = GroupPath.Normalize(group);
                    if (groupName.Length == 0 || !addedGroups.Add(groupName))
                        continue;

                    int appCount;
                    groupCounts.TryGetValue(groupName, out appCount);
                    string subtitle = appCount == 0 ? "No applications" :
                        appCount == 1 ? "1 application in this group tree" : appCount + " applications in this group tree";
                    int index = groupBox.Items.Add(new GroupListEntry(groupName, subtitle));
                    if (string.Equals(groupName, GroupPath.Normalize(selectedGroup), StringComparison.OrdinalIgnoreCase))
                        groupBox.SelectedIndex = index;
                }
            }
            finally
            {
                groupBox.EndUpdate();
            }

            int count = groupBox.Items.Count;
            btnRemove.Enabled = groupBox.SelectedIndex >= 0;
            btnSort.Enabled = count > 1;
            lblNoGroups.Visible = count == 0;
            lblGroupCount.Text = count == 1 ? "1 group" : count + " groups";
        }

        private void groupBox_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                ResetGroupDrag();
                return;
            }

            _groupDragSourceIndex = groupBox.IndexFromPoint(e.Location);
            _groupDragStartPoint = e.Location;
            _groupDropBoundaryIndex = -1;
            _groupDragging = false;
            groupBox.DropIndicatorIndex = -1;
        }

        private void groupBox_MouseMove(object sender, MouseEventArgs e)
        {
            if (_groupDragSourceIndex < 0 || (e.Button & MouseButtons.Left) == 0)
                return;

            if (!_groupDragging)
            {
                Size dragSize = SystemInformation.DragSize;
                Rectangle dragBounds = new Rectangle(
                    _groupDragStartPoint.X - dragSize.Width / 2,
                    _groupDragStartPoint.Y - dragSize.Height / 2,
                    dragSize.Width, dragSize.Height);
                if (dragBounds.Contains(e.Location))
                    return;

                if (_groupDragSourceIndex >= groupBox.Items.Count)
                {
                    ResetGroupDrag();
                    return;
                }

                _groupDragging = true;
                groupBox.SelectedIndex = _groupDragSourceIndex;
                groupBox.Cursor = Cursors.SizeNS;
            }

            int boundary = GetGroupDropBoundary(e.Location);
            if (_groupDropBoundaryIndex == boundary) return;

            _groupDropBoundaryIndex = boundary;
            groupBox.DropIndicatorIndex = boundary;
        }

        private void groupBox_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            if (_groupDragging)
                ReorderGroupTree(_groupDragSourceIndex, GetGroupDropBoundary(e.Location));

            ResetGroupDrag();
        }

        private int GetGroupDropBoundary(Point location)
        {
            int count = groupBox.Items.Count;
            if (count == 0) return 0;

            for (int i = 0; i < count; i++)
            {
                Rectangle bounds = groupBox.GetItemRectangle(i);
                if (location.Y < bounds.Top + bounds.Height / 2)
                    return i;
            }

            return count;
        }

        private void ReorderGroupTree(int sourceIndex, int insertionBoundary)
        {
            if (sourceIndex < 0 || sourceIndex >= groupBox.Items.Count)
                return;

            GroupListEntry draggedEntry = groupBox.Items[sourceIndex] as GroupListEntry;
            if (draggedEntry == null) return;

            string root = draggedEntry.Title;
            List<string> displayedOrder = groupBox.Items.Cast<GroupListEntry>()
                .Select(delegate (GroupListEntry entry) { return entry.Title; })
                .ToList();
            HashSet<string> subtree = new HashSet<string>(
                displayedOrder.Where(delegate (string path) { return GroupPath.IsSameOrDescendant(path, root); }),
                StringComparer.OrdinalIgnoreCase);
            if (subtree.Count == 0) return;

            int boundary = Math.Max(0, Math.Min(insertionBoundary, displayedOrder.Count));
            List<string> movingDisplay = displayedOrder
                .Where(delegate (string path) { return subtree.Contains(path); })
                .ToList();
            List<string> remainingDisplay = displayedOrder
                .Where(delegate (string path) { return !subtree.Contains(path); })
                .ToList();
            int remainingBoundary = displayedOrder.Take(boundary)
                .Count(delegate (string path) { return !subtree.Contains(path); });
            remainingBoundary = Math.Max(0, Math.Min(remainingBoundary, remainingDisplay.Count));

            List<string> reorderedDisplay = new List<string>(remainingDisplay);
            reorderedDisplay.InsertRange(remainingBoundary, movingDisplay);
            if (reorderedDisplay.SequenceEqual(displayedOrder, StringComparer.OrdinalIgnoreCase))
                return;

            List<string> previousGroups = _structure.Groups.ToList();
            List<string> movingStored = previousGroups
                .Where(delegate (string path) { return GroupPath.IsSameOrDescendant(path, root); })
                .ToList();
            if (movingStored.Count == 0) return;

            List<string> remainingStored = previousGroups
                .Where(delegate (string path) { return !GroupPath.IsSameOrDescendant(path, root); })
                .ToList();

            int storedInsertionIndex = remainingStored.Count;
            if (remainingBoundary < remainingDisplay.Count)
            {
                string nextVisibleGroup = remainingDisplay[remainingBoundary];
                int nextStoredIndex = remainingStored.FindIndex(delegate (string path)
                {
                    return string.Equals(GroupPath.Normalize(path), nextVisibleGroup,
                        StringComparison.OrdinalIgnoreCase);
                });
                if (nextStoredIndex >= 0)
                    storedInsertionIndex = nextStoredIndex;
            }

            remainingStored.InsertRange(storedInsertionIndex, movingStored);
            _structure.Groups = remainingStored;
            if (!SaveAppsStructure())
            {
                _structure.Groups = previousGroups;
                RefreshGroups(root);
                return;
            }

            RefreshGroups(root);
        }

        private void ResetGroupDrag()
        {
            _groupDragSourceIndex = -1;
            _groupDropBoundaryIndex = -1;
            _groupDragging = false;
            if (groupBox != null)
            {
                groupBox.DropIndicatorIndex = -1;
                groupBox.Cursor = Cursors.Default;
            }
        }

        private void GroupsForm_Shown(object sender, EventArgs e)
        {
            Fluent.SetPlaceholder(txtGroup, "e.g. Work/Design");
            txtGroup.Focus();
        }

        private bool SaveAppsStructure()
        {
            try
            {
                AppDataStore.SaveAppsStructure(_structure);
                return true;
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, "Mint could not save the group changes.\n\n" + ex.Message,
                    "Unable to save", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void btnAddItem_Click(object sender, EventArgs e)
        {
            string group;
            string error;
            if (!GroupPath.TryNormalize(txtGroup.Text, out group, out error))
            {
                FluentMessageBox.Show(this, error, "Invalid group path", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtGroup.Focus();
                return;
            }

            if (_structure.Groups.Any(delegate (string existing)
            {
                return string.Equals(GroupPath.Normalize(existing), group, StringComparison.OrdinalIgnoreCase);
            }))
            {
                FluentMessageBox.Show(this, "A group with this path already exists.", "Duplicate group",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtGroup.SelectAll();
                txtGroup.Focus();
                return;
            }

            _structure.Groups.Add(group);
            if (!SaveAppsStructure())
            {
                _structure.Groups.RemoveAt(_structure.Groups.Count - 1);
                return;
            }

            txtGroup.Clear();
            RefreshGroups(group);
            txtGroup.Focus();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnSort_Click(object sender, EventArgs e)
        {
            GroupListEntry selected = groupBox.SelectedItem as GroupListEntry;
            string selectedGroup = selected == null ? null : selected.Title;
            List<string> previous = _structure.Groups.ToList();
            _structure.Groups = _structure.Groups
                .Select(delegate (string group) { return GroupPath.Normalize(group); })
                .Where(delegate (string group) { return group.Length > 0; })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(delegate (string group) { return group; }, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (!SaveAppsStructure())
            {
                _structure.Groups = previous;
                return;
            }

            RefreshGroups(selectedGroup);
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            int selectedIndex = groupBox.SelectedIndex;
            if (selectedIndex < 0)
                return;

            GroupListEntry selected = groupBox.SelectedItem as GroupListEntry;
            if (selected == null) return;
            string group = selected.Title;
            if (FluentMessageBox.Show(this,
                "Remove '" + group + "' and its nested groups? Applications in those groups will remain in Mint but become ungrouped.",
                "Remove group", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            List<string> previousGroups = _structure.Groups.ToList();
            List<KeyValuePair<App, string>> affectedApps = _structure.Apps
                .Where(delegate (App app)
                {
                    return app != null && GroupPath.IsSameOrDescendant(app.AppGroup, group);
                })
                .Select(delegate (App app) { return new KeyValuePair<App, string>(app, app.AppGroup); })
                .ToList();

            _structure.Groups.RemoveAll(delegate (string item)
            {
                return GroupPath.IsSameOrDescendant(item, group);
            });
            foreach (KeyValuePair<App, string> pair in affectedApps)
                pair.Key.AppGroup = string.Empty;

            if (!SaveAppsStructure())
            {
                _structure.Groups = previousGroups;
                foreach (KeyValuePair<App, string> pair in affectedApps)
                    pair.Key.AppGroup = pair.Value;
                return;
            }

            RefreshGroups();
            if (groupBox.Items.Count > 0)
                groupBox.SelectedIndex = Math.Min(selectedIndex, groupBox.Items.Count - 1);
        }

        private void groupBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            btnRemove.Enabled = groupBox.SelectedIndex >= 0;
        }
        private sealed class GroupListEntry : IMoonListRow {
            internal GroupListEntry(string title, string subtitle)
            {
                Title = title;
                Subtitle = subtitle;
            }

            public string Title { get; private set; }
            public string Subtitle { get; private set; }
            public string Glyph { get { return Fluent.Glyphs.Tag; } }
            public string IconCacheKey { get { return string.Empty; } }

            public override string ToString()
            {
                return Title;
            }
        }

    }
}
