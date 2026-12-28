using System.Linq;

namespace AccessLauncher.Tests;

public sealed class SettingsOptionCatalogTests
{
    [Fact]
    public void Categories_AreKennethsQuestionsInOrder()
    {
        Assert.Equal(
            new[]
            {
                "How should it talk?",
                "How should it look and feel?",
                "Which apps should open?",
                "What about Braille?",
                "How do I get online?",
                "Are there updates?",
                "What about Windows itself?",
                "About this computer"
            },
            SettingsOptionCatalog.Categories.ToArray());
    }

    [Fact]
    public void BrailleCategory_OpensScreenReaderSettings()
    {
        var options = SettingsOptionCatalog
            .GetOptionsForCategory(3, new AppSettings(), () => { })
            .ToArray();

        Assert.Equal(
            new[] { "Open Braille settings", "Braille typing", "Dot firmness", "Keyboard echo" },
            options.Select(option => option.Label).ToArray());
        Assert.All(options.Skip(1), option => Assert.Equal("Unavailable", option.GetValue()));
    }

    [Fact]
    public void AboutThisComputer_ShowsVersion()
    {
        var options = SettingsOptionCatalog
            .GetOptionsForCategory(7, new AppSettings(), () => { })
            .ToArray();

        Assert.Equal("Network Launcher version", options[0].Label);
        Assert.False(string.IsNullOrWhiteSpace(options[0].GetValue()));
    }

    [Fact]
    public void WhichAppsShouldOpen_HoldsAllSixDefaultAppChoices()
    {
        var draft = new AppSettings();
        var options = SettingsOptionCatalog
            .GetOptionsForCategory(2, draft, () => { })
            .ToArray();

        Assert.Equal(
            new[]
            {
                "Default apps", "Browser choice", "Mail choice",
                "Word Processor choice", "My Memos choice",
                "My Player choice", "Editor choice"
            },
            options.Select(option => option.Label).ToArray());
        Assert.All(options, option =>
            Assert.False(string.IsNullOrWhiteSpace(option.Hint)));

        // Enter cycles the editor choice and it is spoken
        // back as the new value: Not chosen, then Notetastic,
        // then Notepad.
        var editor = options[^1];
        Assert.Equal("Not chosen", editor.GetValue());
        editor.ChangeBy!(1);
        Assert.Equal("notetastic", draft.EditorChoice);
        editor.ChangeBy!(1);
        Assert.Equal("notepad", draft.EditorChoice);
    }

    [Fact]
    public void HowShouldItTalk_HoldsSpeechAndScreenReader()
    {
        var labels = SettingsOptionCatalog
            .GetOptionsForCategory(0, new AppSettings(), () => { })
            .Select(option => option.Label)
            .ToArray();

        Assert.Contains("Voice guidance", labels);
        Assert.Contains("Announce status messages", labels);
        Assert.Contains("Screen reader", labels);
    }
}
