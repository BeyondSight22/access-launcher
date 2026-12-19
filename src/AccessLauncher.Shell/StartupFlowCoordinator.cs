namespace AccessLauncher;

internal interface IStartupHost
{
    void LoadSettings();
    void ApplyTheme();
    void LoadPersistedNotes();
    void PrepareShellUi();
    void PlayStartupSound();
    StartScreenOption GetStartScreen();
    bool TryResolveStartApplet(StartScreenOption startScreen, out AppletId appletId);
    void ShowHomeScreen();
    void OpenApplet(AppletId appletId);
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
        _host.LoadPersistedNotes();
        _host.PrepareShellUi();
        _host.PlayStartupSound();

        _host.ShowHomeScreen();
        if (_host.TryResolveStartApplet(_host.GetStartScreen(), out var appletId))
        {
            _host.OpenApplet(appletId);
        }

        // The greeting plays on every start, whichever screen
        // the app opens on.
        _host.AnnounceHomeScreenHint();
    }
}
