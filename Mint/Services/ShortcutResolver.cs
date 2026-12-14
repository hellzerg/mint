using IWshRuntimeLibrary;
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Mint.Services {
    /// <summary>
    /// Resolves executable paths and Windows shortcuts. Instances are intended to be
    /// used and disposed on the same thread because the Windows Script Host objects are COM based.
    /// </summary>
    internal sealed class ShortcutResolver : IDisposable {
        private WshShell _shell;
        private Exception _shellCreationError;
        private bool _disposed;

        internal bool TryResolve(string selectedPath, ref string parameters,
            out string applicationPath, out string error)
        {
            applicationPath = selectedPath;
            error = null;

            if (_disposed)
                throw new ObjectDisposedException(nameof(ShortcutResolver));

            if (string.IsNullOrWhiteSpace(selectedPath))
            {
                error = "The selected path is empty.";
                return false;
            }

            if (!string.Equals(Path.GetExtension(selectedPath), ".lnk", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    applicationPath = Path.GetFullPath(selectedPath);
                    return true;
                }
                catch (OutOfMemoryException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return false;
                }
            }

            IWshShortcut shortcut = null;
            try
            {
                if (_shell == null)
                {
                    if (_shellCreationError != null)
                        throw new InvalidOperationException("Windows Script Host could not be initialized.", _shellCreationError);

                    try
                    {
                        _shell = new WshShell();
                    }
                    catch (Exception ex)
                    {
                        _shellCreationError = ex;
                        throw;
                    }
                }

                shortcut = (IWshShortcut)_shell.CreateShortcut(selectedPath);
                string targetPath = shortcut.TargetPath;
                if (!string.IsNullOrWhiteSpace(shortcut.Arguments))
                    parameters = shortcut.Arguments;

                if (string.IsNullOrWhiteSpace(targetPath) || !System.IO.File.Exists(targetPath))
                {
                    error = "The shortcut target could not be found. Update the shortcut or choose another application.";
                    return false;
                }

                applicationPath = Path.GetFullPath(targetPath);
                return true;
            }
            catch (OutOfMemoryException)
            {
                throw;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                ReleaseComObject(shortcut);
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            ReleaseComObject(_shell);
            _shell = null;
        }

        private static void ReleaseComObject(object instance)
        {
            if (instance == null || !Marshal.IsComObject(instance))
                return;

            try { Marshal.FinalReleaseComObject(instance); }
            catch (Exception) { }
        }
    }
}
