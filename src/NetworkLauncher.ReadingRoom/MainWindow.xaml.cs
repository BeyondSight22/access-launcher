using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace AccessLauncher;

// The Reading Room standalone window around the recovered
// BrowserModule. Keys same as the old Browser applet:
// Control L address, F6 cycles address, list, and page,
// Enter opens, Alt Left and Right back and forward, F5
// reload, Control D bookmark, Control B bookmarks,
// Control H history, Delete removes a bookmark or history
// entry, Control Home quick sites, Control T page title,
// Control comma settings, F1 help, Escape closes.
// Plain limit: basic pages and links, not a full browser.
public partial class TheReadingRoomMainWindow : Window
{
    private readonly BrowserModule _module;
    private readonly ReadingRoomSettings _settings =
        ReadingRoomSettings.Load();

    public TheReadingRoomMainWindow()
    {
        InitializeComponent();
        _module = new BrowserModule(
            () => false,
            () => _settings,
            update => { update(_settings); _settings.Save(); });
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) => _module.Enter(
            AddressBox, SitesList, StatusText, WebView, Announce);
    }

    private void Announce(string text)
    {
        AnnouncementText.Text = text;
        AutomationProperties.SetName(AnnouncementText, text);
        var peer = UIElementAutomationPeer.FromElement(AnnouncementText)
            ?? UIElementAutomationPeer.CreatePeerForElement(
                AnnouncementText);
        peer?.RaiseAutomationEvent(
            AutomationEvents.LiveRegionChanged);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Escape closes only outside the web page itself, so
        // NVDA browse-mode keys keep working on the page.
        if (e.Key == Key.Escape &&
            WebView.IsKeyboardFocusWithin != true)
        {
            Close();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.F1)
        {
            OnHelp(sender, e);
            e.Handled = true;
            return;
        }

        if (_module.HandleInput(e.Key, Keyboard.Modifiers))
        {
            e.Handled = true;
        }
    }

    private void Send(Key key, ModifierKeys mods = ModifierKeys.None) =>
        _module.HandleInput(key, mods);

    private void OnAddress(object s, RoutedEventArgs e) =>
        Send(Key.L, ModifierKeys.Control);
    private void OnBack(object s, RoutedEventArgs e) =>
        Send(Key.Left, ModifierKeys.Alt);
    private void OnForward(object s, RoutedEventArgs e) =>
        Send(Key.Right, ModifierKeys.Alt);
    private void OnReload(object s, RoutedEventArgs e) => Send(Key.F5);
    private void OnQuickSites(object s, RoutedEventArgs e) =>
        Send(Key.Home, ModifierKeys.Control);
    private void OnTitle(object s, RoutedEventArgs e) =>
        Send(Key.T, ModifierKeys.Control);
    private void OnSettings(object s, RoutedEventArgs e) =>
        Send(Key.OemComma, ModifierKeys.Control);
    private void OnBookmark(object s, RoutedEventArgs e) =>
        Send(Key.D, ModifierKeys.Control);
    private void OnShowBookmarks(object s, RoutedEventArgs e) =>
        Send(Key.B, ModifierKeys.Control);
    private void OnShowHistory(object s, RoutedEventArgs e) =>
        Send(Key.H, ModifierKeys.Control);
    private void OnExit(object s, RoutedEventArgs e) => Close();

    private void OnHelp(object s, RoutedEventArgs e) => Announce(
        "The Reading Room. Control L type an address or " +
        "search words, Enter opens it. F6 cycles address " +
        "box, quick sites list, and web page. Enter on a " +
        "quick site opens it. Alt Left back, Alt Right " +
        "forward, F5 reload. Control D bookmark this page, " +
        "Control B bookmarks, Control H history, Delete " +
        "removes a bookmark or history entry. Control Home " +
        "quick sites, Control T page title, Control comma " +
        "settings. Escape closes outside the page. Plain " +
        "limit: basic pages and links, not a full browser " +
        "replacement. YouTube and other heavy video and " +
        "social sites open in your real browser; The " +
        "Reading Room is for reading pages.");

    private void OnAbout(object s, RoutedEventArgs e)
    {
        var v = typeof(TheReadingRoomMainWindow).Assembly
            .GetName().Version;
        Announce(
            $"The Reading Room version {v?.ToString(3)}. " +
            "Kenneth's own browser small app. " +
            "Help people. Don't hurt people.");
    }
}
