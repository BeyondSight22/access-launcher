using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace AccessLauncher;

// Opens Kenneth's chosen Browser, Mail app, and Word
// Processor. First use asks with an accessible list and saves
// the choice. Later use opens it. A missing choice is
// installed with winget (official packages only), except
// QUILL for All, whose official installer downloads from
// the Community Access GitHub releases. If an install road
// is unavailable or fails, the official download page opens
// and the failure is announced. Nothing fails silently, and
// no third-party binaries are bundled.
internal sealed class ChoiceAppService
{
    private readonly Window _owner;
    private readonly Func<AppSettings> _getSettings;
    private readonly Action<Action<AppSettings>> _updateSettings;
    private readonly Action<string> _announce;
    private readonly HashSet<ChoiceAppCategory> _installing = new();

    public ChoiceAppService(
        Window owner,
        Func<AppSettings> getSettings,
        Action<Action<AppSettings>> updateSettings,
        Action<string> announce)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _getSettings = getSettings ?? throw new ArgumentNullException(nameof(getSettings));
        _updateSettings = updateSettings ?? throw new ArgumentNullException(nameof(updateSettings));
        _announce = announce ?? throw new ArgumentNullException(nameof(announce));
    }

    public void Open(ChoiceAppCategory category, string? filePath = null)
    {
        var chosen = ChoiceAppCatalog.Find(category, SavedChoiceId(category));
        if (chosen is null)
        {
            chosen = PromptForChoice(category);
            if (chosen is null)
            {
                _announce(
                    $"{ChoiceAppCatalog.CategoryLabel(category)} choice canceled.");
                return;
            }
        }

        _ = OpenChosenAsync(chosen, filePath);
    }

    public void ChangeChoice(ChoiceAppCategory category)
    {
        var chosen = PromptForChoice(category);
        if (chosen is null)
        {
            _announce(
                $"{ChoiceAppCatalog.CategoryLabel(category)} choice unchanged.");
            return;
        }

        _announce(
            $"{ChoiceAppCatalog.CategoryLabel(category)} choice saved: " +
            $"{chosen.Label}. Press Enter on {chosen.Label} to open it.");
    }

    public void OpenNotepad()
    {
        // Kenneth's direction: Notepad has to be the one that
        // is currently installed on the computer. Network
        // Launcher never bundles, downloads, or substitutes a
        // different editor. It only launches an installed
        // Windows Notepad from a known Windows location.
        var path = FindInstalledNotepadPath();
        if (path is null)
        {
            _announce(
                "Notepad could not be opened because the " +
                "installed Windows Notepad was not found on " +
                "this computer. Network Launcher will not " +
                "download or substitute another editor.");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                WorkingDirectory = Path.GetDirectoryName(path) ?? string.Empty,
                UseShellExecute = true
            });
            _announce("Opening Notepad.");
        }
        catch (Exception ex)
        {
            _announce($"Notepad could not be opened. {ex.Message}");
        }
    }

    internal static string? FindInstalledNotepadPath() =>
        ResolveInstalledNotepadPath(
            InstalledNotepadCandidatePaths(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(
                    Environment.SpecialFolder.Windows)),
            File.Exists);

    internal static IReadOnlyList<string> InstalledNotepadCandidatePaths(
        string localAppData, string windowsFolder)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            // The execution alias for the installed Microsoft
            // Store version of Windows Notepad.
            candidates.Add(Path.Combine(
                localAppData, "Microsoft", "WindowsApps", "notepad.exe"));
        }

        if (!string.IsNullOrWhiteSpace(windowsFolder))
        {
            // The classic installed Windows Notepad locations.
            // On current Windows the System32 entry opens the
            // installed Notepad app.
            candidates.Add(Path.Combine(
                windowsFolder, "System32", "notepad.exe"));
            candidates.Add(Path.Combine(windowsFolder, "notepad.exe"));
        }

        return candidates;
    }

    internal static string? ResolveInstalledNotepadPath(
        IEnumerable<string> candidates, Func<string, bool> exists) =>
        candidates.FirstOrDefault(exists);

    private string SavedChoiceId(ChoiceAppCategory category)
    {
        var settings = _getSettings();
        return category switch
        {
            ChoiceAppCategory.Browser => settings.BrowserChoice,
            ChoiceAppCategory.Mail => settings.MailChoice,
            ChoiceAppCategory.WordProcessor => settings.WordProcessorChoice,
            ChoiceAppCategory.Recorder => settings.RecorderChoice,
            ChoiceAppCategory.Player => settings.PlayerChoice,
            ChoiceAppCategory.Editor => settings.EditorChoice,
            _ => string.Empty
        };
    }

    private void SaveChoice(ChoiceAppDefinition app)
    {
        _updateSettings(settings =>
        {
            switch (app.Category)
            {
                case ChoiceAppCategory.Browser:
                    settings.BrowserChoice = app.Id;
                    break;
                case ChoiceAppCategory.Mail:
                    settings.MailChoice = app.Id;
                    break;
                case ChoiceAppCategory.WordProcessor:
                    settings.WordProcessorChoice = app.Id;
                    break;
                case ChoiceAppCategory.Recorder:
                    settings.RecorderChoice = app.Id;
                    break;
                case ChoiceAppCategory.Player:
                    settings.PlayerChoice = app.Id;
                    break;
                case ChoiceAppCategory.Editor:
                    settings.EditorChoice = app.Id;
                    break;
            }
        });
    }

    private ChoiceAppDefinition? PromptForChoice(ChoiceAppCategory category)
    {
        var apps = ChoiceAppCatalog.ForCategory(category);
        var currentId = SavedChoiceId(category);
        var labels = apps.Select(app => ChoicePromptLabel(
            app,
            installed: FindInstalledPath(app) is not null,
            current: string.Equals(
                app.Id, currentId, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        _announce(ChoiceAppCatalog.CategoryPrompt(category));
        var initialIndex = InitialChoiceIndex(apps, currentId);
        string? selected = null;
        var dialog = new ContextMenuDialog(
            ChoiceAppCatalog.CategoryLabel(category),
            labels,
            label => selected = label,
            title: ChoiceAppCatalog.CategoryChoiceTitle(category),
            headerText: ChoiceAppCatalog.CategoryChoiceTitle(category),
            instructions:
                "Up and Down to move, Enter to choose, Escape to cancel.",
            listName:
                $"{ChoiceAppCatalog.CategoryLabel(category)} choices",
            initialIndex: initialIndex)
        {
            Owner = _owner
        };
        dialog.ShowDialog();
        if (selected is null)
        {
            return null;
        }

        var index = Array.IndexOf(labels, selected);
        if (index < 0)
        {
            return null;
        }

        var chosen = apps[index];
        SaveChoice(chosen);
        return chosen;
    }

    internal static int InitialChoiceIndex(
        IReadOnlyList<ChoiceAppDefinition> apps, string? currentId)
    {
        for (var i = 0; i < apps.Count; i++)
        {
            if (string.Equals(
                    apps[i].Id, currentId,
                    StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        // Start on the recommended word processor when
        // Kenneth has not chosen one yet.
        for (var i = 0; i < apps.Count; i++)
        {
            if (apps[i].Recommendation?.Contains(
                    "recommended", StringComparison.OrdinalIgnoreCase) == true)
            {
                return i;
            }
        }

        return 0;
    }

    internal static string ChoicePromptLabel(
        ChoiceAppDefinition app, bool installed, bool current)
    {
        var state = installed
            ? "installed"
            : app.SmallAppName is not null
                ? "not set up yet, use Download small apps first"
                : "not installed, will be downloaded and installed";
        var currentText = current ? ", current choice" : string.Empty;
        return $"{app.DisplayLabel}, {state}{currentText}";
    }

    private async Task OpenChosenAsync(
        ChoiceAppDefinition app, string? filePath)
    {
        var path = FindInstalledPath(app);
        if (path is not null)
        {
            Launch(app, path, filePath);
            return;
        }

        if (app.SmallAppName is not null)
        {
            // Built-in small app: the Download small apps
            // button sets it up; never winget or a web page.
            _announce(
                SmallAppCatalog.NotSetUpAnnouncement(app.SmallAppName));
            return;
        }

        if (!_installing.Add(app.Category))
        {
            _announce($"{app.Label} is already installing. Please wait.");
            return;
        }

        try
        {
            if (app.GitHubReleaseRepository is not null)
            {
                await InstallFromGitHubReleaseAsync(app, filePath)
                    .ConfigureAwait(true);
                return;
            }

            var note = app.InstallNote is null
                ? string.Empty
                : " " + app.InstallNote;
            _announce(
                $"{app.Label} is not installed. Downloading and " +
                "installing it with winget. Windows may show an " +
                "installer or ask for permission; follow its " +
                $"prompts with your screen reader.{note}");

            var winget = FindWinget();
            if (winget is null)
            {
                OpenOfficialDownload(app,
                    "winget is not available on this computer.");
                return;
            }

            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = winget,
                Arguments = app.WingetInstallArguments,
                UseShellExecute = false,
                CreateNoWindow = false
            });
            if (process is null)
            {
                OpenOfficialDownload(app, "winget could not be started.");
                return;
            }

            await process.WaitForExitAsync().ConfigureAwait(true);
            path = FindInstalledPath(app);
            if (process.ExitCode == 0 && path is not null)
            {
                _announce($"{app.Label} installed.");
                Launch(app, path, filePath);
                return;
            }

            if (process.ExitCode == 0)
            {
                // Some Store apps register an execution alias
                // only after first sign-in; try the exe name
                // through the shell before giving up.
                if (TryLaunchByName(app, filePath))
                {
                    return;
                }
            }

            OpenOfficialDownload(app,
                $"winget finished with code {process.ExitCode} and " +
                $"{app.Label} was not found afterward.");
        }
        catch (Exception ex)
        {
            OpenOfficialDownload(app, ex.Message);
        }
        finally
        {
            _installing.Remove(app.Category);
        }
    }


    // QUILL for All: download the official installer from the
    // Community Access GitHub releases and run it. The newest
    // non-development editor installer asset wins, current
    // naming Quill-for-All-Setup-<version>.exe first in the
    // release list, older Quill-Setup-<version>.exe naming
    // after it. Every stage is announced; any failure opens
    // the official releases page instead of failing silently.
    private async Task InstallFromGitHubReleaseAsync(
        ChoiceAppDefinition app, string? filePath)
    {
        var note = app.InstallNote is null
            ? string.Empty
            : " " + app.InstallNote;
        _announce(
            $"{app.Label} is not installed. Looking for its " +
            $"official installer on GitHub.{note}");

        (string Name, string Url)? asset;
        try
        {
            asset = await FindGitHubInstallerAssetAsync(app)
                .ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            OpenOfficialDownload(app,
                $"GitHub could not be reached. {ex.Message}");
            return;
        }

        if (asset is null)
        {
            OpenOfficialDownload(app,
                "No official installer was found in its GitHub " +
                "releases yet.");
            return;
        }

        var installerPath = Path.Combine(
            Path.GetTempPath(), "NetworkLauncherChoiceApps",
            asset.Value.Name);
        try
        {
            Directory.CreateDirectory(
                Path.GetDirectoryName(installerPath)!);
            _announce(
                $"Downloading {asset.Value.Name}, the official " +
                $"{app.Label} installer. Please wait.");
            using (var http = CreateGitHubHttpClient())
            await using (var download = await http.GetStreamAsync(
                             asset.Value.Url).ConfigureAwait(true))
            await using (var file = File.Create(installerPath))
            {
                await download.CopyToAsync(file).ConfigureAwait(true);
            }

            _announce(
                $"{app.Label} installer downloaded. Opening it " +
                "now; follow its prompts with your screen reader.");
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                UseShellExecute = true
            });
            if (process is null)
            {
                OpenOfficialDownload(app,
                    "The downloaded installer could not be started.");
                return;
            }

            await process.WaitForExitAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            OpenOfficialDownload(app, ex.Message);
            return;
        }

        var path = FindInstalledPath(app);
        if (path is not null)
        {
            _announce($"{app.Label} installed.");
            Launch(app, path, filePath);
            return;
        }

        OpenOfficialDownload(app,
            $"{app.Label} was not found after its installer finished. " +
            "It may have been canceled.");
    }

    private static HttpClient CreateGitHubHttpClient()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("NetworkLauncher");
        http.DefaultRequestHeaders.Accept.ParseAdd(
            "application/vnd.github+json");
        return http;
    }

    private static async Task<(string Name, string Url)?>
        FindGitHubInstallerAssetAsync(ChoiceAppDefinition app)
    {
        var url =
            $"https://api.github.com/repos/{app.GitHubReleaseRepository}" +
            "/releases?per_page=100";
        using var http = CreateGitHubHttpClient();
        var json = await http.GetStringAsync(url).ConfigureAwait(true);
        return SelectGitHubInstallerAsset(app, json);
    }

    // Pure selection over the GitHub releases JSON, newest
    // release first as the API returns them. Drafts and
    // development builds are skipped. Stable releases win
    // first; prereleases are the fallback because Community
    // Access marks every QUILL editor release prerelease
    // (verified live 2026-12-27: v0.5.0's Quill-Setup-0.5.0.exe
    // is prerelease-flagged, and skipping prereleases left
    // nothing to download, so Kenneth landed on the releases
    // page). Development assets stay excluded either way.
    internal static (string Name, string Url)? SelectGitHubInstallerAsset(
        ChoiceAppDefinition app, string releasesJson)
    {
        using var document = JsonDocument.Parse(releasesJson);
        foreach (var wantPrerelease in new[] { false, true })
        {
            foreach (var release in document.RootElement.EnumerateArray())
            {
                if (release.TryGetProperty("draft", out var draft) &&
                    draft.GetBoolean())
                {
                    continue;
                }

                var isPrerelease =
                    release.TryGetProperty("prerelease", out var prerelease) &&
                    prerelease.GetBoolean();
                if (isPrerelease != wantPrerelease)
                {
                    continue;
                }

                if (release.TryGetProperty("tag_name", out var tag) &&
                    tag.GetString()?.Contains(
                        "dev", StringComparison.OrdinalIgnoreCase) == true)
                {
                    continue;
                }

                if (!release.TryGetProperty("assets", out var assets))
                {
                    continue;
                }

                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString();
                    var downloadUrl = asset
                        .GetProperty("browser_download_url").GetString();
                    if (name is not null && downloadUrl is not null &&
                        app.IsGitHubInstallerAsset(name))
                    {
                        return (name, downloadUrl);
                    }
                }
            }
        }

        return null;
    }

    private void Launch(
        ChoiceAppDefinition app, string path, string? filePath)
    {
        try
        {
            var arguments = string.Join(" ", new[]
            {
                app.LaunchArguments,
                filePath is null ? null : Quote(filePath)
            }.Where(part => !string.IsNullOrWhiteSpace(part)));
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                Arguments = arguments,
                WorkingDirectory = Path.GetDirectoryName(path) ?? string.Empty,
                UseShellExecute = true
            });
            _announce(filePath is null
                ? $"Opening {app.Label}."
                : $"Opening {Path.GetFileName(filePath)} in {app.Label}.");
        }
        catch (Exception ex)
        {
            _announce($"{app.Label} could not be opened. {ex.Message}");
        }
    }

    private bool TryLaunchByName(
        ChoiceAppDefinition app, string? filePath)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = app.ExecutableName,
                Arguments = string.Join(" ", new[]
                {
                    app.LaunchArguments,
                    filePath is null ? null : Quote(filePath)
                }.Where(part => !string.IsNullOrWhiteSpace(part))),
                UseShellExecute = true
            });
            _announce($"Opening {app.Label}.");
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void OpenOfficialDownload(
        ChoiceAppDefinition app, string reason)
    {
        try
        {
            Process.Start(new ProcessStartInfo(app.OfficialDownloadUrl)
            {
                UseShellExecute = true
            });
            _announce(
                $"{app.Label} could not be installed automatically. " +
                $"{reason} Its official download page is opening. " +
                "Your choice is saved; press Enter again after " +
                "installing it.");
        }
        catch (Exception ex)
        {
            _announce(
                $"{app.Label} could not be installed automatically. " +
                $"{reason} The official download page also could " +
                $"not be opened. {ex.Message}");
        }
    }

    internal static string? FindInstalledPath(ChoiceAppDefinition app)
    {
        foreach (var candidate in app.ExpandCandidatePaths(Folders()))
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return AppPathsLookup(app.ExecutableName);
    }

    private static IReadOnlyDictionary<string, string> Folders() =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["ProgramFiles"] = Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFiles),
            ["ProgramFilesX86"] = Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFilesX86),
            ["LocalAppData"] = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            ["AppData"] = Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData),
            ["Windows"] = Environment.GetFolderPath(
                Environment.SpecialFolder.Windows)
        };

    private static string? AppPathsLookup(string executableName)
    {
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            try
            {
                using var key = hive.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" +
                    executableName);
                var value = key?.GetValue(null) as string;
                if (!string.IsNullOrWhiteSpace(value))
                {
                    var path = Environment.ExpandEnvironmentVariables(
                        value.Trim().Trim('"'));
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }
            catch
            {
                // Registry access is best effort; known paths
                // above are the primary detection road.
            }
        }

        return null;
    }

    private static string? FindWinget()
    {
        var alias = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "Microsoft", "WindowsApps", "winget.exe");
        return File.Exists(alias) ? alias : "winget.exe";
    }

    private static string Quote(string path) => "\"" + path + "\"";
}
