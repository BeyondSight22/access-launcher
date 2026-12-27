namespace AccessLauncher;

internal interface IStartupHost
{
    void LoadSettings();
    void ApplyTheme();
    void PrepareShellUi();
    void ShowHomeScreen();
    void AnnounceHomeScreenHint();
}

internal sealed class StartupFlowCoordinator
{
    private readonly IStartupHost _host;

    public StartupFlowCoordinator(IStartupHost host)
    {
        _host = host;
    }

    public void HandleLoaded()
    {
        _host.LoadSettings();
        _host.ApplyTheme();
        _host.PrepareShellUi();
        _host.ShowHomeScreen();
        _host.AnnounceHomeScreenHint();
    }
}
