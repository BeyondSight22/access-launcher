using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;

namespace AccessLauncher;

// Software Update for Network Launcher itself. Checks GitHub
// Releases at startup and on demand from Settings. When a newer
// version is found the user is prompted; on Yes the new build is
// downloaded and a small script swaps the files after this app
// closes, then relaunches it.
internal static class UpdateService
{
    private static bool _checkInProgress;

    // Versions already prompted this session: automatic checks
    // (startup plus the periodic timer) prompt at most once per
    // version per session.
    private static readonly System.Collections.Generic.HashSet<string> _promptedThisSession = new();

    private static string StateFile(string name) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AccessLauncher", name);

    private static Version? ReadVersionFile(string name)
    {
        try
        {
            var path = StateFile(name);
            if (File.Exists(path) &&
                UpdateChecker.TryParseVersion(File.ReadAllText(path), out var version))
            {
                return version;
            }
        }
        catch
        {
            // Unreadable state counts as none remembered.
        }

        return null;
    }

    private static void WriteVersionFile(string name, Version version)
    {
        try
        {
            var path = StateFile(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, UpdateChecker.Normalize(version).ToString());
        }
        catch
        {
            // Best effort; session guard still prevents a loop.
        }
    }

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
                        $"Network Launcher {UpdateChecker.CurrentVersion} is up to date. No update is available.",
                        "Software Update",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }

                return;
            }

            if (!UpdateChecker.ShouldPrompt(
                    update.Version,
                    UpdateChecker.CurrentVersion,
                    ReadVersionFile("declined-update.txt"),
                    ReadVersionFile("attempted-update.txt"),
                    manual))
            {
                return;
            }

            if (!manual &&
                !_promptedThisSession.Add(
                    UpdateChecker.Normalize(update.Version).ToString()))
            {
                return;
            }

            var answer = MessageBox.Show(
                $"Network Launcher {update.Version} is available. You have {UpdateChecker.CurrentVersion}. Download and install the update now? Network Launcher will restart.",
                "Software Update Available",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
            {
                // Remember the decline so automatic checks do not
                // prompt for this version again. Manual check in
                // Settings can still install it.
                WriteVersionFile("declined-update.txt", update.Version);
                return;
            }

            MessageBox.Show(
                $"Downloading Network Launcher {update.Version}. This can take a minute. Press OK to start.",
                "Software Update",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            WriteVersionFile("attempted-update.txt", update.Version);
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
                ?? throw new InvalidOperationException("The update package did not contain Network Launcher.");
            var sourceDir = Path.GetDirectoryName(newExe)!;
            var installDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            var currentExe = Process.GetCurrentProcess().MainModule?.FileName
                ?? Path.Combine(installDir, "Access Launcher.exe");
            var exeName = Path.GetFileName(currentExe);

            // A PowerShell helper waits for this process to exit,
            // copies the new files over the install folder, and
            // relaunches. The old batch script could wait forever
            // because its tasklist search matched other processes.
            var logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AccessLauncher", "update.log");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            var scriptPath = Path.Combine(workDir, "apply-update.ps1");
            string Quote(string value) => "'" + value.Replace("'", "''") + "'";
            var script = string.Join("\r\n",
                "$ErrorActionPreference = 'Continue'",
                $"$log = {Quote(logPath)}",
                "try {",
                $"  Wait-Process -Id {Environment.ProcessId} -Timeout 120 -ErrorAction SilentlyContinue",
                "  Start-Sleep -Seconds 1",
                // Copy with retries and a hard error if it never
                // takes: a silent copy failure used to relaunch
                // the old build, which prompted again, looping.
                "  $copied = $false",
                "  for ($attempt = 1; $attempt -le 10 -and -not $copied; $attempt++) {",
                "    try {",
                $"      Copy-Item -Path {Quote(Path.Combine(sourceDir, "*"))} -Destination {Quote(installDir)} -Recurse -Force -ErrorAction Stop",
                "      $copied = $true",
                "    } catch { Start-Sleep -Seconds 2 }",
                "  }",
                "  if (-not $copied) { throw 'Could not copy the update files over the install folder.' }",
                $"  $installedVersion = (Get-Item {Quote(currentExe)}).VersionInfo.FileVersion",
                $"  if (-not $installedVersion.StartsWith({Quote(UpdateChecker.Normalize(update.Version).ToString())})) {{ throw \"Update copy did not take: installed file version is $installedVersion.\" }}",
                // Repair shortcut name/target on the update road
                // too, so an old "Access Launcher" shortcut is
                // replaced even before the app next starts.
                "  $shell = New-Object -ComObject WScript.Shell",
                "  foreach ($folder in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))) {",
                "    foreach ($old in @('Access Launcher.lnk', 'Access Launcher Network.lnk')) { Remove-Item (Join-Path $folder $old) -Force -ErrorAction SilentlyContinue }",
                $"    $lnk = $shell.CreateShortcut((Join-Path $folder 'Network Launcher.lnk'))",
                $"    $lnk.TargetPath = {Quote(currentExe)}",
                $"    $lnk.WorkingDirectory = {Quote(installDir)}",
                "    $lnk.Description = 'Network Launcher'",
                "    $lnk.Save()",
                "  }",
                $"  \"$(Get-Date) Updated to {update.Version}\" | Out-File -FilePath $log -Append",
                "} catch {",
                "  \"$(Get-Date) Update failed: $_\" | Out-File -FilePath $log -Append",
                "}",
                // Let the relaunched app take keyboard focus even
                // though this helper is not the foreground process.
                "Add-Type -Namespace Win32 -Name Foreground -MemberDefinition '[DllImport(\"user32.dll\")] public static extern bool AllowSetForegroundWindow(int dwProcessId);'",
                "[Win32.Foreground]::AllowSetForegroundWindow(-1) | Out-Null",
                $"Start-Process -FilePath {Quote(currentExe)}",
                "");
            await File.WriteAllTextAsync(scriptPath, script).ConfigureAwait(true);

            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });

            MessageBox.Show(
                "The update is downloaded. Network Launcher will now close, install it, and reopen.",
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
