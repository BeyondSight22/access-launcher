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
            new[] { "Microsoft Edge", "Google Chrome", "Mozilla Firefox", "Brave" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.Browser)
                .Select(app => app.Label).ToArray());
        Assert.Equal(
            new[] { "Outlook", "Mozilla Thunderbird" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.Mail)
                .Select(app => app.Label).ToArray());
        Assert.Equal(
            new[] { "Microsoft Word", "LibreOffice Writer", "ONLYOFFICE Documents" },
            ChoiceAppCatalog.ForCategory(ChoiceAppCategory.WordProcessor)
                .Select(app => app.Label).ToArray());
    }

    [Fact]
    public void WordProcessorPrompt_RecommendsLibreOfficeWriterAsFree()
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
            "LibreOffice Writer, recommended, free",
            libreOffice.DisplayLabel);
        Assert.Equal("ONLYOFFICE Documents, free", onlyOffice.DisplayLabel);
        Assert.Equal(
            "LibreOffice Writer, recommended, free, not installed, " +
            "will be downloaded and installed",
            ChoiceAppService.ChoicePromptLabel(
                libreOffice, installed: false, current: false));
        Assert.Contains(
            "LibreOffice Writer is recommended and free",
            ChoiceAppCatalog.CategoryPrompt(
                ChoiceAppCategory.WordProcessor));
        var choices = ChoiceAppCatalog.ForCategory(
            ChoiceAppCategory.WordProcessor);
        Assert.Equal(
            1,
            ChoiceAppService.InitialChoiceIndex(choices, string.Empty));
        Assert.Equal(
            0,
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
            ["word"] = "Microsoft.Office",
            ["libreoffice-writer"] = "TheDocumentFoundation.LibreOffice",
            ["onlyoffice"] = "ONLYOFFICE.DesktopEditors"
        };

        Assert.Equal(expected.Count, ChoiceAppCatalog.All.Count);
        foreach (var app in ChoiceAppCatalog.All)
        {
            Assert.Equal(expected[app.Id], app.WingetId);
            Assert.Contains("--exact --id " + app.WingetId, app.WingetInstallArguments);
            Assert.Contains("--accept-package-agreements", app.WingetInstallArguments);
            Assert.Contains("--accept-source-agreements", app.WingetInstallArguments);
            Assert.StartsWith("https://", app.OfficialDownloadUrl);
            Assert.NotEmpty(app.CandidatePaths);
        }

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
            .GetOptionsForCategory(0, draft, () => { })
            .ToArray();
        var browser = options.Single(option => option.Label == "Browser choice");
        var mail = options.Single(option => option.Label == "Mail choice");
        var word = options.Single(option => option.Label == "Word Processor choice");

        Assert.Equal("Not chosen", browser.GetValue());
        browser.ChangeBy!(1);
        mail.ChangeBy!(1);
        word.ChangeBy!(1);

        Assert.Equal("edge", draft.BrowserChoice);
        Assert.Equal("Microsoft Edge", browser.GetValue());
        Assert.Equal("outlook", draft.MailChoice);
        Assert.Equal("Outlook", mail.GetValue());
        Assert.Equal("word", draft.WordProcessorChoice);
        Assert.Equal("Microsoft Word", word.GetValue());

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
