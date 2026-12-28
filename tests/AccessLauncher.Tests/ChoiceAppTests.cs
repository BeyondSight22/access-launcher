using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace AccessLauncher.Tests;

public sealed class ChoiceAppTests
{
    [Fact]
    public void Catalog_HasKennethsBrowserMailAndWordProcessorChoices()
    {
        Assert.Equal(
            new[] { "The Reading Room", "Microsoft Edge", "Google Chrome", "Mozilla Firefox", "Brave" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.Browser)
                .Select(app => app.Label).ToArray());
        Assert.Equal(
            new[] { "My Mailbox", "Outlook", "Mozilla Thunderbird", "QuickMail" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.Mail)
                .Select(app => app.Label).ToArray());
        Assert.Equal(
            new[] { "The Writing Desk", "Microsoft Word", "LibreOffice Writer", "ONLYOFFICE Documents", "QUILL for All" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.WordProcessor)
                .Select(app => app.Label).ToArray());
        Assert.Equal(
            new[] { "My Memos", "Windows Sound Recorder" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.Recorder)
                .Select(app => app.Label).ToArray());
        Assert.Equal(
            new[] { "My Player", "VLC", "Windows Media Player" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.Player)
                .Select(app => app.Label).ToArray());
        Assert.Equal("My Memos",
            ChoiceAppCatalog.Find(ChoiceAppCategory.Recorder, "my-memos")!.SmallAppName);
        Assert.Equal("My Player",
            ChoiceAppCatalog.Find(ChoiceAppCategory.Player, "my-player")!.SmallAppName);
        Assert.Equal("VideoLAN.VLC",
            ChoiceAppCatalog.Find(ChoiceAppCategory.Player, "vlc")!.WingetId);
        Assert.Equal(
            new[] { "Notetastic", "Notepad" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.Editor)
                .Select(app => app.Label).ToArray());
        Assert.Equal("Notetastic",
            ChoiceAppCatalog.Find(ChoiceAppCategory.Editor, "notetastic")!.SmallAppName);
    }

    [Fact]
    public void WordProcessorPrompt_RecommendsNetworkWordProcessorAsBuiltIn()
    {
        var word = ChoiceAppCatalog.Find(
            ChoiceAppCategory.WordProcessor, "word");
        var libreOffice = ChoiceAppCatalog.Find(
            ChoiceAppCategory.WordProcessor, "libreoffice-writer");
        var onlyOffice = ChoiceAppCatalog.Find(
            ChoiceAppCategory.WordProcessor, "onlyoffice");
        Assert.NotNull(word);
        Assert.NotNull(libreOffice);
        Assert.NotNull(onlyOffice);

        Assert.Equal("Microsoft Word", word.DisplayLabel);
        Assert.Equal(
            "LibreOffice Writer, free",
            libreOffice.DisplayLabel);
        var network = ChoiceAppCatalog.Find(
            ChoiceAppCategory.WordProcessor, "network-word-processor");
        Assert.NotNull(network);
        Assert.Equal(
            "The Writing Desk, recommended, free, built in",
            network.DisplayLabel);
        Assert.Equal("The Writing Desk", network.SmallAppName);
        Assert.Equal(
            "The Writing Desk, recommended, free, built in, " +
            "not set up yet, use App installer first",
            ChoiceAppService.ChoicePromptLabel(
                network, installed: false, current: false));
        Assert.Equal("ONLYOFFICE Documents, free", onlyOffice.DisplayLabel);
        var quill = ChoiceAppCatalog.Find(
            ChoiceAppCategory.WordProcessor, "quill-for-all");
        Assert.NotNull(quill);
        Assert.Equal(
            "QUILL for All, free, screen-reader-first",
            quill.DisplayLabel);
        Assert.Equal(
            "QUILL for All, free, screen-reader-first, not installed, " +
            "will be downloaded and installed",
            ChoiceAppService.ChoicePromptLabel(
                quill, installed: false, current: false));
        Assert.Equal(
            "LibreOffice Writer, free, not installed, " +
            "will be downloaded and installed",
            ChoiceAppService.ChoicePromptLabel(
                libreOffice, installed: false, current: false));
        Assert.Contains(
            "The Writing Desk is recommended, free, and built in",
            ChoiceAppCatalog.CategoryPrompt(
                ChoiceAppCategory.WordProcessor));
        var choices = ChoiceAppCatalog.ForCategory(
            ChoiceAppCategory.WordProcessor);
        Assert.Equal(
            0,
            ChoiceAppService.InitialChoiceIndex(choices, string.Empty));
        Assert.Equal(
            1,
            ChoiceAppService.InitialChoiceIndex(choices, "word"));
    }

    [Fact]
    public void Catalog_UsesOfficialWingetPackagesAndDownloadPages()
    {
        var expected = new Dictionary<string, string>
        {
            ["edge"] = "Microsoft.Edge",
            ["chrome"] = "Google.Chrome",
            ["firefox"] = "Mozilla.Firefox",
            ["brave"] = "Brave.Brave",
            ["outlook"] = "9NRX63209R7B",
            ["thunderbird"] = "Mozilla.Thunderbird",
            ["quickmail"] = "KellyLford.QuickMail",
            ["word"] = "Microsoft.Office",
            ["libreoffice-writer"] = "TheDocumentFoundation.LibreOffice",
            ["onlyoffice"] = "ONLYOFFICE.DesktopEditors",
            ["windows-sound-recorder"] = "9WZDNCRFHWKN",
            ["vlc"] = "VideoLAN.VLC"
        };

        Assert.Equal(expected.Count + 9, ChoiceAppCatalog.All.Count);
        foreach (var app in ChoiceAppCatalog.All.Where(
                     app => app.Id != "quill-for-all" &&
                     app.Id != "network-word-processor" &&
                     app.Id != "my-memos" &&
                     app.Id != "my-player" &&
                     app.Id != "windows-media-player" &&
                     app.Id != "notetastic" &&
                     app.Id != "notepad" &&
                     app.Id != "my-mailbox" &&
                     app.Id != "the-reading-room"))
        {
            Assert.Equal(expected[app.Id], app.WingetId);
            Assert.Contains("--exact --id " + app.WingetId, app.WingetInstallArguments);
            Assert.Contains("--accept-package-agreements", app.WingetInstallArguments);
            Assert.Contains("--accept-source-agreements", app.WingetInstallArguments);
            Assert.StartsWith("https://", app.OfficialDownloadUrl);
            Assert.NotEmpty(app.CandidatePaths);
        }

        var quickMail = ChoiceAppCatalog.Find(ChoiceAppCategory.Mail, "quickmail");
        Assert.NotNull(quickMail);
        Assert.Equal("QuickMail, free, screen-reader-first", quickMail.DisplayLabel);
        Assert.Equal("QuickMail.exe", quickMail.ExecutableName);

        var outlook = ChoiceAppCatalog.Find(ChoiceAppCategory.Mail, "outlook");
        Assert.NotNull(outlook);
        Assert.Equal("msstore", outlook.WingetSource);
        Assert.Contains("--source msstore", outlook.WingetInstallArguments);
    }

    [Fact]
    public void CandidatePaths_ExpandKnownWindowsFolders()
    {
        var chrome = ChoiceAppCatalog.Find(ChoiceAppCategory.Browser, "chrome");
        Assert.NotNull(chrome);
        var folders = new Dictionary<string, string>
        {
            ["ProgramFiles"] = @"C:\Program Files",
            ["ProgramFilesX86"] = @"C:\Program Files (x86)",
            ["LocalAppData"] = @"C:\Users\Kenneth\AppData\Local"
        };

        var paths = chrome.ExpandCandidatePaths(folders).ToArray();

        Assert.Contains(
            @"C:\Program Files\Google\Chrome\Application\chrome.exe", paths);
        Assert.Contains(
            @"C:\Users\Kenneth\AppData\Local\Google\Chrome\Application\chrome.exe",
            paths);
        Assert.DoesNotContain(paths, path => path.Contains('{'));
    }

    [Fact]
    public void Choices_PersistInSettingsStorage()
    {
        var directory = Directory.CreateDirectory(Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try
        {
            var databasePath = Path.Combine(directory.FullName, "settings.db");
            var storage = new SettingsStorage(databasePath);
            var settings = AppSettings.CreateDefault();
            settings.BrowserChoice = "firefox";
            settings.MailChoice = "thunderbird";
            settings.WordProcessorChoice = "libreoffice-writer";

            storage.SaveSettings(settings);
            var loaded = storage.LoadSettings();

            Assert.Equal("firefox", loaded.BrowserChoice);
            Assert.Equal("thunderbird", loaded.MailChoice);
            Assert.Equal("libreoffice-writer", loaded.WordProcessorChoice);
        }
        finally
        {
            // SQLite pools connections; release the test
            // database file before deleting its folder.
            SqliteConnection.ClearAllPools();
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void GeneralSettings_CanChangeAndClearChoices()
    {
        var draft = AppSettings.CreateDefault();
        var options = SettingsOptionCatalog
            .GetOptionsForCategory(2, draft, () => { })
            .ToArray();
        var browser = options.Single(option => option.Label == "Browser choice");
        var mail = options.Single(option => option.Label == "Mail choice");
        var word = options.Single(option => option.Label == "Word Processor choice");

        Assert.Equal("Not chosen", browser.GetValue());
        browser.ChangeBy!(1);
        mail.ChangeBy!(1);
        word.ChangeBy!(1);

        Assert.Equal("the-reading-room", draft.BrowserChoice);
        Assert.Equal("The Reading Room, recommended, free, built in", browser.GetValue());
        Assert.Equal("my-mailbox", draft.MailChoice);
        Assert.Equal("My Mailbox, recommended, free, built in", mail.GetValue());
        Assert.Equal("network-word-processor", draft.WordProcessorChoice);
        Assert.Equal("The Writing Desk, recommended, free, built in", word.GetValue());

        browser.ChangeBy!(-1);
        Assert.Equal(string.Empty, draft.BrowserChoice);
        Assert.Equal("Not chosen", browser.GetValue());

        var same = draft.Clone();
        Assert.True(SettingsOptionCatalog.AreEqual(draft, same));
        same.MailChoice = "thunderbird";
        Assert.False(SettingsOptionCatalog.AreEqual(draft, same));
    }

    [Fact]
    public void Notepad_OnlyResolvesInstalledWindowsLocations()
    {
        var candidates = ChoiceAppService.InstalledNotepadCandidatePaths(
            @"C:\Users\Kenneth\AppData\Local", @"C:\Windows");

        Assert.Equal(
            new[]
            {
                @"C:\Users\Kenneth\AppData\Local\Microsoft\WindowsApps\notepad.exe",
                @"C:\Windows\System32\notepad.exe",
                @"C:\Windows\notepad.exe"
            },
            candidates.ToArray());
        Assert.Equal(
            @"C:\Windows\System32\notepad.exe",
            ChoiceAppService.ResolveInstalledNotepadPath(
                candidates,
                path => path == @"C:\Windows\System32\notepad.exe"));
        Assert.Null(ChoiceAppService.ResolveInstalledNotepadPath(
            candidates, _ => false));
    }


    [Fact]
    public void QuillForAll_InstallsFromOfficialGitHubRelease()
    {
        var quill = ChoiceAppCatalog.Find(
            ChoiceAppCategory.WordProcessor, "quill-for-all");
        Assert.NotNull(quill);
        Assert.Null(quill.WingetId);
        Assert.Equal("Community-Access/quill", quill.GitHubReleaseRepository);
        Assert.Equal("quill.exe", quill.ExecutableName);
        Assert.Equal("-m quill", quill.LaunchArguments);
        Assert.Equal(
            "https://github.com/Community-Access/quill/releases",
            quill.OfficialDownloadUrl);

        var folders = new Dictionary<string, string>
        {
            ["ProgramFiles"] = @"C:\Program Files",
            ["ProgramFilesX86"] = @"C:\Program Files (x86)",
            ["LocalAppData"] = @"C:\Users\Kenneth\AppData\Local"
        };
        var paths = quill.ExpandCandidatePaths(folders).ToArray();
        Assert.Contains(
            @"C:\Users\Kenneth\AppData\Local\Programs\QUILL for All\quill.exe",
            paths);
        Assert.Contains(
            @"C:\Program Files\QUILL for All\quill.exe", paths);

        Assert.True(quill.IsGitHubInstallerAsset(
            "Quill-for-All-Setup-1.0.0.exe"));
        Assert.True(quill.IsGitHubInstallerAsset("Quill-Setup-0.5.0.exe"));
        Assert.False(quill.IsGitHubInstallerAsset(
            "Quill-for-All-Setup-1.0.0-dev.20261227.1.exe"));
        Assert.False(quill.IsGitHubInstallerAsset(
            "Quill-Weather-Setup-Shared-3.2.3.exe"));
        Assert.False(quill.IsGitHubInstallerAsset(
            "Quill-Portable-1.0.0.zip"));

        // Newest stable editor installer wins; development and
        // companion-app releases are skipped.
        var json = """
            [
              {"draft": false, "prerelease": true, "assets": [
                {"name": "Quill-for-All-Setup-1.0.0-dev.20261227.1.exe",
                 "browser_download_url": "https://example.invalid/dev.exe"}]},
              {"draft": false, "prerelease": false, "assets": [
                {"name": "Quill-Weather-Setup-Shared-3.2.3.exe",
                 "browser_download_url": "https://example.invalid/weather.exe"}]},
              {"draft": false, "prerelease": false, "assets": [
                {"name": "Quill-for-All-Setup-1.0.0.exe",
                 "browser_download_url": "https://example.invalid/quill.exe"}]},
              {"draft": false, "prerelease": false, "assets": [
                {"name": "Quill-Setup-0.5.0.exe",
                 "browser_download_url": "https://example.invalid/old.exe"}]}
            ]
            """;
        var selected = ChoiceAppService.SelectGitHubInstallerAsset(
            quill, json);
        Assert.NotNull(selected);
        Assert.Equal("Quill-for-All-Setup-1.0.0.exe", selected.Value.Name);
        Assert.Equal(
            "https://example.invalid/quill.exe", selected.Value.Url);
        Assert.Null(ChoiceAppService.SelectGitHubInstallerAsset(
            quill, "[]"));

        // Recorded live shape 2026-12-27: companion apps are
        // stable, the editor's dev builds and every numbered
        // editor release are prerelease-flagged, and v0.6.0
        // has no assets. The newest non-dev editor installer
        // (Quill-Setup-0.5.0.exe) must still be picked instead
        // of falling back to the releases page.
        var liveJson = """
            [
              {"tag_name": "quill-weather-v3.2.3-build.1",
               "draft": false, "prerelease": false, "assets": [
                {"name": "Quill-Weather-Setup-Shared-3.2.3.exe",
                 "browser_download_url": "https://example.invalid/weather.exe"}]},
              {"tag_name": "dev-builds",
               "draft": false, "prerelease": true, "assets": [
                {"name": "Quill-for-All-Setup-1.0.0-dev.20261227.1.exe",
                 "browser_download_url": "https://example.invalid/dev.exe"}]},
              {"tag_name": "v0.6.0",
               "draft": false, "prerelease": true, "assets": []},
              {"tag_name": "v0.5.0",
               "draft": false, "prerelease": true, "assets": [
                {"name": "Quill-Setup-0.5.0.exe",
                 "browser_download_url": "https://github.com/Community-Access/quill/releases/download/v0.5.0/Quill-Setup-0.5.0.exe"}]},
              {"tag_name": "v0.1.5",
               "draft": false, "prerelease": true, "assets": [
                {"name": "Quill-Setup-0.1.5.exe",
                 "browser_download_url": "https://example.invalid/older.exe"}]}
            ]
            """;
        var liveSelected = ChoiceAppService.SelectGitHubInstallerAsset(
            quill, liveJson);
        Assert.NotNull(liveSelected);
        Assert.Equal("Quill-Setup-0.5.0.exe", liveSelected.Value.Name);
    }

    [Fact]
    public void Launcher_NoLongerRegistersRemovedChoiceApplets()
    {
        var repoRoot = FindRepositoryRoot();
        var root = File.ReadAllText(Path.Combine(
            repoRoot, "src", "AccessLauncher", "Composition",
            "MainWindowCompositionRoot.cs"));
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "AccessLauncher", "AccessLauncher.csproj"));
        var window = File.ReadAllText(Path.Combine(
            repoRoot, "src", "AccessLauncher", "MainWindow.xaml"));

        foreach (var removed in new[] { "Notes", "Browser", "Mail", "Tools" })
        {
            Assert.DoesNotContain(removed + "AppletRegistration", root);
            Assert.DoesNotContain("Applets." + removed, project);
            Assert.DoesNotContain(removed + "ScreenView", window);
            Assert.False(Directory.Exists(Path.Combine(
                repoRoot, "src", "AccessLauncher.Applets." + removed)));
        }
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "plan.md")) &&
                Directory.Exists(Path.Combine(current.FullName, "src")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root not found from test base directory.");
    }
}
