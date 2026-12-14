using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Mint.Services {
    /// <summary>
    /// File-system operations for staging, replacing and restoring Mint's executable.
    /// Network transfer and user interaction remain outside this class.
    /// </summary>
    internal static class ExecutableUpdater {
        internal const long MaximumDownloadBytes = 128L * 1024L * 1024L;

        internal static string CreateStagingPath(string executablePath)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
                throw new ArgumentException("An executable path is required.", nameof(executablePath));

            string directory = Path.GetDirectoryName(Path.GetFullPath(executablePath));
            string fileName = Path.GetFileName(executablePath);
            return Path.Combine(directory, "." + fileName + ".update-" + Guid.NewGuid().ToString("N") + ".tmp");
        }

        internal static string GetBackupPath(string executablePath)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
                throw new ArgumentException("An executable path is required.", nameof(executablePath));

            return Path.GetFullPath(executablePath) + ".old";
        }

        internal static int StartReplacementAfterExit(string executablePath, string stagedPath, bool startedByWindows = false)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
                throw new ArgumentException("An executable path is required.", nameof(executablePath));
            if (string.IsNullOrWhiteSpace(stagedPath))
                throw new ArgumentException("A staged update path is required.", nameof(stagedPath));
            if (!IsValidExecutable(stagedPath))
                throw new InvalidDataException("The staged update is not a valid Windows executable.");

            string executableDirectory = Path.GetDirectoryName(Path.GetFullPath(executablePath));
            string stagedDirectory = Path.GetDirectoryName(Path.GetFullPath(stagedPath));
            if (!string.Equals(executableDirectory, stagedDirectory, StringComparison.OrdinalIgnoreCase))
                throw new IOException("The staged update must be in the same directory as the installed executable.");

            return StartHelper(executablePath, "--apply-update-helper", executablePath, stagedPath,
                startedByWindows.ToString(CultureInfo.InvariantCulture));
        }

        internal static int StartRestoreAfterExit(string executablePath, bool startedByWindows = false)
        {
            if (!IsValidExecutable(GetBackupPath(executablePath)))
                throw new InvalidDataException("The previous Mint executable backup is missing or invalid.");

            return StartHelper(executablePath, "--restore-previous-helper", executablePath,
                startedByWindows.ToString(CultureInfo.InvariantCulture));
        }

        internal static void RunReplacementHelper(string executablePath, string stagedPath, bool startedByWindows,
            int parentProcessId, long parentStartTimeTicks, bool restartAfterCompletion)
        {
            WaitForParentProcessExit(parentProcessId, parentStartTimeTicks);

            try
            {
                Replace(stagedPath, executablePath);
            }
            catch
            {
                if (restartAfterCompletion && IsValidExecutable(executablePath))
                    StartExecutable(executablePath, startedByWindows);
                throw;
            }

            if (restartAfterCompletion)
                StartExecutable(executablePath, startedByWindows);
        }

        internal static void RunRestoreHelper(string executablePath, bool startedByWindows, int parentProcessId,
            long parentStartTimeTicks, bool restartAfterCompletion)
        {
            WaitForParentProcessExit(parentProcessId, parentStartTimeTicks);

            try
            {
                RestorePreviousVersion(executablePath);
            }
            catch
            {
                if (restartAfterCompletion && IsValidExecutable(executablePath))
                    StartExecutable(executablePath, startedByWindows);
                throw;
            }

            if (restartAfterCompletion)
                StartExecutable(executablePath, startedByWindows);
        }

        internal static void TryDeleteStaleHelpers(string executablePath)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
                return;

            string directory = Path.GetDirectoryName(Path.GetFullPath(executablePath));
            string pattern = Path.GetFileNameWithoutExtension(executablePath) + ".updater-*.exe";
            string[] helpers;
            try
            {
                helpers = Directory.GetFiles(directory, pattern, SearchOption.TopDirectoryOnly);
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }
            catch (System.Security.SecurityException) { return; }

            foreach (string helper in helpers)
            {
                // The previous helper may still be exiting after it starts the new Mint process.
                for (int attempt = 0; attempt < 4 && File.Exists(helper); attempt++)
                {
                    TryDeleteStagingFile(helper);
                    TryDeleteStagingFile(helper + ".config");
                    if (File.Exists(helper))
                        System.Threading.Thread.Sleep(100);
                }
            }
        }

        private static int StartHelper(string executablePath, string helperMode, params string[] operationArguments)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
                throw new ArgumentException("An executable path is required.", nameof(executablePath));
            if (!File.Exists(executablePath))
                throw new FileNotFoundException("Mint's executable could not be found to create the update helper.", executablePath);

            string fullExecutablePath = Path.GetFullPath(executablePath);
            string directory = Path.GetDirectoryName(fullExecutablePath);
            string helperPath = Path.Combine(directory,
                Path.GetFileNameWithoutExtension(fullExecutablePath) + ".updater-" + Guid.NewGuid().ToString("N") + ".exe");
            string helperConfigPath = helperPath + ".config";
            bool helperStarted = false;

            try
            {
                CopyFileDurably(fullExecutablePath, helperPath);
                if (!IsValidExecutable(helperPath))
                    throw new InvalidDataException("Mint could not create a valid executable update helper.");

                string sourceConfigPath = fullExecutablePath + ".config";
                if (File.Exists(sourceConfigPath))
                    CopyFileDurably(sourceConfigPath, helperConfigPath);

                using (Process currentProcess = Process.GetCurrentProcess())
                {
                    long startTimeTicks = currentProcess.StartTime.ToUniversalTime().Ticks;
                    StringBuilder arguments = new StringBuilder(QuoteArgument(helperMode));
                    arguments.Append(' ').Append(QuoteArgument(fullExecutablePath));
                    for (int i = 1; i < operationArguments.Length; i++)
                        arguments.Append(' ').Append(QuoteArgument(operationArguments[i]));
                    arguments.Append(' ').Append(currentProcess.Id.ToString(CultureInfo.InvariantCulture));
                    arguments.Append(' ').Append(startTimeTicks.ToString(CultureInfo.InvariantCulture));

                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        FileName = helperPath,
                        Arguments = arguments.ToString(),
                        WorkingDirectory = directory,
                        UseShellExecute = true
                    };

                    using (Process helper = Process.Start(startInfo))
                    {
                        if (helper == null)
                            throw new InvalidOperationException("Windows did not start Mint's update helper.");

                        helperStarted = true;
                        return helper.Id;
                    }
                }
            }
            finally
            {
                if (!helperStarted)
                {
                    TryDeleteStagingFile(helperPath);
                    TryDeleteStagingFile(helperConfigPath);
                }
            }
        }

        private static string QuoteArgument(string value)
        {
            if (value == null)
                return "\"\"";

            StringBuilder result = new StringBuilder(value.Length + 2);
            result.Append('"');
            int backslashes = 0;
            foreach (char character in value)
            {
                if (character == '\\')
                {
                    backslashes++;
                    continue;
                }

                if (character == '"')
                {
                    result.Append('\\', backslashes * 2 + 1);
                    result.Append('"');
                }
                else
                {
                    if (backslashes > 0)
                        result.Append('\\', backslashes);
                    result.Append(character);
                }

                backslashes = 0;
            }

            if (backslashes > 0)
                result.Append('\\', backslashes * 2);
            result.Append('"');
            return result.ToString();
        }

        private static void WaitForParentProcessExit(int processId, long startTimeTicks)
        {
            if (processId <= 0 || startTimeTicks <= 0)
                throw new ArgumentException("The update helper received an invalid parent process identity.");

            try
            {
                using (Process parent = Process.GetProcessById(processId))
                {
                    if (parent.StartTime.ToUniversalTime().Ticks != startTimeTicks)
                        return;

                    parent.WaitForExit();
                }
            }
            catch (ArgumentException)
            {
                // The original process has already exited.
            }
            catch (InvalidOperationException)
            {
                // The original process has already exited.
            }
        }

        private static void StartExecutable(string executablePath, bool startedByWindows = false)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = Path.GetFullPath(executablePath),
                Arguments = startedByWindows ? "/startup" : string.Empty,
                WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(executablePath)),
                UseShellExecute = true
            };

            using (Process process = Process.Start(startInfo))
            {
                if (process == null)
                    throw new InvalidOperationException("Windows did not restart Mint after the executable operation.");
            }
        }

        internal static bool IsValidExecutable(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            FileInfo file = new FileInfo(path);
            file.Refresh();
            if (!file.Exists || file.Length < 0x40)
                return false;

            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt16() != 0x5A4D) // MZ
                    return false;

                stream.Position = 0x3C;
                int peOffset = reader.ReadInt32();
                if (peOffset < 0x40 || peOffset > stream.Length - 24)
                    return false;

                stream.Position = peOffset;
                if (reader.ReadUInt32() != 0x00004550) // PE\0\0
                    return false;

                reader.ReadUInt16(); // Machine
                ushort sectionCount = reader.ReadUInt16();
                stream.Position += 12; // Timestamp, symbol table pointer and symbol count.
                ushort optionalHeaderSize = reader.ReadUInt16();
                reader.ReadUInt16(); // Characteristics.

                long optionalHeaderOffset = stream.Position;
                if (sectionCount == 0 || sectionCount > 96 || optionalHeaderSize < 2 ||
                    optionalHeaderOffset > stream.Length - optionalHeaderSize)
                    return false;

                ushort optionalHeaderMagic = reader.ReadUInt16();
                return optionalHeaderMagic == 0x010B || optionalHeaderMagic == 0x020B;
            }
        }

        /// <summary>
        /// Replaces the installed executable and writes the replaced executable to the adjacent
        /// .old backup. A durable copy of the current executable is retained temporarily so a
        /// partial native replacement failure can be rolled back safely.
        /// </summary>
        internal static void Replace(string stagedPath, string executablePath)
        {
            if (!IsValidExecutable(stagedPath))
                throw new InvalidDataException("The staged update is not a valid Windows executable.");

            if (!IsValidExecutable(executablePath))
                throw new InvalidDataException("The installed Mint executable is missing or invalid; it cannot be preserved as a recovery backup.");

            string fullStagedPath = Path.GetFullPath(stagedPath);
            string fullExecutablePath = Path.GetFullPath(executablePath);
            if (!string.Equals(Path.GetDirectoryName(fullStagedPath), Path.GetDirectoryName(fullExecutablePath), StringComparison.OrdinalIgnoreCase))
                throw new IOException("The staged update must be in the same directory as the installed executable.");

            string rollbackPath = Path.Combine(
                Path.GetDirectoryName(fullExecutablePath),
                "." + Path.GetFileName(fullExecutablePath) + ".rollback-" + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                CopyFileDurably(fullExecutablePath, rollbackPath);
                if (!IsValidExecutable(rollbackPath))
                    throw new InvalidDataException("Mint could not create a valid rollback copy of the installed executable.");

                try
                {
                    File.Replace(fullStagedPath, fullExecutablePath, GetBackupPath(fullExecutablePath), true);
                }
                catch (Exception replacementException)
                {
                    bool originalStillInstalled = false;
                    try { originalStillInstalled = FilesAreIdentical(rollbackPath, fullExecutablePath); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    catch (System.Security.SecurityException) { }

                    if (!originalStillInstalled)
                    {
                        try
                        {
                            if (File.Exists(fullExecutablePath))
                                File.Replace(rollbackPath, fullExecutablePath, fullExecutablePath + ".failed", true);
                            else
                                File.Move(rollbackPath, fullExecutablePath);

                            rollbackPath = null;
                        }
                        catch (Exception recoveryException)
                        {
                            string preservedRollbackPath = rollbackPath;
                            rollbackPath = null;
                            throw new AggregateException(
                                "Mint's executable replacement failed and automatic recovery could not complete. " +
                                "The last known-good executable copy was preserved at: " + preservedRollbackPath,
                                replacementException, recoveryException);
                        }
                    }

                    throw;
                }
            }
            finally
            {
                TryDeleteStagingFile(rollbackPath);
            }
        }

        /// <summary>
        /// Restores the previous executable and preserves the failed candidate as .failed.
        /// This method is deliberately explicit; it never runs automatically over a live process.
        /// </summary>
        internal static void RestorePreviousVersion(string executablePath)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
                throw new ArgumentException("An executable path is required.", nameof(executablePath));

            string fullExecutablePath = Path.GetFullPath(executablePath);
            string backupPath = GetBackupPath(fullExecutablePath);
            if (!IsValidExecutable(backupPath))
                throw new InvalidDataException("The previous Mint executable backup is missing or invalid.");

            if (!File.Exists(fullExecutablePath))
            {
                File.Move(backupPath, fullExecutablePath);
                return;
            }

            string rollbackPath = Path.Combine(
                Path.GetDirectoryName(fullExecutablePath),
                "." + Path.GetFileName(fullExecutablePath) + ".restore-" + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                CopyFileDurably(backupPath, rollbackPath);
                try
                {
                    File.Replace(backupPath, fullExecutablePath, fullExecutablePath + ".failed", true);
                }
                catch (Exception restoreException)
                {
                    bool previousVersionInstalled = false;
                    try { previousVersionInstalled = FilesAreIdentical(rollbackPath, fullExecutablePath); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    catch (System.Security.SecurityException) { }

                    if (previousVersionInstalled)
                        return;

                    try
                    {
                        if (File.Exists(fullExecutablePath))
                            File.Replace(rollbackPath, fullExecutablePath, fullExecutablePath + ".failed", true);
                        else
                            File.Move(rollbackPath, fullExecutablePath);

                        rollbackPath = null;
                    }
                    catch (Exception recoveryException)
                    {
                        string preservedRollbackPath = rollbackPath;
                        rollbackPath = null;
                        throw new AggregateException(
                            "Mint could not complete executable recovery. The last known-good executable copy " +
                            "was preserved at: " + preservedRollbackPath,
                            restoreException, recoveryException);
                    }

                    return;
                }
            }
            finally
            {
                TryDeleteStagingFile(rollbackPath);
            }
        }

        private static void CopyFileDurably(string sourcePath, string destinationPath)
        {
            using (FileStream source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, 81920, FileOptions.SequentialScan))
            using (FileStream destination = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 81920, FileOptions.WriteThrough))
            {
                source.CopyTo(destination, 81920);
                destination.Flush(true);
            }
        }

        private static bool FilesAreIdentical(string firstPath, string secondPath)
        {
            FileInfo first = new FileInfo(firstPath);
            FileInfo second = new FileInfo(secondPath);
            first.Refresh();
            second.Refresh();
            if (!first.Exists || !second.Exists || first.Length != second.Length)
                return false;

            using (SHA256 algorithm = SHA256.Create())
            using (FileStream firstStream = new FileStream(firstPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            using (FileStream secondStream = new FileStream(secondPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                byte[] firstHash = algorithm.ComputeHash(firstStream);
                byte[] secondHash = algorithm.ComputeHash(secondStream);
                if (firstHash.Length != secondHash.Length)
                    return false;

                for (int i = 0; i < firstHash.Length; i++)
                {
                    if (firstHash[i] != secondHash[i])
                        return false;
                }

                return true;
            }
        }

        internal static void TryDeleteStagingFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
        }
    }
}
