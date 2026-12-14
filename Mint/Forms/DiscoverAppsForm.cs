using Mint.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mint {
    internal sealed partial class DiscoverAppsForm : Form {
        private readonly AppsStructure _structure;
        private readonly List<CandidateListItem> _visibleItems = new List<CandidateListItem>();
        private readonly HashSet<InstalledAppCandidate> _selectedCandidates = new HashSet<InstalledAppCandidate>();
        private readonly Dictionary<InstalledAppCandidate, CandidateState> _candidateStates =
            new Dictionary<InstalledAppCandidate, CandidateState>();
        private IList<InstalledAppCandidate> _candidates = new List<InstalledAppCandidate>();
        private CancellationTokenSource _scanCancellation;
        private bool _selectionUpdate;
        private bool _rebuildingRows;
        private bool _scanning;
        private Exception _scanError;

        internal IList<InstalledAppCandidate> SelectedApps { get; private set; }

        internal bool UseSuggestedGroups
        {
            get
            {
                GroupChoice choice = groupSelector.SelectedItem as GroupChoice;
                return choice != null && choice.UseSuggestions;
            }
        }

        internal string SelectedGroup
        {
            get
            {
                GroupChoice choice = groupSelector.SelectedItem as GroupChoice;
                return choice == null ? string.Empty : choice.TargetGroupPath;
            }
        }

        internal DiscoverAppsForm(AppsStructure structure)
        {
            _structure = structure ?? new AppsStructure();
            SelectedApps = new List<InstalledAppCandidate>();

            InitializeComponent();
            PopulateGroups();
            groupSelector.SelectedIndexChanged += groupSelector_SelectedIndexChanged;
            Options.ApplyTheme(this);

            Shown += DiscoverAppsForm_Shown;
            FormClosing += DiscoverAppsForm_FormClosing;
            AppIconCache.IconUpdated += AppIconCache_IconUpdated;
        }

        private async void DiscoverAppsForm_Shown(object sender, EventArgs e)
        {
            await ScanAsync();
        }

        private void DiscoverAppsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_scanCancellation != null)
                _scanCancellation.Cancel();
        }

        private async Task ScanAsync()
        {
            if (_scanning || IsDisposed)
                return;

            _scanning = true;
            _scanError = null;
            _selectedCandidates.Clear();
            _scanCancellation = new CancellationTokenSource();
            SetScanningState(true);

            try
            {
                _candidates = await InstalledAppDiscoveryService.DiscoverAsync(_scanCancellation.Token);
                if (IsDisposed)
                    return;

                RebuildCandidateRows();
            }
            catch (OperationCanceledException)
            {
                // Closing the dialog cancels discovery without displaying an error.
            }
            catch (Exception ex)
            {
                _scanError = ex;
                _candidates = new List<InstalledAppCandidate>();
                if (!IsDisposed)
                    RebuildCandidateRows();
            }
            finally
            {
                if (_scanCancellation != null)
                {
                    _scanCancellation.Dispose();
                    _scanCancellation = null;
                }

                _scanning = false;
                if (!IsDisposed)
                    SetScanningState(false);
            }
        }

        private void SetScanningState(bool scanning)
        {
            searchBox.Enabled = !scanning;
            chkHideNotReady.Enabled = !scanning;
            candidateList.Enabled = !scanning;
            btnSelectReady.Enabled = !scanning && _visibleItems.Any(item => item.State == CandidateState.Ready);
            btnRescan.Enabled = !scanning;
            btnLocateTarget.Enabled = !scanning && CanLocateSelectedCandidate();
            btnAddSelected.Enabled = !scanning && CountSelectedReady() > 0 && CountSelectedNeedsAttention() == 0;

            if (scanning)
            {
                lblResultCount.Text = "Scanning…";
                lblEmptyState.HintText = "Discovering applications";
                lblEmptyState.Text = "Discovering applications";
                lblEmptyState.Subtitle = "Checking Start Menu shortcuts and Windows application registrations.";
                lblEmptyState.Visible = true;
                candidateList.Visible = false;
            }
            else if (_scanError != null)
            {
                lblResultCount.Text = "Discovery unavailable";
                lblEmptyState.HintText = "Could not discover applications";
                lblEmptyState.Text = "Could not discover applications";
                lblEmptyState.Subtitle = _scanError.Message;
                lblEmptyState.Visible = true;
                candidateList.Visible = false;
            }
        }

        private void PopulateGroups()
        {
            groupSelector.BeginUpdate();
            try
            {
                groupSelector.Items.Clear();
                groupSelector.NoneText = "No group";
                groupSelector.PlaceholderText = "No group";
                groupSelector.Items.Add(new GroupChoice("Suggested groups (automatic)", string.Empty, true));

                if (_structure.Groups != null)
                {
                    HashSet<string> added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string value in _structure.Groups)
                    {
                        string group = GroupPath.Normalize(value);
                        if (group.Length > 0 && added.Add(group))
                            groupSelector.Items.Add(new GroupChoice(group, group, false));
                    }
                }

                groupSelector.SelectedIndex = 0;
            }
            finally
            {
                groupSelector.EndUpdate();
            }
        }

        private void RebuildCandidateRows(InstalledAppCandidate selectedCandidate = null)
        {
            if (selectedCandidate != null)
                _selectedCandidates.Add(selectedCandidate);

            _visibleItems.Clear();
            List<CandidateListItem> allItems = CreateCandidateRows();
            _rebuildingRows = true;
            candidateList.BeginUpdate();
            try
            {
                candidateList.Items.Clear();
                foreach (CandidateListItem item in allItems)
                {
                    if (chkHideNotReady.Checked && item.State != CandidateState.Ready)
                        continue;

                    string search = searchBox.Text.Trim();
                    if (search.Length > 0 && !item.Matches(search))
                        continue;

                    _visibleItems.Add(item);
                    int index = candidateList.Items.Add(item);
                    if (item.IsSelectable && _selectedCandidates.Contains(item.Candidate))
                        candidateList.SetSelected(index, true);

                    if (!string.IsNullOrWhiteSpace(item.Candidate.ExecutablePath))
                    {
                        string identity = AppIconCache.GetPathIdentity(item.Candidate.ExecutablePath);
                        if (identity.Length > 0)
                            AppIconCache.QueueRefreshByIdentity(identity, item.IconCacheKey);
                    }
                }
            }
            finally
            {
                try
                {
                    candidateList.EndUpdate();
                    candidateList.PrepareGroupBadgeMetrics();
                }
                finally
                {
                    _rebuildingRows = false;
                }
            }

            int ready = allItems.Count(item => item.State == CandidateState.Ready);
            int alreadyAdded = allItems.Count(item => item.State == CandidateState.AlreadyInMint);
            int needsAttention = allItems.Count(item => item.State == CandidateState.NeedsAttention);
            int conflicts = allItems.Count(item => item.State == CandidateState.NameConflict);
            lblResultCount.Text = string.Format("{0} found · {1} ready", _candidates.Count, ready);
            lblDescription.Text = string.Format(
                "Group suggestions are shown on each app. {0} already in Mint · {1} need attention · {2} name conflicts.",
                alreadyAdded, needsAttention, conflicts);

            bool hasRows = candidateList.Items.Count > 0;
            candidateList.Visible = hasRows;
            lblEmptyState.Visible = !hasRows;
            if (!hasRows)
            {
                if (_scanError != null)
                {
                    lblEmptyState.HintText = "Could not discover applications";
                    lblEmptyState.Text = "Could not discover applications";
                    lblEmptyState.Subtitle = _scanError.Message;
                }
                else if (_candidates.Count == 0)
                {
                    lblEmptyState.HintText = "No applications found";
                    lblEmptyState.Text = "No applications found";
                    lblEmptyState.Subtitle = "Mint looks for executable Start Menu shortcuts and registered Windows applications.";
                }
                else if (chkHideNotReady.Checked && allItems.All(item => item.State != CandidateState.Ready))
                {
                    lblEmptyState.HintText = "No ready applications";
                    lblEmptyState.Text = "No ready applications";
                    lblEmptyState.Subtitle = "Turn off Hide not ready to review applications that need attention or are already in Mint.";
                }
                else
                {
                    lblEmptyState.HintText = "No matching applications";
                    lblEmptyState.Text = "No matching applications";
                    lblEmptyState.Subtitle = "Try a different search term.";
                }
            }

            UpdateSelectionSummary();
        }

        private List<CandidateListItem> CreateCandidateRows()
        {
            List<CandidateListItem> rows = new List<CandidateListItem>(_candidates.Count);
            _candidateStates.Clear();
            HashSet<string> existingPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> existingTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (_structure.Apps != null)
            {
                foreach (App app in _structure.Apps)
                {
                    if (app == null)
                        continue;

                    string path = GetPathKey(app.AppLink);
                    if (path.Length > 0)
                        existingPaths.Add(path);

                    string title = GetAppTitle(app);
                    if (title.Length > 0)
                        existingTitles.Add(title);
                }
            }

            HashSet<string> discoveredPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> discoveredTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (InstalledAppCandidate candidate in _candidates)
            {
                CandidateState state;
                string path = GetPathKey(candidate.ExecutablePath);
                string title = Utilities.FormatDisplayName(candidate.DisplayName).Trim();

                if (path.Length == 0 || !File.Exists(path))
                {
                    state = CandidateState.NeedsAttention;
                }
                else if (existingPaths.Contains(path) || discoveredPaths.Contains(path))
                {
                    state = CandidateState.AlreadyInMint;
                }
                else if (title.Length == 0 || existingTitles.Contains(title) || discoveredTitles.Contains(title))
                {
                    state = CandidateState.NameConflict;
                }
                else
                {
                    discoveredPaths.Add(path);
                    discoveredTitles.Add(title);
                    state = CandidateState.Ready;
                }

                _candidateStates[candidate] = state;
                string assignedGroup = UseSuggestedGroups
                    ? InstalledAppGroupClassifier.Suggest(candidate)
                    : SelectedGroup;
                CandidateListItem row = new CandidateListItem(candidate, state, assignedGroup);
                if (!row.IsSelectable)
                    _selectedCandidates.Remove(candidate);
                rows.Add(row);
            }

            return rows;
        }

        private void searchBox_TextChanged(object sender, EventArgs e)
        {
            RebuildCandidateRows();
        }

        private void groupSelector_SelectedIndexChanged(object sender, EventArgs e)
        {
            RebuildCandidateRows();
        }

        private void chkHideNotReady_CheckedChanged(object sender, EventArgs e)
        {
            if (chkHideNotReady.Checked)
            {
                _selectedCandidates.RemoveWhere(candidate =>
                {
                    CandidateState state;
                    return !_candidateStates.TryGetValue(candidate, out state) || state != CandidateState.Ready;
                });
            }

            RebuildCandidateRows();
        }

        private void candidateList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_rebuildingRows)
                return;

            if (!_selectionUpdate)
            {
                _selectionUpdate = true;
                try
                {
                    for (int i = candidateList.SelectedIndices.Count - 1; i >= 0; i--)
                    {
                        int index = candidateList.SelectedIndices[i];
                        CandidateListItem item = candidateList.Items[index] as CandidateListItem;
                        if (item != null && !item.IsSelectable)
                            candidateList.SetSelected(index, false);
                    }

                    // Update only the visible subset so selections survive search filtering.
                    foreach (CandidateListItem item in _visibleItems)
                        _selectedCandidates.Remove(item.Candidate);

                    foreach (object value in candidateList.SelectedItems)
                    {
                        CandidateListItem item = value as CandidateListItem;
                        if (item != null && item.IsSelectable)
                            _selectedCandidates.Add(item.Candidate);
                    }
                }
                finally
                {
                    _selectionUpdate = false;
                }
            }

            UpdateSelectionSummary();
        }

        private void btnSelectReady_Click(object sender, EventArgs e)
        {
            _selectionUpdate = true;
            try
            {
                candidateList.ClearSelected();
                _selectedCandidates.Clear();

                for (int i = 0; i < candidateList.Items.Count; i++)
                {
                    CandidateListItem item = candidateList.Items[i] as CandidateListItem;
                    if (item != null && item.State == CandidateState.Ready)
                    {
                        candidateList.SetSelected(i, true);
                        _selectedCandidates.Add(item.Candidate);
                    }
                }
            }
            finally
            {
                _selectionUpdate = false;
            }

            UpdateSelectionSummary();
        }

        private void btnRescan_Click(object sender, EventArgs e)
        {
            if (searchBox.TextLength > 0)
                searchBox.Clear();
            ScanAsync();
        }

        private void btnLocateTarget_Click(object sender, EventArgs e)
        {
            InstalledAppCandidate selected = GetSingleSelectedNeedsAttentionCandidate();
            if (selected == null)
                return;

            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Locate application executable";
                dialog.Filter = "Applications and shortcuts|*.exe;*.lnk|Applications|*.exe|Shortcuts|*.lnk";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                string executablePath = dialog.FileName;
                string arguments = string.Empty;
                string error;
                using (ShortcutResolver resolver = new ShortcutResolver())
                {
                    if (!resolver.TryResolve(dialog.FileName, ref arguments, out executablePath, out error))
                    {
                        FluentMessageBox.Show(this, "Mint could not resolve the selected shortcut.\n\n" + error,
                            "Invalid application", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                if (!string.Equals(Path.GetExtension(executablePath), ".exe", StringComparison.OrdinalIgnoreCase) ||
                    !File.Exists(executablePath))
                {
                    FluentMessageBox.Show(this, "Select an existing Windows executable (.exe).",
                        "Invalid application", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                selected.ExecutablePath = Path.GetFullPath(executablePath);
                selected.Arguments = arguments;
                RebuildCandidateRows(selected);
            }
        }

        private void btnAddSelected_Click(object sender, EventArgs e)
        {
            List<InstalledAppCandidate> selected = GetSelectedReadyCandidates();
            if (selected.Count == 0)
                return;

            SelectedApps = selected;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void UpdateSelectionSummary()
        {
            int selectedCount = _selectedCandidates.Count;
            int readyCount = CountSelectedReady();
            int needsAttentionCount = CountSelectedNeedsAttention();

            if (selectedCount == 0)
                lblSelectionSummary.Text = "Click an application to add it or remove it from the selection.";
            else if (needsAttentionCount > 0)
                lblSelectionSummary.Text = "Locate or deselect unresolved items.";
            else
                lblSelectionSummary.Text = string.Format("{0} applications ready to add.", readyCount);

            btnAddSelected.Text = readyCount > 0 ? "Add selected (" + readyCount + ")" : "Add selected";
            btnAddSelected.Enabled = !_scanning && readyCount > 0 && needsAttentionCount == 0;
            btnLocateTarget.Enabled = !_scanning && CanLocateSelectedCandidate();
            btnSelectReady.Enabled = !_scanning && _visibleItems.Any(item => item.State == CandidateState.Ready);
        }

        private int CountSelectedReady()
        {
            int count = 0;
            foreach (InstalledAppCandidate candidate in _selectedCandidates)
            {
                CandidateState state;
                if (_candidateStates.TryGetValue(candidate, out state) && state == CandidateState.Ready)
                    count++;
            }
            return count;
        }

        private int CountSelectedNeedsAttention()
        {
            int count = 0;
            foreach (InstalledAppCandidate candidate in _selectedCandidates)
            {
                CandidateState state;
                if (_candidateStates.TryGetValue(candidate, out state) && state == CandidateState.NeedsAttention)
                    count++;
            }
            return count;
        }

        private bool CanLocateSelectedCandidate()
        {
            return GetSingleSelectedNeedsAttentionCandidate() != null;
        }

        private InstalledAppCandidate GetSingleSelectedNeedsAttentionCandidate()
        {
            if (CountSelectedNeedsAttention() != 1)
                return null;

            foreach (InstalledAppCandidate candidate in _selectedCandidates)
            {
                CandidateState state;
                if (_candidateStates.TryGetValue(candidate, out state) && state == CandidateState.NeedsAttention)
                    return candidate;
            }

            return null;
        }

        private List<InstalledAppCandidate> GetSelectedReadyCandidates()
        {
            List<InstalledAppCandidate> selected = new List<InstalledAppCandidate>();
            foreach (InstalledAppCandidate candidate in _candidates)
            {
                CandidateState state;
                if (_selectedCandidates.Contains(candidate) &&
                    _candidateStates.TryGetValue(candidate, out state) && state == CandidateState.Ready)
                    selected.Add(candidate);
            }
            return selected;
        }

        private void AppIconCache_IconUpdated(string executablePath)
        {
            if (IsDisposed || !IsHandleCreated || string.IsNullOrWhiteSpace(executablePath))
                return;

            string identity = AppIconCache.GetPathIdentity(executablePath);
            string cacheKey = AppIconCache.GetCacheKeyForIdentity(identity);
            if (cacheKey.Length == 0)
                return;

            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed || candidateList.IsDisposed || !candidateList.IsHandleCreated)
                        return;

                    // Icon extraction runs asynchronously. Repaint only the matching visible
                    // row instead of invalidating the entire native list while it is scrolling.
                    for (int i = 0; i < _visibleItems.Count; i++)
                    {
                        if (!string.Equals(_visibleItems[i].IconCacheKey, cacheKey,
                            StringComparison.OrdinalIgnoreCase))
                            continue;

                        Rectangle itemBounds = candidateList.GetItemRectangle(i);
                        Rectangle dirtyBounds = Rectangle.Intersect(itemBounds, candidateList.ClientRectangle);
                        if (!dirtyBounds.IsEmpty)
                            candidateList.Invalidate(dirtyBounds, false);
                        break;
                    }
                });
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_scanCancellation != null)
                {
                    try { _scanCancellation.Cancel(); }
                    catch (ObjectDisposedException) { }
                }

                AppIconCache.IconUpdated -= AppIconCache_IconUpdated;
                if (components != null)
                    components.Dispose();
            }

            base.Dispose(disposing);
        }

        private static string GetPathKey(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            try
            {
                return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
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

        private static string GetAppTitle(App app)
        {
            if (app == null)
                return string.Empty;

            if (!string.IsNullOrWhiteSpace(app.AppTitle))
                return app.AppTitle.Trim();

            try
            {
                return string.IsNullOrWhiteSpace(app.AppLink)
                    ? string.Empty
                    : Path.GetFileNameWithoutExtension(app.AppLink);
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
            catch (NotSupportedException)
            {
                return string.Empty;
            }
        }

        private enum CandidateState {
            Ready,
            AlreadyInMint,
            NameConflict,
            NeedsAttention
        }

        private sealed class GroupChoice {
            internal readonly string DisplayName;
            internal readonly string TargetGroupPath;
            internal readonly bool UseSuggestions;

            internal GroupChoice(string displayName, string groupPath, bool useSuggestions)
            {
                DisplayName = displayName ?? string.Empty;
                TargetGroupPath = GroupPath.Normalize(groupPath);
                UseSuggestions = useSuggestions;
            }

            public override string ToString()
            {
                return DisplayName;
            }
        }

        private sealed class CandidateListItem : IMoonListItem, IMoonListGroupedRow {
            internal readonly InstalledAppCandidate Candidate;
            internal readonly CandidateState State;
            internal readonly string AssignedGroup;

            internal CandidateListItem(InstalledAppCandidate candidate, CandidateState state, string assignedGroup)
            {
                Candidate = candidate;
                State = state;
                AssignedGroup = GroupPath.Normalize(assignedGroup);
                string identity = AppIconCache.GetPathIdentity(candidate.ExecutablePath);
                IconCacheKey = AppIconCache.GetCacheKeyForIdentity(identity);
            }

            public bool IsAvailable
            {
                get { return State != CandidateState.AlreadyInMint && State != CandidateState.NameConflict; }
            }

            internal bool IsSelectable
            {
                get { return State == CandidateState.Ready || State == CandidateState.NeedsAttention; }
            }

            public string Title { get { return Candidate.DisplayName ?? string.Empty; } }

            public string Subtitle
            {
                get
                {
                    List<string> details = new List<string>();
                    if (!string.IsNullOrWhiteSpace(Candidate.Publisher))
                        details.Add(Candidate.Publisher);
                    if (!string.IsNullOrWhiteSpace(Candidate.Version))
                        details.Add("Version " + Candidate.Version);
                    if (!string.IsNullOrWhiteSpace(Candidate.Source))
                        details.Add(Candidate.Source);
                    string location = !string.IsNullOrWhiteSpace(Candidate.ExecutablePath)
                        ? Candidate.ExecutablePath
                        : !string.IsNullOrWhiteSpace(Candidate.ShortcutPath)
                            ? Candidate.ShortcutPath
                            : Candidate.InstallLocation;
                    if (!string.IsNullOrWhiteSpace(location))
                        details.Add(location);
                    return string.Join("  ·  ", details);
                }
            }

            public string Glyph { get { return State == CandidateState.NeedsAttention ? Fluent.Glyphs.Warning : Fluent.Glyphs.AppFile; } }
            public string IconCacheKey { get; private set; }
            public string GroupBadgeLabel
            {
                get
                {
                    switch (State)
                    {
                        case CandidateState.AlreadyInMint: return "IN MINT";
                        case CandidateState.NameConflict: return "NAME CONFLICT";
                        case CandidateState.NeedsAttention: return "LOCATE";
                        default: return AssignedGroup.ToUpperInvariant();
                    }
                }
            }

            internal bool Matches(string search)
            {
                return Contains(Candidate.DisplayName, search) || Contains(Candidate.Publisher, search) ||
                    Contains(Candidate.Version, search) || Contains(Candidate.Source, search) ||
                    Contains(Candidate.ExecutablePath, search) || Contains(Candidate.ShortcutPath, search) ||
                    Contains(Candidate.InstallLocation, search);
            }

            public override string ToString()
            {
                return Title;
            }

            private static bool Contains(string value, string search)
            {
                return !string.IsNullOrEmpty(value) &&
                    value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }
    }
}
