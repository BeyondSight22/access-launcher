namespace AccessLauncher.Tests;

// Bop It Audio Game + App installer categories/search
// (Kenneth, 2026-12-29).
public sealed class BopItGameTests
{
    [Fact]
    public void Catalog_BopItGameIsInGames()
    {
        var app = SmallAppCatalog.Find("Bop It Audio Game")!;
        Assert.Equal("BopItAudioGame.exe", app.ExeName);
        Assert.Equal("0.20.48", app.AppVersion);
        Assert.Equal(SmallAppCategories.Games, app.Category);
        Assert.Equal("Bop-It-Audio-Game-v0.20.48-win-x64.zip",
            app.AssetName());
    }

    [Fact]
    public void Filter_CategoriesAndSearch()
    {
        var games = SmallAppFilter.Apply(
            SmallAppCatalog.All, "Games", null);
        Assert.Equal(new[] { "Bop It Audio Game", "Audio Simon" },
            games.Select(a => a.Name).ToArray());

        var entertainment = SmallAppFilter.Apply(
            SmallAppCatalog.All, "Entertainment", null);
        Assert.Contains(entertainment, a => a.Name == "My Player");
        Assert.Contains(entertainment,
            a => a.Name == "The Reading Room");

        var all = SmallAppFilter.Apply(
            SmallAppCatalog.All, "All", null);
        Assert.Equal(SmallAppCatalog.All.Count, all.Count);

        var search = SmallAppFilter.Apply(
            SmallAppCatalog.All, "All", "bop");
        Assert.Equal(new[] { "Bop It Audio Game" },
            search.Select(a => a.Name).ToArray());

        // Renamed 2026-12-29: the old name still finds it,
        // in search and in the catalog.
        var oldSearch = SmallAppFilter.Apply(
            SmallAppCatalog.All, "All", "Bop It Game");
        Assert.Equal(new[] { "Bop It Audio Game" },
            oldSearch.Select(a => a.Name).ToArray());
        Assert.Equal("Bop It Audio Game",
            SmallAppCatalog.Find("Bop It Game")!.Name);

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
    public void Manifest_CategoryRidesAlong()
    {
        var manifest = SmallAppManifest.Parse(
            "{\"apps\":[{\"name\":\"Future Game\"," +
            "\"version\":\"0.20.99\",\"releaseTag\":\"v0.20.99\"," +
            "\"asset\":\"Future-Game-v0.20.99-win-x64.zip\"," +
            "\"exeName\":\"FutureGame.exe\"," +
            "\"shortcutName\":\"Future Game\"," +
            "\"category\":\"Games\"}]}")!;
        var future = manifest.Definitions()
            .Single(a => a.Name == "Future Game");
        Assert.Equal(SmallAppCategories.Games, future.Category);
    }

    [Fact]
    public void Logic_ClassicExtremeAndSpeed()
    {
        Assert.Equal(3, BopItGameLogic.Commands(false).Count);
        Assert.Equal(5, BopItGameLogic.Commands(true).Count);
        Assert.Equal(3000,
            BopItGameLogic.TimeLimitMilliseconds(0, false));
        Assert.Equal(900,
            BopItGameLogic.TimeLimitMilliseconds(100, false));
        Assert.Equal(700,
            BopItGameLogic.TimeLimitMilliseconds(100, true));
    }

    [Fact]
    public void AudioIcon_GamesAndBopIt()
    {
        Assert.Equal(AudioIconKind.Games,
            AudioIconPolicy.Resolve("Games", null, false));
        Assert.Equal(AudioIconKind.BopIt,
            AudioIconPolicy.Resolve("Bop It Audio Game", null, false));
    }
}
