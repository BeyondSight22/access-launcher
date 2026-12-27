using System.Collections.Generic;

namespace AccessLauncher;

// Builds Kenneth's Network Launcher home screen, in his exact order.
// Applets that exist open normally; menu items not built yet are
// placeholders that announce they are not available yet. Extra applets
// (Contacts, MIDI Player, System Monitor, Date & Time, App Launcher)
// are intentionally left off this menu for now; their code stays put.
internal static class HomeScreenEntryBuilder
{
    public static IReadOnlyList<HomeScreenEntry> Build(AppletRegistry appletRegistry)
    {
        var entries = new List<HomeScreenEntry>
        {
            AppletOrPlaceholder(appletRegistry, AppletId.Notes, "Editor"),
            AppletOrPlaceholder(appletRegistry, AppletId.Files, "Files"),
            AppletOrPlaceholder(appletRegistry, AppletId.Browser, "Browser"),
            HomeScreenEntry.ForSmallApp("Calendar"),
            HomeScreenEntry.ForSmallApp("Calculator"),
            AppletOrPlaceholder(appletRegistry, AppletId.Mail, "Mail"),
            HomeScreenEntry.ForSmallApp("Voice Recorder"),
            AppletOrPlaceholder(appletRegistry, AppletId.MediaPlayer, "Media Player"),
            AppletOrPlaceholder(appletRegistry, AppletId.Tools, "Tools"),
            HomeScreenEntry.DownloadSmallApps(),
            AppletOrPlaceholder(appletRegistry, AppletId.Settings, "Settings"),
            HomeScreenEntry.Exit("Power and Exit")
        };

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
