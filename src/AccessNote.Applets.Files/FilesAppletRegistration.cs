using System;

namespace AccessNote;

internal sealed class FilesAppletRegistration : IAppletRegistration
{
    private readonly FilesScreenView _screenView;

    public FilesAppletRegistration(FilesScreenView screenView)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new FilesApplet(
            shellView: context.ShellView,
            module: new FilesModule(),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
