using System;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class SettingsStateCoordinator
{
    private readonly SettingsSession _settingsSession;
    private readonly HintAnnouncementPolicy _hintAnnouncementPolicy;
    private readonly ErrorNotifier _errorNotifier;
    private readonly Action<string> _announce;
    private readonly Action<string>? _announceAlways;

    public SettingsStateCoordinator(
        SettingsSession settingsSession,
        HintAnnouncementPolicy hintAnnouncementPolicy,
        ErrorNotifier errorNotifier,
        Action<string> announce,
        Action<string>? announceAlways = null)
    {
        _settingsSession = settingsSession;
        _hintAnnouncementPolicy = hintAnnouncementPolicy;
        _errorNotifier = errorNotifier;
        _announce = announce;
        _announceAlways = announceAlways;
    }

    public void TryLoadSettings()
    {
        var loadError = _settingsSession.LoadOrDefault();
        if (loadError != null)
        {
            _errorNotifier.ShowSettingsLoadError(loadError);
        }
    }

    // The startup greeting always plays, and after a short delay
    // so NVDA has finished announcing the window and focus first.
    // Announcing it immediately at load meant it was never heard.
    public void AnnounceGreeting(string message)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            (_announceAlways ?? _announce)(message);
        };
        timer.Start();
    }

    public void AnnounceHint(string message)
    {
        _hintAnnouncementPolicy.AnnounceIfEnabled(
            _settingsSession.Current.AnnounceHintsOnScreenOpen,
            _announce,
            message);
    }

}
