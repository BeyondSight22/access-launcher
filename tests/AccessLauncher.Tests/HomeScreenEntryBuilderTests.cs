using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

public sealed class HomeScreenEntryBuilderTests
{
    [Fact]
    public void Build_ReturnsKennethsChoiceAppHomeScreenInOrder()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.MediaPlayer, "Media Player")),
            new TestApplet(new AppletDescriptor(AppletId.Settings, "Settings")),
            new TestApplet(new AppletDescriptor(AppletId.Files, "File Manager")),
            new TestApplet(new AppletDescriptor(AppletId.Contacts, "Contacts")),
            new TestApplet(new AppletDescriptor(AppletId.MidiPlayer, "MIDI Player")),
            new TestApplet(new AppletDescriptor(AppletId.SystemMonitor, "System Monitor")),
            new TestApplet(new AppletDescriptor(AppletId.DateTime, "Date and Time")),
            new TestApplet(new AppletDescriptor(AppletId.AppLauncher, "App Launcher"))
        });

        var entries = HomeScreenEntryBuilder.Build(registry);

        Assert.Equal(
            new[]
            {
                "Notepad",
                "File Manager",
                "Browser",
                "Calendar",
                "Calculator",
                "Mail",
                "Voice Recorder",
                "Media Player",
                "Word Processor",
                "Additional apps",
                "Download small apps",
                "Settings",
                "Power and Exit"
            },
            entries.Select(entry => entry.Label).ToArray());
        Assert.Equal(13, entries.Count);

        Assert.Equal(HomeScreenEntryId.ExternalApp, entries[0].Id);
        Assert.Null(entries[0].AppletId);
        Assert.Equal(AppletId.Files, entries[1].AppletId);
        Assert.Equal(HomeScreenEntryId.ChoiceApp, entries[2].Id);
        Assert.Equal(ChoiceAppCategory.Browser, entries[2].ChoiceCategory);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[3].Id);
        Assert.Equal("Calendar", entries[3].SmallAppName);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[4].Id);
        Assert.Equal("Calculator", entries[4].SmallAppName);
        Assert.Equal(HomeScreenEntryId.ChoiceApp, entries[5].Id);
        Assert.Equal(ChoiceAppCategory.Mail, entries[5].ChoiceCategory);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[6].Id);
        Assert.Equal("Voice Recorder", entries[6].SmallAppName);
        Assert.Equal(AppletId.MediaPlayer, entries[7].AppletId);
        Assert.Equal(HomeScreenEntryId.ChoiceApp, entries[8].Id);
        Assert.Equal(ChoiceAppCategory.WordProcessor, entries[8].ChoiceCategory);
        Assert.Equal(HomeScreenEntryId.DownloadSmallApps, entries[10].Id);
        Assert.Equal(AppletId.Settings, entries[11].AppletId);
        Assert.Equal(HomeScreenEntryId.Exit, entries[12].Id);

        var additional = entries[9];
        Assert.Equal(HomeScreenEntryId.Submenu, additional.Id);
        Assert.Equal(
            new[]
            {
                "Contacts",
                "Date and Time",
                "App Launcher",
                "MIDI Player",
                "System Monitor"
            },
            additional.Children.Select(entry => entry.Label).ToArray());
        Assert.DoesNotContain(
            additional.Children,
            entry => entry.Label is "Podcasts" or "Internet Radio" or "Braille TV");
        Assert.DoesNotContain(
            entries,
            entry => entry.Label is "Editor" or "Files" or "Tools" or "Braille Practice Mode");
    }

    [Fact]
    public void Build_WithoutAdditionalApplets_DoesNotAddFakeSubmenu()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.Files, "File Manager")),
            new TestApplet(new AppletDescriptor(AppletId.MediaPlayer, "Media Player")),
            new TestApplet(new AppletDescriptor(AppletId.Settings, "Settings"))
        });

        var entries = HomeScreenEntryBuilder.Build(registry);

        Assert.Equal(12, entries.Count);
        Assert.DoesNotContain(entries, entry => entry.Label == "Additional apps");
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
