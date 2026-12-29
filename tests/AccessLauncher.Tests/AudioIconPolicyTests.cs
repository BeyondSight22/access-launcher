using System.Windows.Input;
using AccessLauncher;

namespace AccessLauncher.Tests;

public sealed class AudioIconPolicyTests
{
    [Fact]
    public void BuiltInAppsResolveToTheirNamedSounds()
    {
        Assert.Equal(AudioIconKind.FilingCabinet,
            AudioIconPolicy.Resolve("My Filing Cabinet", null, false));
        Assert.Equal(AudioIconKind.WritingDesk,
            AudioIconPolicy.Resolve("The Writing Desk", ChoiceAppCategory.WordProcessor, false));
        Assert.Equal(AudioIconKind.ReadingRoom,
            AudioIconPolicy.Resolve("The Reading Room", ChoiceAppCategory.Browser, false));
        Assert.Equal(AudioIconKind.PasswordsNotebook,
            AudioIconPolicy.Resolve("My Passwords Notebook", null, false));
        Assert.Equal(AudioIconKind.Weather,
            AudioIconPolicy.Resolve("Weather by Ear", null, false));
        Assert.Equal(AudioIconKind.ControlRoom,
            AudioIconPolicy.Resolve("The Control Room", null, false));
    }

    [Fact]
    public void ExternalChoicesResolveToPlainKindSounds()
    {
        Assert.Equal(AudioIconKind.BrowserExternal,
            AudioIconPolicy.Resolve("Google Chrome", ChoiceAppCategory.Browser, true));
        Assert.Equal(AudioIconKind.WordProcessorExternal,
            AudioIconPolicy.Resolve("Microsoft Word", ChoiceAppCategory.WordProcessor, true));
        Assert.Equal(AudioIconKind.EditorExternal,
            AudioIconPolicy.Resolve("Notepad", ChoiceAppCategory.Editor, true));
    }

    [Fact]
    public void ExternalChoicesWaitFiveSeconds()
    {
        Assert.Equal(5000,
            AudioIconPolicy.DelayMilliseconds("Google Chrome", isExternalChoice: true));
    }

    [Fact]
    public void BuiltInDelayEstimatesNameSpeech()
    {
        var shortName = AudioIconPolicy.DelayMilliseconds("My People", false);
        var longName = AudioIconPolicy.DelayMilliseconds("The Calculation Machine", false);
        Assert.True(longName > shortName);
        Assert.InRange(shortName, 600, 2500);
        Assert.InRange(longName, 600, 2500);
    }

    [Fact]
    public void EveryHomeEntryHasASound()
    {
        var registry = new AppletRegistry(new IApplet[]
        {
            new TestApplet(new AppletDescriptor(AppletId.Settings, "The Control Room")),
        });
        var entries = HomeScreenEntryBuilder.Build(
            registry,
            category => ChoiceAppCatalog.HomeLabel(category, new AppSettings()),
            category => ChoiceAppCatalog.ChosenIsBuiltIn(category, new AppSettings()));
        foreach (var entry in entries)
        {
            Assert.NotEqual(AudioIconKind.Generic,
                AudioIconPolicy.Resolve(entry.Label, entry.ChoiceCategory, !entry.IsBuiltIn));
            foreach (var child in entry.Children)
            {
                Assert.NotEqual(AudioIconKind.Generic,
                    AudioIconPolicy.Resolve(child.Label, child.ChoiceCategory, !child.IsBuiltIn));
            }
        }
    }

    private sealed class TestApplet : IApplet
    {
        public TestApplet(AppletDescriptor descriptor) => Descriptor = descriptor;
        public AppletDescriptor Descriptor { get; }
        public void Enter() { }
        public void RestoreFocus() { }
        public bool CanLeave() => true;
        public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers) => false;
    }
}
