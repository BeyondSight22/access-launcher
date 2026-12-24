using System;

namespace AccessLauncher;

internal sealed class ChatAppletRegistration : IAppletRegistration
{
    private readonly ChatScreenView _screenView;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public ChatAppletRegistration(
        ChatScreenView screenView,
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new ChatApplet(
            shellView: context.ShellView,
            module: new ChatModule(_getSettings, _updateSettings),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
