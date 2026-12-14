using Mint.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Mint {
    public partial class MainForm {
        private void btnDiscover_Click(object sender, EventArgs e)
        {
            if (_bulkImportActive)
                return;

            if (_AppsStructure == null)
                _AppsStructure = new AppsStructure();
            if (_AppsStructure.Apps == null)
                _AppsStructure.Apps = new List<App>();

            using (DiscoverAppsForm form = new DiscoverAppsForm(_AppsStructure))
            {
                if (form.ShowDialog(this) != DialogResult.OK || form.SelectedApps == null || form.SelectedApps.Count == 0)
                    return;

                List<App> imported = new List<App>(form.SelectedApps.Count);
                HashSet<string> titles = new HashSet<string>(
                    _AppsStructure.Apps.Where(app => app != null).Select(GetAppTitle),
                    StringComparer.OrdinalIgnoreCase);
                HashSet<string> paths = new HashSet<string>(
                    _AppsStructure.Apps.Where(app => app != null)
                        .Select(app => PathComparisonKey(app.AppLink))
                        .Where(path => path.Length > 0),
                    StringComparer.OrdinalIgnoreCase);

                foreach (InstalledAppCandidate candidate in form.SelectedApps)
                {
                    if (candidate == null || string.IsNullOrWhiteSpace(candidate.ExecutablePath) ||
                        !string.Equals(Path.GetExtension(candidate.ExecutablePath), ".exe", StringComparison.OrdinalIgnoreCase) ||
                        !File.Exists(candidate.ExecutablePath))
                        continue;

                    string title = Utilities.FormatDisplayName(candidate.DisplayName);
                    string path = PathComparisonKey(candidate.ExecutablePath);
                    if (title.Length == 0 || path.Length == 0 || !titles.Add(title) || !paths.Add(path))
                        continue;

                    imported.Add(new App
                    {
                        AppTitle = title,
                        AppLink = path,
                        AppParams = candidate.Arguments ?? string.Empty,
                        AppGroup = GroupPath.Normalize(form.SelectedGroup)
                    });
                }

                if (imported.Count == 0)
                {
                    FluentMessageBox.Show(this,
                        "None of the selected applications could be added. They may already exist in Mint or their executable paths may have changed.",
                        "No applications added", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                _AppsStructure.Apps.AddRange(imported);
                if (!SaveAppsStructure(true))
                {
                    _AppsStructure.Apps.RemoveRange(_AppsStructure.Apps.Count - imported.Count, imported.Count);
                    return;
                }

                RefreshAppList(imported[imported.Count - 1]);
                BuildLauncherMenu();
                txtAppLink.Focus();
            }
        }
    }
}
