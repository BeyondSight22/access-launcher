using System.Collections.Generic;

namespace AccessNote;

// Builds Kenneth's Access Launcher main menu, in his exact order.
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
            AppletOrPlaceholder(appletRegistry, AppletId.Notes, "Access Notes"),
            AppletOrPlaceholder(appletRegistry, AppletId.Files, "Access Files"),
            AppletOrPlaceholder(appletRegistry, AppletId.Browser, "Access Browser"),
            AppletOrPlaceholder(appletRegistry, AppletId.Chat, "Access Chat"),
            AppletOrPlaceholder(appletRegistry, AppletId.Calendar, "Access Calendar"),
            AppletOrPlaceholder(appletRegistry, AppletId.Calculator, "Access Calculator"),
            AppletOrPlaceholder(appletRegistry, AppletId.Mail, "Access Mail"),
            AppletOrPlaceholder(appletRegistry, AppletId.VoiceRecorder, "Access Voice Recorder"),
            AppletOrPlaceholder(appletRegistry, AppletId.MediaPlayer, "Access Media Player"),
            AppletOrPlaceholder(appletRegistry, AppletId.Tools, "Tools"),
            HomeScreenEntry.Locked("Braille Display Mode"),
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
