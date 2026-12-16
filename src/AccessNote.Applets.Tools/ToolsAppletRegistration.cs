using System;

namespace AccessNote;

internal sealed class ToolsAppletRegistration : IAppletRegistration
{
    private readonly ToolsScreenView _screenView;

    public ToolsAppletRegistration(ToolsScreenView screenView)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new ToolsApplet(
            shellView: context.ShellView,
            module: new ToolsModule(),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
