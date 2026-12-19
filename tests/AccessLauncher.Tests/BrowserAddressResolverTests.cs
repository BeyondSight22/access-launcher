namespace AccessLauncher.Tests;

public sealed class BrowserAddressResolverTests
{
    [Theory]
    [InlineData("youtube.com", "https://youtube.com")]
    [InlineData("www.example.com/news", "https://www.example.com/news")]
    [InlineData("https://example.com", "https://example.com")]
    [InlineData("http://example.com", "http://example.com")]
    public void Resolve_AddressOpensAsSite(string input, string expected)
    {
        Assert.Equal(expected, BrowserAddressResolver.Resolve(input));
        Assert.False(BrowserAddressResolver.IsSearch(input));
    }

    [Theory]
    [InlineData("braille display", "https://www.google.com/search?q=braille%20display")]
    [InlineData("weather", "https://www.google.com/search?q=weather")]
    public void Resolve_WordsBecomeSearch(string input, string expected)
    {
        Assert.Equal(expected, BrowserAddressResolver.Resolve(input));
        Assert.True(BrowserAddressResolver.IsSearch(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Resolve_EmptyReturnsNull(string? input)
    {
        Assert.Null(BrowserAddressResolver.Resolve(input));
    }
}
