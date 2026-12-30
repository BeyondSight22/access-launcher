using System.IO;
using System.Linq;

namespace AccessLauncher.Tests;

public sealed class ShortcutRepairPlanTests
{
    private static readonly string Desktop =
        Path.Combine("C:", "Users", "Kenneth", "Desktop");
    private static readonly string Programs = Path.Combine(
        "C:", "Users", "Kenneth", "AppData", "Roaming",
        "Microsoft", "Windows", "Start Menu", "Programs");

    [Fact]
    public void CreatesNetworkLauncherShortcutsOnDesktopAndStart()
    {
        var create = ShortcutRepairPlan.ShortcutsToCreate(
            Desktop, Programs);

        Assert.Equal(2, create.Count);
        Assert.Contains(
            Path.Combine(Desktop, "Network Launcher.lnk"), create);
        Assert.Contains(
            Path.Combine(Programs, "Network Launcher.lnk"), create);
    }

    [Fact]
    public void RemovesOldNamedShortcutsFromDesktopAndStart()
    {
        var remove = ShortcutRepairPlan.ShortcutsToRemove(
            Desktop, Programs);

        Assert.Equal(24, remove.Count);
        // Renamed games (2026-12-29): old shortcuts removed.
        Assert.Contains(
            Path.Combine(Desktop, "Bop It Game.lnk"), remove);
        Assert.Contains(
            Path.Combine(Programs, "Simon Game.lnk"), remove);
        Assert.Contains(
            Path.Combine(Desktop, "Audio Simon.lnk"), remove);
        Assert.Contains(
            Path.Combine(Desktop, "Access Launcher.lnk"), remove);
        Assert.Contains(
            Path.Combine(Programs, "Access Launcher.lnk"), remove);
        Assert.Contains(
            Path.Combine(Desktop, "Access Launcher Network.lnk"),
            remove);
        Assert.Contains(
            Path.Combine(Programs, "Access Launcher Network.lnk"),
            remove);
    }

    [Fact]
    public void NeverRemovesTheCurrentShortcut()
    {
        var remove = ShortcutRepairPlan.ShortcutsToRemove(
            Desktop, Programs);

        Assert.DoesNotContain(remove,
            path => path.Contains("Network Launcher.lnk") &&
                    !path.Contains("Access Launcher Network"));
        Assert.All(remove, path =>
            Assert.Contains(
                ShortcutRepairPlan.OldShortcutNames,
                name => path.EndsWith(name + ".lnk")));
    }

    [Fact]
    public void Packaging_IsNeverSingleFile()
    {
        var root = FindRepositoryRoot();
        foreach (var project in new[]
                 {
                     Path.Combine("src", "AccessLauncher",
                         "AccessLauncher.csproj"),
                     Path.Combine("installer", "AccessLauncherSetup",
                         "AccessLauncherSetup.csproj"),
                     Path.Combine("src", "NetworkLauncher.Calculator",
                         "NetworkLauncher.Calculator.csproj"),
                     Path.Combine("src", "NetworkLauncher.VoiceRecorder",
                         "NetworkLauncher.VoiceRecorder.csproj"),
                     Path.Combine("src", "NetworkLauncher.Calendar",
                         "NetworkLauncher.Calendar.csproj"),
                     Path.Combine("src", "NetworkLauncher.Contacts",
                         "NetworkLauncher.Contacts.csproj"),
                     Path.Combine("src", "NetworkLauncher.FileManager",
                         "NetworkLauncher.FileManager.csproj"),
                     Path.Combine("src", "NetworkLauncher.WordProcessor",
                         "NetworkLauncher.WordProcessor.csproj"),
                     Path.Combine("src", "NetworkLauncher.MediaPlayer",
                         "NetworkLauncher.MediaPlayer.csproj")
                 })
        {
            var content = File.ReadAllText(
                Path.Combine(root, project));
            Assert.Contains(
                "<PublishSingleFile>false</PublishSingleFile>",
                content);
            Assert.DoesNotContain(
                "<PublishSingleFile>true</PublishSingleFile>",
                content);
        }
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(
                    current.FullName, "plan.md")) &&
                Directory.Exists(Path.Combine(
                    current.FullName, "src")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root not found from test base directory.");
    }
}
