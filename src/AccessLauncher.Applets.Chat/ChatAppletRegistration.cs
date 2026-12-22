using System;

namespace AccessLauncher;

internal sealed class ChatAppletRegistration : IAppletRegistration
{
    private readonly ChatScreenView _screenView;

    public ChatAppletRegistration(ChatScreenView screenView)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new ChatApplet(
            shellView: context.ShellView,
            module: new ChatModule(),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
