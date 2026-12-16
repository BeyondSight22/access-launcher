using System;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace AccessNote;

internal sealed class StatusAnnouncer
{
    private readonly TextBlock _statusText;
    private readonly Func<bool> _shouldRaiseLiveRegion;

    public StatusAnnouncer(TextBlock statusText, Func<bool> shouldRaiseLiveRegion)
    {
        _statusText = statusText ?? throw new ArgumentNullException(nameof(statusText));
        _shouldRaiseLiveRegion = shouldRaiseLiveRegion ?? throw new ArgumentNullException(nameof(shouldRaiseLiveRegion));
    }

    public void Announce(string message) => Announce(message, force: false);

    // For the startup greeting: always raise the live region,
    // even if status announcements are turned off in settings,
    // and raise it assertively so NVDA speaks it.
    public void AnnounceAlways(string message) => Announce(message, force: true);

    private void Announce(string message, bool force)
    {
        var normalizedMessage = AnnouncementTextPolicy.Normalize(message);
        _statusText.Text = normalizedMessage;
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
}
