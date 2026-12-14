using Mint.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Mint.Tests {
    internal static class Program {
        private static int _failures;

        private static int Main(string[] args)
        {
            int helperExitCode;
            if (TryRunHelperMode(args, out helperExitCode))
                return helperExitCode;

            if (args != null && args.Length > 0)
            {
                if (string.Equals(args[0], "--schedule-update", StringComparison.OrdinalIgnoreCase) && args.Length == 3)
                    return ScheduleReplacement(args[1], args[2]);
                if (string.Equals(args[0], "--schedule-restore", StringComparison.OrdinalIgnoreCase) && args.Length == 2)
                    return ScheduleRecovery(args[1]);
            }

            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
            {
                Console.Error.WriteLine("Mint regression tests require Windows and .NET Framework 4.8.");
                return 2;
            }

            Run("PE32 and PE32+ executable validation", TestExecutableValidation);
            Run("Executable replacement preserves and restores the previous version", TestReplacementAndRecovery);
            Run("Failed executable replacement leaves the installed version intact", TestReplacementFailureIsNonDestructive);
            Run("A running executable is replaced after its process exits", TestRunningExecutableReplacement);
            Run("A running executable is restored after its process exits", TestRunningExecutableRecovery);
            Run("Invalid update cannot replace the installed executable", TestInvalidReplacementIsNonDestructive);
            Run("Recovery works when the installed executable is missing", TestRestoreWhenInstalledExecutableIsMissing);
            Run("Application identity index provides correct path/title lookups", TestAppLookupIndex);
            Run("Configuration export/import preserves application metadata and preferences", TestConfigurationTransferRoundTrip);
            Run("Configuration import detects existing conflicts and rejects conflicting duplicates", TestConfigurationTransferValidation);
            Run("Configuration import reconstructs a saved group filter path", TestConfigurationTransferGroupFilter);
            Run("Configuration merge keeps local metadata and recent history while adding imported entries", TestConfigurationMergePreservesLocalState);
            Run("Legacy configuration migration preserves source files and existing destinations", TestLegacyConfigurationMigration);
            Run("Unknown application and settings fields survive JSON round-trip", TestConfigurationExtensionData);
            Run("Legacy settings default to Dark and appearance preference survives JSON round-trip", TestAppearanceModeConfiguration);
            Run("Window behavior and update preferences preserve defaults and survive JSON round-trip", TestBehaviorAndUpdatePreferences);
            Run("Tray section preferences and favorite application state survive JSON round-trip", TestFavoriteTrayPreferences);
            Run("Installed-app DisplayIcon parsing handles quoted and indexed executable paths", TestDisplayIconParsing);
            Run("Installed applications receive sensible suggested groups", TestInstalledAppGroupClassification);
            Run("Direct executable paths resolve without COM", TestDirectPathResolution);
            Run("Update staging paths are unique and share the executable directory", TestUniqueStagingPaths);
            Run("Invalid updates are rejected before handing off the running process", TestInvalidUpdateHandoffIsRejected);
            Run("Recovery is rejected before handoff when no valid backup exists", TestInvalidRecoveryHandoffIsRejected);

            Console.WriteLine();
            Console.WriteLine(_failures == 0 ? "All Mint regression tests passed." : _failures + " Mint regression test(s) failed.");
            return _failures == 0 ? 0 : 1;
        }

        private static bool TryRunHelperMode(string[] args, out int exitCode)
        {
            exitCode = 0;
            if (args == null || args.Length == 0)
                return false;

            try
            {
                if (string.Equals(args[0], "--apply-update-helper", StringComparison.OrdinalIgnoreCase) && args.Length == 6)
                {
                    bool startedByWindows;
                    int parentProcessId;
                    long parentStartTimeTicks;
                    if (!bool.TryParse(args[3], out startedByWindows) ||
                        !int.TryParse(args[4], out parentProcessId) || !long.TryParse(args[5], out parentStartTimeTicks))
                        throw new ArgumentException("The update helper received invalid process restart information.");

                    ExecutableUpdater.RunReplacementHelper(args[1], args[2], startedByWindows, parentProcessId,
                        parentStartTimeTicks, false);
                    return true;
                }

                if (string.Equals(args[0], "--restore-previous-helper", StringComparison.OrdinalIgnoreCase) && args.Length == 5)
                {
                    bool startedByWindows;
                    int parentProcessId;
                    long parentStartTimeTicks;
                    if (!bool.TryParse(args[2], out startedByWindows) ||
                        !int.TryParse(args[3], out parentProcessId) || !long.TryParse(args[4], out parentStartTimeTicks))
                        throw new ArgumentException("The recovery helper received invalid process restart information.");

                    ExecutableUpdater.RunRestoreHelper(args[1], startedByWindows, parentProcessId,
                        parentStartTimeTicks, false);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                exitCode = 1;
                return true;
            }
        }

        private static int ScheduleReplacement(string stagedPath, string helperPidPath)
        {
            try
            {
                int helperProcessId = ExecutableUpdater.StartReplacementAfterExit(
                    Assembly.GetExecutingAssembly().Location, stagedPath);
                File.WriteAllText(helperPidPath, helperProcessId.ToString());
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        private static int ScheduleRecovery(string helperPidPath)
        {
            try
            {
                int helperProcessId = ExecutableUpdater.StartRestoreAfterExit(Assembly.GetExecutingAssembly().Location);
                File.WriteAllText(helperPidPath, helperProcessId.ToString());
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS  " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.Error.WriteLine("FAIL  " + name + Environment.NewLine + ex);
            }
        }

        private static void TestExecutableValidation()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string pe32Path = Path.Combine(directory.Path, "valid-pe32.exe");
                string pe64Path = Path.Combine(directory.Path, "valid-pe64.exe");
                string invalidPath = Path.Combine(directory.Path, "invalid.exe");

                File.WriteAllBytes(pe32Path, CreatePeImage(false, 0x31));
                File.WriteAllBytes(pe64Path, CreatePeImage(true, 0x32));
                File.WriteAllBytes(invalidPath, new byte[] { 0x4D, 0x5A, 0x00, 0x00 });

                Assert(ExecutableUpdater.IsValidExecutable(pe32Path), "A PE32 executable should be accepted.");
                Assert(ExecutableUpdater.IsValidExecutable(pe64Path), "A PE32+ executable should be accepted.");
                Assert(!ExecutableUpdater.IsValidExecutable(invalidPath), "A truncated executable should be rejected.");
            }
        }

        private static void TestReplacementAndRecovery()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Path.Combine(directory.Path, "Mint.exe");
                string stagingPath = ExecutableUpdater.CreateStagingPath(executablePath);
                string backupPath = ExecutableUpdater.GetBackupPath(executablePath);
                string failedPath = executablePath + ".failed";
                byte[] original = CreatePeImage(false, 0x41);
                byte[] candidate = CreatePeImage(true, 0x42);

                File.WriteAllBytes(executablePath, original);
                File.WriteAllBytes(backupPath, CreatePeImage(false, 0x43));
                File.WriteAllBytes(stagingPath, candidate);

                ExecutableUpdater.Replace(stagingPath, executablePath);

                AssertBytes(candidate, File.ReadAllBytes(executablePath), "The staged executable should become the installed executable.");
                AssertBytes(original, File.ReadAllBytes(backupPath), "The previous executable should replace any stale backup.");
                Assert(!File.Exists(stagingPath), "The staging file should be consumed by replacement.");
                AssertNoRecoveryCopies(directory.Path);

                ExecutableUpdater.RestorePreviousVersion(executablePath);

                AssertBytes(original, File.ReadAllBytes(executablePath), "Recovery should restore the previous executable.");
                AssertBytes(candidate, File.ReadAllBytes(failedPath), "Recovery should preserve the failed candidate as .failed.");
                Assert(!File.Exists(backupPath), "Recovery should consume the .old backup.");
                AssertNoRecoveryCopies(directory.Path);
            }
        }

        private static void TestReplacementFailureIsNonDestructive()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Path.Combine(directory.Path, "Mint.exe");
                string stagingPath = ExecutableUpdater.CreateStagingPath(executablePath);
                string backupPath = ExecutableUpdater.GetBackupPath(executablePath);
                byte[] original = CreatePeImage(false, 0x45);

                File.WriteAllBytes(executablePath, original);
                File.WriteAllBytes(stagingPath, CreatePeImage(true, 0x46));
                Directory.CreateDirectory(backupPath);

                Exception replacementError = null;
                try { ExecutableUpdater.Replace(stagingPath, executablePath); }
                catch (Exception ex) { replacementError = ex; }

                Assert(replacementError != null, "Replacement should fail when the backup path is not a file.");
                AssertBytes(original, File.ReadAllBytes(executablePath), "A failed replacement must leave the installed executable intact.");
                Assert(Directory.Exists(backupPath), "The conflicting backup directory should not be removed.");
                Assert(File.Exists(stagingPath), "The caller should retain responsibility for the staged update after failure.");
                AssertNoRecoveryCopies(directory.Path);
            }
        }

        private static void TestRunningExecutableReplacement()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Path.Combine(directory.Path, "Mint.Tests.Copy.exe");
                string stagingPath = Path.Combine(directory.Path, "replacement.tmp");
                string helperPidPath = Path.Combine(directory.Path, "helper.pid");
                string backupPath = ExecutableUpdater.GetBackupPath(executablePath);
                CopyTestRuntime(executablePath);
                byte[] original = File.ReadAllBytes(executablePath);
                byte[] replacement = new byte[original.Length + 1];
                Buffer.BlockCopy(original, 0, replacement, 0, original.Length);
                replacement[replacement.Length - 1] = 0x7B;
                File.WriteAllBytes(stagingPath, replacement);

                RunTestChild(executablePath, "--schedule-update " + QuoteArgument(stagingPath) + " " + QuoteArgument(helperPidPath));
                WaitForHelper(File.ReadAllText(helperPidPath));

                Assert(File.Exists(backupPath), "The previous running executable should be preserved as .old.");
                AssertBytes(original, File.ReadAllBytes(backupPath), "The .old backup should contain the original executable.");
                AssertBytes(replacement, File.ReadAllBytes(executablePath), "The helper should replace the executable after its original process exits.");
                Assert(ExecutableUpdater.IsValidExecutable(executablePath), "The replacement should remain a valid PE executable.");
                AssertNoRecoveryCopies(directory.Path);
            }
        }

        private static void TestRunningExecutableRecovery()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Path.Combine(directory.Path, "Mint.Tests.Copy.exe");
                string backupPath = ExecutableUpdater.GetBackupPath(executablePath);
                string failedPath = executablePath + ".failed";
                string helperPidPath = Path.Combine(directory.Path, "helper.pid");
                CopyTestRuntime(executablePath);
                byte[] original = File.ReadAllBytes(executablePath);
                byte[] previous = new byte[original.Length + 1];
                Buffer.BlockCopy(original, 0, previous, 0, original.Length);
                previous[previous.Length - 1] = 0x7C;
                File.WriteAllBytes(backupPath, previous);

                RunTestChild(executablePath, "--schedule-restore " + QuoteArgument(helperPidPath));
                WaitForHelper(File.ReadAllText(helperPidPath));

                AssertBytes(previous, File.ReadAllBytes(executablePath), "The helper should restore the previous version after its original process exits.");
                AssertBytes(original, File.ReadAllBytes(failedPath), "The replaced executable should be preserved as .failed.");
                Assert(!File.Exists(backupPath), "The .old backup should be consumed by recovery.");
                Assert(ExecutableUpdater.IsValidExecutable(executablePath), "The restored executable should remain a valid PE executable.");
                AssertNoRecoveryCopies(directory.Path);
            }
        }

        private static string QuoteArgument(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\\\"") + "\"";
        }

        private static void WaitForHelper(string processIdText)
        {
            int processId;
            Assert(int.TryParse(processIdText, out processId) && processId > 0, "The parent process did not record the helper process ID.");

            try
            {
                using (Process helper = Process.GetProcessById(processId))
                {
                    Assert(helper.WaitForExit(30000), "The executable helper did not complete within 30 seconds.");
                    Assert(helper.ExitCode == 0, "The executable helper reported a failure. Exit code: " + helper.ExitCode);
                }
            }
            catch (ArgumentException)
            {
                // The helper may have exited between reading the process ID and opening its process handle.
            }
        }

        private static void AssertNoRecoveryCopies(string directory)
        {
            bool found = Directory.GetFiles(directory).Any(delegate (string path)
            {
                string name = Path.GetFileName(path);
                return name.IndexOf(".rollback-", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf(".restore-", StringComparison.OrdinalIgnoreCase) >= 0;
            });

            Assert(!found, "Temporary executable recovery copies should be removed after a completed operation.");
        }

        private static void CopyTestRuntime(string executablePath)
        {
            string directory = Path.GetDirectoryName(executablePath);
            string testAssemblyPath = Assembly.GetExecutingAssembly().Location;
            string mintAssemblyPath = typeof(ExecutableUpdater).Assembly.Location;
            string jsonAssemblyPath = typeof(JsonConvert).Assembly.Location;

            File.Copy(testAssemblyPath, executablePath);
            File.Copy(mintAssemblyPath, Path.Combine(directory, Path.GetFileName(mintAssemblyPath)));
            File.Copy(jsonAssemblyPath, Path.Combine(directory, Path.GetFileName(jsonAssemblyPath)));

            string configPath = testAssemblyPath + ".config";
            if (File.Exists(configPath))
                File.Copy(configPath, executablePath + ".config");
        }

        private static void RunTestChild(string executablePath, string argument)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = argument,
                WorkingDirectory = Path.GetDirectoryName(executablePath),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (Process child = Process.Start(startInfo))
            {
                if (child == null)
                    throw new InvalidOperationException("Windows did not start the executable lifecycle test process.");

                if (!child.WaitForExit(30000))
                {
                    child.Kill();
                    child.WaitForExit();
                    throw new TimeoutException("The child process did not finish scheduling the executable operation.");
                }

                string output = child.StandardOutput.ReadToEnd();
                string error = child.StandardError.ReadToEnd();
                Assert(child.ExitCode == 0,
                    "The running executable operation failed. Exit code: " + child.ExitCode +
                    Environment.NewLine + output + Environment.NewLine + error);
            }
        }

        private static void TestInvalidReplacementIsNonDestructive()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Path.Combine(directory.Path, "Mint.exe");
                string stagingPath = ExecutableUpdater.CreateStagingPath(executablePath);
                string backupPath = ExecutableUpdater.GetBackupPath(executablePath);
                byte[] original = CreatePeImage(false, 0x51);
                byte[] staleBackup = CreatePeImage(false, 0x52);

                File.WriteAllBytes(executablePath, original);
                File.WriteAllBytes(backupPath, staleBackup);
                File.WriteAllText(stagingPath, "not a Windows executable");

                AssertThrows<InvalidDataException>(delegate
                {
                    ExecutableUpdater.Replace(stagingPath, executablePath);
                });

                AssertBytes(original, File.ReadAllBytes(executablePath), "An invalid update must not alter the installed executable.");
                AssertBytes(staleBackup, File.ReadAllBytes(backupPath), "An invalid update must not alter the recovery backup.");
                Assert(File.Exists(stagingPath), "The caller should retain responsibility for cleaning an invalid staging file.");
            }
        }

        private static void TestRestoreWhenInstalledExecutableIsMissing()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Path.Combine(directory.Path, "Mint.exe");
                string backupPath = ExecutableUpdater.GetBackupPath(executablePath);
                byte[] previous = CreatePeImage(true, 0x61);
                File.WriteAllBytes(backupPath, previous);

                ExecutableUpdater.RestorePreviousVersion(executablePath);

                AssertBytes(previous, File.ReadAllBytes(executablePath), "Recovery should move the backup into place when the installed file is missing.");
                Assert(!File.Exists(backupPath), "The restored backup should no longer remain at the backup path.");
            }
        }


        private static void TestAppLookupIndex()
        {
            App editor = new App { AppTitle = "Editor", AppLink = @"C:\Tools\editor.exe" };
            App editorCopy = new App { AppTitle = " editor ", AppLink = @"C:\Tools\editor.exe" };
            App browser = new App { AppTitle = "Browser", AppLink = @"C:\Tools\browser.exe" };

            AppLookupIndex index = new AppLookupIndex(
                delegate (App app) { return app.AppTitle; },
                delegate (string path) { return (path ?? string.Empty).Trim(); });
            index.Rebuild(new[] { editor, editorCopy, browser });

            Assert(index.Contains(editor), "The membership index should contain configured application instances.");
            Assert(ReferenceEquals(index.FindByPath(@"c:\TOOLS\EDITOR.EXE"), editor),
                "Path lookup should be case-insensitive and preserve the first matching application.");
            Assert(index.HasDuplicateTitle("EDITOR", null), "Duplicate title lookup should detect another matching title.");
            Assert(index.HasDuplicateTitle("Editor", editor),
                "Excluding the edited application should still detect a second application with the same title.");
            Assert(!index.HasDuplicateTitle("Browser", browser),
                "An application should not conflict with its own title.");
            Assert(index.HasDuplicatePath(@"C:\Tools\EDITOR.exe", editor),
                "Path duplicate lookup should detect a second matching application.");
            Assert(!index.HasDuplicatePath(@"C:\Tools\browser.exe", browser),
                "An application should not conflict with its own path.");

            index.Rebuild(new[] { editor, editor });
            Assert(!index.HasDuplicateTitle("Editor", editor),
                "Repeated references to the edited application should not count as another title.");
            Assert(!index.HasDuplicatePath(@"C:\Tools\editor.exe", editor),
                "Repeated references to the edited application should not count as another path.");

            index.Rebuild(new[] { browser });
            Assert(!index.Contains(editor), "Rebuilding must remove stale application membership.");
            Assert(index.FindByPath(@"C:\Tools\editor.exe") == null,
                "Rebuilding must remove stale path lookups.");
        }

        private static void TestConfigurationTransferRoundTrip()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string exportPath = System.IO.Path.Combine(directory.Path, "Mint-Configuration.json");
                AppsStructure apps = new AppsStructure();
                apps.Groups.Add("Development");
                apps.Groups.Add("Development/Editors");
                apps.Apps.Add(new App
                {
                    AppTitle = "Editor",
                    AppLink = @"C:\Tools\editor.exe",
                    AppGroup = "Development/Editors",
                    AppParams = "--safe-mode",
                    RunAsAdministrator = true,
                    RunOnMintStartup = true,
                    IsFavorite = true,
                    ExtensionData = new Dictionary<string, JToken>
                    {
                        { "futureAppFlag", JToken.FromObject(true) }
                    }
                });
                apps.RecentApps.Add(@"C:\Tools\editor.exe");
                apps.ExtensionData["futureAppsOption"] = JToken.FromObject("preserve");

                SettingsJson settings = new SettingsJson
                {
                    Theme = Theme.Jade,
                    AppearanceMode = AppearanceMode.Light,
                    AutoStart = true,
                    StartMinimized = true,
                    CloseToTray = false,
                    AppsGroupFilterPath = "Development/Editors",
                    AppsSearchText = "editor",
                    RecentAppsLimit = 15
                };
                settings.ExtensionData["futureSettingsOption"] = JToken.FromObject(42);

                ConfigurationTransferService.Export(exportPath, apps, settings, true);
                ConfigurationImportPlan plan = ConfigurationTransferService.ReadImport(exportPath, new AppsStructure());

                Assert(plan.Apps.Apps.Count == 1, "The exported application should be imported.");
                App importedApp = plan.Apps.Apps[0];
                Assert(importedApp.AppTitle == "Editor" && importedApp.AppGroup == "Development/Editors", "Application identity and group metadata should survive export/import.");
                Assert(importedApp.AppParams == "--safe-mode" && importedApp.RunAsAdministrator && importedApp.RunOnMintStartup && importedApp.IsFavorite,
                    "Launch arguments, elevation, startup launch and favorite state should survive export/import.");
                Assert(importedApp.ExtensionData.ContainsKey("futureAppFlag"), "Unknown application metadata should survive export/import.");
                Assert(plan.Apps.ExtensionData.ContainsKey("futureAppsOption"), "Unknown application-list metadata should survive export/import.");
                Assert(plan.Settings.ExtensionData.ContainsKey("futureSettingsOption"), "Unknown settings metadata should survive export/import.");
                Assert(plan.Settings.Theme == Theme.Jade && plan.Settings.AppearanceMode == AppearanceMode.Light &&
                    plan.Settings.AutoStart && plan.Settings.StartMinimized && !plan.Settings.CloseToTray &&
                    plan.Settings.AppsGroupFilterPath == "Development/Editors" && plan.Settings.AppsSearchText == "editor" &&
                    plan.Settings.RecentAppsLimit == 15, "Mint preferences and saved Apps view state should survive export/import.");
                Assert(plan.PerMonitorV2DpiEnabled, "The Per-Monitor V2 DPI preference should survive export/import.");
            }
        }

        private static void TestConfigurationTransferValidation()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string exportPath = System.IO.Path.Combine(directory.Path, "Mint-Configuration.json");
                AppsStructure apps = new AppsStructure();
                apps.Apps.Add(new App
                {
                    AppTitle = "Imported Editor",
                    AppLink = @"C:\Tools\editor.exe",
                    AppParams = "--safe-mode"
                });
                ConfigurationTransferService.Export(exportPath, apps, new SettingsJson(), false);

                AppsStructure existingApps = new AppsStructure();
                existingApps.Apps.Add(new App
                {
                    AppTitle = "Current Editor",
                    AppLink = @"C:\Tools\editor.exe",
                    AppParams = "--safe-mode"
                });
                ConfigurationImportPlan plan = ConfigurationTransferService.ReadImport(exportPath, existingApps);
                Assert(plan.ExistingApplicationMatchCount == 1 && plan.ExistingApplicationConflictCount == 1 && plan.NewApplicationCount == 0,
                    "An existing launch identity with different metadata should be reported as a conflict, not a new application.");
                Assert(plan.ExistingApplicationConflictNames.Contains("Imported Editor"),
                    "The import preview should identify which existing applications have conflicting metadata.");

                AppsStructure differentArguments = new AppsStructure();
                differentArguments.Apps.Add(new App
                {
                    AppTitle = "Editor",
                    AppLink = @"c:\tools\EDITOR.exe",
                    AppParams = "--SAFE-MODE"
                });
                ConfigurationImportPlan distinctLaunch = ConfigurationTransferService.ReadImport(exportPath, differentArguments);
                Assert(distinctLaunch.NewApplicationCount == 1 && distinctLaunch.ExistingApplicationMatchCount == 0,
                    "Executable paths should compare case-insensitively while launch arguments remain case-sensitive.");

                apps.Apps.Add(new App
                {
                    AppTitle = "Conflicting Editor",
                    AppLink = @"C:\Tools\editor.exe",
                    AppParams = "--safe-mode"
                });
                ConfigurationTransferService.Export(exportPath, apps, new SettingsJson(), false);
                AssertThrows<InvalidDataException>(delegate
                {
                    ConfigurationTransferService.ReadImport(exportPath, new AppsStructure());
                });

                File.WriteAllText(exportPath,
                    "{ \"format\": \"Mint.Configuration\", \"format\": \"Mint.Configuration\" }", new System.Text.UTF8Encoding(false));
                AssertThrows<InvalidDataException>(delegate
                {
                    ConfigurationTransferService.ReadImport(exportPath, new AppsStructure());
                });

                File.WriteAllText(exportPath,
                    "{ \"format\": \"Mint.Configuration\", \"Format\": \"Mint.Configuration\" }", new System.Text.UTF8Encoding(false));
                AssertThrows<InvalidDataException>(delegate
                {
                    ConfigurationTransferService.ReadImport(exportPath, new AppsStructure());
                });

                AppsStructure missingPath = new AppsStructure();
                missingPath.Apps.Add(new App { AppTitle = "Invalid entry", AppLink = string.Empty });
                ConfigurationTransferService.Export(exportPath, missingPath, new SettingsJson(), false);
                AssertThrows<InvalidDataException>(delegate
                {
                    ConfigurationTransferService.ReadImport(exportPath, new AppsStructure());
                });

                AppsStructure relativePath = new AppsStructure();
                relativePath.Apps.Add(new App { AppTitle = "Relative entry", AppLink = @"Tools\editor.exe" });
                ConfigurationTransferService.Export(exportPath, relativePath, new SettingsJson(), false);
                AssertThrows<InvalidDataException>(delegate
                {
                    ConfigurationTransferService.ReadImport(exportPath, new AppsStructure());
                });

                AppsStructure validApps = new AppsStructure();
                validApps.Apps.Add(new App { AppTitle = "Editor", AppLink = @"C:\Tools\editor.exe" });
                ConfigurationTransferService.Export(exportPath, validApps, new SettingsJson(), false);
                JObject missingDpi = JObject.Parse(File.ReadAllText(exportPath));
                missingDpi.Remove("perMonitorV2DpiEnabled");
                File.WriteAllText(exportPath, missingDpi.ToString(Formatting.Indented), new System.Text.UTF8Encoding(false));
                AssertThrows<InvalidDataException>(delegate
                {
                    ConfigurationTransferService.ReadImport(exportPath, new AppsStructure());
                });
            }
        }

        private static void TestConfigurationTransferGroupFilter()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string exportPath = System.IO.Path.Combine(directory.Path, "Mint-Configuration.json");
                AppsStructure apps = new AppsStructure();
                apps.Groups.Add("Declared/Nested");
                SettingsJson settings = new SettingsJson { AppsGroupFilterPath = "Portable/Review" };
                ConfigurationTransferService.Export(exportPath, apps, settings, false);

                ConfigurationImportPlan plan = ConfigurationTransferService.ReadImport(exportPath, new AppsStructure());
                Assert(plan.Apps.Groups.Contains("Declared") && plan.Apps.Groups.Contains("Declared/Nested"),
                    "A nested group entry should reconstruct its missing parent path.");
                Assert(plan.Apps.Groups.Contains("Portable") && plan.Apps.Groups.Contains("Portable/Review"),
                    "A selected nested group filter should reconstruct its missing parent and child groups.");
                Assert(plan.AddedReferencedGroupCount == 3,
                    "The import plan should report reconstructed parent groups and saved filter paths.");
            }
        }

        private static void TestConfigurationMergePreservesLocalState()
        {
            AppsStructure current = new AppsStructure();
            current.Apps.Add(new App
            {
                AppTitle = "Local Editor",
                AppLink = @"C:\Tools\editor.exe",
                AppParams = "--safe-mode",
                IsFavorite = true
            });
            current.Groups.Add("Local");
            current.RecentApps.Add(@"C:\Tools\editor.exe");
            current.ExtensionData["localSetting"] = JToken.FromObject(true);

            AppsStructure imported = new AppsStructure();
            imported.Apps.Add(new App
            {
                AppTitle = "Imported Editor",
                AppLink = @"c:\tools\EDITOR.exe",
                AppParams = "--safe-mode",
                IsFavorite = false
            });
            imported.Apps.Add(new App
            {
                AppTitle = "New Tool",
                AppLink = @"C:\Tools\new-tool.exe",
                AppGroup = "Imported/Tools"
            });
            imported.Groups.Add("Imported");
            imported.Groups.Add("Imported/Tools");
            imported.RecentApps.Add(@"C:\Tools\new-tool.exe");
            imported.RecentApps.Add(@"C:\Tools\editor.exe");
            imported.ExtensionData["importedSetting"] = JToken.FromObject("preserved");

            int addedApplications;
            int addedGroups;
            int conflictsKept;
            AppsStructure merged = ConfigurationTransferService.MergeAppsStructure(
                current, imported, out addedApplications, out addedGroups, out conflictsKept);

            Assert(merged.Apps.Count == 2 && addedApplications == 1,
                "Merge should add only new launch identities and keep the local conflicting entry.");
            Assert(merged.Apps[0].AppTitle == "Local Editor" && merged.Apps[0].IsFavorite,
                "The current PC's metadata and favorite state must win for an existing launch identity.");
            Assert(addedGroups == 2 && merged.Groups.Contains("Local") && merged.Groups.Contains("Imported/Tools"),
                "Merge should preserve local groups and add imported groups.");
            Assert(conflictsKept == 1, "Merge should report one metadata conflict kept locally.");
            Assert(merged.RecentApps.Count == 2 && merged.RecentApps[0] == @"C:\Tools\editor.exe",
                "Current recent history should remain first, with imported history appended without duplicates.");
            Assert(merged.ExtensionData.ContainsKey("localSetting") && merged.ExtensionData.ContainsKey("importedSetting"),
                "Merge should preserve local and non-conflicting imported extension metadata.");
        }

        private static void TestLegacyConfigurationMigration()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string legacyPath = Path.Combine(directory.Path, "legacy.json");
                string destinationPath = Path.Combine(directory.Path, "Mint", "Apps.json");
                byte[] legacyContent = System.Text.Encoding.UTF8.GetBytes("{ \"Apps\": [] }");
                File.WriteAllBytes(legacyPath, legacyContent);

                AppDataStore.MigrateLegacyFileFromPath(destinationPath, legacyPath);

                AssertBytes(legacyContent, File.ReadAllBytes(destinationPath), "Migration should copy the legacy configuration byte-for-byte.");
                AssertBytes(legacyContent, File.ReadAllBytes(legacyPath), "Migration must leave the original legacy configuration untouched.");

                byte[] currentContent = System.Text.Encoding.UTF8.GetBytes("{ \"Apps\": [ { \"AppTitle\": \"Current\" } ] }");
                File.WriteAllBytes(destinationPath, currentContent);
                AppDataStore.MigrateLegacyFileFromPath(destinationPath, legacyPath);

                AssertBytes(currentContent, File.ReadAllBytes(destinationPath), "Migration must never overwrite an existing destination.");
                AssertBytes(legacyContent, File.ReadAllBytes(legacyPath), "A later migration attempt must still leave the source untouched.");
            }
        }

        private static void TestConfigurationExtensionData()
        {
            const string appsJson = @"{
                'Apps': [ { 'AppTitle': 'Editor', 'AppLink': 'C:\\editor.exe', 'FutureAppSetting': { 'enabled': true } } ],
                'Groups': [ 'Tools' ],
                'FutureRootSetting': { 'revision': 7 }
            }";
            AppsStructure apps = JsonConvert.DeserializeObject<AppsStructure>(appsJson);
            Assert(apps != null && apps.ExtensionData.ContainsKey("FutureRootSetting"), "Unknown root application-list fields should be retained.");
            Assert(apps.Apps.Count == 1 && apps.Apps[0].ExtensionData.ContainsKey("FutureAppSetting"), "Unknown application fields should be retained.");
            Assert(apps.RecentApps != null && apps.RecentApps.Count == 0,
                "Legacy application-list files without recent history should initialize an empty recent list.");
            apps.RecentApps.Add(@"C:\editor.exe");

            JObject serializedApps = JObject.Parse(JsonConvert.SerializeObject(apps));
            Assert(serializedApps["FutureRootSetting"] != null, "Unknown root fields should be written back.");
            Assert(serializedApps["Apps"][0]["FutureAppSetting"] != null, "Unknown application fields should be written back.");
            Assert(serializedApps["RecentApps"] != null && serializedApps["RecentApps"].Count() == 1,
                "Recent application paths should be persisted with the application structure.");
            AppsStructure restoredApps = JsonConvert.DeserializeObject<AppsStructure>(serializedApps.ToString());
            Assert(restoredApps.RecentApps.Count == 1 &&
                string.Equals(restoredApps.RecentApps[0], @"C:\editor.exe", StringComparison.OrdinalIgnoreCase),
                "Recent application paths should survive a JSON round-trip.");

            SettingsJson settings = JsonConvert.DeserializeObject<SettingsJson>(
                "{ 'Theme': 0, 'AutoStart': true, 'FuturePreference': { 'enabled': true } }");
            Assert(settings != null && settings.ExtensionData.ContainsKey("FuturePreference"), "Unknown settings fields should be retained.");
            JObject serializedSettings = JObject.Parse(JsonConvert.SerializeObject(settings));
            Assert(serializedSettings["FuturePreference"] != null, "Unknown settings fields should be written back.");
        }

        private static void TestAppearanceModeConfiguration()
        {
            SettingsJson legacy = JsonConvert.DeserializeObject<SettingsJson>(
                "{ 'Theme': 0, 'AutoStart': true, 'OpenMenuOnSingleClick': true }");
            Assert(legacy != null && legacy.AppearanceMode == AppearanceMode.Dark,
                "Settings written before appearance modes were introduced must retain the Dark default.");

            foreach (AppearanceMode mode in new[] { AppearanceMode.Dark, AppearanceMode.Light, AppearanceMode.System })
            {
                legacy.AppearanceMode = mode;
                SettingsJson restored = JsonConvert.DeserializeObject<SettingsJson>(JsonConvert.SerializeObject(legacy));
                Assert(restored != null && restored.AppearanceMode == mode,
                    "The " + mode + " appearance mode must survive a settings JSON round-trip.");
            }
        }

        private static void TestBehaviorAndUpdatePreferences()
        {
            SettingsJson legacy = JsonConvert.DeserializeObject<SettingsJson>(
                "{ 'Theme': 0, 'AutoStart': false, 'StartMinimized': false, 'OpenMenuOnSingleClick': true }");
            Assert(legacy != null && legacy.RememberWindowBounds,
                "Existing settings should enable window placement memory by default.");
            Assert(legacy.CloseToTray,
                "Existing settings should preserve the current close-to-tray behavior.");
            Assert(legacy.ConfirmBeforeRemovingApps,
                "Existing settings should preserve removal confirmations.");
            Assert(legacy.CheckForUpdatesAutomatically,
                "Existing settings should preserve automatic startup update checks.");
            Assert(legacy.UpdateNotificationMode == UpdateNotificationMode.Smart,
                "Existing settings should retain the current smart notification behavior.");

            legacy.RememberWindowBounds = true;
            legacy.WindowPlacement = new WindowPlacementSettings
            {
                Left = -1200,
                Top = 80,
                Width = 1280,
                Height = 820,
                IsMaximized = true
            };
            legacy.WindowPlacement.ExtensionData["FutureWindowProperty"] = new JValue(true);
            legacy.CloseToTray = false;
            legacy.ConfirmBeforeRemovingApps = false;
            legacy.CheckForUpdatesAutomatically = false;
            legacy.UpdateNotificationMode = UpdateNotificationMode.Tray;

            SettingsJson restored = JsonConvert.DeserializeObject<SettingsJson>(JsonConvert.SerializeObject(legacy));
            Assert(restored != null && !restored.CloseToTray && !restored.ConfirmBeforeRemovingApps &&
                !restored.CheckForUpdatesAutomatically && restored.UpdateNotificationMode == UpdateNotificationMode.Tray,
                "Behavior and update preferences should survive a settings JSON round-trip.");
            Assert(restored.WindowPlacement != null && restored.WindowPlacement.Left == -1200 &&
                restored.WindowPlacement.Width == 1280 && restored.WindowPlacement.Height == 820 &&
                restored.WindowPlacement.IsMaximized,
                "Saved normal window bounds and maximized state should survive a settings JSON round-trip.");
            Assert(restored.WindowPlacement.ExtensionData.ContainsKey("FutureWindowProperty"),
                "Unknown future window placement fields should survive a settings JSON round-trip.");
        }

        private static void TestFavoriteTrayPreferences()
        {
            SettingsJson legacy = JsonConvert.DeserializeObject<SettingsJson>(
                "{ 'Theme': 0, 'AutoStart': false, 'OpenMenuOnSingleClick': true }");
            Assert(legacy != null && legacy.ShowRecentAppsInTray,
                "Existing settings should keep the Recent apps tray section visible by default.");
            Assert(legacy != null && legacy.ShowFavoriteAppsInTray,
                "Existing settings should keep the Favorite apps tray section visible by default.");
            Assert(legacy != null && legacy.RecentAppsLimit == 10,
                "Existing settings should default to ten recent applications.");

            legacy.ShowRecentAppsInTray = false;
            legacy.ShowFavoriteAppsInTray = false;
            foreach (int limit in new[] { 5, 10, 15 })
            {
                legacy.RecentAppsLimit = limit;
                SettingsJson restoredSettings = JsonConvert.DeserializeObject<SettingsJson>(
                    JsonConvert.SerializeObject(legacy));
                Assert(restoredSettings != null && !restoredSettings.ShowRecentAppsInTray &&
                    !restoredSettings.ShowFavoriteAppsInTray && restoredSettings.RecentAppsLimit == limit,
                    "Tray visibility and the " + limit + "-item limit should survive a JSON round-trip.");
            }

            AppsStructure legacyApps = JsonConvert.DeserializeObject<AppsStructure>(
                "{ 'Apps': [ { 'AppTitle': 'Legacy editor', 'AppLink': 'Legacy.exe' } ], 'Groups': [] }");
            Assert(legacyApps != null && legacyApps.Apps.Count == 1 && !legacyApps.Apps[0].IsFavorite,
                "Applications created before favorites were introduced should remain non-favorites.");

            AppsStructure apps = JsonConvert.DeserializeObject<AppsStructure>(
                "{ 'Apps': [ { 'AppTitle': 'Editor', 'AppLink': 'Editor.exe', 'IsFavorite': true } ], 'Groups': [] }");
            Assert(apps != null && apps.Apps.Count == 1 && apps.Apps[0].IsFavorite,
                "Favorite state should deserialize for an application.");
            JObject serialized = JObject.Parse(JsonConvert.SerializeObject(apps));
            Assert((bool)serialized["Apps"][0]["IsFavorite"],
                "Favorite state should be persisted with the application entry.");
        }

        private static void TestDisplayIconParsing()
        {
            string quotedPath = @"C:\Program Files\Vendor, Inc\Editor.exe";
            string parsedQuoted = InstalledAppDiscoveryService.ParseDisplayIconPath("\"" + quotedPath + "\",0");
            Assert(string.Equals(quotedPath, parsedQuoted, StringComparison.OrdinalIgnoreCase),
                "Quoted DisplayIcon paths must preserve spaces, commas and the executable path.");

            string unquotedPath = @"C:\Program Files\Vendor\Editor.exe, -1";
            string parsedUnquoted = InstalledAppDiscoveryService.ParseDisplayIconPath(unquotedPath);
            Assert(string.Equals(@"C:\Program Files\Vendor\Editor.exe", parsedUnquoted, StringComparison.OrdinalIgnoreCase),
                "Unquoted DisplayIcon paths must exclude the optional icon index.");

            Assert(InstalledAppDiscoveryService.ParseDisplayIconPath("\"C:\\Broken\\Editor.exe,0") == null,
                "A quoted DisplayIcon value without a closing quote must be rejected.");
            Assert(InstalledAppDiscoveryService.ParseDisplayIconPath(string.Empty) == null,
                "An empty DisplayIcon value must not produce a launch path.");
        }

        private static void TestInstalledAppGroupClassification()
        {
            Assert(string.Equals("Development", InstalledAppGroupClassifier.Suggest(new InstalledAppCandidate
            {
                DisplayName = "Microsoft Visual Studio Code"
            }), StringComparison.Ordinal), "Visual Studio Code should be grouped under Development.");

            Assert(string.Equals("Browsers", InstalledAppGroupClassifier.Suggest(new InstalledAppCandidate
            {
                DisplayName = "Google Chrome"
            }), StringComparison.Ordinal), "Google Chrome should be grouped under Browsers.");

            Assert(string.Equals("Communication", InstalledAppGroupClassifier.Suggest(new InstalledAppCandidate
            {
                DisplayName = "Discord"
            }), StringComparison.Ordinal), "Discord should be grouped under Communication.");

            Assert(string.Equals("Multimedia", InstalledAppGroupClassifier.Suggest(new InstalledAppCandidate
            {
                DisplayName = "VLC media player"
            }), StringComparison.Ordinal), "VLC should be grouped under Multimedia.");

            Assert(string.Equals("Creative", InstalledAppGroupClassifier.Suggest(new InstalledAppCandidate
            {
                DisplayName = "Adobe Photoshop 2026"
            }), StringComparison.Ordinal), "Photoshop should be grouped under Creative.");

            Assert(string.Equals("Tools", InstalledAppGroupClassifier.Suggest(new InstalledAppCandidate
            {
                DisplayName = "7-Zip"
            }), StringComparison.Ordinal), "7-Zip should be grouped under Tools.");

            Assert(string.Equals("Development", InstalledAppGroupClassifier.Suggest(new InstalledAppCandidate
            {
                DisplayName = "Unrecognized product",
                InstallLocation = @"C:\Program Files\JetBrains\Rider"
            }), StringComparison.Ordinal), "The installation location should help classify applications when the display name is generic.");

            Assert(string.Equals("Tools", InstalledAppGroupClassifier.Suggest(new InstalledAppCandidate
            {
                DisplayName = "An unrecognized desktop utility"
            }), StringComparison.Ordinal), "Unknown applications should fall back to Tools.");
        }

        private static void TestDirectPathResolution()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            using (ShortcutResolver resolver = new ShortcutResolver())
            {
                string executablePath = Path.Combine(directory.Path, "editor.exe");
                File.WriteAllText(executablePath, "test file");
                string parameters = "--profile test";
                string resolvedPath;
                string error;

                bool resolved = resolver.TryResolve(executablePath, ref parameters, out resolvedPath, out error);

                Assert(resolved, "A direct executable path should resolve successfully.");
                Assert(string.Equals(Path.GetFullPath(executablePath), resolvedPath, StringComparison.OrdinalIgnoreCase), "The path should be normalized.");
                Assert(parameters == "--profile test", "Direct path resolution must not change launch parameters.");
                Assert(error == null, "Successful resolution should not return an error.");
            }
        }

        private static void TestUniqueStagingPaths()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Path.Combine(directory.Path, "Mint.exe");
                string first = ExecutableUpdater.CreateStagingPath(executablePath);
                string second = ExecutableUpdater.CreateStagingPath(executablePath);

                Assert(!string.Equals(first, second, StringComparison.OrdinalIgnoreCase), "Each update should receive a unique staging path.");
                Assert(string.Equals(Path.GetDirectoryName(first), directory.Path, StringComparison.OrdinalIgnoreCase), "The staging file must share the executable directory.");
            }
        }

        private static void TestInvalidUpdateHandoffIsRejected()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Assembly.GetExecutingAssembly().Location;
                string invalidStagingPath = Path.Combine(directory.Path, "invalid.tmp");
                File.WriteAllText(invalidStagingPath, "not an executable");
                string helperDirectory = Path.GetDirectoryName(executablePath);
                int helperCountBefore = Directory.GetFiles(helperDirectory, "Mint.Tests.updater-*.exe").Length;

                AssertThrows<InvalidDataException>(delegate
                {
                    ExecutableUpdater.StartReplacementAfterExit(executablePath, invalidStagingPath);
                });

                string externalStagingPath = Path.Combine(directory.Path, "valid-but-external.exe");
                File.WriteAllBytes(externalStagingPath, CreatePeImage(false, 0x71));
                AssertThrows<IOException>(delegate
                {
                    ExecutableUpdater.StartReplacementAfterExit(executablePath, externalStagingPath);
                });

                Assert(Directory.GetFiles(helperDirectory, "Mint.Tests.updater-*.exe").Length == helperCountBefore,
                    "An invalid or external update must not create an updater helper.");
            }
        }

        private static void TestInvalidRecoveryHandoffIsRejected()
        {
            using (TemporaryDirectory directory = new TemporaryDirectory())
            {
                string executablePath = Path.Combine(directory.Path, "Mint.Tests.Copy.exe");
                File.Copy(Assembly.GetExecutingAssembly().Location, executablePath);

                AssertThrows<InvalidDataException>(delegate
                {
                    ExecutableUpdater.StartRestoreAfterExit(executablePath);
                });

                Assert(Directory.GetFiles(directory.Path, "Mint.Tests.Copy.updater-*.exe").Length == 0,
                    "Recovery without a valid backup must not create an updater helper.");
            }
        }

        private static byte[] CreatePeImage(bool is64Bit, byte marker)
        {
            const int peOffset = 0x80;
            ushort optionalHeaderSize = is64Bit ? (ushort)0xF0 : (ushort)0xE0;
            int optionalHeaderOffset = peOffset + 4 + 20;
            byte[] image = new byte[optionalHeaderOffset + optionalHeaderSize + 1];

            image[0] = 0x4D;
            image[1] = 0x5A;
            WriteUInt32(image, 0x3C, peOffset);
            WriteUInt32(image, peOffset, 0x00004550);

            int fileHeaderOffset = peOffset + 4;
            WriteUInt16(image, fileHeaderOffset, is64Bit ? (ushort)0x8664 : (ushort)0x014C);
            WriteUInt16(image, fileHeaderOffset + 2, 1);
            WriteUInt16(image, fileHeaderOffset + 16, optionalHeaderSize);
            WriteUInt16(image, fileHeaderOffset + 18, 0x0022);
            WriteUInt16(image, optionalHeaderOffset, is64Bit ? (ushort)0x020B : (ushort)0x010B);
            image[image.Length - 1] = marker;
            return image;
        }

        private static void WriteUInt16(byte[] buffer, int offset, ushort value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            Buffer.BlockCopy(bytes, 0, buffer, offset, bytes.Length);
        }

        private static void WriteUInt32(byte[] buffer, int offset, uint value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            Buffer.BlockCopy(bytes, 0, buffer, offset, bytes.Length);
        }

        private static void AssertBytes(byte[] expected, byte[] actual, string message)
        {
            Assert(expected.SequenceEqual(actual), message);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void AssertThrows<TException>(Action action) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }

            throw new InvalidOperationException("Expected exception: " + typeof(TException).FullName);
        }

        private sealed class TemporaryDirectory : IDisposable {
            internal readonly string Path;

            internal TemporaryDirectory()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Mint.Tests-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            public void Dispose()
            {
                try
                {
                    if (Directory.Exists(Path))
                        Directory.Delete(Path, true);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
