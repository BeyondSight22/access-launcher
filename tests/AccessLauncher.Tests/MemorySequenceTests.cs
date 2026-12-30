namespace AccessLauncher.Tests;

// Memory Sequence (Kenneth, 2026-12-29; renamed from
// Audio Simon): its own small app, in the Games category.
public sealed class MemorySequenceTests
{
    [Fact]
    public void Catalog_MemorySequenceIsInGames()
    {
        var app = SmallAppCatalog.Find("Memory Sequence")!;
        Assert.Equal("MemorySequence.exe", app.ExeName);
        Assert.Equal("0.20.54", app.AppVersion);
        Assert.Equal(SmallAppCategories.Games, app.Category);
        Assert.Equal("Memory-Sequence-v0.20.54-win-x64.zip",
            app.AssetName());
    }

    [Fact]
    public void Filter_SearchFindsMemorySequenceInGames()
    {
        var search = SmallAppFilter.Apply(
            SmallAppCatalog.All, "Games", "memory");
        Assert.Equal(new[] { "Memory Sequence" },
            search.Select(a => a.Name).ToArray());

        // Renamed 2026-12-29: both old names still find it.
        foreach (var oldName in
            new[] { "Audio Simon", "simon", "Simon Game" })
        {
            var oldSearch = SmallAppFilter.Apply(
                SmallAppCatalog.All, "Games", oldName);
            Assert.Equal(new[] { "Memory Sequence" },
                oldSearch.Select(a => a.Name).ToArray());
        }
        Assert.Equal("Memory Sequence",
            SmallAppCatalog.Find("Audio Simon")!.Name);
        Assert.Equal("Memory Sequence",
            SmallAppCatalog.Find("Simon Game")!.Name);
    }

    [Fact]
    public void Logic_FourPadsDistinctTones()
    {
        Assert.Equal(4, MemorySequenceLogic.Pads.Count);
        Assert.Equal(new[] { "1", "2", "3", "4" },
            MemorySequenceLogic.Pads.Select(p => p.Key).ToArray());
        Assert.Equal(4,
            MemorySequenceLogic.Pads.Select(p => p.Frequency)
                .Distinct().Count());
        Assert.True(MemorySequenceLogic.ToneMilliseconds(true) <
                    MemorySequenceLogic.ToneMilliseconds(false));
    }

    [Fact]
    public void Logic_SpeedsUpAfterSeveralSequences()
    {
        // Starting pace for the first
        // sequences, then quicker stages at 5, 9, 13, 17,
        // on both Speed settings.
        foreach (var fast in new[] { false, true })
        {
            Assert.Equal(
                MemorySequenceLogic.ToneMilliseconds(fast, 1),
                MemorySequenceLogic.ToneMilliseconds(fast, 4));
            Assert.True(MemorySequenceLogic.ToneMilliseconds(fast, 5) <
                        MemorySequenceLogic.ToneMilliseconds(fast, 4));
            Assert.True(MemorySequenceLogic.ToneMilliseconds(fast, 9) <
                        MemorySequenceLogic.ToneMilliseconds(fast, 5));
            Assert.True(MemorySequenceLogic.ToneMilliseconds(fast, 13) <
                        MemorySequenceLogic.ToneMilliseconds(fast, 9));
            Assert.True(MemorySequenceLogic.ToneMilliseconds(fast, 17) <
                        MemorySequenceLogic.ToneMilliseconds(fast, 13));
            Assert.Equal(
                MemorySequenceLogic.ToneMilliseconds(fast, 17),
                MemorySequenceLogic.ToneMilliseconds(fast, 30));
            Assert.True(MemorySequenceLogic.GapMilliseconds(fast, 17) <
                        MemorySequenceLogic.GapMilliseconds(fast, 1));
            // Fast stays quicker than Normal at every stage.
            Assert.True(MemorySequenceLogic.ToneMilliseconds(true, 17) <
                        MemorySequenceLogic.ToneMilliseconds(false, 17));
        }
        Assert.True(MemorySequenceLogic.IsSpeedUpRound(5));
        Assert.True(MemorySequenceLogic.IsSpeedUpRound(9));
        Assert.False(MemorySequenceLogic.IsSpeedUpRound(6));
        Assert.True(MemorySequenceLogic.NameMilliseconds(17) <
                    MemorySequenceLogic.NameMilliseconds(1));
    }

    [Fact]
    public void AudioIcon_MemorySequence()
    {
        Assert.Equal(AudioIconKind.MemorySequence,
            AudioIconPolicy.Resolve("Memory Sequence", null, false));
        Assert.Equal(AudioIconKind.MemorySequence,
            AudioIconPolicy.Resolve("Audio Simon", null, false));
    }
}
