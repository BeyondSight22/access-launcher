using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AccessLauncher;

// The small Windows apps Network Launcher can download and set
// up for Kenneth, one button for all of them. Calculator was
// the first, My Memos second, Calendar third, Contacts
// fourth, My Filing Cabinet fifth, Word Processor sixth, My Player seventh; later apps join this list as
// they become small apps.
public sealed record SmallAppDefinition(
    string Name,
    string ExeName,
    string ShortcutName,
    // This app's own version, independent of the launcher
    // (Kenneth, 2026-12-27: apps update independently). It
    // only moves when this app changes, and equals the
    // release tag that carries this app's zip.
    string AppVersion,
    // App installer category (Kenneth, 2026-12-29):
    // Games, Utilities, or Entertainment. All shows every
    // app. Older manifests without a category read as
    // Utilities.
    string Category = SmallAppCategories.Utilities)
{
    public Version Version => System.Version.Parse(AppVersion);

    // Release asset in Kenneth's GitHub repo, named for this
    // app's own version, not the launcher's.
    public string AssetName() =>
        $"{Name.Replace("'", "").Replace(' ', '-')}-v{AppVersion}-win-x64.zip";

    public string AssetName(Version version) =>
        $"{Name.Replace("'", "").Replace(' ', '-')}-v{version.ToString(3)}-win-x64.zip";

    // The zip lives in the release tagged with this app's
    // own version, so unchanged apps are never re-fetched
    // just because the launcher moved.
    public string DownloadUrl() =>
        $"https://github.com/{UpdateChecker.Repository}/releases/download/" +
        $"v{AppVersion}/{AssetName()}";

    public string DownloadUrl(Version version) =>
        $"https://github.com/{UpdateChecker.Repository}/releases/download/" +
        $"v{version.ToString(3)}/{AssetName(version)}";

    // Per-user install folder, no admin needed:
    // %LOCALAPPDATA%\Programs\Network Launcher Small Apps\Calculator
    public string InstallDirectory(string localApplicationData) =>
        Path.Combine(localApplicationData, "Programs",
            "Network Launcher Small Apps", Name);

    public string ExePath(string localApplicationData) =>
        Path.Combine(InstallDirectory(localApplicationData), ExeName);

    public string VersionMarkerPath(string localApplicationData) =>
        Path.Combine(InstallDirectory(localApplicationData),
            "small-app-version.txt");

    public string DesktopShortcutPath(string desktopDirectory) =>
        Path.Combine(desktopDirectory, ShortcutName + ".lnk");

    public string StartMenuShortcutPath(string programsDirectory) =>
        Path.Combine(programsDirectory, ShortcutName + ".lnk");

    public bool IsInstalled(string localApplicationData) =>
        File.Exists(ExePath(localApplicationData));

    // True when this exact version is already set up, so the
    // button can say so instead of downloading again.
    public bool IsCurrentVersion(string localApplicationData, Version version) =>
        IsCurrentVersion(localApplicationData, version.ToString(3));

    // The marker holds this app's own version, so an app is
    // current when its marker matches its own latest version,
    // whatever the launcher version is.
    public bool IsCurrentVersion(string localApplicationData, string appVersion)
    {
        if (!IsInstalled(localApplicationData))
        {
            return false;
        }

        var marker = VersionMarkerPath(localApplicationData);
        return File.Exists(marker) &&
               File.ReadAllText(marker).Trim() == appVersion;
    }

    public string? InstalledVersion(string localApplicationData)
    {
        var marker = VersionMarkerPath(localApplicationData);
        return IsInstalled(localApplicationData) && File.Exists(marker)
            ? File.ReadAllText(marker).Trim()
            : null;
    }
}

public static class SmallAppCategories
{
    public const string All = "All";
    public const string Games = "Games";
    public const string Utilities = "Utilities";
    public const string Entertainment = "Entertainment";

    // Kenneth's order, 2026-12-29: games, utilities,
    // entertainment, and all. All last in his words; the
    // installer starts on All so nothing is hidden first.
    public static IReadOnlyList<string> Cycle { get; } =
        new[] { All, Games, Utilities, Entertainment };

    public static string Normalize(string? category) =>
        Cycle.FirstOrDefault(c => string.Equals(
            c, category, StringComparison.OrdinalIgnoreCase))
        ?? Utilities;
}

// Category plus search filtering for App installer
// (Kenneth, 2026-12-29: categories like games, utilities,
// entertainment, and all, and a search feature).
public static class SmallAppFilter
{
    public static IReadOnlyList<SmallAppDefinition> Apply(
        IEnumerable<SmallAppDefinition> apps,
        string? category,
        string? search)
    {
        var wanted = SmallAppCategories.Normalize(category);
        var text = (search ?? string.Empty).Trim();
        return apps.Where(app =>
            (wanted == SmallAppCategories.All ||
             string.Equals(
                 SmallAppCategories.Normalize(app.Category),
                 wanted, StringComparison.OrdinalIgnoreCase)) &&
            (text.Length == 0 ||
             app.Name.Contains(text,
                 StringComparison.OrdinalIgnoreCase) ||
             app.Category.Contains(text,
                 StringComparison.OrdinalIgnoreCase) ||
             // Renamed games (Kenneth, 2026-12-29): searching
             // the old name still finds the app.
SmallAppCatalog.PreviousNamesFor(app.Name).Any(
                 previous => previous.Contains(text,
                     StringComparison.OrdinalIgnoreCase))))
            .ToArray();
    }

    public static string NextCategory(string? category)
    {
        var current = SmallAppCategories.Normalize(category);
        var cycle = SmallAppCategories.Cycle;
        for (var i = 0; i < cycle.Count; i++)
        {
            if (cycle[i] == current)
            {
                return cycle[(i + 1) % cycle.Count];
            }
        }
        return SmallAppCategories.All;
    }
}

public static class SmallAppCatalog
{
    // Renamed small apps (Kenneth, 2026-12-29): Simon Game
    // became Audio Simon, then Memory Sequence. Every old
    // name still resolves -- in search, in an older
    // manifest, and for shortcut/install-folder migration
    // -- so nothing already set up is stranded under an
    // old name.
    public static IReadOnlyDictionary<string,
        IReadOnlyList<string>> PreviousNames { get; } =
        new Dictionary<string, IReadOnlyList<string>>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["Memory Sequence"] =
                new[] { "Audio Simon", "Simon Game" }
        };

    // Retired small apps (Kenneth, 2026-12-29): Bop It
    // Audio Game was removed from the launcher and made a
    // separate full Windows app. An older manifest naming
    // it must not bring it back into App installer.
    public static IReadOnlyList<string> RetiredNames { get; } =
        new[] { "Bop It Audio Game", "Bop It Game" };

    public static bool IsRetired(string name) =>
        RetiredNames.Any(n => string.Equals(
            n, name, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<string> PreviousNamesFor(
        string name) =>
        PreviousNames.TryGetValue(name, out var previous)
            ? previous
            : Array.Empty<string>();

    // The current name for a name that may be an old one.
    public static string CanonicalName(string name)
    {
        foreach (var pair in PreviousNames)
        {
            if (pair.Value.Any(previous => string.Equals(
                    previous, name,
                    StringComparison.OrdinalIgnoreCase)))
            {
                return pair.Key;
            }
        }

        return name;
    }

    public static SmallAppDefinition? Find(string name)
    {
        var canonical = CanonicalName(name);
        foreach (var app in All)
        {
            if (string.Equals(app.Name, canonical,
                    StringComparison.OrdinalIgnoreCase))
            {
                return app;
            }
        }

        return null;
    }

    // Spoken when a home entry is pressed before the small app
    // has been set up: plain, and names the next step.
    public static string NotSetUpAnnouncement(string name) =>
        $"{name} is not set up yet. " +
        "Press Enter on App installer first, then try again.";

    public static string OpeningAnnouncement(string name) =>
        $"Opening {name}.";

    public static string CouldNotOpenAnnouncement(
        string name, string detail) =>
        $"{name} could not be opened. {detail} " +
        "Press Enter on App installer to set it up again.";

    public static IReadOnlyList<SmallAppDefinition> All { get; } = new[]
    {
        new SmallAppDefinition(
            Name: "The Calculation Machine",
            ExeName: "TheCalculationMachine.exe",
            ShortcutName: "The Calculation Machine",
            AppVersion: "0.20.29"),
        new SmallAppDefinition(
            Name: "My Memos",
            ExeName: "MyMemos.exe",
            ShortcutName: "My Memos",
            AppVersion: "0.20.28"),
        new SmallAppDefinition(
            Name: "When Is It",
            ExeName: "WhenIsIt.exe",
            ShortcutName: "When Is It",
            AppVersion: "0.20.28"),
        new SmallAppDefinition(
            Name: "My People",
            ExeName: "MyPeople.exe",
            ShortcutName: "My People",
            AppVersion: "0.20.28"),
        new SmallAppDefinition(
            Name: "My Filing Cabinet",
            ExeName: "MyFilingCabinet.exe",
            ShortcutName: "My Filing Cabinet",
            AppVersion: "0.20.28"),
        new SmallAppDefinition(
            Name: "The Writing Desk",
            ExeName: "TheWritingDesk.exe",
            ShortcutName: "The Writing Desk",
            AppVersion: "0.20.28"),
        new SmallAppDefinition(
            Name: "My Player",
            ExeName: "MyPlayer.exe",
            ShortcutName: "My Player",
            AppVersion: "0.20.28",
            Category: SmallAppCategories.Entertainment),
        new SmallAppDefinition(
            Name: "How's My Computer",
            ExeName: "HowsMyComputer.exe",
            ShortcutName: "How's My Computer",
            AppVersion: "0.20.28"),
        new SmallAppDefinition(
            Name: "Notetastic",
            ExeName: "Notetastic.exe",
            ShortcutName: "Notetastic",
            AppVersion: "0.20.28"),
        new SmallAppDefinition(
            Name: "My Mailbox",
            ExeName: "MyMailbox.exe",
            ShortcutName: "My Mailbox",
            AppVersion: "0.20.31"),
        new SmallAppDefinition(
            Name: "The Reading Room",
            ExeName: "TheReadingRoom.exe",
            ShortcutName: "The Reading Room",
            AppVersion: "0.20.33",
            Category: SmallAppCategories.Entertainment),
        new SmallAppDefinition(
            Name: "The Travel Desk",
            ExeName: "TheTravelDesk.exe",
            ShortcutName: "The Travel Desk",
            AppVersion: "0.20.34"),
        // App installer is its own small app too (Kenneth,
        // 2026-12-28). It is in the catalog and manifest so
        // the launcher can set it up and update it before
        // opening it; it never updates or removes itself
        // while it is open.
        new SmallAppDefinition(
            Name: "App installer",
            ExeName: "AppInstaller.exe",
            ShortcutName: "App installer",
            AppVersion: "0.20.54"),
        // My Shopping List (Kenneth, 2026-12-28): first of
        // the four Useful examples he approved, add/check/
        // remove with quantities, text export for phone.
        new SmallAppDefinition(
            Name: "My Shopping List",
            ExeName: "MyShoppingList.exe",
            ShortcutName: "My Shopping List",
            AppVersion: "0.20.39"),
        // The other three Useful examples Kenneth approved
        // 2026-12-28, built all at once at his direction
        // after My Shopping List worked (v0.20.41).
        new SmallAppDefinition(
            Name: "The Bill Keeper",
            ExeName: "TheBillKeeper.exe",
            ShortcutName: "The Bill Keeper",
            AppVersion: "0.20.41"),
        new SmallAppDefinition(
            Name: "My Passwords Notebook",
            ExeName: "MyPasswordsNotebook.exe",
            ShortcutName: "My Passwords Notebook",
            AppVersion: "0.20.41"),
        new SmallAppDefinition(
            Name: "Weather by Ear",
            ExeName: "WeatherByEar.exe",
            ShortcutName: "Weather by Ear",
            AppVersion: "0.20.41"),
        // Memory Sequence (Kenneth, 2026-12-29): renamed
        // from Audio Simon, in the Games category.
        new SmallAppDefinition(
            Name: "Memory Sequence",
            ExeName: "MemorySequence.exe",
            ShortcutName: "Memory Sequence",
            AppVersion: "0.20.54",
            Category: SmallAppCategories.Games),
        // Response (Kenneth, 2026-12-29): Kenneth's own
        // copyright-free reaction game, its own small app
        // in the Games category, independent updates.
        // Basic: Tap, Twist, Tug. Advanced adds Twirl and
        // Toggle.
        new SmallAppDefinition(
            Name: "Response",
            ExeName: "Response.exe",
            ShortcutName: "Response",
            AppVersion: "0.20.53",
            Category: SmallAppCategories.Games)
    };

    public static bool IsAppInstaller(SmallAppDefinition app) =>
        string.Equals(app.Name, "App installer",
            StringComparison.OrdinalIgnoreCase);
}
