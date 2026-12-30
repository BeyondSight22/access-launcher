namespace AccessLauncher.Tests;

// Games category + App installer categories/search
// (Kenneth, 2026-12-29). Bop It Audio Game was removed
// from the launcher the same day (v0.20.52) and is a
// separate full Windows app, not included here.
public sealed class GamesCategoryTests
{
    [Fact]
    public void Catalog_BopItAudioGameIsRetired()
    {
        Assert.Null(SmallAppCatalog.Find("Bop It Audio Game"));
        Assert.Null(SmallAppCatalog.Find("Bop It Game"));
        Assert.True(SmallAppCatalog.IsRetired("Bop It Audio Game"));
        Assert.DoesNotContain(SmallAppCatalog.All,
            a => a.Name.Contains("Bop It"));
    }

    [Fact]
    public void Filter_CategoriesAndSearch()
    {
        var games = SmallAppFilter.Apply(
            SmallAppCatalog.All, "Games", null);
        Assert.Equal(new[] { "Memory Sequence", "Response" },
            games.Select(a => a.Name).ToArray());

        var entertainment = SmallAppFilter.Apply(
            SmallAppCatalog.All, "Entertainment", null);
        Assert.Contains(entertainment, a => a.Name == "My Player");
        Assert.Contains(entertainment,
            a => a.Name == "The Reading Room");

        var all = SmallAppFilter.Apply(
            SmallAppCatalog.All, "All", null);
        Assert.Equal(SmallAppCatalog.All.Count, all.Count);
        Assert.Empty(SmallAppFilter.Apply(
            SmallAppCatalog.All, "All", "bop"));

        // Renamed 2026-12-29: both old names still find it.
        var oldSearch = SmallAppFilter.Apply(
            SmallAppCatalog.All, "All", "Audio Simon");
        Assert.Equal(new[] { "Memory Sequence" },
            oldSearch.Select(a => a.Name).ToArray());

        Assert.Empty(SmallAppFilter.Apply(
            SmallAppCatalog.All, "Games", "weather"));
    }

    [Fact]
    public void Filter_CategoryCycle()
    {
        Assert.Equal("Games",
            SmallAppFilter.NextCategory("All"));
        Assert.Equal("Utilities",
            SmallAppFilter.NextCategory("Games"));
        Assert.Equal("Entertainment",
            SmallAppFilter.NextCategory("Utilities"));
        Assert.Equal("All",
            SmallAppFilter.NextCategory("Entertainment"));
    }

    [Fact]
    public void Manifest_CategoryRidesAlongAndRetiredStaysOut()
    {
        var manifest = SmallAppManifest.Parse(
            "{\"apps\":[{\"name\":\"Future Game\"," +
            "\"version\":\"0.20.99\",\"releaseTag\":\"v0.20.99\"," +
            "\"asset\":\"Future-Game-v0.20.99-win-x64.zip\"," +
            "\"exeName\":\"FutureGame.exe\"," +
            "\"shortcutName\":\"Future Game\"," +
            "\"category\":\"Games\"}," +
            "{\"name\":\"Bop It Audio Game\"," +
            "\"version\":\"0.20.48\",\"releaseTag\":\"v0.20.48\"," +
            "\"asset\":\"Bop-It-Audio-Game-v0.20.48-win-x64.zip\"," +
            "\"exeName\":\"BopItAudioGame.exe\"," +
            "\"shortcutName\":\"Bop It Audio Game\"," +
            "\"category\":\"Games\"}]}")!;
        var future = manifest.Definitions()
            .Single(a => a.Name == "Future Game");
        Assert.Equal(SmallAppCategories.Games, future.Category);
        Assert.DoesNotContain(manifest.Definitions(),
            a => a.Name.Contains("Bop It"));
    }

    [Fact]
    public void AudioIcon_GamesAndMemorySequence()
    {
        Assert.Equal(AudioIconKind.Games,
            AudioIconPolicy.Resolve("Games", null, false));
        Assert.Equal(AudioIconKind.MemorySequence,
            AudioIconPolicy.Resolve("Memory Sequence", null, false));
        Assert.Equal(AudioIconKind.Response,
            AudioIconPolicy.Resolve("Response", null, false));
    }
}
