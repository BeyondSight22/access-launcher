using System;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace AccessLauncher;

internal sealed class StatusAnnouncer
{
    private readonly TextBlock _statusText;
    private readonly Func<bool> _shouldRaiseLiveRegion;
    private readonly Func<AppSettings?>? _speechSettings;

    public StatusAnnouncer(TextBlock statusText, Func<bool> shouldRaiseLiveRegion,
        Func<AppSettings?>? speechSettings = null)
    {
        _statusText = statusText ?? throw new ArgumentNullException(nameof(statusText));
        _shouldRaiseLiveRegion = shouldRaiseLiveRegion ?? throw new ArgumentNullException(nameof(shouldRaiseLiveRegion));
        _speechSettings = speechSettings;
    }

    public void Announce(string message) => Announce(message, force: false);

    // For the startup greeting: always raise the live region,
    // even if status announcements are turned off in settings,
    // and raise it assertively so NVDA speaks it.
    public void AnnounceAlways(string message) => Announce(message, force: true);

    private void Announce(string message, bool force)
    {
        var normalizedMessage = AnnouncementTextPolicy.Normalize(message);

        // Voice guidance speaks every announcement with built-in
        // Windows speech, for use without a screen reader.
        if (_speechSettings?.Invoke() is { VoiceGuidanceEnabled: true } speech)
        {
            SpeechService.Speak(
                normalizedMessage, speech.SpeechVoice, speech.SpeechRate, speech.SpeechVolume);
        }
        _statusText.Text = normalizedMessage;

        // UI Automation calls must never crash the app: an
        // automation failure at startup (v0.20.20 report) left
        // Kenneth with an error box instead of the greeting.
        // The status text is already set, so NVDA can still
        // read it even if the automation calls fail.
        try
        {
            AutomationProperties.SetName(_statusText, normalizedMessage);
            if (force)
            {
                AutomationProperties.SetLiveSetting(_statusText, AutomationLiveSetting.Assertive);
            }

            if (!force && !_shouldRaiseLiveRegion())
            {
                return;
            }

            var peer = FrameworkElementAutomationPeer.FromElement(_statusText)
                       ?? FrameworkElementAutomationPeer.CreatePeerForElement(_statusText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch
        {
            // Announcement automation is best effort.
        }
    }
}
