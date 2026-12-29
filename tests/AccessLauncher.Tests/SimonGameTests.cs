namespace AccessLauncher.Tests;

// Simon Game (Kenneth, 2026-12-29): audio Simon as its own
// small app, second in the Games category.
public sealed class SimonGameTests
{
    [Fact]
    public void Catalog_SimonGameIsInGames()
    {
        var app = SmallAppCatalog.Find("Simon Game")!;
        Assert.Equal("SimonGame.exe", app.ExeName);
        Assert.Equal("0.20.46", app.AppVersion);
        Assert.Equal(SmallAppCategories.Games, app.Category);
        Assert.Equal("Simon-Game-v0.20.46-win-x64.zip",
            app.AssetName());
    }

    [Fact]
    public void Filter_SearchFindsSimonInGames()
    {
        var search = SmallAppFilter.Apply(
            SmallAppCatalog.All, "Games", "simon");
        Assert.Equal(new[] { "Simon Game" },
            search.Select(a => a.Name).ToArray());
    }

    [Fact]
    public void Logic_FourPadsDistinctTones()
    {
        Assert.Equal(4, SimonGameLogic.Pads.Count);
        Assert.Equal(new[] { "1", "2", "3", "4" },
            SimonGameLogic.Pads.Select(p => p.Key).ToArray());
        Assert.Equal(4,
            SimonGameLogic.Pads.Select(p => p.Frequency)
                .Distinct().Count());
        Assert.True(SimonGameLogic.ToneMilliseconds(true) <
                    SimonGameLogic.ToneMilliseconds(false));
    }

    [Fact]
    public void AudioIcon_Simon()
    {
        Assert.Equal(AudioIconKind.Simon,
            AudioIconPolicy.Resolve("Simon Game", null, false));
    }
}
