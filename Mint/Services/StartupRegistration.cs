using Microsoft.Win32;
using System;
using System.Windows.Forms;

namespace Mint.Services {
    /// <summary>
    /// Owns Mint's per-user Windows sign-in registration.
    /// </summary>
    internal static class StartupRegistration {
        private const string RunRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "Mint";

        internal static bool TryGetEnabled(out bool enabled, out string error)
        {
            enabled = false;
            error = null;

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key == null)
                        return true;

                    object value = key.GetValue(ValueName, null);
                    enabled = value != null && !string.IsNullOrWhiteSpace(Convert.ToString(value));
                }

                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        internal static bool TrySetEnabled(bool enabled, out string error)
        {
            error = null;

            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunRegistryPath))
                {
                    if (key == null)
                        throw new InvalidOperationException("The Windows startup registry key could not be opened.");

                    if (enabled)
                    {
                        string command = "\"" + Application.ExecutablePath + "\" /startup";
                        key.SetValue(ValueName, command, RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
