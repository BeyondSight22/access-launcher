using System.Collections.Generic;
using System.Linq;

namespace AccessLauncher;

// Builds Kenneth's Network Launcher home screen (2026-12-27
// rearrangement). Normal note taker apps sit on the main Home
// screen: Notepad, File Manager, Browser, Mail, Voice Recorder
// (Kenneth's 50/50 call: main Home), and Word Processor.
// Useful apps have their own submenu: Calendar, Calculator,
// and Contacts, each its own small Windows app. Apps that are
// not part of the main launcher sit under Additional apps and
// shall not be applets: Media Player is its own small app
// there (the in-launcher Media applet code stays only until
// Kenneth proves the standalone, then it is removed), and
// Date and Time and System Monitor remain only until their
// own-app slices. App Launcher and MIDI Player are removed.
// Podcasts, Internet Radio, and Braille TV join Additional
// apps only once beta comes out, so they are not listed yet.
internal static class HomeScreenEntryBuilder
{
    public static IReadOnlyList<HomeScreenEntry> Build(AppletRegistry appletRegistry)
    {
        var useful = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ForSmallApp("Calendar"),
            HomeScreenEntry.ForSmallApp("Calculator"),
            HomeScreenEntry.ForSmallApp("Contacts")
        };

        var additional = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ForSmallApp("Media Player")
        };
        additional.AddRange(new[]
            {
                (AppletId.DateTime, "Date and Time"),
                (AppletId.SystemMonitor, "System Monitor")
            }
            .Where(item => appletRegistry.TryGetDescriptor(item.Item1, out _))
            .Select(item => AppletOrPlaceholder(
                appletRegistry, item.Item1, item.Item2)));

        var entries = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ExternalApp("Notepad"),
            HomeScreenEntry.ForSmallApp("File Manager"),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Browser),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Mail),
            HomeScreenEntry.ForSmallApp("Voice Recorder"),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.WordProcessor),
            HomeScreenEntry.Submenu("Useful apps", useful),
            HomeScreenEntry.Submenu("Additional apps", additional),
        };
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
