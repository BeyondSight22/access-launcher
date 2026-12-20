using System;

namespace AccessLauncher;

internal sealed class ToolsAppletRegistration : IAppletRegistration
{
    private readonly ToolsScreenView _screenView;
    private readonly Func<bool>? _menuMode;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public ToolsAppletRegistration(
        ToolsScreenView screenView,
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

        return new ToolsApplet(
            shellView: context.ShellView,
            module: new ToolsModule(_menuMode, _getSettings, _updateSettings),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
