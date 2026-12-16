namespace AccessNote.Tests;

public class MailAddressResolverTests
{
    [Fact]
    public void Resolve_EmailAddress_StartsNewMessage()
    {
        Assert.Equal("mailto:someone@example.com", MailAddressResolver.Resolve("someone@example.com"));
        Assert.True(MailAddressResolver.IsEmailAddress("someone@example.com"));
    }

    [Fact]
    public void Resolve_Words_SearchesGmail()
    {
        Assert.Equal(
            "https://mail.google.com/mail/u/0/#search/orbit%20reader",
            MailAddressResolver.Resolve("orbit reader"));
        Assert.True(MailAddressResolver.IsSearch("orbit reader"));
    }

    [Fact]
    public void Resolve_Empty_ReturnsNull()
    {
        Assert.Null(MailAddressResolver.Resolve("  "));
    }
}
