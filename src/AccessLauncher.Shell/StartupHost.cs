using System;

namespace AccessLauncher;

internal sealed class StartupHost : IStartupHost
{
    private readonly Action _loadSettings;
    private readonly Action _applyTheme;
    private readonly Action _prepareShellUi;
    private readonly Action _showHomeScreen;
    private readonly Action _announceHomeScreenHint;

    public StartupHost(
        Action loadSettings,
        Action applyTheme,
        Action prepareShellUi,
        Action showHomeScreen,
        Action announceHomeScreenHint)
    {
        _loadSettings = loadSettings;
        _applyTheme = applyTheme;
        _prepareShellUi = prepareShellUi;
        _showHomeScreen = showHomeScreen;
        _announceHomeScreenHint = announceHomeScreenHint;
    }

    public void LoadSettings() => _loadSettings();
    public void ApplyTheme() => _applyTheme();
    public void PrepareShellUi() => _prepareShellUi();
    public void ShowHomeScreen() => _showHomeScreen();
    public void AnnounceHomeScreenHint() => _announceHomeScreenHint();
}
