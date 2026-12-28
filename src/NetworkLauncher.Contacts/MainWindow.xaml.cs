using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace AccessLauncher;

// Contacts as its own small Windows app under Additional
// apps, fourth of the small apps Network Launcher downloads
// and sets up. Those apps shall not be applets, so there is
// no in-launcher Contacts applet. It runs the exact Contacts
// module Kenneth used before: Control N new contact, Control
// S save, Control F search, Control I import, Control E
// export, Delete removes the selected contact from the list
// (with a confirm message), F6 cycles list, form, and
// actions, F1 help, Escape or Back closes My People.
// Contacts live in the same shared database the launcher
// used, so existing contacts carry over. No program sounds.
public partial class ContactsMainWindow : Window
{
    private readonly ContactsModule _module;

    public ContactsMainWindow()
    {
        InitializeComponent();
        _module = new ContactsModule(
            storage: new ContactStorage(
                NoteStorage.GetDefaultDatabasePath()),
            screenView: ContactsScreen,
            announce: Announce,
            dispatcher: Dispatcher,
            closeContacts: Close);
        // Enter announces how many contacts are shown; the
        // window title says Contacts, so no second announcement
        // to cancel the first.
        Loaded += (_, _) => _module.Enter();
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F1 && Keyboard.Modifiers == ModifierKeys.None)
        {
            Announce(
                "My People. Control N new contact, Control S save, " +
                "Control F search, Control I import, Control E " +
                "export, Delete removes the selected contact, " +
                "F6 switches between the contacts list, the " +
                "contact form, and the actions, Escape closes " +
                "My People.");
            e.Handled = true;
            return;
        }

        if (_module.HandleInput(e.Key, Keyboard.Modifiers))
        {
            e.Handled = true;
        }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        try
        {
    AutomationProperties.SetName(AnnouncementText, message);
            var peer = FrameworkElementAutomationPeer.FromElement(AnnouncementText)
                       ?? FrameworkElementAutomationPeer.CreatePeerForElement(
                           AnnouncementText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch
        {
            // Announcement automation is best effort; never crash.
        }
    }
}
