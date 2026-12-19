using System;

namespace AccessLauncher;

internal sealed class MailAppletRegistration : IAppletRegistration
{
    private readonly MailScreenView _screenView;
    private readonly Func<bool>? _menuMode;

    public MailAppletRegistration(MailScreenView screenView, Func<bool>? menuMode = null)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _menuMode = menuMode;
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new MailApplet(
            shellView: context.ShellView,
            module: new MailModule(_menuMode),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
