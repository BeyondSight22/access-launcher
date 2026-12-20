using System;

namespace AccessLauncher;

internal sealed class FilesAppletRegistration : IAppletRegistration
{
    private readonly FilesScreenView _screenView;
    private readonly Action<AppletId>? _openApplet;
    private readonly Func<bool>? _menuMode;
    private readonly Func<string>? _fileListLabels;
    private readonly Action<string>? _setFileListLabels;

    public FilesAppletRegistration(
        FilesScreenView screenView,
        Action<AppletId>? openApplet = null,
        Func<bool>? menuMode = null,
        Func<string>? fileListLabels = null,
        Action<string>? setFileListLabels = null)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _openApplet = openApplet;
        _menuMode = menuMode;
        _fileListLabels = fileListLabels;
        _setFileListLabels = setFileListLabels;
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new FilesApplet(
            shellView: context.ShellView,
            module: new FilesModule(_openApplet, _menuMode, _fileListLabels, _setFileListLabels),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
