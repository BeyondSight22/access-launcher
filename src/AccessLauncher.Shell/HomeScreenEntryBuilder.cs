using System.Collections.Generic;

namespace AccessLauncher;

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
            AppletOrPlaceholder(appletRegistry, AppletId.Notes, "Editor"),
            AppletOrPlaceholder(appletRegistry, AppletId.Files, "Files"),
            AppletOrPlaceholder(appletRegistry, AppletId.Browser, "Browser"),
            AppletOrPlaceholder(appletRegistry, AppletId.Chat, "ACN chat bridge"),
            AppletOrPlaceholder(appletRegistry, AppletId.Calendar, "Calendar"),
            AppletOrPlaceholder(appletRegistry, AppletId.Calculator, "Calculator"),
            AppletOrPlaceholder(appletRegistry, AppletId.Mail, "Mail"),
            AppletOrPlaceholder(appletRegistry, AppletId.VoiceRecorder, "Voice Recorder"),
            AppletOrPlaceholder(appletRegistry, AppletId.MediaPlayer, "Media Player"),
            AppletOrPlaceholder(appletRegistry, AppletId.Tools, "Tools"),
            AppletOrPlaceholder(appletRegistry, AppletId.BrailleDisplayMode, "Braille Practice Mode"),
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
