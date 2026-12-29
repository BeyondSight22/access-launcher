namespace AccessLauncher.Tests;

// Response (Kenneth, 2026-12-29): Kenneth's own copyright-
// free reaction game. Basic Tap/Twist/Tug, Advanced adds
// Twirl/Toggle, modes named Basic and Advanced.
public sealed class ResponseGameTests
{
    [Fact]
    public void Commands_BasicAndAdvanced()
    {
        Assert.Equal(
            new[] { "Tap", "Twist", "Tug" },
            ResponseGameLogic.BasicCommands
                .Select(c => c.Name).ToArray());
        Assert.Equal(
            new[] { "Tap", "Twist", "Tug", "Twirl", "Toggle" },
            ResponseGameLogic.AdvancedCommands
                .Select(c => c.Name).ToArray());
        Assert.Equal("Space",
            ResponseGameLogic.BasicCommands[0].KeyName);
        Assert.Equal("Twist",
            ResponseGameLogic.CommandForKey(false, "T")!.Name);
        Assert.Equal("Tug",
            ResponseGameLogic.CommandForKey(false, "U")!.Name);
        Assert.Null(ResponseGameLogic.CommandForKey(false, "W"));
        Assert.Null(ResponseGameLogic.CommandForKey(false, "G"));
        Assert.Equal("Twirl",
            ResponseGameLogic.CommandForKey(true, "W")!.Name);
        Assert.Equal("Toggle",
            ResponseGameLogic.CommandForKey(true, "G")!.Name);
    }

    [Fact]
    public void Timing_ShrinksAndAdvancedIsQuicker()
    {
        Assert.True(
            ResponseGameLogic.AnswerMilliseconds(false, 10) <
            ResponseGameLogic.AnswerMilliseconds(false, 0));
        Assert.True(
            ResponseGameLogic.AnswerMilliseconds(true, 0) <
            ResponseGameLogic.AnswerMilliseconds(false, 0));
        Assert.Equal(1000,
            ResponseGameLogic.AnswerMilliseconds(false, 100));
        Assert.Equal(800,
            ResponseGameLogic.AnswerMilliseconds(true, 100));
    }

    [Fact]
    public void Catalog_ResponseIsGamesSmallApp()
    {
        var app = SmallAppCatalog.Find("Response")!;
        Assert.Equal("Response.exe", app.ExeName);
        Assert.Equal("0.20.53", app.AppVersion);
        Assert.Equal("Response-v0.20.53-win-x64.zip",
            app.AssetName());
        Assert.Equal(SmallAppCategories.Games, app.Category);
        Assert.Equal(19, SmallAppCatalog.All.Count);
    }
}
