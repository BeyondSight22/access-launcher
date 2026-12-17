using System;

namespace AccessNote;

internal sealed class FilesAppletRegistration : IAppletRegistration
{
    private readonly FilesScreenView _screenView;
    private readonly Action<AppletId>? _openApplet;
    private readonly Func<bool>? _menuMode;

    public FilesAppletRegistration(
        FilesScreenView screenView,
        Action<AppletId>? openApplet = null,
        Func<bool>? menuMode = null)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _openApplet = openApplet;
        _menuMode = menuMode;
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new FilesApplet(
            shellView: context.ShellView,
            module: new FilesModule(_openApplet, _menuMode),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
