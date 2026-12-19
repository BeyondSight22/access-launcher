using System;

namespace AccessLauncher;

internal sealed class BrailleAppletRegistration : IAppletRegistration
{
    private readonly BrailleScreenView _screenView;

    public BrailleAppletRegistration(BrailleScreenView screenView)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new BrailleApplet(
            shellView: context.ShellView,
            module: new BrailleModule(),
            screenView: _screenView,
            announce: context.Announce ?? context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
