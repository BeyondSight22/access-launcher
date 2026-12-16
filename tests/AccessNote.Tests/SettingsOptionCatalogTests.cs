using System.Linq;

namespace AccessNote.Tests;

public sealed class SettingsOptionCatalogTests
{
    [Fact]
    public void Categories_AreKennethsListInOrder()
    {
        Assert.Equal(
            new[]
            {
                "Speech Settings",
                "Braille (unavailable)",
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
    public void BrailleCategory_OptionsAreUnavailable()
    {
        var options = SettingsOptionCatalog
            .GetOptionsForCategory(1, new AppSettings(), () => { })
            .ToArray();

        Assert.Equal(
            new[] { "Braille typing", "Dot firmness", "Keyboard echo" },
            options.Select(option => option.Label).ToArray());
        Assert.All(options, option => Assert.Equal("Unavailable", option.GetValue()));
    }

    [Fact]
    public void AboutDevice_ShowsVersion()
    {
        var options = SettingsOptionCatalog
            .GetOptionsForCategory(7, new AppSettings(), () => { })
            .ToArray();

        Assert.Equal("Access Launcher version", options[0].Label);
        Assert.False(string.IsNullOrWhiteSpace(options[0].GetValue()));
    }
}
