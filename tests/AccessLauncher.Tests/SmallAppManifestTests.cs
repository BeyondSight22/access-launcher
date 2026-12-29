using System;
using System.IO;
using System.Linq;

namespace AccessLauncher.Tests;

// Kenneth, 2026-12-27: small apps update independently from
// the launcher. Per-app versions, a release manifest, and
// only changed apps download.
public sealed class SmallAppManifestTests
{
    [Fact]
    public void EachApp_HasItsOwnVersion()
    {
        // Word Processor moved for the menu fix; the other six
        // stayed where they were.
        Assert.Equal("0.20.28",
            SmallAppCatalog.Find("The Writing Desk")!.AppVersion);
        foreach (var app in SmallAppCatalog.All.Where(
                     a => a.Name != "The Writing Desk" && a.Name != "How's My Computer" && a.Name != "My Memos" && a.Name != "My Player" && a.Name != "My Filing Cabinet" && a.Name != "My People" && a.Name != "When Is It" && a.Name != "Notetastic" && a.Name != "The Calculation Machine" && a.Name != "My Mailbox" && a.Name != "The Reading Room" && a.Name != "The Travel Desk" && a.Name != "App installer" && a.Name != "My Shopping List" && a.Name != "The Bill Keeper" && a.Name != "My Passwords Notebook" && a.Name != "Weather by Ear" && a.Name != "Bop It Audio Game" && a.Name != "Audio Simon"))
        {
            Assert.Equal("0.20.23", app.AppVersion);
        }
    }

    [Fact]
    public void AssetAndUrl_UseAppVersionNotLauncherVersion()
    {
        var wordProcessor = SmallAppCatalog.Find("The Writing Desk")!;
        Assert.Equal("The-Writing-Desk-v0.20.28-win-x64.zip",
            wordProcessor.AssetName());
        Assert.Equal(
            "https://github.com/BeyondSight22/network-launcher/" +
            "releases/download/v0.20.28/The-Writing-Desk-v0.20.28-win-x64.zip",
            wordProcessor.DownloadUrl());
        var calculator = SmallAppCatalog.Find("The Calculation Machine")!;
        Assert.Contains("releases/download/v0.20.29/",
            calculator.DownloadUrl());
    }

    [Fact]
    public void Manifest_ParsesAndPointsAtOwningRelease()
    {
        var manifest = SmallAppManifest.Parse(
            "{\"apps\":[{\"name\":\"The Calculation Machine\",\"version\":\"0.20.25\"," +
            "\"releaseTag\":\"v0.20.25\"," +
            "\"asset\":\"The-Calculation-Machine-v0.20.25-win-x64.zip\"}]}");
        Assert.NotNull(manifest);
        var entry = manifest!.For(SmallAppCatalog.Find("The Calculation Machine")!);
        Assert.Equal("0.20.25", entry.Version);
        Assert.Contains("releases/download/v0.20.25/", entry.DownloadUrl);
        // Apps the manifest does not name fall back to built-in.
        Assert.Equal("0.20.28",
            manifest.For(SmallAppCatalog.Find("The Writing Desk")!).Version);
    }

    [Fact]
    public void Manifest_RejectsGarbage()
    {
        Assert.Null(SmallAppManifest.Parse("not json"));
        Assert.Null(SmallAppManifest.Parse("{\"apps\":[]}"));
    }

    [Fact]
    public void ChangedApps_OnlyAppsWhoseOwnVersionMoved()
    {
        var localAppData = Path.Combine(
            Path.GetTempPath(), "nl-manifest-test-" + Guid.NewGuid());
        try
        {
            // Simulate Kenneth's machine after v0.20.23: all
            // seven installed, markers at 0.20.23.
            foreach (var app in SmallAppCatalog.All)
            {
                Directory.CreateDirectory(
                    app.InstallDirectory(localAppData));
                File.WriteAllText(app.ExePath(localAppData), "exe");
                File.WriteAllText(
                    app.VersionMarkerPath(localAppData), "0.20.23");
            }

            var changed = SmallAppManifest.BuiltIn()
                .ChangedApps(localAppData);
            Assert.Equal(19, changed.Count);
            Assert.Contains(changed, a => a.Name == "The Writing Desk");
            Assert.Contains(changed, a => a.Name == "How's My Computer");
            Assert.Contains(changed, a => a.Name == "My Memos");
            Assert.Contains(changed, a => a.Name == "My Player");
            Assert.Contains(changed, a => a.Name == "My Filing Cabinet");
            Assert.Contains(changed, a => a.Name == "My People");
            Assert.Contains(changed, a => a.Name == "When Is It");
            Assert.Contains(changed, a => a.Name == "Notetastic");
            Assert.Contains(changed, a => a.Name == "The Calculation Machine");
            Assert.Contains(changed, a => a.Name == "My Mailbox");
            Assert.Contains(changed, a => a.Name == "The Reading Room");
            Assert.Contains(changed, a => a.Name == "The Travel Desk");
            Assert.Contains(changed, a => a.Name == "My Shopping List");
            Assert.Contains(changed, a => a.Name == "The Bill Keeper");
            Assert.Contains(changed, a => a.Name == "My Passwords Notebook");
            Assert.Contains(changed, a => a.Name == "Weather by Ear");
        }
        finally
        {
            Directory.Delete(localAppData, recursive: true);
        }
    }

    [Fact]
    public void RepoManifest_MatchesCatalog()
    {
        var root = FindRepositoryRoot();
        var json = File.ReadAllText(
            Path.Combine(root, "small-apps-manifest.json"));
        var manifest = SmallAppManifest.Parse(json);
        Assert.NotNull(manifest);
        foreach (var app in SmallAppCatalog.All)
        {
            var entry = manifest!.For(app);
            Assert.Equal(app.AppVersion, entry.Version);
            Assert.Equal(app.AssetName(), entry.Asset);
            Assert.Equal("v" + app.AppVersion, entry.ReleaseTag);
            Assert.Equal(app.ExeName, entry.ExeName);
            Assert.Equal(app.ShortcutName, entry.ShortcutName);
        }
    }

    [Fact]
    public void Manifest_DefinitionsIncludeAppsNewerThanBuild()
    {
        // Kenneth, 2026-12-28: My Shopping List never showed
        // in App installer because its compiled-in catalog
        // predated the app. The manifest must be able to
        // teach an older App installer about a newer app.
        var manifest = SmallAppManifest.Parse(
            "{\"apps\":[{\"name\":\"Future App\"," +
            "\"version\":\"0.21.0\",\"releaseTag\":\"v0.21.0\"," +
            "\"asset\":\"Future-App-v0.21.0-win-x64.zip\"," +
            "\"exeName\":\"FutureApp.exe\"," +
            "\"shortcutName\":\"Future App\"}]}");
        Assert.NotNull(manifest);
        var definitions = manifest!.Definitions();
        Assert.Equal(SmallAppCatalog.All.Count + 1,
            definitions.Count);
        var future = definitions[^1];
        Assert.Equal("Future App", future.Name);
        Assert.Equal("FutureApp.exe", future.ExeName);
        Assert.Equal("0.21.0", future.AppVersion);
        // Without an exe name an unknown app cannot install,
        // so it stays out.
        var noExe = SmallAppManifest.Parse(
            "{\"apps\":[{\"name\":\"Future App\"," +
            "\"version\":\"0.21.0\",\"releaseTag\":\"v0.21.0\"," +
            "\"asset\":\"Future-App-v0.21.0-win-x64.zip\"}]}");
        Assert.Null(noExe);
    }

    [Fact]
    public void WordProcessor_HasRealMenuBarAndFullContextMenu()
    {
        var root = FindRepositoryRoot();
        var window = File.ReadAllText(Path.Combine(root, "src",
            "NetworkLauncher.WordProcessor", "MainWindow.xaml"));
        foreach (var menu in new[]
                 { "_File", "_Edit", "F_ormat", "_Tools", "_Help" })
        {
            Assert.Contains($"Header=\"{menu}\"", window);
        }

        foreach (var item in new[]
                 {
                     "New", "Open", "Save", "Save As", "Exit",
                     "Undo", "Redo", "Cut", "Copy", "Paste",
                     "Select All", "Find", "Bold", "Italic",
                     "Underline", "Heading 1", "Spell Check",
                     "Word Count", "Keyboard Help"
                 })
        {
            Assert.Contains(
                $"AutomationProperties.Name=\"{item}\"", window);
        }

        Assert.Contains("RichTextBox.ContextMenu", window);
        Assert.Contains("QuietMenuItem", window);
        var quiet = File.ReadAllText(Path.Combine(root, "src",
            "NetworkLauncher.WordProcessor", "QuietMenuItem.cs"));
        Assert.Contains("GetPositionInSetCore", quiet);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null &&
               !File.Exists(Path.Combine(directory.FullName,
                   "small-apps-manifest.json")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
               ?? throw new DirectoryNotFoundException("repo root");
    }
}
