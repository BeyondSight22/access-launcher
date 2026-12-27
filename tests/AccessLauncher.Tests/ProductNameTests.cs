using System.IO;
using System.Linq;

namespace AccessLauncher.Tests;

public sealed class ProductNameTests
{
    [Fact]
    public void ProductDisplayName_IsAccessLauncherNetwork()
    {
        var repoRoot = FindRepositoryRoot();
        var mainWindow = File.ReadAllText(Path.Combine(
            repoRoot, "src", "AccessLauncher", "MainWindow.xaml"));
        var flow = File.ReadAllText(Path.Combine(
            repoRoot, "src", "AccessLauncher", "Composition", "FlowFeatureFactory.cs"));
        var readme = File.ReadAllText(Path.Combine(repoRoot, "README.md"));

        Assert.Contains("Title=\"Access Launcher Network\"", mainWindow);
        Assert.Contains("Welcome to Braillemer. Access Launcher Network.", flow);
        Assert.StartsWith("# Access Launcher Network", readme);
        Assert.Contains("Boo15mario", readme);
    }

    [Fact]
    public void AcnChatBridge_IsRemoved()
    {
        var repoRoot = FindRepositoryRoot();

        Assert.DoesNotContain("Chat", Enum.GetNames<AppletId>());
        Assert.False(Directory.Exists(Path.Combine(
            repoRoot, "src", "AccessLauncher.Applets.Chat")));

        var sourceFiles = Directory
            .EnumerateFiles(Path.Combine(repoRoot, "src"), "*.*", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));
        foreach (var file in sourceFiles)
        {
            var content = File.ReadAllText(file);
            Assert.DoesNotContain("ACN chat bridge", content);
            Assert.DoesNotContain("Ability Corner", content);
        }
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

        throw new DirectoryNotFoundException("Repository root not found from test base directory.");
    }
}
