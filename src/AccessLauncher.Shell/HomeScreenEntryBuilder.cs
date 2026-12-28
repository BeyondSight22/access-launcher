using System;
using System.Collections.Generic;
using System.Linq;

namespace AccessLauncher;

// Builds Kenneth's Network Launcher home screen (2026-12-27
// rearrangement). Normal note taker apps sit on the main Home
// screen: Notepad, File Manager, Browser, Mail, and Word
// Processor. Kenneth's rule: if an app is useful and lets
// people do things like taking important notes, it goes
// under Useful apps, with a spoken description of what it
// is really for. Useful apps: Calendar, Calculator,
// Contacts, and Voice Recorder, each its own small app. Apps that are
// not part of the main launcher sit under Additional apps and
// shall not be applets: Media Player is its own small app
// there (the in-launcher Media applet code stays only until
// Kenneth proves the standalone, then it is removed), and
// Date and Time is a shortcut entry that announces the
// date and time (Kenneth, 2026-12-28), not an applet.
// System Monitor remains only until its own-app slice. App Launcher and MIDI Player are removed.
// Podcasts, Internet Radio, and Braille TV join Additional
// apps only once beta comes out, so they are not listed yet.
internal static class HomeScreenEntryBuilder
{
    public static IReadOnlyList<HomeScreenEntry> Build(
        AppletRegistry appletRegistry,
        Func<ChoiceAppCategory, string?>? chosenChoiceLabel = null)
    {
        var useful = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ForSmallApp("Calendar",
                "Keep track of your days, events, and appointments so you do not miss what matters."),
            HomeScreenEntry.ForSmallApp("Calculator",
                "Work out numbers, money, and everyday math."),
            HomeScreenEntry.ForSmallApp("Contacts",
                "Keep people's names, phone numbers, and email addresses in one place."),
            HomeScreenEntry.ForSmallApp("Voice Recorder",
                "Record important notes and memos by voice, and play them back later.")
        };

        var additional = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ForSmallApp("Media Player"),
            HomeScreenEntry.DateAndTimeShortcut()
        };
        if (appletRegistry.TryGetDescriptor(AppletId.SystemMonitor, out _))
        {
            additional.Add(AppletOrPlaceholder(
                appletRegistry, AppletId.SystemMonitor, "System Monitor"));
        }

        var entries = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ExternalApp("Notepad"),
            HomeScreenEntry.ForSmallApp("File Manager"),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Browser,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Browser)),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Mail,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Mail)),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.WordProcessor,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.WordProcessor)),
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
