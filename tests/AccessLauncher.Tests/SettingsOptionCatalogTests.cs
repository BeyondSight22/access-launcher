using System;
using System.Linq;
using System.Threading;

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
    public void OpenBrailleSettings_NvdaWithAddon_SendsAddonKey()
    {
        // Kenneth, 2026-12-28: What about Braille? should
        // call the Braille Settings add-on (NVDA+Alt+Shift+B)
        // to open NVDA Braille settings directly.
        var sent = false;
        ScreenReaderSettings.NvdaRunningForTests = () => true;
        ScreenReaderSettings.BrailleSettingsAddonInstalledForTests = () => true;
        ScreenReaderSettings.SendBrailleSettingsKeysForTests = () =>
        {
            sent = true;
            return true;
        };
        try
        {
            var result = ScreenReaderSettings.OpenSettings("NVDA", braille: true);

            Assert.True(sent);
            // Null: the NVDA dialog opened and speaks itself;
            // no message box on top of it.
            Assert.Null(result);
        }
        finally
        {
            ScreenReaderSettings.NvdaRunningForTests = null;
            ScreenReaderSettings.BrailleSettingsAddonInstalledForTests = null;
            ScreenReaderSettings.SendBrailleSettingsKeysForTests = null;
        }
    }

    [Fact]
    public void OpenBrailleSettings_NvdaWithoutAddon_SaysSoPlainly()
    {
        ScreenReaderSettings.NvdaRunningForTests = () => true;
        ScreenReaderSettings.BrailleSettingsAddonInstalledForTests = () => false;
        ScreenReaderSettings.SendBrailleSettingsKeysForTests = () =>
            throw new InvalidOperationException("Must not send without the add-on.");
        try
        {
            var result = ScreenReaderSettings.OpenSettings("NVDA", braille: true);

            Assert.Contains("Braille Settings add-on is not installed", result);
            Assert.Contains("NVDA plus N", result);
        }
        finally
        {
            ScreenReaderSettings.NvdaRunningForTests = null;
            ScreenReaderSettings.BrailleSettingsAddonInstalledForTests = null;
            ScreenReaderSettings.SendBrailleSettingsKeysForTests = null;
        }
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

    [Fact]
    public void HowDoIGetOnline_DoesNotWaitForWifiAndBluetoothChecks()
    {
        // Kenneth, 2026-12-28: lag arrowing from Braille to
        // online. Entering the section must return at once
        // with Checking... rows while the netsh/PowerShell
        // checks run in the background, then fill in.
        SettingsOptionCatalog.ResetOnlineSnapshotForTests();
        using var releaseLoader = new ManualResetEventSlim(false);
        using var loaded = new ManualResetEventSlim(false);
        SettingsOptionCatalog.OnlineSnapshotLoaderForTests = () =>
        {
            releaseLoader.Wait(TimeSpan.FromSeconds(10));
            return new SettingsOptionCatalog.OnlineSnapshot(
                "Connected to Home", Array.Empty<SystemSettings.WifiNetwork>(),
                new[] { "Headphones" }, "Off");
        };
        try
        {
            var options = SettingsOptionCatalog
                .GetOptionsForCategory(
                    4, new AppSettings(), () => { },
                    onlineOptionsLoaded: () => loaded.Set())
                .ToArray();

            Assert.Equal("Wi-Fi status", options[0].Label);
            Assert.Equal("Checking...", options[0].GetValue());
            Assert.Contains(options, option =>
                option.Label == "Bluetooth devices" &&
                option.GetValue() == "Checking...");

            releaseLoader.Set();
            Assert.True(loaded.Wait(TimeSpan.FromSeconds(10)));

            var filled = SettingsOptionCatalog
                .GetOptionsForCategory(4, new AppSettings(), () => { })
                .ToArray();
            Assert.Equal("Connected to Home", filled[0].GetValue());
            Assert.Contains(filled, option =>
                option.Label == "Headphones");
        }
        finally
        {
            releaseLoader.Set();
            SettingsOptionCatalog.ResetOnlineSnapshotForTests();
        }
    }
}
