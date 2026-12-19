using System;
using Xunit;

namespace AccessLauncher.Tests;

public sealed class UpdateCheckerTests
{
    [Theory]
    [InlineData("v0.3.0", 0, 3, 0)]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("v2.0.0-beta", 2, 0, 0)]
    public void TryParseVersion_ParsesReleaseTags(string tag, int major, int minor, int build)
    {
        Assert.True(UpdateChecker.TryParseVersion(tag, out var version));
        Assert.Equal(new Version(major, minor, build), version);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-version")]
    public void TryParseVersion_RejectsBadTags(string? tag)
    {
        Assert.False(UpdateChecker.TryParseVersion(tag, out _));
    }

    [Fact]
    public void IsNewer_OnlyWhenStrictlyHigher()
    {
        Assert.True(UpdateChecker.IsNewer(new Version(0, 3, 0), new Version(0, 2, 0)));
        Assert.False(UpdateChecker.IsNewer(new Version(0, 2, 0), new Version(0, 2, 0)));
        Assert.False(UpdateChecker.IsNewer(new Version(0, 1, 0), new Version(0, 2, 0)));
    }
}
