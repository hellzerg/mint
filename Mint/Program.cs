using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;
using Mint.Services;

namespace Mint
{
    internal static class Program
    {
        internal static readonly Version CurrentVersion = new Version(2, 1);
        private const string JsonAssembly = "Mint.Newtonsoft.Json.dll";
        private const string MutexName = "DEADMOON-0EFC7B9A-D7FC-437F-B4B3-0118C643FE19-MINT";

        internal static Mutex MUTEX;
        internal static bool RestartRequested { get; set; }

        internal static string GetCurrentVersionToString()
        {
            return CurrentVersion.ToString();
        }

        [STAThread]
        private static void Main(string[] args)
        {
            if (TryRunUpdateHelper(args))
                return;

            // Load private dependencies before entering RunApplication. The CLR may resolve
            // types referenced by RunApplication while JIT-compiling that method, before its
            // first statement executes. Registering AssemblyResolve inside RunApplication is
            // therefore too late for types whose metadata references Newtonsoft.Json.
            if (!TryLoadEmbeddedDependencies())
                return;

            RunApplication(args);
        }

        private static bool TryLoadEmbeddedDependencies()
        {
            AppDomain.CurrentDomain.AssemblyResolve -= CurrentDomain_AssemblyResolve;
            AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;

            try
            {
                EmbeddedAssembly.Load(JsonAssembly);
                return true;
            }
            catch (Exception ex)
            {
                // Do not invoke FluentMessageBox here: its palette depends on Options,
                // which may itself require the embedded JSON assembly.
                MessageBox.Show(
                    "Mint could not load its bundled Newtonsoft.Json component. Verify that " +
                    "the Release build embeds '" + JsonAssembly + "' and that the package " +
                    "version matches the project reference.\n\n" + ex,
                    "Mint startup failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RunApplication(string[] args)
        {
            bool startedByWindows = false;
            bool restorePreviousVersion = false;
            if (args != null)
            {
                foreach (string argument in args)
                {
                    if (string.Equals(argument, "/startup", StringComparison.OrdinalIgnoreCase))
                        startedByWindows = true;
                    else if (string.Equals(argument, "/restore-previous", StringComparison.OrdinalIgnoreCase))
                        restorePreviousVersion = true;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool ownsMutex = false;
            Mutex mutex = null;
            try
            {
                mutex = new Mutex(true, MutexName, out ownsMutex);
                if (!ownsMutex)
                {
                    // The duplicate-instance path must not initialize the Fluent palette
                    // before the embedded JSON assembly has been loaded.
                    MessageBox.Show("Mint is already running in the system tray.", "Mint", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                MUTEX = mutex;
                if (restorePreviousVersion)
                {
                    try
                    {
                        ExecutableUpdater.StartRestoreAfterExit(Application.ExecutablePath, startedByWindows);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Mint could not start executable recovery. Check Mint.exe, Mint.exe.old and available updater files before trying again.\n\n" + ex.Message,
                            "Mint recovery failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                else
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        ExecutableUpdater.TryDeleteStaleHelpers(Application.ExecutablePath);
                    });
                    string settingsWarning;
                    Options.LoadSettings(out settingsWarning);
                    if (!string.IsNullOrEmpty(settingsWarning))
                        FluentMessageBox.Show(settingsWarning, "Mint configuration", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    bool registeredAutoStart;
                    string startupError;
                    if (StartupRegistration.TryGetEnabled(out registeredAutoStart, out startupError))
                    {
                        // The Run key is authoritative: it reflects the behavior Windows will actually apply.
                        // This also repairs older settings files where the checkbox state was not persisted.
                        bool settingsChanged = Options.CurrentOptions.AutoStart != registeredAutoStart;
                        Options.CurrentOptions.AutoStart = registeredAutoStart;
                        if (settingsChanged)
                        {
                            try { Options.SaveSettings(); }
                            catch (Exception ex)
                            {
                                FluentMessageBox.Show("Mint could not update its saved startup preference.\n\n" + ex.Message,
                                    "Startup setting", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }

                        if (!StartupRegistration.TrySetEnabled(registeredAutoStart, out startupError))
                            FluentMessageBox.Show("Mint could not synchronize its Windows sign-in command.\n\n" + startupError,
                                "Startup setting", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    else
                    {
                        FluentMessageBox.Show("Mint could not read its Windows sign-in setting.\n\n" + startupError,
                            "Startup setting", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }

                    Application.Run(new MainForm(startedByWindows));
                }
            }
            catch (Exception ex)
            {
                // Do not use FluentMessageBox here: startup may have failed while Options
                // was being initialized, and the themed dialog depends on Options itself.
                MessageBox.Show(
                    "Mint could not start. No application data has been intentionally removed.\n\n" + ex,
                    "Mint startup failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (ownsMutex && MUTEX != null)
                {
                    try { MUTEX.ReleaseMutex(); }
                    catch (ApplicationException) { }
                    MUTEX = null;
                }

                AppIconCache.Shutdown();
                Fluent.ReleaseCachedFonts();
                if (mutex != null)
                    mutex.Dispose();
            }

            if (RestartRequested)
            {
                RestartRequested = false;
                try
                {
                    Process process = Process.Start(new ProcessStartInfo(Application.ExecutablePath)
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath)
                    });
                    if (process != null)
                        process.Dispose();
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(
                        "Mint saved the DPI configuration but could not restart automatically. Restart Mint manually for the change to take effect.\n\n" + ex.Message,
                        "Restart Mint", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private static bool TryRunUpdateHelper(string[] args)
        {
            if (args == null || args.Length == 0)
                return false;

            bool applyUpdate = string.Equals(args[0], "--apply-update-helper", StringComparison.OrdinalIgnoreCase);
            bool restorePrevious = string.Equals(args[0], "--restore-previous-helper", StringComparison.OrdinalIgnoreCase);
            if (!applyUpdate && !restorePrevious)
                return false;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                if (applyUpdate && args.Length == 6)
                {
                    bool startedByWindows;
                    int parentProcessId;
                    long parentStartTimeTicks;
                    if (!bool.TryParse(args[3], out startedByWindows) ||
                        !int.TryParse(args[4], NumberStyles.None, CultureInfo.InvariantCulture, out parentProcessId) ||
                        !long.TryParse(args[5], NumberStyles.None, CultureInfo.InvariantCulture, out parentStartTimeTicks))
                        throw new ArgumentException("The update helper received invalid process restart information.");

                    ExecutableUpdater.RunReplacementHelper(args[1], args[2], startedByWindows, parentProcessId,
                        parentStartTimeTicks, true);
                }
                else if (restorePrevious && args.Length == 5)
                {
                    bool startedByWindows;
                    int parentProcessId;
                    long parentStartTimeTicks;
                    if (!bool.TryParse(args[2], out startedByWindows) ||
                        !int.TryParse(args[3], NumberStyles.None, CultureInfo.InvariantCulture, out parentProcessId) ||
                        !long.TryParse(args[4], NumberStyles.None, CultureInfo.InvariantCulture, out parentStartTimeTicks))
                        throw new ArgumentException("The recovery helper received invalid process restart information.");

                    ExecutableUpdater.RunRestoreHelper(args[1], startedByWindows, parentProcessId,
                        parentStartTimeTicks, true);
                }
                else
                {
                    throw new ArgumentException("The update helper received an invalid command line.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Mint's executable helper could not complete its operation. Review Mint.exe, Mint.exe.old, Mint.exe.failed and any preserved rollback file before retrying.\n\n" + ex.Message,
                    "Mint executable recovery", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return true;
        }

        internal static void ReleaseSingleInstanceMutex()
        {
            if (MUTEX == null)
                return;

            try { MUTEX.ReleaseMutex(); }
            catch (ApplicationException) { }
            MUTEX = null;
        }

        private static System.Reflection.Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            return EmbeddedAssembly.Get(args.Name);
        }
    }
}
