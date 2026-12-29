using AccessLauncher;

namespace AccessLauncher.Tests;

// Dominic Wysokinski's System Utilities idea (2026-12-29):
// SFC's own verdicts, translated into plain results.
public sealed class SystemScanResultTests
{
    [Fact]
    public void HealthySystemReadsPlainly()
    {
        var result = SystemScanResult.Interpret(
            "Windows Resource Protection did not find any " +
            "integrity violations.", 0);
        Assert.Contains("did not find", result);
        Assert.Contains("healthy", result);
    }

    [Fact]
    public void RepairedFilesReadPlainly()
    {
        var result = SystemScanResult.Interpret(
            "Windows Resource Protection found corrupt files " +
            "and successfully repaired them.", 0);
        Assert.Contains("repaired", result);
    }

    [Fact]
    public void UnrepairableFilesPointAtTheSavedReport()
    {
        var result = SystemScanResult.Interpret(
            "Windows Resource Protection found corrupt files " +
            "but was unable to fix some of them.", 0);
        Assert.Contains("could not repair", result);
        Assert.Contains("System Utilities", result);
    }

    [Fact]
    public void CouldNotRunReadsPlainly()
    {
        var result = SystemScanResult.Interpret(
            "Windows Resource Protection could not perform " +
            "the requested operation.", 1);
        Assert.Contains("could not run", result);
    }

    [Fact]
    public void UnknownWordingDoesNotGuessAVerdict()
    {
        var result = SystemScanResult.Interpret("something else", 3);
        Assert.Contains("not one of the usual ones", result);
        Assert.Contains("exit code 3", result);
    }

    [Fact]
    public void SystemUtilitiesEntriesHaveTheirSounds()
    {
        Assert.Equal(AudioIconKind.SystemUtilities,
            AudioIconPolicy.Resolve("System Utilities", null, false));
        Assert.Equal(AudioIconKind.SystemScan,
            AudioIconPolicy.Resolve("System scan", null, false));
    }
}
