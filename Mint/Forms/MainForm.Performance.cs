using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Mint.Services;

namespace Mint
{
    public partial class MainForm
    {
        private bool _startupUiReady;
        private bool _shortcutAvailabilityScanRunning;
        private bool _shortcutAvailabilityScanRequested;
        private volatile bool _shortcutAvailabilityScanStopping;

        private void QueueVisibleAppIcons()
        {
            if (listApps == null || listApps.IsDisposed)
                return;

            foreach (object item in listApps.Items)
            {
                AppListEntry entry = item as AppListEntry;
                if (entry != null && entry.IsAvailable && entry.IconCacheKey.Length > 0)
                    AppIconCache.QueueRefreshByIdentity(entry.PathIdentity, entry.IconCacheKey);
            }
        }

        private void QueueShortcutAvailabilityScan()
        {
            if (!_startupUiReady || _shortcutAvailabilityScanStopping ||
                _AppsStructure == null || _AppsStructure.Apps == null)
                return;

            if (_shortcutAvailabilityScanRunning)
            {
                _shortcutAvailabilityScanRequested = true;
                return;
            }

            DateTime now = DateTime.UtcNow;
            List<ShortcutAvailabilityRequest> requests = new List<ShortcutAvailabilityRequest>();
            HashSet<string> queuedIdentities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (App app in _AppsStructure.Apps)
            {
                if (app == null || string.IsNullOrWhiteSpace(app.AppLink) || !IsShortcutPath(app.AppLink))
                    continue;

                string identity = AppIconCache.GetPathIdentity(app.AppLink);
                if (identity.Length == 0 || !queuedIdentities.Add(identity))
                    continue;

                AvailabilityEntry cached;
                if (_availabilityCache.TryGetValue(identity, out cached) &&
                    cached.ShortcutTargetValidated && now - cached.CheckedUtc < TimeSpan.FromSeconds(5))
                    continue;

                requests.Add(new ShortcutAvailabilityRequest(app.AppLink, identity));
            }

            if (requests.Count == 0)
            {
                _shortcutAvailabilityScanRequested = false;
                return;
            }

            _shortcutAvailabilityScanRunning = true;
            _shortcutAvailabilityScanRequested = false;

            System.Threading.Thread worker = new System.Threading.Thread(
                new System.Threading.ThreadStart(delegate { ScanShortcutAvailability(requests); }))
            {
                IsBackground = true,
                Name = "Mint shortcut availability"
            };
            worker.SetApartmentState(System.Threading.ApartmentState.STA);
            try
            {
                worker.Start();
            }
            catch
            {
                _shortcutAvailabilityScanRunning = false;
                _shortcutAvailabilityScanRequested = false;
            }
        }

        private void ScanShortcutAvailability(IList<ShortcutAvailabilityRequest> requests)
        {
            List<ShortcutAvailabilityResult> results = new List<ShortcutAvailabilityResult>(requests.Count);
            try
            {
                using (ShortcutResolver resolver = new ShortcutResolver())
                {
                    foreach (ShortcutAvailabilityRequest request in requests)
                    {
                        if (_shortcutAvailabilityScanStopping)
                            break;

                        bool available = File.Exists(request.Path);
                        if (available)
                        {
                            string targetPath = request.Path;
                            string parameters = string.Empty;
                            string error;
                            bool resolved = resolver.TryResolve(request.Path, ref parameters, out targetPath, out error);
                            available = resolved
                                ? File.Exists(targetPath)
                                : error == null || !error.StartsWith(
                                    "The shortcut target could not be found.", StringComparison.Ordinal);
                        }

                        results.Add(new ShortcutAvailabilityResult(request.Identity, available));
                    }
                }
            }
            catch
            {
                // A failed WSH inspection is not proof that a shortcut is broken. Leave
                // unresolved entries provisionally available and allow ShellExecute to decide.
            }

            if (_shortcutAvailabilityScanStopping)
                return;

            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed)
                        return;

                    DateTime checkedUtc = DateTime.UtcNow;
                    foreach (ShortcutAvailabilityResult result in results)
                        _availabilityCache[result.Identity] = new AvailabilityEntry(
                            result.Available, checkedUtc, true);

                    if (results.Count > 0)
                    {
                        RefreshAppList(GetSelectedApp());
                        BuildLauncherMenu();
                    }

                    bool scanAgain = _shortcutAvailabilityScanRequested;
                    _shortcutAvailabilityScanRunning = false;
                    _shortcutAvailabilityScanRequested = false;
                    if (scanAgain)
                        QueueShortcutAvailabilityScan();
                });
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private sealed class ShortcutAvailabilityRequest
        {
            internal readonly string Path;
            internal readonly string Identity;

            internal ShortcutAvailabilityRequest(string path, string identity)
            {
                Path = path;
                Identity = identity;
            }
        }

        private sealed class ShortcutAvailabilityResult
        {
            internal readonly string Identity;
            internal readonly bool Available;

            internal ShortcutAvailabilityResult(string identity, bool available)
            {
                Identity = identity;
                Available = available;
            }
        }
    }
}
