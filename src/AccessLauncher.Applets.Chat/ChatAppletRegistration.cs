using System;

namespace AccessLauncher;

internal sealed class ChatAppletRegistration : IAppletRegistration
{
    private readonly ChatScreenView _screenView;
    private readonly Func<bool>? _menuMode;

    public ChatAppletRegistration(ChatScreenView screenView, Func<bool>? menuMode = null)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _menuMode = menuMode;
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new ChatApplet(
            shellView: context.ShellView,
            module: new ChatModule(_menuMode),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
