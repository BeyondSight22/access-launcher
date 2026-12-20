using System;

namespace AccessLauncher;

internal sealed class BrailleAppletRegistration : IAppletRegistration
{
    private readonly BrailleScreenView _screenView;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public BrailleAppletRegistration(
        BrailleScreenView screenView,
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

        return new BrailleApplet(
            shellView: context.ShellView,
            module: new BrailleModule(_getSettings, _updateSettings),
            screenView: _screenView,
            announce: context.Announce ?? context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
