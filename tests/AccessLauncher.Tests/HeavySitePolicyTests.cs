namespace AccessLauncher.Tests;

// Kenneth, 2026-12-28: YouTube etc. go to a real browser;
// The Reading Room is for reading pages.
public sealed class HeavySitePolicyTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc", "YouTube")]
    [InlineData("https://youtu.be/abc", "YouTube")]
    [InlineData("https://m.facebook.com/", "Facebook")]
    [InlineData("https://www.instagram.com/", "Instagram")]
    [InlineData("https://www.tiktok.com/", "TikTok")]
    [InlineData("https://x.com/home", "X")]
    [InlineData("https://twitter.com/home", "X")]
    [InlineData("https://www.netflix.com/browse", "Netflix")]
    public void HeavySites_AreRecognized(string url, string name)
    {
        Assert.True(HeavySitePolicy.IsHeavySite(url));
        Assert.Equal(name, HeavySitePolicy.FriendlyName(url));
    }

    [Theory]
    [InlineData("https://en.wikipedia.org/wiki/Braille")]
    [InlineData("https://nlsbard.loc.gov")]
    [InlineData("https://www.bookshare.org")]
    [InlineData("https://www.google.com/search?q=youtube")]
    [InlineData("https://notyoutube.com/")]
    [InlineData("about:blank")]
    [InlineData("")]
    [InlineData(null)]
    public void ReadingSites_StayInTheReadingRoom(string? url)
    {
        Assert.False(HeavySitePolicy.IsHeavySite(url));
    }
}
