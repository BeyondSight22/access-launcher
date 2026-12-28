using System;
using System.Collections.Generic;
using System.Linq;

namespace AccessLauncher;

// Builds Kenneth's Network Launcher home screen (2026-12-27
// rearrangement). Normal note taker apps sit on the main Home
// screen: Notepad, My Filing Cabinet, Browser, Mail, and Word
// Processor. Kenneth's rule: if an app is useful and lets
// people do things like taking important notes, it goes
// under Useful apps, with a spoken description of what it
// is really for. Useful apps: Calendar, Calculator,
// Contacts, and My Memos, each its own small app. Apps that are
// not part of the main launcher sit under Additional apps and
// shall not be applets: My Player is its own small app
// there (the in-launcher Media applet code stays only until
// Kenneth proves the standalone, then it is removed), and
// Date and Time is a shortcut entry that announces the
// date and time (Kenneth, 2026-12-28), not an applet.
// How's My Computer (formerly System Monitor) is its own small app. App Launcher and MIDI Player are removed.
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
            HomeScreenEntry.ForSmallApp("When Is It",
                "Keep track of your days, events, and appointments so you do not miss what matters."),
            HomeScreenEntry.ForSmallApp("The Calculation Machine",
                "Work out numbers, money, and everyday math."),
            HomeScreenEntry.ForSmallApp("My People",
                "Keep people's names, phone numbers, and email addresses in one place."),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Recorder,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Recorder),
                "Record important notes and memos by voice, and play them back later."),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Editor,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Editor),
                "Write and keep plain text files, quick and simple."),
            HomeScreenEntry.ForSmallApp("The Travel Desk",
                "Plan a trip, an Uber ride or a vacation, and carry the exact words to your phone.")
        };

        var additional = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Player,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Player)),
            HomeScreenEntry.DateAndTimeShortcut(),
            // Its own small app (2026-12-28); the applet code
            // stays only until Kenneth proves the standalone.
            HomeScreenEntry.ForSmallApp("How's My Computer")
        };

        var entries = new List<HomeScreenEntry>
        {
            // Notetastic/editor choice lives only under Useful
            // apps (Kenneth, 2026-12-28: it was in two places,
            // Useful apps stays). Control comma (or O in
            // Classic) on that entry switches editors, and
            // Default apps in The Control Room does too.
            HomeScreenEntry.ForSmallApp("My Filing Cabinet"),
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
        entries.Add(AppletOrPlaceholder(appletRegistry, AppletId.Settings, "The Control Room"));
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
