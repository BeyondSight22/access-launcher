using System;

namespace AccessLauncher;

internal sealed class BrowserAppletRegistration : IAppletRegistration
{
    private readonly BrowserScreenView _screenView;
    private readonly Func<bool>? _menuMode;

    public BrowserAppletRegistration(BrowserScreenView screenView, Func<bool>? menuMode = null)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _menuMode = menuMode;
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new BrowserApplet(
            shellView: context.ShellView,
            module: new BrowserModule(_menuMode),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
