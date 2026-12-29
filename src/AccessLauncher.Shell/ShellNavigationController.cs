using System;
using System.ComponentModel;

namespace AccessLauncher;

internal sealed class ShellNavigationController
{
    private readonly HelpTextProvider _helpTextProvider;
    private readonly ScreenRouter _screenRouter;
    private readonly ExitFlowCoordinator _exitFlowCoordinator;
    private string? _contextMenuFilterCategory;

    public ShellNavigationController(
        HelpTextProvider helpTextProvider,
        ScreenRouter screenRouter,
        ExitFlowCoordinator exitFlowCoordinator)
    {
        _helpTextProvider = helpTextProvider ?? throw new ArgumentNullException(nameof(helpTextProvider));
        _screenRouter = screenRouter ?? throw new ArgumentNullException(nameof(screenRouter));
        _exitFlowCoordinator = exitFlowCoordinator ?? throw new ArgumentNullException(nameof(exitFlowCoordinator));
    }

    public void OpenApplet(AppletId appletId)
    {
        _screenRouter.OpenApplet(appletId);
    }

    public void OpenSettingsForCategory(string category)
    {
        _contextMenuFilterCategory = category;
        _screenRouter.OpenApplet(AppletId.Settings);
        _contextMenuFilterCategory = null;
    }

    public string? ContextMenuFilterCategory => _contextMenuFilterCategory;

    public void ReturnToHomeScreenFromSettings()
    {
        // The Control Room is item 10 of 11 on Home (index 9),
        // after System Utilities joined Home in v0.20.49.
        _screenRouter.ShowHomeScreen(9, shouldAnnounce: true);
    }

    public void ShowHomeScreen(int focusIndex, bool shouldAnnounce)
    {
        _screenRouter.ShowHomeScreen(focusIndex, shouldAnnounce);
    }

    public void HandleClosing(CancelEventArgs e)
    {
        _exitFlowCoordinator.HandleClosing(e);
    }

    public void ShowExitPrompt()
    {
        _exitFlowCoordinator.ShowExitPrompt();
    }

    public void RestoreFocusForActiveScreen()
    {
        _screenRouter.RestoreFocusForActiveScreen();
    }

    public string GetHelpText()
    {
        return _helpTextProvider.GetScreenHelpText(_screenRouter.ActiveAppletId);
    }
}
