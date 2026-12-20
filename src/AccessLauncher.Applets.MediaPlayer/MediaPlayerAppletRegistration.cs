using System;

namespace AccessLauncher;

internal sealed class MediaPlayerAppletRegistration : IAppletRegistration
{
    private readonly MediaPlayerScreenView _screenView;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public MediaPlayerAppletRegistration(
        MediaPlayerScreenView screenView,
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

        return new MediaPlayerApplet(
            shellView: context.ShellView,
            module: new MediaPlayerModule(_getSettings, _updateSettings),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
