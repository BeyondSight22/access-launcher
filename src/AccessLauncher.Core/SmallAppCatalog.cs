using System;
using System.Collections.Generic;
using System.IO;

namespace AccessLauncher;

// The small Windows apps Network Launcher can download and set
// up for Kenneth, one button for all of them. Calculator was
// the first, Voice Recorder second, Calendar third, Contacts
// fourth, File Manager fifth, Word Processor sixth, Media Player seventh; later apps join this list as
// they become small apps.
public sealed record SmallAppDefinition(
    string Name,
    string ExeName,
    string ShortcutName)
{
    // Release asset in Kenneth's GitHub repo, named for the
    // launcher version that offers it, so the button always
    // fetches the small apps that shipped with that release.
    public string AssetName(Version version) =>
        $"{Name.Replace(' ', '-')}-v{version.ToString(3)}-win-x64.zip";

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
    public bool IsCurrentVersion(string localApplicationData, Version version)
    {
        if (!IsInstalled(localApplicationData))
        {
            return false;
        }

        var marker = VersionMarkerPath(localApplicationData);
        return File.Exists(marker) &&
               File.ReadAllText(marker).Trim() == version.ToString(3);
    }
}

public static class SmallAppCatalog
{
    public static SmallAppDefinition? Find(string name)
    {
        foreach (var app in All)
        {
            if (string.Equals(app.Name, name,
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
        "Press Enter on Download small apps first, then try again.";

    public static string OpeningAnnouncement(string name) =>
        $"Opening {name}.";

    public static string CouldNotOpenAnnouncement(
        string name, string detail) =>
        $"{name} could not be opened. {detail} " +
        "Press Enter on Download small apps to set it up again.";

    public static IReadOnlyList<SmallAppDefinition> All { get; } = new[]
    {
        new SmallAppDefinition(
            Name: "Calculator",
            ExeName: "Calculator.exe",
            ShortcutName: "Calculator"),
        new SmallAppDefinition(
            Name: "Voice Recorder",
            ExeName: "VoiceRecorder.exe",
            ShortcutName: "Voice Recorder"),
        new SmallAppDefinition(
            Name: "Calendar",
            ExeName: "Calendar.exe",
            ShortcutName: "Calendar"),
        new SmallAppDefinition(
            Name: "Contacts",
            ExeName: "Contacts.exe",
            ShortcutName: "Contacts"),
        new SmallAppDefinition(
            Name: "File Manager",
            ExeName: "FileManager.exe",
            ShortcutName: "File Manager"),
        new SmallAppDefinition(
            Name: "Word Processor",
            ExeName: "WordProcessor.exe",
            ShortcutName: "Word Processor"),
        new SmallAppDefinition(
            Name: "Media Player",
            ExeName: "MediaPlayer.exe",
            ShortcutName: "Media Player")
    };
}
