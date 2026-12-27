using AccessLauncher;

namespace AccessLauncher.Tests;

public sealed class StartupFlowCoordinatorTests
{
    [Fact]
    public void HandleLoaded_LoadsSettingsShowsHomeAndAnnouncesGreeting()
    {
        var host = new FakeStartupHost();
        var coordinator = new StartupFlowCoordinator(host);

        coordinator.HandleLoaded();

        Assert.Equal(
            new[]
            {
                "load_settings",
                "apply_theme",
                "prepare_ui",
                "show_home_screen",
                "announce_greeting"
            },
            host.Calls);
    }

    private sealed class FakeStartupHost : IStartupHost
    {
        public List<string> Calls { get; } = new();
        public void LoadSettings() => Calls.Add("load_settings");
        public void ApplyTheme() => Calls.Add("apply_theme");
        public void PrepareShellUi() => Calls.Add("prepare_ui");
        public void ShowHomeScreen() => Calls.Add("show_home_screen");
        public void AnnounceHomeScreenHint() => Calls.Add("announce_greeting");
    }
}
