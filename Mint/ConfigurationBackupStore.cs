using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Mint {
    internal sealed class ConfigurationBackupInfo {
        internal string Path { get; set; }
        internal DateTime CreatedAtUtc { get; set; }
        internal string Reason { get; set; }
    }

    internal static class ConfigurationBackupStore {
        private const int MaximumBackups = 30;
        private const long MaximumBackupFileBytes = 100L * 1024L * 1024L;
        private const string BackupFormat = "Mint.AutomaticBackup";
        private const int BackupSchemaVersion = 3;

        internal static string BackupDirectory
        {
            get { return Path.Combine(Path.GetDirectoryName(AppDataStore.AppsStructureFile), "Backups"); }
        }

        internal static string CreateAutomaticBackup(string reason)
        {
            lock (AppDataStore.WriteSyncRoot)
                return CreateAutomaticBackupUnsafe(reason);
        }

        internal static string CreateAutomaticBackupUnsafe(string reason)
        {
            long maximumRawConfigurationBytes = MaximumBackupFileBytes * 3L / 4L - 65536L;
            long appsLength = File.Exists(AppDataStore.AppsStructureFile)
                ? new FileInfo(AppDataStore.AppsStructureFile).Length
                : 0L;
            long settingsLength = File.Exists(AppDataStore.SettingsFile)
                ? new FileInfo(AppDataStore.SettingsFile).Length
                : 0L;
            if (appsLength > maximumRawConfigurationBytes || settingsLength > maximumRawConfigurationBytes - appsLength)
                throw new InvalidDataException("Mint's configuration is too large to back up within the 100 MB safety limit. The configuration change was not saved.");

            Directory.CreateDirectory(BackupDirectory);

            bool dpiAwarenessEnabled;
            string dpiError;
            if (!DpiAwarenessConfiguration.TryGetEnabled(out dpiAwarenessEnabled, out dpiError))
                throw new IOException("Mint could not read its DPI preference to create a complete restore point.", new IOException(dpiError));

            AutomaticBackupPackage package = new AutomaticBackupPackage
            {
                Format = BackupFormat,
                SchemaVersion = BackupSchemaVersion,
                CreatedAtUtc = DateTime.UtcNow,
                Reason = string.IsNullOrWhiteSpace(reason) ? "Configuration change" : reason.Trim(),
                Apps = CaptureFile(AppDataStore.AppsStructureFile),
                Settings = CaptureFile(AppDataStore.SettingsFile),
                PerMonitorV2DpiEnabled = dpiAwarenessEnabled
            };
            package.PackageSha256 = ComputePackageSha256(package);

            string fileName = "Mint-Backup-" + package.CreatedAtUtc.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) +
                "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mintbackup.json";
            string destinationPath = Path.Combine(BackupDirectory, fileName);
            string temporaryPath = destinationPath + ".tmp";
            byte[] content = new UTF8Encoding(false).GetBytes(JsonConvert.SerializeObject(package, Formatting.Indented));
            if (content.LongLength > MaximumBackupFileBytes)
                throw new InvalidDataException("Mint's automatic restore point exceeds the 100 MB safety limit. The configuration change was not saved.");

            try
            {
                using (FileStream stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(content, 0, content.Length);
                    stream.Flush(true);
                }

                File.Move(temporaryPath, destinationPath);
            }
            finally
            {
                TryDelete(temporaryPath);
            }

            TrimBackups();
            return destinationPath;
        }

        internal static IList<ConfigurationBackupInfo> GetBackups()
        {
            if (!Directory.Exists(BackupDirectory))
                return new List<ConfigurationBackupInfo>();

            List<ConfigurationBackupInfo> backups = new List<ConfigurationBackupInfo>();
            string[] paths = Directory.GetFiles(BackupDirectory, "*.mintbackup.json", SearchOption.TopDirectoryOnly);
            const string filePrefix = "Mint-Backup-";
            const string timestampFormat = "yyyyMMdd-HHmmssfff";
            foreach (string path in paths)
            {
                try
                {
                    FileInfo file = new FileInfo(path);
                    string fileName = file.Name;
                    if (file.Length <= 0 || file.Length > MaximumBackupFileBytes ||
                        !fileName.StartsWith(filePrefix, StringComparison.OrdinalIgnoreCase) ||
                        fileName.Length < filePrefix.Length + timestampFormat.Length)
                        continue;

                    string timestamp = fileName.Substring(filePrefix.Length, timestampFormat.Length);
                    DateTime createdAtUtc;
                    if (!DateTime.TryParseExact(timestamp, timestampFormat, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out createdAtUtc))
                        continue;

                    // This is a lightweight inventory for the Options page. The selected file is
                    // fully deserialized and integrity-checked before any restore operation.
                    backups.Add(new ConfigurationBackupInfo
                    {
                        Path = path,
                        CreatedAtUtc = createdAtUtc,
                        Reason = string.Empty
                    });
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }

            return backups.OrderByDescending(delegate (ConfigurationBackupInfo backup) { return backup.CreatedAtUtc; }).ToList();
        }

        internal static int GetBackupCount()
        {
            return GetBackups().Count;
        }

        internal static DateTime? GetLatestBackupDateUtc()
        {
            IList<ConfigurationBackupInfo> backups = GetBackups();
            return backups.Count == 0 ? (DateTime?)null : backups[0].CreatedAtUtc;
        }

        internal static void RestoreAutomaticBackup(string backupPath)
        {
            lock (AppDataStore.WriteSyncRoot)
            {
                AutomaticBackupPackage package = ReadAndValidate(backupPath);
                bool previousDpiEnabled;
                string dpiError;
                if (!DpiAwarenessConfiguration.TryGetEnabled(out previousDpiEnabled, out dpiError))
                    throw new IOException("Mint could not read its current DPI preference. Restore was cancelled.", new IOException(dpiError));

                CreateAutomaticBackupUnsafe("Before restoring a configuration backup");

                FileSnapshot previousApps = CaptureFile(AppDataStore.AppsStructureFile);
                FileSnapshot previousSettings = CaptureFile(AppDataStore.SettingsFile);
                bool dpiChangeAttempted = false;

                try
                {
                    ApplyFileSnapshot(AppDataStore.AppsStructureFile, package.Apps);
                    ApplyFileSnapshot(AppDataStore.SettingsFile, package.Settings);

                    bool dpiChanged;
                    dpiChangeAttempted = true;
                    if (!DpiAwarenessConfiguration.TrySetEnabled(package.PerMonitorV2DpiEnabled.Value, out dpiChanged, out dpiError))
                        throw new IOException("Mint could not restore its DPI preference.", new IOException(dpiError));
                }
                catch (Exception restoreException)
                {
                    List<Exception> rollbackErrors = new List<Exception>();
                    try
                    {
                        ApplyFileSnapshot(AppDataStore.AppsStructureFile, previousApps);
                        ApplyFileSnapshot(AppDataStore.SettingsFile, previousSettings);
                    }
                    catch (Exception ex)
                    {
                        rollbackErrors.Add(ex);
                    }

                    if (dpiChangeAttempted)
                    {
                        bool ignoredChanged;
                        if (!DpiAwarenessConfiguration.TrySetEnabled(previousDpiEnabled, out ignoredChanged, out dpiError))
                            rollbackErrors.Add(new IOException("DPI preference: " + dpiError));
                    }

                    if (rollbackErrors.Count > 0)
                    {
                        rollbackErrors.Insert(0, restoreException);
                        throw new IOException("Mint could not complete the restore, and rollback also failed. The pre-restore safety backup was preserved in " + BackupDirectory + ".", new AggregateException(rollbackErrors));
                    }

                    throw new IOException("Mint could not restore the selected backup. The current configuration was returned to its previous state.", restoreException);
                }
            }
        }

        internal static bool IsAutomaticBackup(string path)
        {
            try
            {
                ReadAndValidate(path);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static AutomaticBackupPackage ReadAndValidate(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Select a Mint backup file.", nameof(path));

            string fullPath = Path.GetFullPath(path);
            string backupRoot = Path.GetFullPath(BackupDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(backupRoot, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetExtension(fullPath), ".json", StringComparison.OrdinalIgnoreCase) ||
                !fullPath.EndsWith(".mintbackup.json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Restore is limited to Mint's automatic backup files in the local Backups folder.");

            FileInfo file = new FileInfo(fullPath);
            if (!file.Exists)
                throw new FileNotFoundException("The selected Mint backup no longer exists.", fullPath);
            if (file.Length <= 0 || file.Length > MaximumBackupFileBytes)
                throw new InvalidDataException("The selected Mint backup is empty or exceeds the 100 MB safety limit.");

            AutomaticBackupPackage package;
            try
            {
                string json = File.ReadAllText(fullPath, new UTF8Encoding(false, true));
                package = JsonConvert.DeserializeObject<AutomaticBackupPackage>(json,
                    new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.None, MaxDepth = 32 });
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Mint could not read the selected backup file.", ex);
            }

            if (package == null || !string.Equals(package.Format, BackupFormat, StringComparison.Ordinal) ||
                package.SchemaVersion != BackupSchemaVersion || package.CreatedAtUtc == DateTime.MinValue ||
                package.Apps == null || package.Settings == null || !package.PerMonitorV2DpiEnabled.HasValue)
                throw new InvalidDataException("The selected file is not a supported Mint automatic backup.");

            ValidateFileSnapshot(package.Apps, "Apps.json");
            ValidateFileSnapshot(package.Settings, "Mint.json");
            if (!string.Equals(ComputePackageSha256(package), package.PackageSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The backup metadata integrity check failed.");

            ValidateConfigurationSnapshot(package.Apps, "Apps.json", delegate (string json)
            {
                AppsStructure apps = JsonConvert.DeserializeObject<AppsStructure>(json, new JsonSerializerSettings
                {
                    TypeNameHandling = TypeNameHandling.None,
                    MaxDepth = 64
                });
                if (apps == null || apps.Apps == null || apps.Groups == null || apps.RecentApps == null)
                    throw new InvalidDataException("The application data is incomplete.");
            });
            ValidateConfigurationSnapshot(package.Settings, "Mint.json", delegate (string json)
            {
                if (JsonConvert.DeserializeObject<SettingsJson>(json, new JsonSerializerSettings
                {
                    TypeNameHandling = TypeNameHandling.None,
                    MaxDepth = 64
                }) == null)
                    throw new InvalidDataException("The preferences data is empty.");
            });
            return package;
        }

        private static FileSnapshot CaptureFile(string path)
        {
            if (!File.Exists(path))
                return new FileSnapshot { Exists = false };

            byte[] content = File.ReadAllBytes(path);
            return new FileSnapshot
            {
                Exists = true,
                Content = Convert.ToBase64String(content),
                Sha256 = ComputeSha256(content)
            };
        }

        private static void ValidateFileSnapshot(FileSnapshot snapshot, string description)
        {
            if (!snapshot.Exists)
            {
                if (!string.IsNullOrEmpty(snapshot.Content) || !string.IsNullOrEmpty(snapshot.Sha256))
                    throw new InvalidDataException("The backup contains inconsistent metadata for " + description + ".");
                return;
            }

            if (string.IsNullOrWhiteSpace(snapshot.Content) || string.IsNullOrWhiteSpace(snapshot.Sha256))
                throw new InvalidDataException("The backup is missing " + description + ".");

            byte[] content;
            try { content = Convert.FromBase64String(snapshot.Content); }
            catch (FormatException ex) { throw new InvalidDataException("The backup contains invalid encoded data for " + description + ".", ex); }

            if (!string.Equals(ComputeSha256(content), snapshot.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The backup integrity check failed for " + description + ".");
        }

        private static void ValidateConfigurationSnapshot(FileSnapshot snapshot, string description, Action<string> validate)
        {
            if (!snapshot.Exists)
                return;

            try
            {
                byte[] content = Convert.FromBase64String(snapshot.Content);
                validate(new UTF8Encoding(false, true).GetString(content));
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("The backup contains an invalid " + description + " snapshot and cannot be restored safely.", ex);
            }
        }

        private static void ApplyFileSnapshot(string path, FileSnapshot snapshot)
        {
            if (!snapshot.Exists)
            {
                if (File.Exists(path))
                    File.Delete(path);
                return;
            }

            byte[] content = Convert.FromBase64String(snapshot.Content);
            AppDataStore.WriteFileAtomically(path, content);
        }

        private static string ComputePackageSha256(AutomaticBackupPackage package)
        {
            JObject payload = new JObject
            {
                ["format"] = package.Format,
                ["schemaVersion"] = package.SchemaVersion,
                ["createdAtUtc"] = package.CreatedAtUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
                ["reason"] = package.Reason,
                ["appsExists"] = package.Apps.Exists,
                ["appsSha256"] = package.Apps.Sha256,
                ["settingsExists"] = package.Settings.Exists,
                ["settingsSha256"] = package.Settings.Sha256,
                ["perMonitorV2DpiEnabled"] = package.PerMonitorV2DpiEnabled.Value
            };
            byte[] content = new UTF8Encoding(false).GetBytes(payload.ToString(Formatting.None));
            return ComputeSha256(content);
        }

        private static string ComputeSha256(byte[] content)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(content);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    builder.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return builder.ToString();
            }
        }

        private static void TrimBackups()
        {
            try
            {
                string[] paths = Directory.GetFiles(BackupDirectory, "*.mintbackup.json", SearchOption.TopDirectoryOnly);
                if (paths.Length <= MaximumBackups)
                    return;

                Array.Sort(paths, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < paths.Length - MaximumBackups; i++)
                    TryDelete(paths[i]);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private sealed class AutomaticBackupPackage {
            public AutomaticBackupPackage() { }

            public string Format { get; set; }
            public int SchemaVersion { get; set; }
            public DateTime CreatedAtUtc { get; set; }
            public string Reason { get; set; }
            public FileSnapshot Apps { get; set; }
            public FileSnapshot Settings { get; set; }
            public bool? PerMonitorV2DpiEnabled { get; set; }
            public string PackageSha256 { get; set; }
        }

        private sealed class FileSnapshot {
            public FileSnapshot() { }

            public bool Exists { get; set; }
            public string Content { get; set; }
            public string Sha256 { get; set; }
        }
    }
}
