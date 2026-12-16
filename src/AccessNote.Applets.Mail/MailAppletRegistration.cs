using System;

namespace AccessNote;

internal sealed class MailAppletRegistration : IAppletRegistration
{
    private readonly MailScreenView _screenView;

    public MailAppletRegistration(MailScreenView screenView)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new MailApplet(
            shellView: context.ShellView,
            module: new MailModule(),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
