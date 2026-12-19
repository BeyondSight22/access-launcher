using System;

namespace AccessLauncher;

internal sealed class ToolsAppletRegistration : IAppletRegistration
{
    private readonly ToolsScreenView _screenView;
    private readonly Func<bool>? _menuMode;

    public ToolsAppletRegistration(ToolsScreenView screenView, Func<bool>? menuMode = null)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _menuMode = menuMode;
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new ToolsApplet(
            shellView: context.ShellView,
            module: new ToolsModule(_menuMode),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
