using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

public sealed class HomeScreenEntryBuilderTests
{
    [Fact]
    public void Build_ReturnsKennethsRearrangedHomeScreenInOrder()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.MediaPlayer, "Media Player")),
            new TestApplet(new AppletDescriptor(AppletId.Settings, "Settings")),
            new TestApplet(new AppletDescriptor(AppletId.Files, "File Manager")),
            new TestApplet(new AppletDescriptor(AppletId.SystemMonitor, "System Monitor")),
            new TestApplet(new AppletDescriptor(AppletId.DateTime, "Date and Time")),
        });

        var entries = HomeScreenEntryBuilder.Build(registry);

        Assert.Equal(
            new[]
            {
                "Notepad",
                "File Manager",
                "Browser",
                "Mail",
                "Voice Recorder",
                "Word Processor",
                "Useful apps",
                "Additional apps",
                "Download small apps",
                "Settings",
                "Power and Exit"
            },
            entries.Select(entry => entry.Label).ToArray());
        Assert.Equal(11, entries.Count);

        Assert.Equal(HomeScreenEntryId.ExternalApp, entries[0].Id);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[1].Id);
        Assert.Equal("File Manager", entries[1].SmallAppName);
        Assert.Equal(ChoiceAppCategory.Browser, entries[2].ChoiceCategory);
        Assert.Equal(ChoiceAppCategory.Mail, entries[3].ChoiceCategory);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[4].Id);
        Assert.Equal("Voice Recorder", entries[4].SmallAppName);
        Assert.Equal(ChoiceAppCategory.WordProcessor, entries[5].ChoiceCategory);
        Assert.Equal(HomeScreenEntryId.DownloadSmallApps, entries[8].Id);
        Assert.Equal(AppletId.Settings, entries[9].AppletId);
        Assert.Equal(HomeScreenEntryId.Exit, entries[10].Id);
        Assert.DoesNotContain(entries, entry => entry.AppletId == AppletId.MediaPlayer);

        var useful = entries[6];
        Assert.Equal(HomeScreenEntryId.Submenu, useful.Id);
        Assert.Equal(
            new[] { "Calendar", "Calculator", "Contacts" },
            useful.Children.Select(entry => entry.Label).ToArray());
        Assert.All(useful.Children, entry =>
        {
            Assert.Equal(HomeScreenEntryId.SmallApp, entry.Id);
            Assert.Equal(entry.Label, entry.SmallAppName);
            Assert.Null(entry.AppletId);
        });

        var additional = entries[7];
        Assert.Equal(HomeScreenEntryId.Submenu, additional.Id);
        Assert.Equal(
            new[] { "Media Player", "Date and Time", "System Monitor" },
            additional.Children.Select(entry => entry.Label).ToArray());
        Assert.Equal(HomeScreenEntryId.SmallApp, additional.Children[0].Id);
        Assert.Equal("Media Player", additional.Children[0].SmallAppName);
        Assert.Null(additional.Children[0].AppletId);
        Assert.DoesNotContain(
            additional.Children.Concat(useful.Children).Concat(entries),
            entry => entry.Label is "App Launcher" or "MIDI Player" or "Podcasts" or "Internet Radio" or "Braille TV" or "Editor" or "Files" or "Tools" or "Braille Practice Mode");
    }

    [Fact]
    public void Build_WithoutAdditionalApplets_AdditionalAppsHasMediaPlayerSmallAppOnly()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.Files, "File Manager")),
            new TestApplet(new AppletDescriptor(AppletId.MediaPlayer, "Media Player")),
            new TestApplet(new AppletDescriptor(AppletId.Settings, "Settings"))
        });

        var entries = HomeScreenEntryBuilder.Build(registry);

        Assert.Equal(11, entries.Count);
        var additional = entries.Single(entry => entry.Label == "Additional apps");
        Assert.Equal(
            new[] { "Media Player" },
            additional.Children.Select(entry => entry.Label).ToArray());
        Assert.Equal(HomeScreenEntryId.SmallApp, additional.Children[0].Id);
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
