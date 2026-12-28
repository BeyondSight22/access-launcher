using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace AccessLauncher;

// My Mailbox standalone window around recovered MailModule.
// Keys same as old applet: F6 cycle, Enter folder/message,
// Control N compose, Control R reply, Control F search,
// Control A save attachments, Delete, F5 refresh,
// Control comma settings, F1 help, Escape closes.
public partial class MyMailboxMainWindow : Window
{
    private readonly MailModule _module;
    private MailLocalSettings _settings = MailLocalSettings.Load();
    public MyMailboxMainWindow()
    {
        InitializeComponent();
        _module = new MailModule(() => false, () => _settings,
            update => { update(_settings); _settings.Save(); });
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) => _module.Enter(FoldersList, MessagesList, BodyBox, StatusText, Announce);
    }
    private void Announce(string text)
    {
        AnnouncementText.Text = text;
        AutomationProperties.SetName(AnnouncementText, text);
        var peer = UIElementAutomationPeer.FromElement(AnnouncementText)
            ?? UIElementAutomationPeer.CreatePeerForElement(AnnouncementText);
        peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Close(); e.Handled = true; return; }
        if (e.Key == Key.F1) { OnHelp(sender, e); e.Handled = true; return; }
        if (_module.HandleInput(e.Key, Keyboard.Modifiers)) e.Handled = true;
    }
    private void Send(Key key, ModifierKeys mods = ModifierKeys.None) => _module.HandleInput(key, mods);
    private void OnCompose(object s, RoutedEventArgs e) => Send(Key.N, ModifierKeys.Control);
    private void OnReply(object s, RoutedEventArgs e) => Send(Key.R, ModifierKeys.Control);
    private void OnRefresh(object s, RoutedEventArgs e) => Send(Key.F5);
    private void OnSearch(object s, RoutedEventArgs e) => Send(Key.F, ModifierKeys.Control);
    private void OnAttachments(object s, RoutedEventArgs e) => Send(Key.A, ModifierKeys.Control);
    private void OnDelete(object s, RoutedEventArgs e) => Send(Key.Delete);
    private void OnSetup(object s, RoutedEventArgs e) => _module.SetupAccount();
    private void OnSettings(object s, RoutedEventArgs e) => Send(Key.OemComma, ModifierKeys.Control);
    private void OnExit(object s, RoutedEventArgs e) => Close();
    private void OnHelp(object s, RoutedEventArgs e) => Announce("My Mailbox. F6 cycles folders, messages, and message text. Enter on a folder loads it, Enter on a message reads it. Control N compose, Control R reply, Control A save attachments, Control F search this folder, Delete deletes, F5 refresh, Control comma settings. Escape closes. Plain limit: app password sign-in only; Gmail browser OAuth sign-in is not supported.");
    private void OnAbout(object s, RoutedEventArgs e)
    {
        var v = typeof(MyMailboxMainWindow).Assembly.GetName().Version;
        Announce($"My Mailbox version {v?.ToString(3)}. Kenneth's own mail small app. Help people. Don't hurt people.");
    }
}
