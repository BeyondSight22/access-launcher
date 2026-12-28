using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace AccessLauncher;

// Media Player as its own small Windows app, seventh of the
// small apps Network Launcher downloads and sets up. Kenneth
// directed 2026-12-27: "Make media player it's own small
// app." (He first said remove it, then corrected himself:
// MIDI Player was the one to remove.) It runs the exact
// Media Player module Kenneth used in the launcher: tracks
// from Music and Recordings, Enter or Space play/pause, N
// next, L previous, S stop, Left/Right seek 10 seconds,
// Plus/Minus volume, M mute, T track info, P play a file,
// Control comma Media Player Settings (Classic O), F5
// refresh, F1 help, Escape closes. Settings come from the
// same shared settings database as the launcher. The
// in-launcher applet stays until Kenneth proves this
// standalone app, then it is replaced. No program sounds.
public partial class MediaPlayerMainWindow : Window
{
    private readonly MediaPlayerModule _module;
    private readonly SettingsStorage _settingsStorage;
    private AppSettings _settings;

    public MediaPlayerMainWindow()
    {
        _settingsStorage = new SettingsStorage(
            NoteStorage.GetDefaultDatabasePath());
        _settings = LoadSettingsSafely();

        InitializeComponent();

        _module = new MediaPlayerModule(
            getSettings: () => _settings,
            updateSettings: UpdateSettings);

        Loaded += (_, _) => _module.Enter(
            MediaPlayerScreen.TrackTitleTextControl,
            MediaPlayerScreen.ArtistTextControl,
            MediaPlayerScreen.ProgressTextControl,
            MediaPlayerScreen.VolumeTextControl,
            MediaPlayerScreen.PlaybackStateTextControl,
            MediaPlayerScreen.PlaylistListControl,
            Announce);
        PreviewKeyDown += OnPreviewKeyDown;
        Closing += (_, _) => _module.Stop();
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

    private void UpdateSettings(Action<AppSettings> update)
    {
        update(_settings);
        try
        {
            _settingsStorage.SaveSettings(_settings);
        }
        catch
        {
            // Settings still apply for this run even if the
            // shared database cannot be written.
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F1 && Keyboard.Modifiers == ModifierKeys.None)
        {
            Announce(
                "Media Player. Tracks come from your Music " +
                "folder and your Recordings folder. Enter or " +
                "Space plays or pauses, N next, L previous, " +
                "S stop, Left and Right seek 10 seconds, " +
                "Plus and Minus volume, M mute, T track " +
                "info, P play a file, Control comma Media " +
                "Player Settings (Classic O), F5 refresh " +
                "playlist, Escape closes Media Player.");
            e.Handled = true;
            return;
        }

        if (_module.HandleInput(e.Key, Keyboard.Modifiers))
        {
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape &&
            Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            Close();
        }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        try
        {
            AutomationProperties.SetName(AnnouncementText, message);
            var peer = FrameworkElementAutomationPeer.FromElement(
                           AnnouncementText)
                       ?? FrameworkElementAutomationPeer
                           .CreatePeerForElement(AnnouncementText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch
        {
            // Announcement automation is best effort; never crash.
        }
    }
}
