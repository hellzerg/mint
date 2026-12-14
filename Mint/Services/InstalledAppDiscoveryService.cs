using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace Mint.Services {
    internal sealed class InstalledAppCandidate {
        internal string DisplayName { get; set; }
        internal string Publisher { get; set; }
        internal string Version { get; set; }
        internal string Source { get; set; }
        internal string ExecutablePath { get; set; }
        internal string Arguments { get; set; }
        internal string ShortcutPath { get; set; }
        internal string InstallLocation { get; set; }
    }

    /// <summary>
    /// Read-only discovery of applications with a conventional executable launch target.
    /// Registry command strings are never executed and no installation directories are scanned.
    /// </summary>
    internal static class InstalledAppDiscoveryService {
        private const string UninstallRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private const string AppPathsRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths";

        internal static Task<IList<InstalledAppCandidate>> DiscoverAsync(CancellationToken cancellationToken)
        {
            TaskCompletionSource<IList<InstalledAppCandidate>> completion =
                new TaskCompletionSource<IList<InstalledAppCandidate>>();

            Thread worker = new Thread(new ThreadStart(delegate
            {
                try
                {
                    completion.TrySetResult(Discover(cancellationToken));
                }
                catch (OperationCanceledException)
                {
                    completion.TrySetCanceled();
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            }))
            {
                IsBackground = true,
                Name = "Mint installed-app discovery"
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

        internal static string ParseDisplayIconPath(string displayIcon)
        {
            if (string.IsNullOrWhiteSpace(displayIcon))
                return null;

            string value = Environment.ExpandEnvironmentVariables(displayIcon.Trim());
            string path;

            if (value[0] == '"')
            {
                int closingQuote = value.IndexOf('"', 1);
                if (closingQuote < 0)
                    return null;

                path = value.Substring(1, closingQuote - 1);
            }
            else
            {
                int executableEnd = value.LastIndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (executableEnd >= 0)
                {
                    path = value.Substring(0, executableEnd + 4);
                }
                else
                {
                    int comma = value.LastIndexOf(',');
                    int iconIndex;
                    if (comma > 0 && int.TryParse(value.Substring(comma + 1).Trim(), out iconIndex))
                        value = value.Substring(0, comma).Trim();
                    path = value.Trim().Trim('"');
                }
            }

            path = Environment.ExpandEnvironmentVariables(path.Trim());
            return path.Length == 0 ? null : path;
        }

        private static IList<InstalledAppCandidate> Discover(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DiscoveryAccumulator accumulator = new DiscoveryAccumulator();

            using (ShortcutResolver resolver = new ShortcutResolver())
            {
                ScanStartMenu(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), resolver,
                    accumulator, cancellationToken);
                ScanStartMenu(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), resolver,
                    accumulator, cancellationToken);
            }

            ScanAppPaths(accumulator, cancellationToken);
            ScanUninstallEntries(accumulator, cancellationToken);

            return accumulator.ToList();
        }

        private static void ScanStartMenu(string startMenuPath, ShortcutResolver resolver,
            DiscoveryAccumulator accumulator, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(startMenuPath))
                return;

            string programsPath = Path.Combine(startMenuPath, "Programs");
            if (!Directory.Exists(programsPath))
                return;

            Stack<string> pendingDirectories = new Stack<string>();
            pendingDirectories.Push(programsPath);

            while (pendingDirectories.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string directory = pendingDirectories.Pop();

                string[] shortcuts;
                try
                {
                    shortcuts = Directory.GetFiles(directory, "*.lnk", SearchOption.TopDirectoryOnly);
                }
                catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
                {
                    shortcuts = new string[0];
                }

                foreach (string shortcutPath in shortcuts)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    DiscoverShortcut(shortcutPath, resolver, accumulator);
                }

                string[] subdirectories;
                try
                {
                    subdirectories = Directory.GetDirectories(directory, "*", SearchOption.TopDirectoryOnly);
                }
                catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
                {
                    continue;
                }

                foreach (string subdirectory in subdirectories)
                {
                    try
                    {
                        if ((File.GetAttributes(subdirectory) & FileAttributes.ReparsePoint) == 0)
                            pendingDirectories.Push(subdirectory);
                    }
                    catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
                    {
                        // Skip inaccessible or transient directories without stopping discovery.
                    }
                }
            }
        }

        private static void DiscoverShortcut(string shortcutPath, ShortcutResolver resolver,
            DiscoveryAccumulator accumulator)
        {
            string displayName;
            try
            {
                displayName = Utilities.FormatDisplayName(Path.GetFileNameWithoutExtension(shortcutPath));
            }
            catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(displayName))
                return;

            string executablePath = null;
            string arguments = string.Empty;
            string error = null;
            bool resolved;
            try
            {
                resolved = resolver.TryResolve(shortcutPath, ref arguments, out executablePath, out error);
            }
            catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
            {
                resolved = false;
            }

            if (resolved)
            {
                if (!IsLaunchableExecutable(executablePath))
                    return;

                string publisher;
                string version;
                ReadFileMetadata(executablePath, out publisher, out version);
                accumulator.Add(displayName, publisher, version, "Start Menu", executablePath,
                    arguments, shortcutPath, null);
                return;
            }

            // Only retain shortcuts with an explicitly missing target. Other failures
            // (for example, Windows Script Host being unavailable by policy) must not
            // turn every Start Menu entry into a manual-location candidate.
            if (string.IsNullOrWhiteSpace(error) ||
                error.IndexOf("shortcut target could not be found", StringComparison.OrdinalIgnoreCase) < 0)
                return;

            accumulator.Add(displayName, string.Empty, string.Empty, "Start Menu", null,
                string.Empty, shortcutPath, null);
        }

        private static void ScanAppPaths(DiscoveryAccumulator accumulator, CancellationToken cancellationToken)
        {
            foreach (RegistryHive hive in GetHives())
            {
                foreach (RegistryView view in GetRegistryViews())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey appPaths = baseKey.OpenSubKey(AppPathsRegistryPath, false))
                        {
                            if (appPaths == null)
                                continue;

                            foreach (string registeredName in appPaths.GetSubKeyNames())
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                try
                                {
                                    if (!string.Equals(Path.GetExtension(registeredName), ".exe", StringComparison.OrdinalIgnoreCase))
                                        continue;

                                    using (RegistryKey appKey = appPaths.OpenSubKey(registeredName, false))
                                    {
                                        if (appKey == null)
                                            continue;

                                        string executablePath = ParseRegisteredPath(ReadRegistryString(appKey, string.Empty));
                                        if (IsPackagedApplicationPath(executablePath) || !IsLaunchableExecutable(executablePath))
                                            continue;

                                        string publisher;
                                        string version;
                                        ReadFileMetadata(executablePath, out publisher, out version);
                                        string displayName = Utilities.FormatDisplayName(Path.GetFileNameWithoutExtension(registeredName));
                                        accumulator.Add(displayName, publisher, version, "App Paths", executablePath,
                                            string.Empty, null, null);
                                    }
                                }
                                catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
                                {
                                    // Ignore a malformed or inaccessible registration and continue.
                                }
                            }
                        }
                    }
                    catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
                    {
                        // Registry access is best-effort and does not require elevation.
                    }
                }
            }
        }

        private static void ScanUninstallEntries(DiscoveryAccumulator accumulator, CancellationToken cancellationToken)
        {
            foreach (RegistryHive hive in GetHives())
            {
                foreach (RegistryView view in GetRegistryViews())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey uninstall = baseKey.OpenSubKey(UninstallRegistryPath, false))
                        {
                            if (uninstall == null)
                                continue;

                            foreach (string subKeyName in uninstall.GetSubKeyNames())
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                try
                                {
                                    using (RegistryKey appKey = uninstall.OpenSubKey(subKeyName, false))
                                    {
                                        if (appKey == null || IsExcludedUninstallEntry(appKey))
                                            continue;

                                        string displayName = ReadRegistryString(appKey, "DisplayName");
                                        if (string.IsNullOrWhiteSpace(displayName))
                                            continue;

                                        string displayIcon = ReadRegistryString(appKey, "DisplayIcon");
                                        string installLocation = ReadRegistryString(appKey, "InstallLocation").Trim().Trim('"').Trim();
                                        if (IsPackagedApplicationPath(displayIcon) || IsPackagedApplicationPath(installLocation))
                                            continue;

                                        string executablePath = ParseDisplayIconPath(displayIcon);
                                        if (IsLaunchableExecutable(executablePath))
                                        {
                                            accumulator.Add(displayName, ReadRegistryString(appKey, "Publisher"),
                                                ReadRegistryString(appKey, "DisplayVersion"), "Installed Programs",
                                                executablePath, string.Empty, null, installLocation);
                                        }
                                        else if (!string.IsNullOrWhiteSpace(displayIcon) || IsRootedPath(installLocation))
                                        {
                                            accumulator.Add(displayName, ReadRegistryString(appKey, "Publisher"),
                                                ReadRegistryString(appKey, "DisplayVersion"), "Installed Programs",
                                                null, string.Empty, null, installLocation);
                                        }
                                    }
                                }
                                catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
                                {
                                    // Skip malformed registrations individually.
                                }
                            }
                        }
                    }
                    catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
                    {
                        // Registry access is best-effort and does not require elevation.
                    }
                }
            }
        }

        private static bool IsExcludedUninstallEntry(RegistryKey key)
        {
            object systemComponent = key.GetValue("SystemComponent", null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (systemComponent != null)
            {
                try
                {
                    if (Convert.ToInt32(systemComponent) == 1)
                        return true;
                }
                catch (FormatException) { }
                catch (InvalidCastException) { }
                catch (OverflowException) { }
            }

            if (!string.IsNullOrWhiteSpace(ReadRegistryString(key, "ParentKeyName")))
                return true;

            string releaseType = ReadRegistryString(key, "ReleaseType");
            if (!string.IsNullOrWhiteSpace(releaseType) &&
                (releaseType.IndexOf("update", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 releaseType.IndexOf("hotfix", StringComparison.OrdinalIgnoreCase) >= 0))
                return true;

            string displayName = ReadRegistryString(key, "DisplayName");
            return !string.IsNullOrWhiteSpace(displayName) &&
                displayName.StartsWith("Update for ", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPackagedApplicationPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            string value = path.Trim();
            return value.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.StartsWith("@{", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("shell:AppsFolder", StringComparison.OrdinalIgnoreCase);
        }

        private static string ParseRegisteredPath(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            string path = value.Trim();
            if (path.Length > 0 && path[0] == '"')
            {
                int closingQuote = path.IndexOf('"', 1);
                if (closingQuote < 0)
                    return null;
                path = path.Substring(1, closingQuote - 1);
            }
            else
            {
                int executableEnd = path.LastIndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (executableEnd >= 0)
                    path = path.Substring(0, executableEnd + 4);
            }

            return Environment.ExpandEnvironmentVariables(path.Trim());
        }

        private static string ReadRegistryString(RegistryKey key, string valueName)
        {
            object value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            string text = value as string;
            return text == null ? string.Empty : Environment.ExpandEnvironmentVariables(text.Trim());
        }

        private static bool IsRootedPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                return Path.IsPathRooted(path);
            }
            catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
            {
                return false;
            }
        }

        private static bool IsLaunchableExecutable(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                if (!Path.IsPathRooted(path) ||
                    !string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase) ||
                    IsGenericHostExecutable(Path.GetFileName(path)))
                    return false;

                return File.Exists(path);
            }
            catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
            {
                return false;
            }
        }

        private static bool IsGenericHostExecutable(string fileName)
        {
            switch ((fileName ?? string.Empty).ToLowerInvariant())
            {
                case "explorer.exe":
                case "rundll32.exe":
                case "cmd.exe":
                case "powershell.exe":
                case "pwsh.exe":
                case "wscript.exe":
                case "cscript.exe":
                case "msiexec.exe":
                case "control.exe":
                case "uninstall.exe":
                case "unins000.exe":
                case "setup.exe":
                    return true;
                default:
                    return false;
            }
        }

        private static void ReadFileMetadata(string executablePath, out string publisher, out string version)
        {
            publisher = string.Empty;
            version = string.Empty;
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(executablePath);
                publisher = info.CompanyName ?? string.Empty;
                version = !string.IsNullOrWhiteSpace(info.ProductVersion)
                    ? info.ProductVersion
                    : info.FileVersion ?? string.Empty;
            }
            catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
            {
                // File version resources are optional metadata.
            }
        }

        private static IEnumerable<RegistryHive> GetHives()
        {
            yield return RegistryHive.CurrentUser;
            yield return RegistryHive.LocalMachine;
        }

        private static IEnumerable<RegistryView> GetRegistryViews()
        {
            if (Environment.Is64BitOperatingSystem)
            {
                yield return RegistryView.Registry64;
                yield return RegistryView.Registry32;
            }
            else
            {
                yield return RegistryView.Default;
            }
        }

        private static bool IsRecoverableDiscoveryException(Exception exception)
        {
            return exception is UnauthorizedAccessException || exception is SecurityException ||
                exception is IOException || exception is ArgumentException ||
                exception is InvalidOperationException || exception is System.ComponentModel.Win32Exception ||
                exception is NotSupportedException || exception is ObjectDisposedException;
        }

        private static string GetPathKey(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            try
            {
                return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch (Exception ex) when (IsRecoverableDiscoveryException(ex))
            {
                return path.Trim();
            }
        }

        private sealed class DiscoveryAccumulator {
            private readonly Dictionary<string, InstalledAppCandidate> _byPath =
                new Dictionary<string, InstalledAppCandidate>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, InstalledAppCandidate> _withoutPath =
                new Dictionary<string, InstalledAppCandidate>(StringComparer.OrdinalIgnoreCase);
            private readonly List<InstalledAppCandidate> _items = new List<InstalledAppCandidate>();

            internal void Add(string displayName, string publisher, string version, string source,
                string executablePath, string arguments, string shortcutPath, string installLocation)
            {
                if (string.IsNullOrWhiteSpace(displayName))
                    return;

                displayName = displayName.Trim();
                publisher = (publisher ?? string.Empty).Trim();
                version = (version ?? string.Empty).Trim();
                source = (source ?? string.Empty).Trim();
                executablePath = IsLaunchableExecutable(executablePath) ? GetPathKey(executablePath) : null;

                if (!string.IsNullOrWhiteSpace(executablePath))
                {
                    InstalledAppCandidate existing;
                    if (_byPath.TryGetValue(executablePath, out existing))
                    {
                        Merge(existing, displayName, publisher, version, source, arguments, shortcutPath, installLocation);
                        return;
                    }

                    InstalledAppCandidate candidate = new InstalledAppCandidate
                    {
                        DisplayName = displayName,
                        Publisher = publisher,
                        Version = version,
                        Source = source,
                        ExecutablePath = executablePath,
                        Arguments = arguments ?? string.Empty,
                        ShortcutPath = shortcutPath,
                        InstallLocation = installLocation
                    };
                    _byPath.Add(executablePath, candidate);
                    _items.Add(candidate);
                    return;
                }

                string unresolvedKey = !string.IsNullOrWhiteSpace(shortcutPath)
                    ? "shortcut:" + GetPathKey(shortcutPath)
                    : "registration:" + displayName + "|" + publisher;
                InstalledAppCandidate unresolved;
                if (_withoutPath.TryGetValue(unresolvedKey, out unresolved))
                {
                    Merge(unresolved, displayName, publisher, version, source, arguments, shortcutPath, installLocation);
                    return;
                }

                InstalledAppCandidate unresolvedCandidate = new InstalledAppCandidate
                {
                    DisplayName = displayName,
                    Publisher = publisher,
                    Version = version,
                    Source = source,
                    ExecutablePath = null,
                    Arguments = arguments ?? string.Empty,
                    ShortcutPath = shortcutPath,
                    InstallLocation = installLocation
                };
                _withoutPath.Add(unresolvedKey, unresolvedCandidate);
                _items.Add(unresolvedCandidate);
            }

            internal IList<InstalledAppCandidate> ToList()
            {
                return _items.OrderBy(item => item.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
            }

            private static void Merge(InstalledAppCandidate existing, string displayName, string publisher,
                string version, string source, string arguments, string shortcutPath, string installLocation)
            {
                if (string.IsNullOrWhiteSpace(existing.DisplayName) && !string.IsNullOrWhiteSpace(displayName))
                    existing.DisplayName = displayName;
                if (string.IsNullOrWhiteSpace(existing.Publisher) && !string.IsNullOrWhiteSpace(publisher))
                    existing.Publisher = publisher;
                if (string.IsNullOrWhiteSpace(existing.Version) && !string.IsNullOrWhiteSpace(version))
                    existing.Version = version;
                if (string.IsNullOrWhiteSpace(existing.Arguments) && !string.IsNullOrWhiteSpace(arguments))
                    existing.Arguments = arguments;
                if (string.IsNullOrWhiteSpace(existing.ShortcutPath) && !string.IsNullOrWhiteSpace(shortcutPath))
                    existing.ShortcutPath = shortcutPath;
                if (string.IsNullOrWhiteSpace(existing.InstallLocation) && !string.IsNullOrWhiteSpace(installLocation))
                    existing.InstallLocation = installLocation;

                if (!string.IsNullOrWhiteSpace(source) &&
                    (string.IsNullOrWhiteSpace(existing.Source) ||
                     existing.Source.IndexOf(source, StringComparison.OrdinalIgnoreCase) < 0))
                    existing.Source = string.IsNullOrWhiteSpace(existing.Source) ? source : existing.Source + ", " + source;
            }
        }
    }
}
