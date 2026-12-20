using System;

namespace AccessLauncher;

internal sealed class BrowserAppletRegistration : IAppletRegistration
{
    private readonly BrowserScreenView _screenView;
    private readonly Func<bool>? _menuMode;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public BrowserAppletRegistration(
        BrowserScreenView screenView,
        Func<bool>? menuMode = null,
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _menuMode = menuMode;
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new BrowserApplet(
            shellView: context.ShellView,
            module: new BrowserModule(_menuMode, _getSettings, _updateSettings),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
