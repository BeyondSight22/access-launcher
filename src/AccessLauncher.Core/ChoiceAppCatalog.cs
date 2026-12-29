using System;
using System.Collections.Generic;
using System.Linq;

namespace AccessLauncher;

// Kenneth's choice apps: Browser, Mail, and Word Processor are
// no longer built into Network Launcher. Each home entry asks
// which real Windows app he wants, remembers it, opens it, and
// can install it when it is missing: with winget for most
// choices, or from the official GitHub release for QUILL
// for All. This catalog is the single source of truth for
// the choices, their executable names, known install
// locations, winget package ids, GitHub release installer
// naming, and official download pages. No third-party
// binaries are bundled with Network Launcher.
public enum ChoiceAppCategory
{
    Browser,
    Mail,
    WordProcessor,
    Recorder,
    Player,
    Editor
}

public sealed record ChoiceAppDefinition(
    ChoiceAppCategory Category,
    string Id,
    string Label,
    string ExecutableName,
    IReadOnlyList<string> CandidatePaths,
    string? WingetId,
    string? WingetSource,
    string OfficialDownloadUrl,
    string? InstallNote = null,
    string? LaunchArguments = null,
    string? Recommendation = null,
    string? GitHubReleaseRepository = null,
    IReadOnlyList<string>? GitHubInstallerAssetPrefixes = null,
    string? SmallAppName = null)
{
    // Shown in the choice prompt and Settings, for example
    // "LibreOffice Writer, recommended, free".
    public string DisplayLabel => Recommendation is null
        ? Label
        : $"{Label}, {Recommendation}";

    // Candidate paths use {Token} placeholders for Windows
    // special folders so detection can be tested off Windows.
    public IEnumerable<string> ExpandCandidatePaths(
        IReadOnlyDictionary<string, string> folders)
    {
        foreach (var candidate in CandidatePaths)
        {
            var expanded = candidate;
            foreach (var (token, folder) in folders)
            {
                expanded = expanded.Replace(
                    "{" + token + "}", folder,
                    StringComparison.OrdinalIgnoreCase);
            }

            if (!expanded.Contains('{'))
            {
                yield return expanded;
            }
        }
    }

    public string WingetInstallArguments =>
        "install --exact --id " + WingetId +
        (WingetSource is null ? string.Empty : " --source " + WingetSource) +
        " --accept-package-agreements --accept-source-agreements";

    // True for an official installer asset from this app's
    // GitHub releases, for example Quill-for-All-Setup-1.0.0.exe
    // (current naming) or Quill-Setup-0.5.0.exe (older naming).
    // Development builds are never picked.
    public bool IsGitHubInstallerAsset(string assetName) =>
        GitHubInstallerAssetPrefixes is not null &&
        assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
        !assetName.Contains("-dev.", StringComparison.OrdinalIgnoreCase) &&
        GitHubInstallerAssetPrefixes.Any(prefix =>
            assetName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}

public static class ChoiceAppCatalog
{
    public static string CategoryLabel(ChoiceAppCategory category) => category switch
    {
        ChoiceAppCategory.Browser => "Browser",
        ChoiceAppCategory.Mail => "Mail",
        ChoiceAppCategory.WordProcessor => "Word Processor",
        ChoiceAppCategory.Recorder => "My Memos",
        ChoiceAppCategory.Player => "My Player",
        ChoiceAppCategory.Editor => "Editor",
        _ => category.ToString()
    };

    public static string CategoryPrompt(ChoiceAppCategory category) => category switch
    {
        ChoiceAppCategory.Browser =>
            "Choose your browser. The Reading Room is recommended, free, and built in. Up and Down to move, Enter to choose, Escape to cancel.",
        ChoiceAppCategory.Mail =>
            "Choose your mail app. My Mailbox is recommended, free, and built in. Up and Down to move, Enter to choose, Escape to cancel.",
        ChoiceAppCategory.WordProcessor =>
            "Choose your word processor. The Writing Desk is recommended, free, and built in. Up and Down to move, Enter to choose, Escape to cancel.",
        ChoiceAppCategory.Recorder =>
            "Choose your recorder. My Memos is recommended, free, and built in. Up and Down to move, Enter to choose, Escape to cancel.",
        ChoiceAppCategory.Player =>
            "Choose your player. My Player is recommended, free, and built in. Up and Down to move, Enter to choose, Escape to cancel.",
        ChoiceAppCategory.Editor =>
            "Choose your editor. Notetastic is recommended, free, and built in. Up and Down to move, Enter to choose, Escape to cancel.",
        _ => "Choose an app. Up and Down to move, Enter to choose, Escape to cancel."
    };

    public static string ChosenId(
        ChoiceAppCategory category, AppSettings settings) => category switch
    {
        ChoiceAppCategory.Browser => settings.BrowserChoice,
        ChoiceAppCategory.Mail => settings.MailChoice,
        ChoiceAppCategory.WordProcessor => settings.WordProcessorChoice,
        ChoiceAppCategory.Recorder => settings.RecorderChoice,
        ChoiceAppCategory.Player => settings.PlayerChoice,
        ChoiceAppCategory.Editor => settings.EditorChoice,
        _ => string.Empty
    };

    // Kenneth, 2026-12-28: whatever app people choose is
    // what the home list calls it (Google Chrome, QuickMail,
    // The Writing Desk). Before a choice, the generic
    // category name stands.
    public static string HomeLabel(
        ChoiceAppCategory category, AppSettings settings) =>
        Find(category, ChosenId(category, settings))?.Label
        ?? CategoryLabel(category);

    // True when the chosen app is one of Kenneth's own
    // small apps made for the launcher. Before any choice,
    // and for outside apps (Edge, Word, VLC...), false:
    // those were not originally made for the launcher, so
    // their audio icon waits 5 seconds (Kenneth,
    // 2026-12-29).
    public static bool ChosenIsBuiltIn(
        ChoiceAppCategory category, AppSettings settings) =>
        Find(category, ChosenId(category, settings))?.SmallAppName
            is not null;

    public static string CategoryChoiceTitle(ChoiceAppCategory category) => category switch
    {
        ChoiceAppCategory.Recorder => "Choose your recorder",
        ChoiceAppCategory.Player => "Choose your player",
        ChoiceAppCategory.Editor => "Choose your editor",
        _ => $"Choose your {CategoryLabel(category).ToLowerInvariant()}"
    };

    public static IReadOnlyList<ChoiceAppDefinition> ForCategory(
        ChoiceAppCategory category) =>
        All.Where(app => app.Category == category).ToArray();

    public static ChoiceAppDefinition? Find(
        ChoiceAppCategory category, string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : All.FirstOrDefault(app =>
                app.Category == category &&
                string.Equals(app.Id, id, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<ChoiceAppDefinition> All { get; } =
    [
        new(
            ChoiceAppCategory.Browser, "the-reading-room",
            "The Reading Room", "TheReadingRoom.exe",
            [
                @"{LocalAppData}\Programs\Network Launcher Small Apps\The Reading Room\TheReadingRoom.exe"
            ],
            null, null,
            "https://github.com/BeyondSight22/network-launcher/releases",
            InstallNote:
                "The Reading Room is Kenneth's own browser " +
                "small app. Press Enter on App installer to " +
                "set it up. Plain limit: basic pages and " +
                "links, not a full browser replacement. " +
                "YouTube and other heavy sites open in " +
                "your real browser.",
            Recommendation: "recommended, free, built in",
            SmallAppName: "The Reading Room"),
        new(
            ChoiceAppCategory.Browser, "edge", "Microsoft Edge", "msedge.exe",
            [
                @"{ProgramFilesX86}\Microsoft\Edge\Application\msedge.exe",
                @"{ProgramFiles}\Microsoft\Edge\Application\msedge.exe"
            ],
            "Microsoft.Edge", null,
            "https://www.microsoft.com/edge/download"),
        new(
            ChoiceAppCategory.Browser, "chrome", "Google Chrome", "chrome.exe",
            [
                @"{ProgramFiles}\Google\Chrome\Application\chrome.exe",
                @"{ProgramFilesX86}\Google\Chrome\Application\chrome.exe",
                @"{LocalAppData}\Google\Chrome\Application\chrome.exe"
            ],
            "Google.Chrome", null,
            "https://www.google.com/chrome/"),
        new(
            ChoiceAppCategory.Browser, "firefox", "Mozilla Firefox", "firefox.exe",
            [
                @"{ProgramFiles}\Mozilla Firefox\firefox.exe",
                @"{ProgramFilesX86}\Mozilla Firefox\firefox.exe"
            ],
            "Mozilla.Firefox", null,
            "https://www.mozilla.org/firefox/download/"),
        new(
            ChoiceAppCategory.Browser, "brave", "Brave", "brave.exe",
            [
                @"{ProgramFiles}\BraveSoftware\Brave-Browser\Application\brave.exe",
                @"{ProgramFilesX86}\BraveSoftware\Brave-Browser\Application\brave.exe",
                @"{LocalAppData}\BraveSoftware\Brave-Browser\Application\brave.exe"
            ],
            "Brave.Brave", null,
            "https://brave.com/download/"),

        new(
            ChoiceAppCategory.Mail, "my-mailbox",
            "My Mailbox", "MyMailbox.exe",
            [
                @"{LocalAppData}\Programs\Network Launcher Small Apps\My Mailbox\MyMailbox.exe"
            ],
            null, null,
            "https://github.com/BeyondSight22/network-launcher/releases",
            InstallNote:
                "My Mailbox is Kenneth's own mail small app. " +
                "Press Enter on App installer to set it up. " +
                "It uses an app password; Gmail browser " +
                "OAuth sign-in is not supported.",
            Recommendation: "recommended, free, built in",
            SmallAppName: "My Mailbox"),
        new(
            ChoiceAppCategory.Mail, "outlook", "Outlook", "olk.exe",
            [
                @"{LocalAppData}\Microsoft\WindowsApps\olk.exe",
                @"{ProgramFiles}\Microsoft Office\root\Office16\OUTLOOK.EXE",
                @"{ProgramFilesX86}\Microsoft Office\root\Office16\OUTLOOK.EXE"
            ],
            "9NRX63209R7B", "msstore",
            "https://www.microsoft.com/en-us/microsoft-365/outlook/email-and-calendar-software-microsoft-outlook",
            "Outlook may ask you to sign in with your Microsoft account."),
        new(
            ChoiceAppCategory.Mail, "thunderbird", "Mozilla Thunderbird", "thunderbird.exe",
            [
                @"{ProgramFiles}\Mozilla Thunderbird\thunderbird.exe",
                @"{ProgramFilesX86}\Mozilla Thunderbird\thunderbird.exe"
            ],
            "Mozilla.Thunderbird", null,
            "https://www.thunderbird.net/en-US/download/"),
        new(
            ChoiceAppCategory.Mail, "quickmail", "QuickMail", "QuickMail.exe",
            [
                @"{LocalAppData}\Programs\QuickMail\QuickMail.exe",
                @"{LocalAppData}\QuickMail\current\QuickMail.exe",
                @"{LocalAppData}\QuickMail\QuickMail.exe",
                @"{ProgramFiles}\QuickMail\QuickMail.exe",
                @"{ProgramFilesX86}\QuickMail\QuickMail.exe"
            ],
            "KellyLford.QuickMail", null,
            "https://github.com/kellylford/QuickMail/releases",
            InstallNote:
                "QuickMail by Kelly Ford is free, keyboard-first, " +
                "and built screen-reader-first.",
            Recommendation: "free, screen-reader-first"),

        new(
            ChoiceAppCategory.WordProcessor, "network-word-processor",
            "The Writing Desk", "TheWritingDesk.exe",
            [
                @"{LocalAppData}\Programs\Network Launcher Small Apps\The Writing Desk\TheWritingDesk.exe"
            ],
            null, null,
            "https://github.com/BeyondSight22/network-launcher/releases",
            InstallNote:
                "The Writing Desk is Kenneth's own small " +
                "app. Press Enter on App installer to " +
                "set it up.",
            Recommendation: "recommended, free, built in",
            SmallAppName: "The Writing Desk"),
        new(
            ChoiceAppCategory.WordProcessor, "word", "Microsoft Word", "WINWORD.EXE",
            [
                @"{ProgramFiles}\Microsoft Office\root\Office16\WINWORD.EXE",
                @"{ProgramFilesX86}\Microsoft Office\root\Office16\WINWORD.EXE"
            ],
            "Microsoft.Office", null,
            "https://www.microsoft.com/en-us/microsoft-365/word",
            "Microsoft Word is part of Microsoft 365 or Office and may ask you to sign in or activate."),
        new(
            ChoiceAppCategory.WordProcessor, "libreoffice-writer",
            "LibreOffice Writer", "soffice.exe",
            [
                @"{ProgramFiles}\LibreOffice\program\soffice.exe",
                @"{ProgramFilesX86}\LibreOffice\program\soffice.exe"
            ],
            "TheDocumentFoundation.LibreOffice", null,
            "https://www.libreoffice.org/download/download-libreoffice/",
            LaunchArguments: "--writer",
            Recommendation: "free"),
        new(
            ChoiceAppCategory.WordProcessor, "onlyoffice",
            "ONLYOFFICE Documents", "DesktopEditors.exe",
            [
                @"{ProgramFiles}\ONLYOFFICE\DesktopEditors\DesktopEditors.exe",
                @"{ProgramFilesX86}\ONLYOFFICE\DesktopEditors\DesktopEditors.exe",
                @"{LocalAppData}\Programs\ONLYOFFICE\DesktopEditors\DesktopEditors.exe"
            ],
            "ONLYOFFICE.DesktopEditors", null,
            "https://www.onlyoffice.com/download-desktop.aspx",
            Recommendation: "free"),
        new(
            ChoiceAppCategory.WordProcessor, "quill-for-all",
            "QUILL for All", "quill.exe",
            [
                @"{LocalAppData}\Programs\QUILL for All\quill.exe",
                @"{ProgramFiles}\QUILL for All\quill.exe",
                @"{ProgramFilesX86}\QUILL for All\quill.exe"
            ],
            null, null,
            "https://github.com/Community-Access/quill/releases",
            InstallNote:
                "QUILL for All is free and screen-reader-first, " +
                "from Community Access. Its official installer " +
                "downloads from GitHub; follow its prompts with " +
                "your screen reader.",
            LaunchArguments: "-m quill",
            Recommendation: "free, screen-reader-first",
            GitHubReleaseRepository: "Community-Access/quill",
            GitHubInstallerAssetPrefixes:
                ["Quill-for-All-Setup-", "Quill-Setup-"]),
        new(
            ChoiceAppCategory.Recorder, "my-memos",
            "My Memos", "MyMemos.exe",
            [
                @"{LocalAppData}\Programs\Network Launcher Small Apps\My Memos\MyMemos.exe"
            ],
            null, null,
            "https://github.com/BeyondSight22/network-launcher/releases",
            InstallNote:
                "My Memos is Kenneth's own small app for " +
                "recording important notes and memos by voice. " +
                "Press Enter on App installer to set it up.",
            Recommendation: "recommended, free, built in",
            SmallAppName: "My Memos"),
        new(
            ChoiceAppCategory.Recorder, "windows-sound-recorder",
            "Windows Sound Recorder", "SoundRecorder.exe",
            [
                @"{LocalAppData}\Microsoft\WindowsApps\SoundRecorder.exe"
            ],
            "9WZDNCRFHWKN", "msstore",
            "https://apps.microsoft.com/detail/9wzdncrfhwkn",
            InstallNote:
                "Windows Sound Recorder is Microsoft's recorder " +
                "app from the Microsoft Store."),
        new(
            ChoiceAppCategory.Player, "my-player",
            "My Player", "MyPlayer.exe",
            [
                @"{LocalAppData}\Programs\Network Launcher Small Apps\My Player\MyPlayer.exe"
            ],
            null, null,
            "https://github.com/BeyondSight22/network-launcher/releases",
            InstallNote:
                "My Player is Kenneth's own small app. Press " +
                "Enter on App installer to set it up.",
            Recommendation: "recommended, free, built in",
            SmallAppName: "My Player"),
        new(
            ChoiceAppCategory.Player, "vlc", "VLC", "vlc.exe",
            [
                @"{ProgramFiles}\VideoLAN\VLC\vlc.exe",
                @"{ProgramFilesX86}\VideoLAN\VLC\vlc.exe"
            ],
            "VideoLAN.VLC", null,
            "https://www.videolan.org/vlc/",
            Recommendation: "free"),
        new(
            ChoiceAppCategory.Player, "windows-media-player",
            "Windows Media Player", "wmplayer.exe",
            [
                @"{ProgramFilesX86}\Windows Media Player\wmplayer.exe",
                @"{ProgramFiles}\Windows Media Player\wmplayer.exe",
                @"{LocalAppData}\Microsoft\WindowsApps\Microsoft.Media.Player.exe"
            ],
            null, null,
            "https://www.microsoft.com/windows/windows-media-player",
            InstallNote:
                "Windows Media Player comes with Windows. If it " +
                "is missing, add it in Windows Settings, Apps, " +
                "Optional features.")
,
        new(
            ChoiceAppCategory.Editor, "notetastic",
            "Notetastic", "Notetastic.exe",
            [
                @"{LocalAppData}\Programs\Network Launcher Small Apps\Notetastic\Notetastic.exe"
            ],
            null, null,
            "https://github.com/BeyondSight22/network-launcher/releases",
            InstallNote:
                "Notetastic is Kenneth's own plain text files " +
                "editor. Press Enter on App installer " +
                "to set it up.",
            Recommendation: "recommended, free, built in",
            SmallAppName: "Notetastic"),
        new(
            ChoiceAppCategory.Editor, "notepad",
            "Notepad", "notepad.exe",
            [
                @"{LocalAppData}\Microsoft\WindowsApps\notepad.exe",
                @"{Windows}\System32\notepad.exe",
                @"{Windows}\notepad.exe"
            ],
            null, null,
            "https://www.microsoft.com/windows",
            InstallNote:
                "Notepad is the editor already installed on " +
                "this computer. Network Launcher never " +
                "downloads or substitutes another editor.")

    ];
}
