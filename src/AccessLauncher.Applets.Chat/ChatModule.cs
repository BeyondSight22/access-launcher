using System;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// ACN chat bridge: strictly the Ability Corner Network
// hand-off, per Nasko's ruling (2026-12-18) and Kenneth's
// direction (2026-12-22). No local chat. Access Launcher
// launches or brings forward the Network's own Windows app,
// or offers its official download. Sign-in happens only in
// the Network app; Access Launcher never sees or stores a
// Network username or password.
internal sealed class ChatModule
{
    private ListBox? _bridgeList;
    private TextBlock? _statusText;
    private Action<string> _announce = _ => { };

    private static readonly string[] BridgeItems =
    [
        "Open Ability Corner Network",
        "Download Ability Corner Network"
    ];

    public void Enter(
        ListBox bridgeList,
        TextBlock statusText,
        Action<string> announce)
    {
        _bridgeList = bridgeList;
        _statusText = statusText;
        _announce = announce;
        _bridgeList.ItemsSource = BridgeItems;
        _bridgeList.SelectedIndex = 0;
        _bridgeList.Focus();
        SetStatus(NetworkBridge.IsInstalled()
            ? "ACN chat bridge. Enter on Open Ability Corner Network to go to Message Central in the Network app, signing in there."
            : "ACN chat bridge. Ability Corner Network is not installed yet. Enter on Download Ability Corner Network to get it, then open it from here.");
    }

    public void RestoreFocus() => _bridgeList?.Focus();

    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if (modifiers != ModifierKeys.None ||
            _bridgeList?.IsKeyboardFocusWithin != true)
        {
            return false;
        }

        switch (key)
        {
            case Key.Enter:
                Activate(_bridgeList.SelectedIndex);
                return true;
            case Key.O:
                _bridgeList.SelectedIndex = 0;
                Activate(0);
                return true;
            case Key.D:
                _bridgeList.SelectedIndex = 1;
                Activate(1);
                return true;
            default:
                return false;
        }
    }

    private void Activate(int index)
    {
        SetStatus(index == 1
            ? NetworkBridge.OpenDownload()
            : NetworkBridge.OpenNetworkApp());
    }

    private void SetStatus(string message)
    {
        if (_statusText is not null)
        {
            _statusText.Text = message;
            AutomationProperties.SetName(_statusText, message);
            var peer = FrameworkElementAutomationPeer.FromElement(_statusText)
                       ?? FrameworkElementAutomationPeer.CreatePeerForElement(_statusText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        _announce(message);
    }
}
