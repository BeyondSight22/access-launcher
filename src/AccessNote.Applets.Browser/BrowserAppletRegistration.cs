using System;

namespace AccessNote;

internal sealed class BrowserAppletRegistration : IAppletRegistration
{
    private readonly BrowserScreenView _screenView;

    public BrowserAppletRegistration(BrowserScreenView screenView)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new BrowserApplet(
            shellView: context.ShellView,
            module: new BrowserModule(),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
