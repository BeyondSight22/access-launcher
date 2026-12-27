using System;
using System.IO;
using System.Linq;

namespace AccessLauncher.Tests;

public sealed class SmallAppCatalogTests
{
    [Fact]
    public void Catalog_StartsWithCalculator()
    {
        var calculator = Assert.Single(SmallAppCatalog.All);
        Assert.Equal("Calculator", calculator.Name);
        Assert.Equal("Calculator.exe", calculator.ExeName);
        Assert.Equal("Calculator", calculator.ShortcutName);
    }

    [Fact]
    public void DownloadUrl_PointsAtMatchingReleaseAsset()
    {
        var calculator = SmallAppCatalog.All[0];
        var version = new Version(0, 20, 9);

        Assert.Equal("Calculator-v0.20.9-win-x64.zip",
            calculator.AssetName(version));
        Assert.Equal(
            "https://github.com/BeyondSight22/access-launcher/" +
            "releases/download/v0.20.9/Calculator-v0.20.9-win-x64.zip",
            calculator.DownloadUrl(version));
    }

    [Fact]
    public void InstallPaths_ArePerUserWithDesktopAndStartShortcuts()
    {
        var calculator = SmallAppCatalog.All[0];
        var localAppData = Path.Combine("C:", "Users", "Kenneth",
            "AppData", "Local");

        Assert.Equal(
            Path.Combine(localAppData, "Programs",
                "Network Launcher Small Apps", "Calculator"),
            calculator.InstallDirectory(localAppData));
        Assert.EndsWith("Calculator.exe",
            calculator.ExePath(localAppData));
        Assert.EndsWith("Calculator.lnk",
            calculator.DesktopShortcutPath(
                Path.Combine("C:", "Users", "Kenneth", "Desktop")));
        Assert.EndsWith("Calculator.lnk",
            calculator.StartMenuShortcutPath(
                Path.Combine(localAppData, "Microsoft", "Windows",
                    "Start Menu", "Programs")));
    }

    [Fact]
    public void IsCurrentVersion_OnlyWhenExeAndMarkerMatch()
    {
        var calculator = SmallAppCatalog.All[0];
        var root = Directory.CreateDirectory(Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try
        {
            var version = new Version(0, 20, 9);
            Assert.False(calculator.IsInstalled(root.FullName));
            Assert.False(calculator.IsCurrentVersion(root.FullName, version));

            Directory.CreateDirectory(
                calculator.InstallDirectory(root.FullName));
            File.WriteAllText(calculator.ExePath(root.FullName), "exe");
            Assert.True(calculator.IsInstalled(root.FullName));
            Assert.False(calculator.IsCurrentVersion(root.FullName, version));

            File.WriteAllText(
                calculator.VersionMarkerPath(root.FullName), "0.20.8");
            Assert.False(calculator.IsCurrentVersion(root.FullName, version));

            File.WriteAllText(
                calculator.VersionMarkerPath(root.FullName), "0.20.9");
            Assert.True(calculator.IsCurrentVersion(root.FullName, version));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void StandaloneCalculatorProject_ExistsAndReusesEvaluator()
    {
        var repoRoot = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Calculator",
            "NetworkLauncher.Calculator.csproj"));
        var window = File.ReadAllText(Path.Combine(
            repoRoot, "src", "NetworkLauncher.Calculator",
            "MainWindow.xaml"));

        Assert.Contains("<AssemblyName>Calculator</AssemblyName>", project);
        Assert.Contains("ExpressionEvaluator.cs", project);
        Assert.Contains("Title=\"Calculator\"", window);
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "plan.md")) &&
                Directory.Exists(Path.Combine(current.FullName, "src")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root not found from test base directory.");
    }
}
