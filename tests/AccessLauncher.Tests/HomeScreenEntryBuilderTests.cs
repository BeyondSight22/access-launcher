using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

public sealed class HomeScreenEntryBuilderTests
{
    [Fact]
    public void Build_ReturnsKennethsTwelveItemMenuInOrder()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.Notes, "Notes")),
            new TestApplet(new AppletDescriptor(AppletId.Calendar, "Calendar")),
            new TestApplet(new AppletDescriptor(AppletId.Calculator, "Calculator")),
            new TestApplet(new AppletDescriptor(AppletId.MediaPlayer, "Media Player")),
            new TestApplet(new AppletDescriptor(AppletId.Settings, "Settings")),
            new TestApplet(new AppletDescriptor(AppletId.Files, "Files")),
            new TestApplet(new AppletDescriptor(AppletId.Browser, "Browser")),
            new TestApplet(new AppletDescriptor(AppletId.VoiceRecorder, "Voice Recorder")),
            new TestApplet(new AppletDescriptor(AppletId.Chat, "Chat")),
            new TestApplet(new AppletDescriptor(AppletId.Mail, "Mail")),
            // Extras stay off the menu for now.
            new TestApplet(new AppletDescriptor(AppletId.Contacts, "Contacts")),
            new TestApplet(new AppletDescriptor(AppletId.MidiPlayer, "MIDI Player")),
            new TestApplet(new AppletDescriptor(AppletId.SystemMonitor, "System Monitor")),
            new TestApplet(new AppletDescriptor(AppletId.DateTime, "Date & Time")),
            new TestApplet(new AppletDescriptor(AppletId.AppLauncher, "App Launcher"))
        });

        var entries = HomeScreenEntryBuilder.Build(registry);

        Assert.Equal(
            new[]
            {
                "Editor",
                "Files",
                "Browser",
                "Chat",
                "Calendar",
                "Calculator",
                "Mail",
                "Voice Recorder",
                "Media Player",
                "Tools",
                "Braille Practice Mode",
                "Settings",
                "Power and Exit"
            },
            entries.Select(entry => entry.Label).ToArray());

        Assert.Equal(AppletId.Notes, entries[0].AppletId);
        Assert.Equal(AppletId.Files, entries[1].AppletId);
        Assert.Equal(AppletId.Browser, entries[2].AppletId);
        Assert.Equal(AppletId.VoiceRecorder, entries[7].AppletId);
        Assert.Equal(AppletId.Chat, entries[3].AppletId);
        Assert.Equal(AppletId.Mail, entries[6].AppletId);
        Assert.Equal(AppletId.Calendar, entries[4].AppletId);
        Assert.Equal(AppletId.Calculator, entries[5].AppletId);
        Assert.Equal(AppletId.MediaPlayer, entries[8].AppletId);
        Assert.Equal(AppletId.Settings, entries[11].AppletId);
        Assert.Equal(HomeScreenEntryId.Exit, entries[12].Id);

        // Tools and Braille Practice Mode are placeholders here
        // because this test registry does not register them.
        foreach (var index in new[] { 9, 10 })
        {
            Assert.Equal(HomeScreenEntryId.Placeholder, entries[index].Id);
        }
    }

    private sealed class TestApplet : IApplet
    {
        public TestApplet(AppletDescriptor descriptor)
        {
            Descriptor = descriptor;
        }

        public AppletDescriptor Descriptor { get; }

        public void Enter()
        {
        }

        public void RestoreFocus()
        {
        }

        public bool CanLeave()
        {
            return true;
        }

        public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers)
        {
            return false;
        }
    }
}
