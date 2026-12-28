using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace AccessLauncher;

// Calendar as its own small Windows app, third of the small
// apps Network Launcher downloads and sets up. It runs the
// exact applet module: Left and Right move a day, Up and Down
// move a week, Page Up and Page Down change month, Home goes
// to today, Enter hears the day's events, Control N adds an
// event, Delete removes an event (twice to confirm by
// default), F6 switches between days and events, T announces
// today, Control comma opens When Is It Settings (Classic O),
// Escape closes. Events live in
// Documents\BrailleMER files\Calendar data, shared with the
// launcher, and settings come from the same settings database.
// No program sounds.
public partial class CalendarMainWindow : Window
{
    private readonly CalendarModule _module;
    private readonly SettingsStorage _settingsStorage;
    private AppSettings _settings;

    public CalendarMainWindow()
    {
        _settingsStorage = new SettingsStorage(
            NoteStorage.GetDefaultDatabasePath());
        _settings = LoadSettingsSafely();
        _module = new CalendarModule(
            new CalendarEventStorage(
                NoteStorage.GetDefaultDatabasePath()),
            menuMode: () => _settings.IsClassicMode,
            standalone: true,
            getSettings: () => _settings,
            updateSettings: update =>
            {
                update(_settings);
                try
                {
                    _settingsStorage.SaveSettings(_settings);
                }
                catch
                {
                    // Settings still apply for this run even if
                    // the shared database cannot be written.
                }
            });

        InitializeComponent();
        Loaded += (_, _) => _module.Enter(
            CalendarScreen.MonthYearHeaderControl,
            CalendarScreen.DayCellsListControl,
            CalendarScreen.SelectedDateTextControl,
            CalendarScreen.EventsListControl,
            CalendarScreen.EventDetailTextControl,
            Announce);
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private AppSettings LoadSettingsSafely()
    {
        try
        {
            return _settingsStorage.LoadSettings();
        }
        catch
        {
            return AppSettings.CreateDefault();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var modifiers = Keyboard.Modifiers;
        if (e.Key == Key.F1)
        {
            Announce(
                "When Is It. Left and Right move a day, Up and Down " +
                "move a week, Page Up and Page Down change month, " +
                "Home goes to today, Enter hears the day's events, " +
                "Control N adds an event, Delete removes an event, " +
                "F6 switches between days and events, T announces " +
                "today, Control comma When Is It Settings, Escape " +
                "closes When Is It.");
            e.Handled = true;
            return;
        }

        if (_module.HandleInput(e.Key, modifiers))
        {
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            Close();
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
