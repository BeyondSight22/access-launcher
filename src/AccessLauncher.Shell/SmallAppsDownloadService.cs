using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading.Tasks;

namespace AccessLauncher;

// Kenneth's button: downloads and sets up the small apps.
// Apps update independently from the launcher (2026-12-27):
// the button fetches small-apps-manifest.json from the latest
// release, compares each app's own installed version marker
// to that app's own version, and downloads only the apps
// that changed. Each installs per-user (no admin) with
// Desktop and Start menu shortcuts. Progress, done, and
// failure are all announced for NVDA; nothing claims
// success it did not do.
internal static class SmallAppsDownloadService
{
    private static bool _inProgress;

    public static async Task DownloadAndSetUpAllAsync(Action<string> announce)
    {
        if (_inProgress)
        {
            announce("Small apps are already downloading. Please wait.");
            return;
        }

        _inProgress = true;
        try
        {
            var localAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            var done = new System.Collections.Generic.List<string>();
            var already = new System.Collections.Generic.List<string>();

            announce("Checking each small app for its own update. Please wait.");
            var manifest = await FetchManifestAsync().ConfigureAwait(true);
            foreach (var app in manifest.Definitions())
            {
                // Never overwrite the running App installer:
                // it updates from the launcher Home screen,
                // before it opens.
                if (SmallAppCatalog.IsAppInstaller(app))
                {
                    continue;
                }
                var entry = manifest.For(app);
                if (app.IsCurrentVersion(localAppData, entry.Version))
                {
                    already.Add(app.Name);
                    continue;
                }

                announce(
                    $"Downloading {app.Name} version {entry.Version}. " +
                    "Please wait.");
                await DownloadAndSetUpAsync(app, entry, localAppData)
                    .ConfigureAwait(true);
                done.Add($"{app.Name} version {entry.Version}");
            }

            var parts = new System.Collections.Generic.List<string>();
            if (done.Count > 0)
            {
                parts.Add($"{string.Join(", ", done)} set up.");
            }

            if (already.Count > 0)
            {
                parts.Add(
                    $"{string.Join(", ", already)} already set up and up to date.");
            }

            parts.Add(
                "Shortcuts on your Desktop and in the Start menu. " +
                "Open them from there whenever you like.");
            announce(string.Join(" ", parts));
        }
        catch (Exception ex)
        {
            announce(
                "Small apps could not be set up. " +
                "Check your internet connection, close the small app " +
                $"if it is open, and try again. {ex.Message}");
        }
        finally
        {
            _inProgress = false;
        }
    }

    // App installer: install or update just this one app.
    public static async Task InstallOneAsync(
        SmallAppDefinition app, Action<string> announce)
    {
        if (SmallAppCatalog.IsAppInstaller(app) &&
            System.Diagnostics.Process.GetCurrentProcess()
                .ProcessName.Contains("AppInstaller",
                    StringComparison.OrdinalIgnoreCase))
        {
            announce("App installer cannot update itself " +
                "while open. Close it and press Enter on " +
                "App installer on the Home screen.");
            return;
        }
        if (_inProgress)
        {
            announce("An app is already downloading. Please wait.");
            return;
        }
        _inProgress = true;
        try
        {
            var localAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            var manifest = await FetchManifestAsync().ConfigureAwait(true);
            var entry = manifest.For(app);
            if (app.IsCurrentVersion(localAppData, entry.Version))
            {
                announce($"{app.Name} is already set up and up to date.");
                return;
            }
            announce($"Downloading {app.Name} version {entry.Version}. Please wait.");
            await DownloadAndSetUpAsync(app, entry, localAppData)
                .ConfigureAwait(true);
            announce($"{app.Name} version {entry.Version} set up. " +
                "Shortcuts on your Desktop and in the Start menu.");
        }
        catch (Exception ex)
        {
            announce($"{app.Name} could not be set up. " +
                $"Check your internet connection and try again. {ex.Message}");
        }
        finally { _inProgress = false; }
    }

    // App installer: remove this app's program folder and
    // shortcuts. Its data in Documents\BrailleMER files is
    // kept, so reinstalling picks up where it left off.
    public static void Remove(
        SmallAppDefinition app, Action<string> announce)
    {
        if (SmallAppCatalog.IsAppInstaller(app))
        {
            announce("App installer cannot remove itself " +
                "while open.");
            return;
        }
        try
        {
            var localAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            var installDir = app.InstallDirectory(localAppData);
            if (Directory.Exists(installDir))
            {
                Directory.Delete(installDir, recursive: true);
            }
            foreach (var shortcut in new[]
            {
                app.DesktopShortcutPath(Environment.GetFolderPath(
                    Environment.SpecialFolder.DesktopDirectory)),
                app.StartMenuShortcutPath(Environment.GetFolderPath(
                    Environment.SpecialFolder.Programs))
            })
            {
                if (File.Exists(shortcut)) File.Delete(shortcut);
            }
            // A renamed app's old folder and shortcuts go too
            // (Memory Sequence's old names, renamed
            // 2026-12-29),
            // so removing the new name leaves nothing behind
            // under the old one. Data is still kept.
            RemovePreviousNameRemains(app, localAppData);
            announce($"{app.Name} removed. Its data is kept.");
        }
        catch (Exception ex)
        {
            announce($"{app.Name} could not be removed. " +
                $"Close it if it is open, then try again. {ex.Message}");
        }
    }

    // Launcher bootstrap for the standalone App installer:
    // set it up or update it before opening, while it is not
    // running, so self-update never overwrites a live exe.
    // If the update fails but an older copy is installed,
    // open that copy and say so plainly.
    public static async Task<bool> EnsureAppInstallerAsync(
        Action<string> announce)
    {
        var app = SmallAppCatalog.Find("App installer")!;
        var localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        try
        {
            var manifest = await FetchManifestAsync()
                .ConfigureAwait(true);
            var entry = manifest.For(app);
            if (app.IsCurrentVersion(localAppData, entry.Version))
            {
                return true;
            }
            announce(app.IsInstalled(localAppData)
                ? $"Updating App installer to version {entry.Version}. Please wait."
                : $"Setting up App installer version {entry.Version}. Please wait.");
            await DownloadAndSetUpAsync(app, entry, localAppData)
                .ConfigureAwait(true);
            return true;
        }
        catch (Exception ex)
        {
            if (app.IsInstalled(localAppData))
            {
                announce("App installer could not update. " +
                    $"Opening the installed version. {ex.Message}");
                return true;
            }
            announce("App installer could not be set up. " +
                $"Check your internet connection and try again. {ex.Message}");
            return false;
        }
    }

    internal static async Task<SmallAppManifest> FetchManifestAsync()
    {
        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "NetworkLauncher-SmallApps");
            client.Timeout = TimeSpan.FromSeconds(30);
            var json = await client.GetStringAsync(
                SmallAppManifest.LatestUrl).ConfigureAwait(true);
            return SmallAppManifest.Parse(json) ?? SmallAppManifest.BuiltIn();
        }
        catch
        {
            // Offline or no manifest yet: built-in per-app
            // versions still fetch only what changed.
            return SmallAppManifest.BuiltIn();
        }
    }

    private static async Task DownloadAndSetUpAsync(
        SmallAppDefinition app, SmallAppManifestEntry entry,
        string localAppData)
    {
        var workDir = Path.Combine(
            Path.GetTempPath(), "NetworkLauncherSmallApps", app.Name);
        if (Directory.Exists(workDir))
        {
            Directory.Delete(workDir, recursive: true);
        }

        Directory.CreateDirectory(workDir);
        var zipPath = Path.Combine(workDir, entry.Asset);

        using (var client = new HttpClient())
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "NetworkLauncher-SmallApps");
            client.Timeout = TimeSpan.FromMinutes(10);
            var bytes = await client.GetByteArrayAsync(
                entry.DownloadUrl).ConfigureAwait(true);
            await File.WriteAllBytesAsync(zipPath, bytes).ConfigureAwait(true);
        }

        var extractDir = Path.Combine(workDir, "extracted");
        ZipFile.ExtractToDirectory(zipPath, extractDir);

        var exe = FindExe(extractDir, app.ExeName)
            ?? throw new InvalidOperationException(
                $"The {app.Name} download did not contain {app.ExeName}.");
        var sourceDir = Path.GetDirectoryName(exe)!;
        var installDir = app.InstallDirectory(localAppData);
        Directory.CreateDirectory(installDir);

        foreach (var file in Directory.EnumerateFiles(
                     sourceDir, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourceDir, file);
            var target = Path.Combine(installDir, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }

        await File.WriteAllTextAsync(
            app.VersionMarkerPath(localAppData),
            entry.Version).ConfigureAwait(true);

        CreateShortcut(
            app.DesktopShortcutPath(Environment.GetFolderPath(
                Environment.SpecialFolder.DesktopDirectory)),
            app.ExePath(localAppData), installDir);
        CreateShortcut(
            app.StartMenuShortcutPath(Environment.GetFolderPath(
                Environment.SpecialFolder.Programs)),
            app.ExePath(localAppData), installDir);

        // Installing under a new name retires the old name's
        // folder and shortcuts (renamed games, 2026-12-29).
        RemovePreviousNameRemains(app, localAppData);
    }

    private static void RemovePreviousNameRemains(
        SmallAppDefinition app, string localAppData)
    {
        foreach (var previous in
            SmallAppCatalog.PreviousNamesFor(app.Name))
        {
        try
        {
            var oldDir = Path.Combine(localAppData, "Programs",
                "Network Launcher Small Apps", previous);
            if (Directory.Exists(oldDir) &&
                !string.Equals(oldDir,
                    app.InstallDirectory(localAppData),
                    StringComparison.OrdinalIgnoreCase))
            {
                Directory.Delete(oldDir, recursive: true);
            }
            foreach (var folder in new[]
            {
                Environment.GetFolderPath(
                    Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(
                    Environment.SpecialFolder.Programs)
            })
            {
                var shortcut = Path.Combine(
                    folder, previous + ".lnk");
                if (File.Exists(shortcut)) File.Delete(shortcut);
            }
        }
        catch
        {
            // Migration cleanup is a kindness; the new name
            // is already installed either way.
        }
        }
    }

    private static string? FindExe(string directory, string exeName)
    {
        foreach (var exe in Directory.EnumerateFiles(
                     directory, exeName, SearchOption.AllDirectories))
        {
            return exe;
        }

        return null;
    }

    private static void CreateShortcut(
        string shortcutPath, string targetPath, string workingDirectory)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(shortcutPath)!);
        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException(
                "Windows shortcut service is not available.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetPath;
        shortcut.WorkingDirectory = workingDirectory;
        shortcut.Description = Path.GetFileNameWithoutExtension(shortcutPath);
        shortcut.Save();
    }
}
