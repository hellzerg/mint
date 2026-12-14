using Mint.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mint {
    public partial class MainForm {
        private static readonly HttpClient UpdateClient = CreateUpdateClient();
        private const string LatestVersionUrl = "https://raw.githubusercontent.com/hellzerg/mint/master/version.txt";

        private static HttpClient CreateUpdateClient()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            return new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        }

        private async Task CheckForUpdateAsync(bool automatic)
        {
            if (_updateChecking || _allowExit || IsDisposed ||
                (automatic && !Options.CurrentOptions.CheckForUpdatesAutomatically))
                return;

            _updateChecking = true;
            CancellationTokenSource cancellation = new CancellationTokenSource();
            _updateCancellation = cancellation;
            CancellationToken cancellationToken = cancellation.Token;
            btnUpdate.Enabled = false;
            btnUpdate.Text = "Checking…";

            try
            {
                string latestVersionText = !automatic ? _availableUpdateVersion : null;
                if (string.IsNullOrWhiteSpace(latestVersionText))
                {
                    using (HttpResponseMessage response = await UpdateClient.GetAsync(
                        LatestVersionUrl, HttpCompletionOption.ResponseContentRead, cancellationToken))
                    {
                        response.EnsureSuccessStatusCode();
                        latestVersionText = (await response.Content.ReadAsStringAsync()).Trim();
                    }
                }
                cancellationToken.ThrowIfCancellationRequested();

                Version latestVersion;
                if (!Version.TryParse(latestVersionText, out latestVersion))
                {
                    _availableUpdateVersion = null;
                    if (!automatic)
                        FluentMessageBox.Show(this, "The update service returned an invalid version number.", "Update check failed",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int comparison = latestVersion.CompareTo(Program.CurrentVersion);
                if (comparison <= 0)
                {
                    _availableUpdateVersion = null;
                    if (!automatic)
                    {
                        string message = comparison == 0
                            ? "You already have the latest version."
                            : "You are using a version newer than the latest published release.";
                        FluentMessageBox.Show(this, message, "No update available",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return;
                }

                _availableUpdateVersion = latestVersionText;
                if (automatic && Options.CurrentOptions.UpdateNotificationMode == UpdateNotificationMode.Silent)
                    return;

                bool useTrayNotification = automatic &&
                    (Options.CurrentOptions.UpdateNotificationMode == UpdateNotificationMode.Tray ||
                     (Options.CurrentOptions.UpdateNotificationMode == UpdateNotificationMode.Smart &&
                      (!Visible || WindowState == FormWindowState.Minimized)));
                if (useTrayNotification)
                {
                    launcherIcon.BalloonTipTitle = "Mint update available";
                    launcherIcon.BalloonTipText = string.Format("Version {0} is available. Click here to review the update.", latestVersionText);
                    launcherIcon.ShowBalloonTip(5000);
                    return;
                }

                string messageText = string.Format(
                    "A new version is available.\n\nLatest version: {0}\nCurrent version: {1}\n\nDownload and install it now?",
                    latestVersionText, Program.GetCurrentVersionToString());
                if (FluentMessageBox.Show(this, messageText, "Update available", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                cancellationToken.ThrowIfCancellationRequested();
                await InstallUpdateAsync(latestVersionText, cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                if (!automatic && !cancellationToken.IsCancellationRequested && !IsDisposed)
                    FluentMessageBox.Show(this, "Mint could not contact the update service.\n\n" + ex.Message, "Update check failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (OperationCanceledException)
            {
                if (!automatic && !cancellationToken.IsCancellationRequested && !IsDisposed)
                    FluentMessageBox.Show(this, "The update request timed out. Check your connection and try again.", "Update check failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                // A background startup check should stay silent on service/metadata failures.
                // Once an update version is known, installation failures remain actionable.
                if ((!automatic || !string.IsNullOrEmpty(_availableUpdateVersion)) &&
                    !cancellationToken.IsCancellationRequested && !IsDisposed)
                    FluentMessageBox.Show(this, "Mint could not complete the update. Review the recovery details before retrying.\n\n" + ex.Message,
                        "Update failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _updateChecking = false;
                if (ReferenceEquals(_updateCancellation, cancellation))
                    _updateCancellation = null;
                cancellation.Dispose();
                if (!_allowExit && !IsDisposed && IsHandleCreated)
                {
                    btnUpdate.Enabled = true;
                    bool updateAvailable = !string.IsNullOrEmpty(_availableUpdateVersion);
                    btnUpdate.Text = updateAvailable ? "Update available" : "Check for updates";
                    btnUpdate.Variant = updateAvailable ? ButtonVariant.Primary : ButtonVariant.Secondary;
                }
            }
        }

        private async Task InstallUpdateAsync(string version, CancellationToken cancellationToken)
        {
            string executablePath = Application.ExecutablePath;
            string temporaryPath = ExecutableUpdater.CreateStagingPath(executablePath);
            bool updateHandedOff = false;

            try
            {
                Exception lastDownloadError = null;
                bool downloaded = false;
                foreach (string downloadUrl in UpdateDownloadLinks(version))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    using (HttpResponseMessage response = await UpdateClient.GetAsync(
                        downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
                    {
                        if (response.StatusCode == HttpStatusCode.NotFound)
                        {
                            lastDownloadError = new FileNotFoundException("Release asset was not found: " + downloadUrl);
                            continue;
                        }

                        // Only a missing canonical asset should trigger the version-specific fallback.
                        // Network errors and other unsuccessful HTTP responses must not be masked by it.
                        response.EnsureSuccessStatusCode();
                        if (response.Content.Headers.ContentLength.HasValue &&
                            response.Content.Headers.ContentLength.Value > ExecutableUpdater.MaximumDownloadBytes)
                            throw new InvalidDataException("The update package exceeds the maximum permitted size.");

                        using (Stream source = await response.Content.ReadAsStreamAsync())
                        using (FileStream destination = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write,
                            FileShare.None, 81920, true))
                        {
                            await CopyUpdateStreamAsync(source, destination, ExecutableUpdater.MaximumDownloadBytes, cancellationToken);
                            await destination.FlushAsync(cancellationToken);
                            destination.Flush(true);
                        }
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    if (!ExecutableUpdater.IsValidExecutable(temporaryPath))
                        throw new InvalidDataException("Release asset was not a valid Windows executable: " + downloadUrl);

                    downloaded = true;
                    break;
                }

                if (!downloaded)
                    throw new InvalidDataException("Mint could not find either Mint.exe or the version-specific installer in the release.", lastDownloadError);

                cancellationToken.ThrowIfCancellationRequested();

                ExecutableUpdater.StartReplacementAfterExit(executablePath, temporaryPath, _startedByWindows);
                updateHandedOff = true;
                _allowExit = true;
                launcherIcon.Visible = false;
                Program.ReleaseSingleInstanceMutex();
                Application.Exit();
            }
            finally
            {
                if (!updateHandedOff)
                    ExecutableUpdater.TryDeleteStagingFile(temporaryPath);
            }
        }

        private static async Task CopyUpdateStreamAsync(Stream source, Stream destination, long maximumBytes,
            CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[81920];
            long totalBytes = 0;
            int bytesRead;
            while ((bytesRead = await source.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
            {
                totalBytes += bytesRead;
                if (totalBytes > maximumBytes)
                    throw new InvalidDataException("The update package exceeds the maximum permitted size.");

                await destination.WriteAsync(buffer, 0, bytesRead, cancellationToken);
            }
        }

        private static IEnumerable<string> UpdateDownloadLinks(string version)
        {
            string releaseUrl = "https://github.com/hellzerg/mint/releases/download/" + Uri.EscapeDataString(version) + "/";
            yield return releaseUrl + "Mint.exe";
            yield return releaseUrl + "Mint-" + Uri.EscapeDataString(version) + ".exe";
        }
    }
}
