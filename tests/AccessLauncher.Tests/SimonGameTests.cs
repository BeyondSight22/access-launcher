namespace AccessLauncher.Tests;

// Audio Simon (Kenneth, 2026-12-29): audio Simon as its own
// small app, second in the Games category.
public sealed class SimonGameTests
{
    [Fact]
    public void Catalog_SimonGameIsInGames()
    {
        var app = SmallAppCatalog.Find("Audio Simon")!;
        Assert.Equal("AudioSimon.exe", app.ExeName);
        Assert.Equal("0.20.48", app.AppVersion);
        Assert.Equal(SmallAppCategories.Games, app.Category);
        Assert.Equal("Audio-Simon-v0.20.48-win-x64.zip",
            app.AssetName());
    }

    [Fact]
    public void Filter_SearchFindsSimonInGames()
    {
        var search = SmallAppFilter.Apply(
            SmallAppCatalog.All, "Games", "simon");
        Assert.Equal(new[] { "Audio Simon" },
            search.Select(a => a.Name).ToArray());

        // Renamed 2026-12-29: the old name still finds it.
        var oldSearch = SmallAppFilter.Apply(
            SmallAppCatalog.All, "Games", "Simon Game");
        Assert.Equal(new[] { "Audio Simon" },
            oldSearch.Select(a => a.Name).ToArray());
        Assert.Equal("Audio Simon",
            SmallAppCatalog.Find("Simon Game")!.Name);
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
    public void Logic_SpeedsUpAfterSeveralSequences()
    {
        // Like a normal Simon: starting pace for the first
        // sequences, then quicker stages at 5, 9, 13, 17,
        // on both Speed settings.
        foreach (var fast in new[] { false, true })
        {
            Assert.Equal(
                SimonGameLogic.ToneMilliseconds(fast, 1),
                SimonGameLogic.ToneMilliseconds(fast, 4));
            Assert.True(SimonGameLogic.ToneMilliseconds(fast, 5) <
                        SimonGameLogic.ToneMilliseconds(fast, 4));
            Assert.True(SimonGameLogic.ToneMilliseconds(fast, 9) <
                        SimonGameLogic.ToneMilliseconds(fast, 5));
            Assert.True(SimonGameLogic.ToneMilliseconds(fast, 13) <
                        SimonGameLogic.ToneMilliseconds(fast, 9));
            Assert.True(SimonGameLogic.ToneMilliseconds(fast, 17) <
                        SimonGameLogic.ToneMilliseconds(fast, 13));
            Assert.Equal(
                SimonGameLogic.ToneMilliseconds(fast, 17),
                SimonGameLogic.ToneMilliseconds(fast, 30));
            Assert.True(SimonGameLogic.GapMilliseconds(fast, 17) <
                        SimonGameLogic.GapMilliseconds(fast, 1));
            // Fast stays quicker than Normal at every stage.
            Assert.True(SimonGameLogic.ToneMilliseconds(true, 17) <
                        SimonGameLogic.ToneMilliseconds(false, 17));
        }
        Assert.True(SimonGameLogic.IsSpeedUpRound(5));
        Assert.True(SimonGameLogic.IsSpeedUpRound(9));
        Assert.False(SimonGameLogic.IsSpeedUpRound(6));
        Assert.True(SimonGameLogic.NameMilliseconds(17) <
                    SimonGameLogic.NameMilliseconds(1));
    }

    [Fact]
    public void AudioIcon_Simon()
    {
        Assert.Equal(AudioIconKind.Simon,
            AudioIconPolicy.Resolve("Audio Simon", null, false));
    }
}
