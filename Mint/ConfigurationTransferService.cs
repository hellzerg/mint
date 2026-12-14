using Mint.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Mint {
    internal sealed class ConfigurationImportPlan {
        internal AppsStructure Apps { get; set; }
        internal IList<string> ExistingApplicationConflictNames { get; set; }
        internal SettingsJson Settings { get; set; }
        internal bool PerMonitorV2DpiEnabled { get; set; }
        internal int ImportedApplicationCount { get; set; }
        internal int ImportedGroupCount { get; set; }
        internal int IdenticalDuplicateCount { get; set; }
        internal int ExistingApplicationMatchCount { get; set; }
        internal int ExistingApplicationConflictCount { get; set; }
        internal int NewApplicationCount { get; set; }
        internal int NewGroupCount { get; set; }
        internal int AddedReferencedGroupCount { get; set; }
    }

    internal sealed class ConfigurationImportResult {
        internal AppsStructure Apps { get; set; }
        internal SettingsJson Settings { get; set; }
        internal bool PerMonitorV2DpiChanged { get; set; }
        internal bool Merged { get; set; }
        internal int AddedApplications { get; set; }
        internal int AddedGroups { get; set; }
        internal int ExistingConflictsKept { get; set; }
    }

    internal static class ConfigurationTransferService {
        private const string PackageFormat = "Mint.Configuration";
        private const int CurrentSchemaVersion = 1;
        private const long MaximumImportBytes = 25L * 1024L * 1024L;
        private const int MaximumApplications = 50000;
        private const int MaximumGroups = 5000;
        private const int MaximumRecentApplications = 1000;

        internal static void Export(string destinationPath, AppsStructure apps, SettingsJson settings, bool perMonitorV2DpiEnabled)
        {
            if (string.IsNullOrWhiteSpace(destinationPath))
                throw new ArgumentException("Choose a destination for the configuration export.", nameof(destinationPath));
            if (apps == null)
                throw new ArgumentNullException(nameof(apps));
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            ConfigurationPackage package = new ConfigurationPackage
            {
                Format = PackageFormat,
                SchemaVersion = CurrentSchemaVersion,
                ExportedAtUtc = DateTime.UtcNow,
                MintVersion = Program.GetCurrentVersionToString(),
                PerMonitorV2DpiEnabled = perMonitorV2DpiEnabled,
                Apps = apps,
                Settings = settings
            };

            byte[] content = new UTF8Encoding(false).GetBytes(JsonConvert.SerializeObject(package, Formatting.Indented));
            if (content.LongLength > MaximumImportBytes)
                throw new InvalidDataException("The complete Mint configuration exceeds the 25 MB import/export limit. No file was written.");

            string fullPath = Path.GetFullPath(destinationPath);
            if (!string.Equals(Path.GetExtension(fullPath), ".json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Mint configuration exports must use the .json file extension.");

            string backupRoot = Path.GetFullPath(ConfigurationBackupStore.BackupDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (string.Equals(fullPath, Path.GetFullPath(AppDataStore.AppsStructureFile), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fullPath, Path.GetFullPath(AppDataStore.SettingsFile), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fullPath, Path.GetFullPath(Application.ExecutablePath + ".config"), StringComparison.OrdinalIgnoreCase) ||
                fullPath.StartsWith(backupRoot, StringComparison.OrdinalIgnoreCase) ||
                fullPath.EndsWith(".mintbackup.json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose a separate export file. Mint's active configuration and automatic restore points cannot be overwritten by an export.");

            string directory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(directory))
                throw new InvalidOperationException("The selected export folder is not valid.");

            Directory.CreateDirectory(directory);
            string temporaryPath = Path.Combine(directory, "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(content, 0, content.Length);
                    stream.Flush(true);
                }

                if (File.Exists(fullPath))
                    File.Replace(temporaryPath, fullPath, null);
                else
                    File.Move(temporaryPath, fullPath);
            }
            finally
            {
                try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        internal static ConfigurationImportPlan ReadImport(string path, AppsStructure existingApps)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Choose a Mint configuration file.", nameof(path));

            FileInfo file = new FileInfo(path);
            if (!file.Exists)
                throw new FileNotFoundException("The selected configuration file could not be found.", path);
            if (file.Length <= 0 || file.Length > MaximumImportBytes)
                throw new InvalidDataException("The configuration file is empty or exceeds the 25 MB safety limit.");

            JObject root;
            try
            {
                string json = File.ReadAllText(file.FullName, new UTF8Encoding(false, true));
                using (StringReader stringReader = new StringReader(json))
                using (JsonTextReader jsonReader = new JsonTextReader(stringReader))
                {
                    jsonReader.DateParseHandling = DateParseHandling.None;
                    jsonReader.MaxDepth = 64;
                    root = JObject.Load(jsonReader, new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
                        CommentHandling = CommentHandling.Ignore,
                        LineInfoHandling = LineInfoHandling.Load
                    });
                    if (jsonReader.Read())
                        throw new JsonReaderException("Unexpected content after the configuration object.");
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Mint could not parse the selected configuration file. No data was changed.", ex);
            }

            ValidateUniquePropertyNames(root);

            ConfigurationPackage package;
            try
            {
                package = root.ToObject<ConfigurationPackage>(JsonSerializer.Create(new JsonSerializerSettings
                {
                    TypeNameHandling = TypeNameHandling.None,
                    MissingMemberHandling = MissingMemberHandling.Ignore,
                    MaxDepth = 64
                }));
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("The configuration contains values Mint could not read. No data was changed.", ex);
            }

            if (package == null || !string.Equals(package.Format, PackageFormat, StringComparison.Ordinal))
                throw new InvalidDataException("This file is not a Mint configuration export.");
            if (package.SchemaVersion != CurrentSchemaVersion)
                throw new InvalidDataException("This Mint configuration uses schema version " + package.SchemaVersion + ". This version supports schema " + CurrentSchemaVersion + ".");
            JToken dpiPreference = root["perMonitorV2DpiEnabled"];
            if (package.ExportedAtUtc == DateTime.MinValue || package.Apps == null || package.Settings == null ||
                dpiPreference == null || dpiPreference.Type != JTokenType.Boolean)
                throw new InvalidDataException("The configuration is missing required application, preference or DPI data.");

            int identicalDuplicateCount;
            int addedReferencedGroupCount;
            ValidateAndNormalize(package.Apps, package.Settings, out identicalDuplicateCount, out addedReferencedGroupCount);
            ConfigurationImportPlan plan = new ConfigurationImportPlan
            {
                Apps = package.Apps,
                Settings = package.Settings,
                ExistingApplicationConflictNames = new List<string>(),
                PerMonitorV2DpiEnabled = package.PerMonitorV2DpiEnabled,
                ImportedApplicationCount = package.Apps.Apps.Count,
                ImportedGroupCount = package.Apps.Groups.Count,
                IdenticalDuplicateCount = identicalDuplicateCount,
                AddedReferencedGroupCount = addedReferencedGroupCount
            };

            AnalyzeConflicts(plan, existingApps);
            return plan;
        }

        internal static ConfigurationImportResult ApplyImport(
            ConfigurationImportPlan plan,
            AppsStructure existingApps,
            SettingsJson existingSettings,
            bool currentPerMonitorV2DpiEnabled,
            bool merge)
        {
            lock (AppDataStore.WriteSyncRoot)
            {
                return ApplyImportUnsafe(plan, existingApps, existingSettings, currentPerMonitorV2DpiEnabled, merge);
            }
        }

        private static ConfigurationImportResult ApplyImportUnsafe(
            ConfigurationImportPlan plan,
            AppsStructure existingApps,
            SettingsJson existingSettings,
            bool currentPerMonitorV2DpiEnabled,
            bool merge)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (existingApps == null) existingApps = new AppsStructure();
            if (existingSettings == null) existingSettings = new SettingsJson();

            int addedApplications;
            int addedGroups;
            int conflictsKept;
            AppsStructure targetApps;
            SettingsJson targetSettings;
            bool targetDpi;

            if (merge)
            {
                targetApps = MergeAppsStructure(existingApps, plan.Apps, out addedApplications, out addedGroups, out conflictsKept);
                targetSettings = existingSettings;
                targetDpi = currentPerMonitorV2DpiEnabled;
            }
            else
            {
                targetApps = plan.Apps;
                targetSettings = plan.Settings;
                targetDpi = plan.PerMonitorV2DpiEnabled;
                addedApplications = plan.Apps.Apps.Count;
                addedGroups = plan.Apps.Groups.Count;
                conflictsKept = 0;
            }

            bool previousStartupEnabled;
            string error;
            if (!StartupRegistration.TryGetEnabled(out previousStartupEnabled, out error))
                throw new InvalidOperationException("Mint could not read the current Windows startup registration. Import was cancelled.", new IOException(error));

            bool previousDpiEnabled;
            if (!DpiAwarenessConfiguration.TryGetEnabled(out previousDpiEnabled, out error))
                throw new InvalidOperationException("Mint could not read the current executable DPI setting. Import was cancelled.", new IOException(error));

            string safetyBackup = ConfigurationBackupStore.CreateAutomaticBackup("Before importing a configuration");
            bool startupChanged = false;
            bool dpiChanged = false;

            try
            {
                if (!merge && targetSettings.AutoStart != previousStartupEnabled)
                {
                    if (!StartupRegistration.TrySetEnabled(targetSettings.AutoStart, out error))
                        throw new InvalidOperationException("Mint could not apply the imported Windows startup preference. No configuration was imported.", new IOException(error));
                    startupChanged = true;
                }

                if (!merge && targetDpi != previousDpiEnabled)
                {
                    bool changed;
                    if (!DpiAwarenessConfiguration.TrySetEnabled(targetDpi, out changed, out error))
                        throw new InvalidOperationException("Mint could not apply the imported DPI preference. No configuration was imported.", new IOException(error));
                    dpiChanged = changed;
                }

                AppDataStore.ReplaceConfiguration(targetApps, targetSettings, false);
            }
            catch (Exception importException)
            {
                List<string> rollbackErrors = new List<string>();
                if (dpiChanged)
                {
                    bool changed;
                    if (!DpiAwarenessConfiguration.TrySetEnabled(previousDpiEnabled, out changed, out error))
                        rollbackErrors.Add("DPI preference: " + error);
                }
                if (startupChanged && !StartupRegistration.TrySetEnabled(previousStartupEnabled, out error))
                    rollbackErrors.Add("Windows startup registration: " + error);

                if (rollbackErrors.Count > 0)
                    throw new IOException("Import failed and Mint could not restore every external preference. The safety backup is preserved at " + safetyBackup + ". " + string.Join("; ", rollbackErrors), importException);
                throw;
            }

            return new ConfigurationImportResult
            {
                Apps = targetApps,
                Settings = targetSettings,
                PerMonitorV2DpiChanged = dpiChanged,
                Merged = merge,
                AddedApplications = addedApplications,
                AddedGroups = addedGroups,
                ExistingConflictsKept = conflictsKept
            };
        }

        private static void ValidateAndNormalize(AppsStructure apps, SettingsJson settings,
            out int identicalDuplicateCount, out int addedReferencedGroupCount)
        {
            if (apps.Apps == null || apps.Groups == null || apps.RecentApps == null)
                throw new InvalidDataException("The application data must include application, group and recent-item collections.");
            if (apps.ExtensionData == null)
                apps.ExtensionData = new Dictionary<string, JToken>();
            if (apps.Apps.Count > MaximumApplications)
                throw new InvalidDataException("The configuration contains more than " + MaximumApplications + " applications.");
            if (apps.Groups.Count > MaximumGroups)
                throw new InvalidDataException("The configuration contains more than " + MaximumGroups + " groups.");
            if (apps.RecentApps.Count > MaximumRecentApplications)
                throw new InvalidDataException("The configuration contains an invalid recent-application history.");

            if (!Enum.IsDefined(typeof(Theme), settings.Theme) ||
                !Enum.IsDefined(typeof(AppearanceMode), settings.AppearanceMode) ||
                !Enum.IsDefined(typeof(UpdateNotificationMode), settings.UpdateNotificationMode))
                throw new InvalidDataException("The configuration contains an unsupported appearance or update preference.");
            if (settings.RecentAppsLimit != 5 && settings.RecentAppsLimit != 10 && settings.RecentAppsLimit != 15)
                throw new InvalidDataException("The recent-applications limit must be 5, 10 or 15.");
            if (settings.AppsSearchText != null && settings.AppsSearchText.Length > 4096)
                throw new InvalidDataException("The saved application search text is too long.");
            if (settings.AppsSelectedPath != null && settings.AppsSelectedPath.Length > 32767)
                throw new InvalidDataException("The saved selected application path is too long.");
            if (settings.AppsSelectedPath != null && settings.AppsSelectedPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                throw new InvalidDataException("The saved selected application path contains invalid path characters.");

            if (settings.WindowPlacement == null)
                settings.WindowPlacement = new WindowPlacementSettings();
            WindowPlacementSettings placement = settings.WindowPlacement;
            if (placement.ExtensionData == null)
                placement.ExtensionData = new Dictionary<string, JToken>();
            if (placement.Width < 0 || placement.Width > 10000 || placement.Height < 0 || placement.Height > 10000 ||
                placement.Left < -100000 || placement.Left > 100000 || placement.Top < -100000 || placement.Top > 100000)
                throw new InvalidDataException("The saved window placement contains out-of-range dimensions or coordinates.");

            HashSet<string> normalizedGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> groups = new List<string>();
            addedReferencedGroupCount = 0;
            foreach (string group in apps.Groups)
            {
                string normalized;
                string groupError;
                if (!GroupPath.TryNormalize(group, out normalized, out groupError))
                    throw new InvalidDataException("An imported group name is invalid: " + groupError);

                string[] segments = normalized.Split('/');
                string prefix = string.Empty;
                for (int i = 0; i < segments.Length; i++)
                {
                    prefix = prefix.Length == 0 ? segments[i] : prefix + "/" + segments[i];
                    if (normalizedGroups.Add(prefix))
                    {
                        groups.Add(prefix);
                        if (i < segments.Length - 1)
                            addedReferencedGroupCount++;
                    }
                }
            }
            apps.Groups = groups;

            foreach (App app in apps.Apps)
            {
                if (app == null)
                    throw new InvalidDataException("The application list contains an empty record.");
                if (string.IsNullOrWhiteSpace(app.AppLink))
                    throw new InvalidDataException("An application entry is missing its executable or shortcut path.");
                if (app.AppTitle != null && app.AppTitle.Length > 512)
                    throw new InvalidDataException("An application title exceeds 512 characters.");
                if (app.AppTitle != null && app.AppTitle.Any(char.IsControl))
                    throw new InvalidDataException("An application title contains unsupported control characters.");
                if (app.AppLink.Length > 32767)
                    throw new InvalidDataException("An application path exceeds the Windows path-length limit.");
                if (app.AppLink.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                    throw new InvalidDataException("An application path contains invalid path characters.");
                string pathRoot = Path.GetPathRoot(app.AppLink);
                if (!Path.IsPathRooted(app.AppLink) || string.IsNullOrEmpty(pathRoot) || pathRoot.Length < 3)
                    throw new InvalidDataException("Application paths must be fully qualified Windows paths. Relative paths cannot be migrated safely.");
                if (app.AppParams != null && app.AppParams.Length > 32767)
                    throw new InvalidDataException("An application's launch arguments are too long.");
                if (app.AppParams != null && app.AppParams.IndexOf('\0') >= 0)
                    throw new InvalidDataException("An application's launch arguments contain a null character.");
                if (app.ExtensionData == null)
                    app.ExtensionData = new Dictionary<string, JToken>();

                if (!string.IsNullOrWhiteSpace(app.AppGroup))
                {
                    string normalized;
                    string groupError;
                    if (!GroupPath.TryNormalize(app.AppGroup, out normalized, out groupError))
                        throw new InvalidDataException("An application references an invalid group: " + groupError);
                    app.AppGroup = normalized;
                    string[] segments = normalized.Split('/');
                    string prefix = string.Empty;
                    for (int i = 0; i < segments.Length; i++)
                    {
                        prefix = prefix.Length == 0 ? segments[i] : prefix + "/" + segments[i];
                        if (normalizedGroups.Add(prefix))
                        {
                            groups.Add(prefix);
                            addedReferencedGroupCount++;
                        }
                    }
                }
                else
                {
                    app.AppGroup = string.Empty;
                }
            }
            apps.Groups = groups;

            Dictionary<string, App> firstAppByKey = new Dictionary<string, App>(StringComparer.Ordinal);
            List<App> deduplicatedApps = new List<App>(apps.Apps.Count);
            identicalDuplicateCount = 0;
            foreach (App app in apps.Apps)
            {
                string key = GetApplicationKey(app);
                if (key == null)
                {
                    deduplicatedApps.Add(app);
                    continue;
                }

                App existing;
                if (!firstAppByKey.TryGetValue(key, out existing))
                {
                    firstAppByKey.Add(key, app);
                    deduplicatedApps.Add(app);
                    continue;
                }

                if (!ApplicationsEquivalent(existing, app))
                    throw new InvalidDataException("The configuration contains conflicting duplicate entries for '" + GetAppDisplayName(app) + "'. Resolve the duplicate in Mint before exporting again.");

                identicalDuplicateCount++;
            }
            apps.Apps = deduplicatedApps;

            HashSet<string> recentKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> recentApps = new List<string>();
            foreach (string recent in apps.RecentApps)
            {
                if (string.IsNullOrWhiteSpace(recent))
                    continue;
                if (recent.Length > 32767)
                    throw new InvalidDataException("A recent application path exceeds the Windows path-length limit.");
                if (recent.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                    throw new InvalidDataException("A recent application path contains invalid path characters.");
                if (recentKeys.Add(recent.Trim()))
                    recentApps.Add(recent.Trim());
            }
            apps.RecentApps = recentApps;

            if (settings.AppsGroupFilterPath != null && settings.AppsGroupFilterPath.Length > 0)
            {
                string normalized;
                string groupError;
                if (!GroupPath.TryNormalize(settings.AppsGroupFilterPath, out normalized, out groupError))
                    throw new InvalidDataException("The saved group filter is invalid: " + groupError);
                settings.AppsGroupFilterPath = normalized;
                string[] filterSegments = normalized.Split('/');
                string filterPrefix = string.Empty;
                for (int i = 0; i < filterSegments.Length; i++)
                {
                    filterPrefix = filterPrefix.Length == 0 ? filterSegments[i] : filterPrefix + "/" + filterSegments[i];
                    if (normalizedGroups.Add(filterPrefix))
                    {
                        groups.Add(filterPrefix);
                        addedReferencedGroupCount++;
                    }
                }
                apps.Groups = groups;
            }
            if (settings.ExtensionData == null)
                settings.ExtensionData = new Dictionary<string, JToken>();

        }

        private static void ValidateUniquePropertyNames(JToken token)
        {
            JObject jsonObject = token as JObject;
            if (jsonObject != null)
            {
                HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (JProperty property in jsonObject.Properties())
                {
                    if (!names.Add(property.Name))
                        throw new InvalidDataException("The configuration contains JSON properties that differ only by letter casing. No data was changed.");
                    ValidateUniquePropertyNames(property.Value);
                }
                return;
            }

            JArray jsonArray = token as JArray;
            if (jsonArray != null)
            {
                foreach (JToken item in jsonArray)
                    ValidateUniquePropertyNames(item);
            }
        }

        private static void AnalyzeConflicts(ConfigurationImportPlan plan, AppsStructure existingApps)
        {
            Dictionary<string, App> existingByKey = new Dictionary<string, App>(StringComparer.Ordinal);
            if (existingApps != null && existingApps.Apps != null)
            {
                foreach (App app in existingApps.Apps)
                {
                    string key = GetApplicationKey(app);
                    if (key != null && !existingByKey.ContainsKey(key))
                        existingByKey.Add(key, app);
                }
            }

            foreach (App app in plan.Apps.Apps)
            {
                string key = GetApplicationKey(app);
                App existing;
                if (key == null || !existingByKey.TryGetValue(key, out existing))
                {
                    plan.NewApplicationCount++;
                    continue;
                }

                plan.ExistingApplicationMatchCount++;
                if (!ApplicationsEquivalent(existing, app))
                {
                    plan.ExistingApplicationConflictCount++;
                    if (plan.ExistingApplicationConflictNames != null)
                        plan.ExistingApplicationConflictNames.Add(GetAppDisplayName(app));
                }
            }

            HashSet<string> existingGroups = new HashSet<string>(
                existingApps == null || existingApps.Groups == null ? Enumerable.Empty<string>() : existingApps.Groups,
                StringComparer.OrdinalIgnoreCase);
            foreach (string group in plan.Apps.Groups)
            {
                if (!existingGroups.Contains(group))
                    plan.NewGroupCount++;
            }
        }

        internal static AppsStructure MergeAppsStructure(
            AppsStructure current,
            AppsStructure imported,
            out int addedApplications,
            out int addedGroups,
            out int conflictsKept)
        {
            AppsStructure merged = Clone(current ?? new AppsStructure());
            if (merged.Apps == null) merged.Apps = new List<App>();
            if (merged.Groups == null) merged.Groups = new List<string>();
            if (merged.RecentApps == null) merged.RecentApps = new List<string>();
            if (merged.ExtensionData == null) merged.ExtensionData = new Dictionary<string, JToken>();

            Dictionary<string, App> existingByKey = new Dictionary<string, App>(StringComparer.Ordinal);
            foreach (App app in merged.Apps)
            {
                string key = GetApplicationKey(app);
                if (key != null && !existingByKey.ContainsKey(key))
                    existingByKey.Add(key, app);
            }

            addedApplications = 0;
            conflictsKept = 0;
            foreach (App incoming in imported.Apps)
            {
                string key = GetApplicationKey(incoming);
                App existing;
                if (key != null && existingByKey.TryGetValue(key, out existing))
                {
                    if (!ApplicationsEquivalent(existing, incoming))
                        conflictsKept++;
                    continue;
                }

                App clone = Clone(incoming);
                merged.Apps.Add(clone);
                if (key != null)
                    existingByKey.Add(key, clone);
                addedApplications++;
            }

            HashSet<string> groups = new HashSet<string>(merged.Groups, StringComparer.OrdinalIgnoreCase);
            addedGroups = 0;
            foreach (string group in imported.Groups)
            {
                if (groups.Add(group))
                {
                    merged.Groups.Add(group);
                    addedGroups++;
                }
            }

            HashSet<string> recent = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> mergedRecent = new List<string>();
            foreach (string path in merged.RecentApps.Concat(imported.RecentApps))
            {
                if (!string.IsNullOrWhiteSpace(path) && recent.Add(path) && mergedRecent.Count < MaximumRecentApplications)
                    mergedRecent.Add(path);
            }
            merged.RecentApps = mergedRecent;
            MergeExtensionData(merged.ExtensionData, imported.ExtensionData);
            return merged;
        }

        private static void MergeExtensionData(IDictionary<string, JToken> target, IDictionary<string, JToken> source)
        {
            if (target == null || source == null)
                return;

            foreach (KeyValuePair<string, JToken> pair in source)
            {
                if (!target.ContainsKey(pair.Key))
                    target.Add(pair.Key, pair.Value == null ? null : pair.Value.DeepClone());
            }
        }

        private static T Clone<T>(T value)
        {
            if (value == null)
                return default(T);
            string json = JsonConvert.SerializeObject(value);
            return JsonConvert.DeserializeObject<T>(json);
        }

        private static string GetApplicationKey(App app)
        {
            if (app == null || string.IsNullOrWhiteSpace(app.AppLink))
                return null;

            string path = app.AppLink.Trim();
            try
            {
                path = Path.GetFullPath(path);
            }
            catch (Exception)
            {
                path = path.Replace('/', '\\');
            }
            return path.TrimEnd('\\').ToUpperInvariant() + "\0" + (app.AppParams ?? string.Empty);
        }

        private static bool ApplicationsEquivalent(App left, App right)
        {
            if (left == null || right == null)
                return left == right;

            return string.Equals(left.AppTitle ?? string.Empty, right.AppTitle ?? string.Empty, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(GroupPath.Normalize(left.AppGroup), GroupPath.Normalize(right.AppGroup), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(left.AppParams ?? string.Empty, right.AppParams ?? string.Empty, StringComparison.Ordinal) &&
                left.RunAsAdministrator == right.RunAsAdministrator &&
                left.RunOnMintStartup == right.RunOnMintStartup &&
                left.IsFavorite == right.IsFavorite &&
                JToken.DeepEquals(JObject.FromObject(left.ExtensionData ?? new Dictionary<string, JToken>()),
                    JObject.FromObject(right.ExtensionData ?? new Dictionary<string, JToken>()));
        }

        private static string GetAppDisplayName(App app)
        {
            if (app == null)
                return "application";
            return string.IsNullOrWhiteSpace(app.AppTitle) ? app.AppLink ?? "application" : app.AppTitle;
        }

        private sealed class ConfigurationPackage {
            public ConfigurationPackage() { }

            [JsonProperty("format")]
            public string Format { get; set; }

            [JsonProperty("schemaVersion")]
            public int SchemaVersion { get; set; }

            [JsonProperty("exportedAtUtc")]
            public DateTime ExportedAtUtc { get; set; }

            [JsonProperty("mintVersion")]
            public string MintVersion { get; set; }

            [JsonProperty("perMonitorV2DpiEnabled")]
            public bool PerMonitorV2DpiEnabled { get; set; }

            [JsonProperty("apps")]
            public AppsStructure Apps { get; set; }

            [JsonProperty("settings")]
            public SettingsJson Settings { get; set; }

            [JsonIgnore]
            public int IdenticalDuplicateCount { get; set; }

            [JsonIgnore]
            public int AddedReferencedGroupCount { get; set; }
        }
    }
}
