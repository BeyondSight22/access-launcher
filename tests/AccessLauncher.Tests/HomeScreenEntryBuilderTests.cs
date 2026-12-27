using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

public sealed class HomeScreenEntryBuilderTests
{
    [Fact]
    public void Build_ReturnsKennethsHomeScreenInOrderWithoutChatBridge()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.Notes, "Notes")),
            new TestApplet(new AppletDescriptor(AppletId.MediaPlayer, "Media Player")),
            new TestApplet(new AppletDescriptor(AppletId.Settings, "Settings")),
            new TestApplet(new AppletDescriptor(AppletId.Files, "Files")),
            new TestApplet(new AppletDescriptor(AppletId.Browser, "Browser")),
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
                "Calendar",
                "Calculator",
                "Mail",
                "Voice Recorder",
                "Media Player",
                "Tools",
                "Download small apps",
                "Settings",
                "Power and Exit"
            },
            entries.Select(entry => entry.Label).ToArray());

        Assert.Equal(AppletId.Notes, entries[0].AppletId);
        Assert.Equal(AppletId.Files, entries[1].AppletId);
        Assert.Equal(AppletId.Browser, entries[2].AppletId);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[6].Id);
        Assert.Equal("Voice Recorder", entries[6].SmallAppName);
        Assert.Null(entries[6].AppletId);
        Assert.DoesNotContain(entries, entry => entry.Label.Contains("ACN") || entry.Label.Contains("Chat"));
        Assert.Equal(AppletId.Mail, entries[5].AppletId);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[3].Id);
        Assert.Equal("Calendar", entries[3].SmallAppName);
        Assert.Null(entries[3].AppletId);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[4].Id);
        Assert.Equal("Calculator", entries[4].SmallAppName);
        Assert.Null(entries[4].AppletId);
        Assert.Equal(AppletId.MediaPlayer, entries[7].AppletId);
        Assert.Equal(HomeScreenEntryId.DownloadSmallApps, entries[9].Id);
        Assert.Equal(AppletId.Settings, entries[10].AppletId);
        Assert.Equal(HomeScreenEntryId.Exit, entries[11].Id);

        // Tools is a placeholder here because this test
        // registry does not register it.
        Assert.Equal(HomeScreenEntryId.Placeholder, entries[8].Id);
        Assert.Equal(12, entries.Count);
        Assert.DoesNotContain(entries,
            entry => entry.Label.Contains("Braille Practice"));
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
