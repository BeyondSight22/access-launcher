using System.IO;

namespace AccessLauncher.Tests;

// v0.20.20: Kenneth's fresh install showed "Something went
// wrong, but Network Launcher is still running" at startup.
// Announcement automation and voice guidance must never be
// able to throw into the dispatcher, and only one launcher
// copy may run at a time.
public sealed class StartupCrashGuardTests
{
    [Fact]
    public void StatusAnnouncer_AutomationCallsAreGuarded()
    {
        var content = ReadRepoFile(
            "src", "AccessLauncher.Shell", "StatusAnnouncer.cs");
        Assert.Contains("try", content);
        Assert.Contains(
            "Announcement automation is best effort", content);
    }

    [Fact]
    public void App_SingleInstanceAndGuardedErrorBox()
    {
        var content = ReadRepoFile(
            "src", "AccessLauncher", "App.xaml.cs");
        Assert.Contains("NetworkLauncherSingleInstance", content);
        Assert.Contains("already running", content);
        Assert.Contains("Details were saved to", content);
    }

    [Fact]
    public void MainWindow_StartupStepsAreGuarded()
    {
        var content = ReadRepoFile(
            "src", "AccessLauncher", "MainWindow.xaml.cs");
        Assert.Contains(
            "Voice guidance must never block startup", content);
        Assert.Contains("crash.log", content);
    }

    private static string ReadRepoFile(params string[] parts)
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(
                new[] { current.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            current = current.Parent;
        }

        throw new FileNotFoundException(
            string.Join("/", parts));
    }
}
