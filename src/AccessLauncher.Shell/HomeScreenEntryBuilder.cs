using System.Collections.Generic;
using System.Linq;

namespace AccessLauncher;

// Builds Kenneth's Network Launcher home screen, in his exact
// order. Calculator, Voice Recorder, and Calendar open their
// small Windows apps. Notepad is only the Windows Notepad
// already installed on the computer. Browser,
// Mail, and Word Processor open Kenneth's chosen real apps
// and ask on first use. Apps that are not part of the main
// launcher sit under Additional apps; Podcasts, Internet
// Radio, and Braille TV join that submenu only once beta
// comes out, so they are not listed yet.
internal static class HomeScreenEntryBuilder
{
    public static IReadOnlyList<HomeScreenEntry> Build(AppletRegistry appletRegistry)
    {
        var additional = new[]
            {
                (AppletId.Contacts, "Contacts"),
                (AppletId.DateTime, "Date and Time"),
                (AppletId.AppLauncher, "App Launcher"),
                (AppletId.MidiPlayer, "MIDI Player"),
                (AppletId.SystemMonitor, "System Monitor")
            }
            .Where(item => appletRegistry.TryGetDescriptor(item.Item1, out _))
            .Select(item => AppletOrPlaceholder(
                appletRegistry, item.Item1, item.Item2))
            .ToArray();

        var entries = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ExternalApp("Notepad"),
            AppletOrPlaceholder(appletRegistry, AppletId.Files, "File Manager"),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Browser),
            HomeScreenEntry.ForSmallApp("Calendar"),
            HomeScreenEntry.ForSmallApp("Calculator"),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Mail),
            HomeScreenEntry.ForSmallApp("Voice Recorder"),
            AppletOrPlaceholder(appletRegistry, AppletId.MediaPlayer, "Media Player"),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.WordProcessor),
        };
        if (additional.Length > 0)
        {
            entries.Add(HomeScreenEntry.Submenu("Additional apps", additional));
        }
        entries.Add(HomeScreenEntry.DownloadSmallApps());
        entries.Add(AppletOrPlaceholder(appletRegistry, AppletId.Settings, "Settings"));
        entries.Add(HomeScreenEntry.Exit("Power and Exit"));
        return entries;
    }

    private static HomeScreenEntry AppletOrPlaceholder(
        AppletRegistry appletRegistry,
        AppletId appletId,
        string label)
    {
        return appletRegistry.TryGetDescriptor(appletId, out var descriptor)
            ? HomeScreenEntry.ForApplet(descriptor, label)
            : HomeScreenEntry.Placeholder(label);
    }
}
