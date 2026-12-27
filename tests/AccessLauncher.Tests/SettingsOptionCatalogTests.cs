using System.Linq;

namespace AccessLauncher.Tests;

public sealed class SettingsOptionCatalogTests
{
    [Fact]
    public void Categories_AreKennethsListInOrder()
    {
        Assert.Equal(
            new[]
            {
                "General",
                "Speech Settings",
                "Braille",
                "Wi-Fi",
                "Bluetooth",
                "Airplane Mode",
                "Software Update",
                "Control Panel",
                "About Device"
            },
            SettingsOptionCatalog.Categories.ToArray());
    }

    [Fact]
    public void BrailleCategory_OpensScreenReaderSettings()
    {
        var options = SettingsOptionCatalog
            .GetOptionsForCategory(2, new AppSettings(), () => { })
            .ToArray();

        Assert.Equal(
            new[] { "Open Braille settings", "Braille typing", "Dot firmness", "Keyboard echo" },
            options.Select(option => option.Label).ToArray());
        Assert.All(options.Skip(1), option => Assert.Equal("Unavailable", option.GetValue()));
    }

    [Fact]
    public void AboutDevice_ShowsVersion()
    {
        var options = SettingsOptionCatalog
            .GetOptionsForCategory(8, new AppSettings(), () => { })
            .ToArray();

        Assert.Equal("Access Launcher Network version", options[0].Label);
        Assert.False(string.IsNullOrWhiteSpace(options[0].GetValue()));
    }
}
