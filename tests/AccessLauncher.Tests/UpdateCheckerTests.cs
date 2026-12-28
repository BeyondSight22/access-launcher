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

    [Fact]
    public void IsNewer_EqualDespiteAssemblyFourthPart()
    {
        // Assembly version 0.20.19.0 versus release tag v0.20.19
        // is the same version and must not prompt.
        Assert.False(UpdateChecker.IsNewer(
            new Version(0, 20, 19), new Version(0, 20, 18, 0)));
        Assert.False(UpdateChecker.IsNewer(
            new Version(0, 20, 18, 0), new Version(0, 20, 19)));
        Assert.True(UpdateChecker.IsNewer(
            new Version(0, 20, 19), new Version(0, 20, 18, 0)));
    }

    [Fact]
    public void ShouldPrompt_NeverWhenCurrentEqualsLatest()
    {
        Assert.False(UpdateChecker.ShouldPrompt(
            new Version(0, 20, 19), new Version(0, 20, 18, 0),
            declinedVersion: null, attemptedVersion: null, manual: false));
        Assert.False(UpdateChecker.ShouldPrompt(
            new Version(0, 20, 19), new Version(0, 20, 18, 0),
            declinedVersion: null, attemptedVersion: null, manual: true));
    }

    [Fact]
    public void ShouldPrompt_DeclineRememberedForAutomaticChecks()
    {
        Assert.False(UpdateChecker.ShouldPrompt(
            new Version(0, 20, 19), new Version(0, 20, 17),
            declinedVersion: new Version(0, 20, 19),
            attemptedVersion: null, manual: false));
        // A newer release after the declined one prompts again.
        Assert.True(UpdateChecker.ShouldPrompt(
            new Version(0, 20, 19), new Version(0, 20, 17),
            declinedVersion: new Version(0, 20, 19),
            attemptedVersion: null, manual: false));
        // Manual check always prompts so the user can retry.
        Assert.True(UpdateChecker.ShouldPrompt(
            new Version(0, 20, 19), new Version(0, 20, 17),
            declinedVersion: new Version(0, 20, 19),
            attemptedVersion: null, manual: true));
    }

    [Fact]
    public void ShouldPrompt_FailedAttemptDoesNotLoopAutomatically()
    {
        Assert.False(UpdateChecker.ShouldPrompt(
            new Version(0, 20, 19), new Version(0, 20, 17),
            declinedVersion: null,
            attemptedVersion: new Version(0, 20, 19), manual: false));
        Assert.True(UpdateChecker.ShouldPrompt(
            new Version(0, 20, 19), new Version(0, 20, 17),
            declinedVersion: null,
            attemptedVersion: new Version(0, 20, 19), manual: true));
    }
}
