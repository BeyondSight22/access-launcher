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
// there, and
// Date and Time is a shortcut entry that announces the
// date and time (Kenneth, 2026-12-28), not an applet.
// How's My Computer (formerly System Monitor) is its own small app. App Launcher and MIDI Player are removed.
// Podcasts, Internet Radio, and Braille TV join Additional
// apps only once beta comes out, so they are not listed yet.
internal static class HomeScreenEntryBuilder
{
    public static IReadOnlyList<HomeScreenEntry> Build(
        AppletRegistry appletRegistry,
        Func<ChoiceAppCategory, string?>? chosenChoiceLabel = null,
        Func<ChoiceAppCategory, bool>? chosenChoiceIsBuiltIn = null)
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
                "Record important notes and memos by voice, and play them back later.",
                () => chosenChoiceIsBuiltIn?.Invoke(ChoiceAppCategory.Recorder) ?? false),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Editor,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Editor),
                "Write and keep plain text files, quick and simple.",
                () => chosenChoiceIsBuiltIn?.Invoke(ChoiceAppCategory.Editor) ?? false),
            HomeScreenEntry.ForSmallApp("The Travel Desk",
                "Plan a trip, an Uber ride or a vacation, and carry the exact words to your phone."),
            HomeScreenEntry.ForSmallApp("My Shopping List",
                "Keep what you need to buy, check items off, and carry the list to your phone."),
            HomeScreenEntry.ForSmallApp("The Bill Keeper",
                "Keep track of your bills, amounts, and due dates, and mark them paid."),
            HomeScreenEntry.ForSmallApp("My Passwords Notebook",
                "Keep your passwords in one notebook, locked with your own master password."),
            HomeScreenEntry.ForSmallApp("Weather by Ear",
                "Hear the weather in plain words: right now, today, and the week ahead.")
        };

        // Games (Kenneth, 2026-12-29): Bop It Audio Game first,
        // then Audio Simon, each its own small app in the
        // Games category.
        var games = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ForSmallApp("Bop It Audio Game",
                "Play Bop It by ear: Space bop, T twist, P pull, and in Extreme, S spin and F flick. The bop it game for this launcher is not a game by Hasbro, and Bop it is copyrighted by Hasbro. This version is only a fan made version, and is audio only, but not physical in any way."),
            HomeScreenEntry.ForSmallApp("Audio Simon",
                "Play Audio Simon by ear: listen to the tones, then play them back on keys 1 to 4.")
        };

        // System Utilities (Dominic Wysokinski's idea,
        // 2026-12-29; System Utils for short): a section
        // for looking after Windows itself. First item is
        // his system scan. It sits on Home after Additional
        // apps: it is neither a Useful app that gets a job
        // done nor entertainment, it looks after the
        // computer the launcher runs on.
        var systemUtilities = new List<HomeScreenEntry>
        {
            HomeScreenEntry.SystemScanEntry(
                "Check Windows system files with SFC and repair " +
                "problems it finds. Idea by Dominic Wysokinski. " +
                "Windows will ask permission, then a progress " +
                "window opens, and it can take a long while.")
        };

        var additional = new List<HomeScreenEntry>
        {
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Player,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Player),
                chosenIsBuiltIn: () => chosenChoiceIsBuiltIn?.Invoke(ChoiceAppCategory.Player) ?? false),
            HomeScreenEntry.DateAndTimeShortcut(),
            // Its own small app (2026-12-28).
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
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Browser),
                chosenIsBuiltIn: () => chosenChoiceIsBuiltIn?.Invoke(ChoiceAppCategory.Browser) ?? false),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.Mail,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.Mail),
                chosenIsBuiltIn: () => chosenChoiceIsBuiltIn?.Invoke(ChoiceAppCategory.Mail) ?? false),
            HomeScreenEntry.ChoiceApp(ChoiceAppCategory.WordProcessor,
                () => chosenChoiceLabel?.Invoke(ChoiceAppCategory.WordProcessor),
                chosenIsBuiltIn: () => chosenChoiceIsBuiltIn?.Invoke(ChoiceAppCategory.WordProcessor) ?? false),
            HomeScreenEntry.Submenu("Useful apps", useful),
            HomeScreenEntry.Submenu("Games", games),
            HomeScreenEntry.Submenu("Additional apps", additional),
            HomeScreenEntry.Submenu("System Utilities", systemUtilities),
        };
        entries.Add(HomeScreenEntry.ForSmallApp("App installer"));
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
