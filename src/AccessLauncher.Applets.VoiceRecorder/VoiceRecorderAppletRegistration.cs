using System;

namespace AccessLauncher;

internal sealed class VoiceRecorderAppletRegistration : IAppletRegistration
{
    private readonly VoiceRecorderScreenView _screenView;

    public VoiceRecorderAppletRegistration(VoiceRecorderScreenView screenView)
    {
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
    }

    public IApplet Create(AppletRegistrationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new VoiceRecorderApplet(
            shellView: context.ShellView,
            module: new VoiceRecorderModule(),
            screenView: _screenView,
            announceHint: context.AnnounceHint,
            dispatcher: context.Dispatcher);
    }
}
