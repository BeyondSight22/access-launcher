using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

public sealed class HomeScreenEntryBuilderTests
{
    [Fact]
    public void Build_ReturnsKennethsRearrangedHomeScreenInOrder()
    {
        // The Control Room is the only in-launcher screen;
        // every other entry is a small app or a choice
        // (Kenneth, 2026-12-28: all applets removed).
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.Settings, "The Control Room")),
        });

        var entries = HomeScreenEntryBuilder.Build(registry);

        Assert.Equal(
            new[]
            {
                "My Filing Cabinet",
                "Browser",
                "Mail",
                "Word Processor",
                "Useful apps",
                "Games",
                "Additional apps",
                "System Utilities",
                "App installer",
                "The Control Room",
                "Power and Exit"
            },
            entries.Select(entry => entry.Label).ToArray());
        Assert.Equal(11, entries.Count);

        // Notetastic/editor lives only under Useful apps
        // (Kenneth: it was in two places, Useful apps stays).
        Assert.DoesNotContain(entries,
            entry => entry.ChoiceCategory == ChoiceAppCategory.Editor);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[0].Id);
        Assert.Equal("My Filing Cabinet", entries[0].SmallAppName);
        Assert.Equal(ChoiceAppCategory.Browser, entries[1].ChoiceCategory);
        Assert.Equal(ChoiceAppCategory.Mail, entries[2].ChoiceCategory);
        Assert.Equal(ChoiceAppCategory.WordProcessor, entries[3].ChoiceCategory);
        Assert.Equal(HomeScreenEntryId.SmallApp, entries[8].Id);
        Assert.Equal("App installer", entries[8].SmallAppName);
        Assert.Equal(AppletId.Settings, entries[9].AppletId);
        Assert.Equal(HomeScreenEntryId.Exit, entries[10].Id);
        Assert.All(entries.Where((_, i) => i != 9), entry => Assert.Null(entry.AppletId));
        // System Utilities (Dominic Wysokinski's idea): first
        // item System scan, credited in its description.
        var systemUtilities = entries[7];
        Assert.Equal(HomeScreenEntryId.Submenu, systemUtilities.Id);
        Assert.Equal(new[] { "System scan" },
            systemUtilities.Children.Select(entry => entry.Label).ToArray());
        Assert.Equal(HomeScreenEntryId.SystemScan, systemUtilities.Children[0].Id);
        Assert.Contains("Dominic Wysokinski", systemUtilities.Children[0].Description);
        var games = entries[5];
        Assert.Equal(HomeScreenEntryId.Submenu, games.Id);
        Assert.Equal(new[] { "Bop It Audio Game", "Audio Simon" },
            games.Children.Select(entry => entry.Label).ToArray());

        var useful = entries[4];
        Assert.Equal(HomeScreenEntryId.Submenu, useful.Id);
        Assert.Equal(
            new[] { "When Is It", "The Calculation Machine", "My People", "My Memos", "Editor", "The Travel Desk", "My Shopping List", "The Bill Keeper", "My Passwords Notebook", "Weather by Ear" },
            useful.Children.Select(entry => entry.Label).ToArray());
        Assert.All(useful.Children.Where((_, i) => i < 3 || i >= 5), entry =>
        {
            Assert.Equal(HomeScreenEntryId.SmallApp, entry.Id);
            Assert.Equal(entry.Label, entry.SmallAppName);
        });
        Assert.All(useful.Children, entry =>
        {
            Assert.Null(entry.AppletId);
            Assert.False(string.IsNullOrWhiteSpace(entry.Description));
            Assert.Equal($"{entry.Label}. {entry.Description}", entry.ToString());
        });
        Assert.Equal(HomeScreenEntryId.ChoiceApp, useful.Children[4].Id);
        Assert.Equal(ChoiceAppCategory.Editor, useful.Children[4].ChoiceCategory);
        Assert.Equal(HomeScreenEntryId.ChoiceApp, useful.Children[3].Id);
        Assert.Equal(ChoiceAppCategory.Recorder, useful.Children[3].ChoiceCategory);
        Assert.Contains("important notes", useful.Children[3].Description);

        var additional = entries[6];
        Assert.Equal(HomeScreenEntryId.Submenu, additional.Id);
        Assert.Equal(
            new[] { "My Player", "Date and Time", "How's My Computer" },
            additional.Children.Select(entry => entry.Label).ToArray());
        Assert.Equal(HomeScreenEntryId.ChoiceApp, additional.Children[0].Id);
        Assert.Equal(ChoiceAppCategory.Player, additional.Children[0].ChoiceCategory);
        Assert.Null(additional.Children[0].AppletId);
        // Date and Time is an announce shortcut, not an applet.
        Assert.Equal(HomeScreenEntryId.AnnounceDateTime, additional.Children[1].Id);
        Assert.Null(additional.Children[1].AppletId);
        Assert.Equal(HomeScreenEntryId.SmallApp, additional.Children[2].Id);
        Assert.Equal("How's My Computer", additional.Children[2].SmallAppName);
        Assert.Null(additional.Children[2].AppletId);
        Assert.DoesNotContain(
            additional.Children.Concat(useful.Children).Concat(entries),
            entry => entry.Label is "App Launcher" or "MIDI Player" or "Podcasts" or "Internet Radio" or "Braille TV" or "Files" or "Tools" or "Braille Practice Mode");
    }

    [Fact]
    public void Build_AdditionalAppsHasSmallAppsAndDateTimeShortcut()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.Settings, "The Control Room"))
        });

        var entries = HomeScreenEntryBuilder.Build(registry);

        Assert.Equal(11, entries.Count);
        var additional = entries.Single(entry => entry.Label == "Additional apps");
        Assert.Equal(
            new[] { "My Player", "Date and Time", "How's My Computer" },
            additional.Children.Select(entry => entry.Label).ToArray());
        Assert.Equal(HomeScreenEntryId.ChoiceApp, additional.Children[0].Id);
        Assert.Equal(HomeScreenEntryId.AnnounceDateTime, additional.Children[1].Id);
        Assert.Equal(HomeScreenEntryId.SmallApp, additional.Children[2].Id);
    }

    [Fact]
    public void Build_ChoiceEntriesRenameToChosenApp_GenericBeforeChoice()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.Settings, "The Control Room")),
        });
        string? browser = null;
        var entries = HomeScreenEntryBuilder.Build(
            registry,
            category => category switch
            {
                ChoiceAppCategory.Browser => browser,
                ChoiceAppCategory.Mail => "QuickMail",
                ChoiceAppCategory.WordProcessor => "The Writing Desk",
                _ => null
            });

        // Before a choice the generic name stands; chosen
        // entries carry the chosen app's name.
        Assert.Equal("Browser", entries[1].Label);
        Assert.Equal("QuickMail", entries[2].Label);
        Assert.Equal("The Writing Desk", entries[3].Label);
        Assert.Equal(ChoiceAppCategory.Mail, entries[2].ChoiceCategory);

        // Choosing later renames the same entry live.
        browser = "Google Chrome";
        Assert.Equal("Google Chrome", entries[1].Label);
        Assert.Equal("Google Chrome", entries[1].ToString());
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
