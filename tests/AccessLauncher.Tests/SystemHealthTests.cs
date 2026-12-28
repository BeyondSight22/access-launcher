using System;
using Xunit;

namespace AccessLauncher.Tests;

public sealed class SystemHealthTests
{
    private static SystemHealthSnapshot Fine() => new(
        10, 40, 6, 16, 50, "C: has 100 of 200 gigabytes free.",
        90, false, true, TimeSpan.FromHours(3), true, "Through Wi-Fi.");

    [Fact]
    public void Summary_FineComputer()
    {
        Assert.Contains("doing fine", SystemHealth.Summary(Fine()));
    }

    [Fact]
    public void Summary_NamesConcerns()
    {
        var s = Fine() with { BatteryPercent = 10, BatteryCharging = false, NetworkConnected = false };
        var summary = SystemHealth.Summary(s);
        Assert.Contains("needs attention", summary);
        Assert.Contains("battery is low", summary);
        Assert.Contains("no network", summary);
    }

    [Fact]
    public void Sections_SummaryFirstThenDetails()
    {
        var sections = SystemHealth.Sections(Fine());
        Assert.Equal(7, sections.Count);
        Assert.StartsWith("Summary.", sections[0]);
        Assert.StartsWith("Battery.", sections[1]);
        Assert.StartsWith("Network.", sections[6]);
    }

    [Fact]
    public void Catalog_EighthIsHowsMyComputer()
    {
        var app = SmallAppCatalog.All[^1];
        Assert.Equal("How's My Computer", app.Name);
        Assert.Equal("HowsMyComputer.exe", app.ExeName);
        Assert.Equal("How's My Computer", app.ShortcutName);
        Assert.Equal("Hows-My-Computer-v0.20.27-win-x64.zip", app.AssetName());
        Assert.Equal("0.20.27", app.AppVersion);
    }
}
