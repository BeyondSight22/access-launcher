using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace AccessLauncher;

// Voice Recorder as its own small Windows app, second of the
// small apps Network Launcher downloads and sets up. It runs
// the exact applet module: R starts and stops recording, Up
// and Down move through recordings, Space, Enter, or P plays
// or stops, O or Control comma opens Voice Recorder Settings,
// Delete deletes (press twice to confirm), F5 refreshes,
// Escape stops recording or playback, or closes when idle.
// Recordings live in Documents\BrailleMER files\Recordings,
// shared with the launcher, and settings come from the same
// settings database. No program sounds.
public partial class VoiceRecorderMainWindow : Window
{
    private readonly VoiceRecorderModule _module;
    private readonly SettingsStorage _settingsStorage;
    private AppSettings _settings;

    public VoiceRecorderMainWindow()
    {
        _settingsStorage = new SettingsStorage(
            NoteStorage.GetDefaultDatabasePath());
        _settings = LoadSettingsSafely();
        _module = new VoiceRecorderModule(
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
            RecorderScreen.StatusTextControl,
            RecorderScreen.RecordingsListControl,
            Announce);
        PreviewKeyDown += OnPreviewKeyDown;
        Closing += (_, _) => _module.CanLeave();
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
                "Voice Recorder. R starts and stops recording, " +
                "Up and Down move through recordings, Space or P " +
                "plays or stops the selected recording, O Voice " +
                "Recorder Settings (Control comma too), Delete " +
                "deletes it, F5 refreshes, Escape stops recording " +
                "or playback, or closes Voice Recorder.");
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
