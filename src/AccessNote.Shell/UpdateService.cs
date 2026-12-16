using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;

namespace AccessNote;

// Software Update for Access Launcher itself. Checks GitHub
// Releases at startup and on demand from Settings. When a newer
// version is found the user is prompted; on Yes the new build is
// downloaded and a small script swaps the files after this app
// closes, then relaunches it.
internal static class UpdateService
{
    private static bool _checkInProgress;

    public static async Task CheckAsync(bool manual)
    {
        if (_checkInProgress)
        {
            return;
        }

        _checkInProgress = true;
        try
        {
            UpdateInfo? update;
            try
            {
                update = await UpdateChecker.CheckForUpdateAsync().ConfigureAwait(true);
            }
            catch (Exception)
            {
                if (manual)
                {
                    MessageBox.Show(
                        "Could not check for updates. Check your internet connection and try again.",
                        "Software Update",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }

                return;
            }

            if (update is null)
            {
                if (manual)
                {
                    MessageBox.Show(
                        $"Access Launcher {UpdateChecker.CurrentVersion} is up to date. No update is available.",
                        "Software Update",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }

                return;
            }

            var answer = MessageBox.Show(
                $"Access Launcher {update.Version} is available. You have {UpdateChecker.CurrentVersion}. Download and install the update now? Access Launcher will restart.",
                "Software Update Available",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            await DownloadAndInstallAsync(update).ConfigureAwait(true);
        }
        finally
        {
            _checkInProgress = false;
        }
    }

    private static async Task DownloadAndInstallAsync(UpdateInfo update)
    {
        var workDir = Path.Combine(Path.GetTempPath(), "AccessLauncherUpdate");
        try
        {
            if (Directory.Exists(workDir))
            {
                Directory.Delete(workDir, recursive: true);
            }

            Directory.CreateDirectory(workDir);
            var zipPath = Path.Combine(workDir, "update.zip");

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("AccessLauncher-UpdateCheck");
                client.Timeout = TimeSpan.FromMinutes(10);
                var bytes = await client.GetByteArrayAsync(update.DownloadUrl).ConfigureAwait(true);
                await File.WriteAllBytesAsync(zipPath, bytes).ConfigureAwait(true);
            }

            var extractDir = Path.Combine(workDir, "extracted");
            ZipFile.ExtractToDirectory(zipPath, extractDir);

            var newExe = FindExe(extractDir)
                ?? throw new InvalidOperationException("The update package did not contain Access Launcher.");
            var sourceDir = Path.GetDirectoryName(newExe)!;
            var installDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            var currentExe = Process.GetCurrentProcess().MainModule?.FileName
                ?? Path.Combine(installDir, "Access Launcher.exe");
            var exeName = Path.GetFileName(currentExe);

            // The script waits for this process to exit, copies the
            // new files over the install folder, and relaunches.
            var scriptPath = Path.Combine(workDir, "apply-update.bat");
            var script = string.Join("\r\n",
                "@echo off",
                $"set PID={Environment.ProcessId}",
                ":wait",
                "tasklist /FI \"PID eq %PID%\" | find \"%PID%\" >nul",
                "if not errorlevel 1 (",
                "  timeout /t 1 /nobreak >nul",
                "  goto wait",
                ")",
                $"xcopy /E /Y /I \"{sourceDir}\\*\" \"{installDir}\\\" >nul",
                $"if exist \"{Path.Combine(installDir, Path.GetFileName(newExe))}\" ren \"{Path.Combine(installDir, Path.GetFileName(newExe))}\" \"{exeName}\" 2>nul",
                $"start \"\" \"{currentExe}\"",
                "");
            await File.WriteAllTextAsync(scriptPath, script).ConfigureAwait(true);

            Process.Start(new ProcessStartInfo
            {
                FileName = scriptPath,
                UseShellExecute = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });

            MessageBox.Show(
                "The update is downloaded. Access Launcher will now close, install it, and reopen.",
                "Software Update",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The update could not be installed: {ex.Message}",
                "Software Update",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private static string? FindExe(string directory)
    {
        string? fallback = null;
        foreach (var exe in Directory.EnumerateFiles(directory, "*.exe", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(exe).Contains("Access", StringComparison.OrdinalIgnoreCase))
            {
                return exe;
            }

            fallback ??= exe;
        }

        return fallback;
    }
}
