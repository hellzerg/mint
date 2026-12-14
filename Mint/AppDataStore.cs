using Newtonsoft.Json;
using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Mint {
    internal static class AppDataStore {
        private const int CopyBufferSize = 81920;
        private static readonly object WriteSync = new object();

        internal static object WriteSyncRoot
        {
            get { return WriteSync; }
        }

        private static readonly string DataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mint");

        internal static string AppsStructureFile
        {
            get { return Path.Combine(DataDirectory, "Apps.json"); }
        }

        internal static string SettingsFile
        {
            get { return Path.Combine(DataDirectory, "Mint.json"); }
        }

        internal static AppsStructure LoadAppsStructure(out string warning)
        {
            AppsStructure structure = LoadJson(AppsStructureFile, "Apps.json", delegate
            {
                return new AppsStructure
                {
                    Apps = new System.Collections.Generic.List<App>(),
                    Groups = new System.Collections.Generic.List<string>()
                };
            }, out warning);

            if (structure.Apps == null)
                structure.Apps = new System.Collections.Generic.List<App>();
            if (structure.Groups == null)
                structure.Groups = new System.Collections.Generic.List<string>();
            if (structure.RecentApps == null)
                structure.RecentApps = new System.Collections.Generic.List<string>();

            return structure;
        }

        internal static SettingsJson LoadSettings(out string warning)
        {
            SettingsJson settings = LoadJson(SettingsFile, "Mint.json", delegate
            {
                return new SettingsJson
                {
                    Theme = Theme.Amethyst,
                    AutoStart = false,
                    StartMinimized = false,
                    OpenMenuOnSingleClick = true
                };
            }, out warning);

            if (settings == null)
                settings = new SettingsJson
                {
                    Theme = Theme.Amethyst,
                    AutoStart = false,
                    StartMinimized = false,
                    OpenMenuOnSingleClick = true
                };

            if (!Enum.IsDefined(typeof(Theme), settings.Theme))
                settings.Theme = Theme.Amethyst;

            return settings;
        }

        internal static void SaveAppsStructure(AppsStructure structure)
        {
            if (structure == null) throw new ArgumentNullException(nameof(structure));
            WriteJsonAtomically(AppsStructureFile, structure, "Before application list change");
        }

        internal static void SaveSettings(SettingsJson settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            WriteJsonAtomically(SettingsFile, settings, "Before preferences change");
        }

        internal static void ReplaceConfiguration(AppsStructure structure, SettingsJson settings, bool createBackup)
        {
            if (structure == null) throw new ArgumentNullException(nameof(structure));
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            lock (WriteSync)
            {
                if (createBackup)
                    ConfigurationBackupStore.CreateAutomaticBackupUnsafe("Before configuration replacement");

                byte[] appsContent = SerializeJson(structure);
                byte[] settingsContent = SerializeJson(settings);
                byte[] previousApps = ReadOptionalFile(AppsStructureFile);
                byte[] previousSettings = ReadOptionalFile(SettingsFile);

                try
                {
                    WriteBytesAtomically(AppsStructureFile, appsContent);
                    WriteBytesAtomically(SettingsFile, settingsContent);
                }
                catch (Exception writeException)
                {
                    Exception rollbackException = null;
                    try
                    {
                        RestoreOptionalFile(AppsStructureFile, previousApps);
                        RestoreOptionalFile(SettingsFile, previousSettings);
                    }
                    catch (Exception ex)
                    {
                        rollbackException = ex;
                    }

                    if (rollbackException != null)
                        throw new IOException("Mint could not replace the configuration, and rollback also failed. The pre-change backup was preserved in " + ConfigurationBackupStore.BackupDirectory + ".", new AggregateException(writeException, rollbackException));

                    throw new IOException("Mint could not replace the configuration. The previous configuration was restored.", writeException);
                }
            }
        }

        private static T LoadJson<T>(string destinationPath, string legacyFileName, Func<T> createDefault, out string warning)
        {
            lock (WriteSync)
            {
                warning = null;
                Directory.CreateDirectory(DataDirectory);
                MigrateLegacyFile(destinationPath, legacyFileName);

                if (!File.Exists(destinationPath))
                    return createDefault();

                try
                {
                    T value = JsonConvert.DeserializeObject<T>(File.ReadAllText(destinationPath, new UTF8Encoding(false, true)));
                    return value == null
                        ? RecoverInvalidJson(destinationPath, legacyFileName, createDefault, new JsonSerializationException("The configuration contains no JSON value."), out warning)
                        : value;
                }
                catch (JsonException ex)
                {
                    return RecoverInvalidJson(destinationPath, legacyFileName, createDefault, ex, out warning);
                }
                catch (DecoderFallbackException ex)
                {
                    return RecoverInvalidJson(destinationPath, legacyFileName, createDefault, ex, out warning);
                }
            }
        }

        private static T RecoverInvalidJson<T>(string destinationPath, string fileName, Func<T> createDefault, Exception cause, out string warning)
        {
            string backupPath = destinationPath + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            try
            {
                File.Copy(destinationPath, backupPath, false);
            }
            catch (Exception backupException)
            {
                throw new IOException("Mint could not read or preserve " + destinationPath + ". No data was changed.", backupException);
            }

            T defaultValue = createDefault();
            // The invalid source has already been preserved as a .corrupt-* file. Do not
            // create a normal restore point containing invalid JSON that cannot be restored.
            WriteBytesAtomically(destinationPath, SerializeJson(defaultValue));
            warning = "Mint found invalid data in " + fileName + ". A copy was preserved at:\n" + backupPath +
                "\n\nA default configuration will be used. Details: " + cause.Message;
            return defaultValue;
        }

        private static void MigrateLegacyFile(string destinationPath, string fileName)
        {
            MigrateLegacyFileFromPath(destinationPath, Path.Combine(Application.StartupPath, fileName));
        }

        internal static void MigrateLegacyFileFromPath(string destinationPath, string legacyPath)
        {
            if (string.IsNullOrWhiteSpace(destinationPath))
                throw new ArgumentException("A configuration destination path is required.", nameof(destinationPath));
            if (string.IsNullOrWhiteSpace(legacyPath))
                throw new ArgumentException("A legacy configuration path is required.", nameof(legacyPath));

            if (string.Equals(Path.GetFullPath(legacyPath), Path.GetFullPath(destinationPath), StringComparison.OrdinalIgnoreCase))
                return;

            if (!File.Exists(destinationPath) && File.Exists(legacyPath))
                CopyFileAtomically(legacyPath, destinationPath);
        }

        private static void WriteJsonAtomically<T>(string path, T value, string backupReason)
        {
            lock (WriteSync)
            {
                byte[] content = SerializeJson(value);
                if (FileContentsEqual(path, content))
                    return;

                ConfigurationBackupStore.CreateAutomaticBackupUnsafe(backupReason);
                WriteBytesAtomically(path, content);
            }
        }

        private static byte[] SerializeJson<T>(T value)
        {
            string json = JsonConvert.SerializeObject(value, Formatting.Indented);
            return new UTF8Encoding(false).GetBytes(json);
        }

        private static bool FileContentsEqual(string path, byte[] content)
        {
            if (!File.Exists(path))
                return false;

            FileInfo file = new FileInfo(path);
            if (file.Length != content.Length)
                return false;

            byte[] existing = File.ReadAllBytes(path);
            if (existing.Length != content.Length)
                return false;
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != content[i])
                    return false;
            }
            return true;
        }

        private static byte[] ReadOptionalFile(string path)
        {
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }

        private static void RestoreOptionalFile(string path, byte[] content)
        {
            if (content == null)
            {
                if (File.Exists(path))
                    File.Delete(path);
                return;
            }

            WriteBytesAtomically(path, content);
        }

        internal static void WriteFileAtomically(string path, byte[] content)
        {
            WriteBytesAtomically(path, content);
        }

        private static void CopyFileAtomically(string sourcePath, string destinationPath)
        {
            string directory = Path.GetDirectoryName(destinationPath);
            Directory.CreateDirectory(directory);
            string temporaryPath = CreateTemporaryPath(directory, Path.GetFileName(destinationPath));

            try
            {
                using (FileStream source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferSize, FileOptions.SequentialScan))
                using (FileStream destination = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, CopyBufferSize, FileOptions.SequentialScan))
                {
                    source.CopyTo(destination, CopyBufferSize);
                    destination.Flush(true);
                }

                CommitNewFileIfMissing(temporaryPath, destinationPath);
            }
            finally
            {
                DeleteTemporaryFile(temporaryPath);
            }
        }

        private static void WriteBytesAtomically(string path, byte[] content)
        {
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            string temporaryPath = CreateTemporaryPath(directory, Path.GetFileName(path));

            try
            {
                using (FileStream stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, CopyBufferSize, FileOptions.SequentialScan))
                {
                    stream.Write(content, 0, content.Length);
                    stream.Flush(true);
                }

                CommitTemporaryFile(temporaryPath, path);
            }
            finally
            {
                DeleteTemporaryFile(temporaryPath);
            }
        }

        private static string CreateTemporaryPath(string directory, string fileName)
        {
            return Path.Combine(directory, "." + fileName + "." + Guid.NewGuid().ToString("N") + ".tmp");
        }

        private static void CommitTemporaryFile(string temporaryPath, string destinationPath)
        {
            if (File.Exists(destinationPath))
            {
                File.Replace(temporaryPath, destinationPath, null);
                return;
            }

            try
            {
                File.Move(temporaryPath, destinationPath);
            }
            catch (IOException)
            {
                // A concurrent save may have created the destination after the existence check.
                // Replace that file atomically; never delete the live file as a fallback.
                if (!File.Exists(destinationPath)) throw;
                File.Replace(temporaryPath, destinationPath, null);
            }
        }

        private static void CommitNewFileIfMissing(string temporaryPath, string destinationPath)
        {
            try
            {
                File.Move(temporaryPath, destinationPath);
            }
            catch (IOException)
            {
                // Another instance may have completed migration or saved newer settings first.
                // Keep its destination rather than replacing it with the older legacy copy.
                if (!File.Exists(destinationPath)) throw;
            }
        }

        private static void DeleteTemporaryFile(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
