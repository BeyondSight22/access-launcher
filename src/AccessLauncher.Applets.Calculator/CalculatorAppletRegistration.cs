using System;

namespace AccessLauncher;

internal sealed class CalculatorAppletRegistration : IAppletRegistration
{
    private readonly CalculatorScreenView _screenView;
    private readonly Func<bool>? _menuMode;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public CalculatorAppletRegistration(
        CalculatorScreenView screenView,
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

        return new CalculatorApplet(
            shellView: context.ShellView,
            module: new CalculatorModule(_menuMode, _getSettings, _updateSettings),
            screenView: _screenView,
            announceHint: context.Announce ?? context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
