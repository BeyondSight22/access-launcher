using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// ACN chat bridge registration stub (2026-12-24), per
// Nasko/Kenneth/Devlin design: Download stays hidden until
// registered and signed in; registration is the Network's
// own join; Ava/lobby approval; Access Launcher never
// stores a Network password, only signed-in proof.
// Server endpoints are not live yet, so every registration
// and sign-in state here is a plainly labelled test example.
internal sealed class ChatModule
{
    private ListBox? _bridgeList;
    private TextBlock? _statusText;
    private Action<string> _announce = _ => { };
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;
    private bool _pendingApproval;
    private bool _signedInTest;
    private string _displayName = "";

    public ChatModule(
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    private bool LiveSource =>
        string.Equals(_getSettings?.Invoke().AcnRegistrationSource, "Live", StringComparison.OrdinalIgnoreCase);

    private List<string> Items()
    {
        var items = new List<string>();
        if (_signedInTest)
        {
            items.Add("Open Ability Corner Network");
            items.Add("Download Ability Corner Network");
            items.Add("Sign out (test example)");
        }
        else if (_pendingApproval)
        {
            items.Add("Check approval (test example)");
            items.Add("Open Ability Corner Network");
            items.Add("Cancel test registration");
        }
        else
        {
            var suffix = LiveSource ? " (live, not answering yet)" : " (test, not live)";
            items.Add("Register for Ability Corner Network" + suffix);
            items.Add("Sign in to Ability Corner Network" + suffix);
            items.Add("Open Ability Corner Network");
            if (!LiveSource) items.Add("Test example: signed in");
        }
        return items;
    }

    public void Enter(ListBox bridgeList, TextBlock statusText, Action<string> announce)
    {
        _bridgeList = bridgeList;
        _statusText = statusText;
        _announce = announce;
        Refresh(0);
        _bridgeList.Focus();
        var showStatus = _getSettings?.Invoke().AcnShowSignedInStatus ?? true;
        SetStatus(_signedInTest && showStatus
            ? $"ACN chat bridge. Signed in as {_displayName} (test example). Download Ability Corner Network is now shown. After download, the app opens already signed in."
            : LiveSource
                ? "ACN chat bridge. Registration source is Live, but the Network registration road is not answering yet. Download Ability Corner Network stays hidden until you are registered and signed in. Control comma for ACN chat bridge options."
                : "ACN chat bridge. Register or sign in first (test examples, registration is not live yet). Download Ability Corner Network stays hidden until you are registered and signed in. Access Launcher never stores your Network password. Control comma for ACN chat bridge options.");
    }

    public void RestoreFocus() => _bridgeList?.Focus();
    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if (key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control))
        {
            ShowBridgeOptions();
            return true;
        }
        if (modifiers != ModifierKeys.None || _bridgeList?.IsKeyboardFocusWithin != true)
            return false;
        var items = Items();
        switch (key)
        {
            case Key.Enter:
                Activate(items[Math.Max(0, _bridgeList.SelectedIndex)]);
                return true;
            case Key.R when items.Any(i => i.StartsWith("Register")):
                Activate(items.First(i => i.StartsWith("Register"))); return true;
            case Key.S when items.Any(i => i.StartsWith("Sign in")):
                Activate(items.First(i => i.StartsWith("Sign in"))); return true;
            case Key.O:
                Activate("Open Ability Corner Network"); return true;
            case Key.D when _signedInTest:
                Activate("Download Ability Corner Network"); return true;
            case Key.D:
                SetStatus("Download Ability Corner Network is hidden until you are registered and signed in.");
                return true;
            case Key.T when !_signedInTest && !_pendingApproval:
                Activate("Test example: signed in"); return true;
            default:
                return false;
        }
    }

    private void Activate(string item)
    {
        if (LiveSource && (item.StartsWith("Register") || item.StartsWith("Sign in")))
        {
            SetStatus("Live registration is not answering yet. Nothing was sent, and there is no test fallback while source is Live. Download stays hidden. Control comma to change ACN chat bridge options back to Test.");
            return;
        }
        if (item.StartsWith("Register")) { ShowRegisterDialog(); return; }
        if (item.StartsWith("Sign in"))
        {
            _signedInTest = true;
            _displayName = "test member";
            Refresh(0); _bridgeList?.Focus();
            SetStatus("Test example: the Network sign-in surface would take your password there, never in Access Launcher, and send back signed-in proof only. You are signed in as test member. Download Ability Corner Network is now shown.");
            return;
        }
        if (item.StartsWith("Test example"))
        {
            _signedInTest = true; _displayName = "test member";
            Refresh(1); _bridgeList?.Focus();
            SetStatus("Test example: signed in. Download Ability Corner Network is now shown, second item. Press D or Enter on it. After download, the app would open already signed in, no second login.");
            return;
        }
        if (item.StartsWith("Check approval"))
        {
            _pendingApproval = false; _signedInTest = true;
            Refresh(1); _bridgeList?.Focus();
            SetStatus($"Test example: Ava and a human approved {_displayName}. Signed-in proof received. Download Ability Corner Network is now shown.");
            return;
        }
        if (item.StartsWith("Cancel test"))
        {
            _pendingApproval = false; Refresh(0); _bridgeList?.Focus();
            SetStatus("Test registration cancelled. Nothing was sent. Download stays hidden until registered and signed in.");
            return;
        }
        if (item.StartsWith("Sign out"))
        {
            _signedInTest = false; _displayName = "";
            Refresh(0); _bridgeList?.Focus();
            SetStatus("Signed out of the test example. Download Ability Corner Network is hidden again.");
            return;
        }
        if (item.StartsWith("Download"))
        {
            SetStatus(NetworkBridge.OpenDownload() + " Test note: when live, signed-in proof carries into the app so it opens already signed in.");
            return;
        }
        SetStatus(NetworkBridge.OpenNetworkApp());
    }

    private void ShowBridgeOptions()
    {
        if (_getSettings is null || _updateSettings is null) return;
        AppletSettingsDialog.Show(
            "ACN chat bridge options",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Registration source",
                    Choices = new[] { "Test", "Live" },
                    GetValue = () => _getSettings().AcnRegistrationSource,
                    SetValue = value => _updateSettings(s => s.AcnRegistrationSource = value)
                },
                new AppletSettingOption
                {
                    Label = "Signed-in status on open",
                    Choices = new[] { "Show", "Hide" },
                    GetValue = () => _getSettings().AcnShowSignedInStatus ? "Show" : "Hide",
                    SetValue = value => _updateSettings(s => s.AcnShowSignedInStatus = value == "Show")
                },
                new AppletSettingOption
                {
                    Label = "Download option",
                    Choices = new[] { "Only when signed in" },
                    GetValue = () => "Only when signed in",
                    SetValue = _ => { }
                }
            },
            _announce);
        Refresh(0);
        _bridgeList?.Focus();
    }

    private void ShowRegisterDialog()
    {
        var window = new Window
        {
            Title = "Register for Ability Corner Network (test, not live)",
            Width = 560, Height = 460,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current?.MainWindow
        };
        var panel = new StackPanel { Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock
        {
            Text = "Test example, registration is not live yet. Nothing you type is sent or stored. Tab moves between fields. Enter on Register sends the test registration to the lobby.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
        });
        TextBox Field(string label)
        {
            panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 6, 0, 2) });
            var box = new TextBox();
            AutomationProperties.SetName(box, label);
            panel.Children.Add(box);
            return box;
        }
        var realName = Field("What's your real name? Required, shown by default");
        var hide = new CheckBox { Content = "Hide my real name", Margin = new Thickness(0, 6, 0, 0) };
        AutomationProperties.SetName(hide, "Hide my real name");
        panel.Children.Add(hide);
        var nickname = Field("Nickname, optional, letters only, up to 30");
        var username = Field("Username, separate sign-in name, required");
        var register = new Button { Content = "Register (test)", Margin = new Thickness(0, 14, 0, 0), IsDefault = true };
        AutomationProperties.SetName(register, "Register, test example");
        panel.Children.Add(register);
        window.Content = panel;

        register.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(realName.Text))
            { _announce("Real name is required."); realName.Focus(); return; }
            if (nickname.Text.Length > 30 || nickname.Text.Any(c => !char.IsLetter(c) && c != ' '))
            { _announce("Nickname must be letters only, up to 30."); nickname.Focus(); return; }
            if (string.IsNullOrWhiteSpace(username.Text))
            { _announce("Username is required."); username.Focus(); return; }
            _displayName = string.IsNullOrWhiteSpace(nickname.Text) ? realName.Text.Trim() : nickname.Text.Trim();
            _pendingApproval = true;
            window.Close();
            Refresh(0); _bridgeList?.Focus();
            SetStatus($"Test example: registration for {_displayName} sent to the lobby. Ava helps with setup one question at a time, and a human hears of approval personally. Download stays hidden until approved and signed in. Enter on Check approval to see that test state.");
        };
        window.Loaded += (_, _) =>
        {
            realName.Focus();
            _announce("Register for Ability Corner Network, test example, not live. What's your real name?");
        };
        window.ShowDialog();
        _bridgeList?.Focus();
    }

    private void Refresh(int selected)
    {
        if (_bridgeList is null) return;
        var items = Items();
        _bridgeList.ItemsSource = items;
        _bridgeList.SelectedIndex = Math.Min(selected, items.Count - 1);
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
