using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace AccessLauncher;

// My Filing Cabinet as its own small Windows app, fifth of the
// small apps Network Launcher downloads and sets up. It runs
// the exact Files module Kenneth used in the launcher: Up and
// Down move through folders and files, Enter opens, .docx and
// .rtf files open in the chosen Word Processor (QUILL for All
// included), Backspace goes up one folder, Control N text
// files folder, Control D Access Documents, Control F search,
// F6 search box and list, F5 refresh, Delete twice Recycle
// Bin, F2 rename, Control C copy, Control X cut, Control V
// paste, Control Shift N new folder, Control B battery,
// Control comma My Filing Cabinet Settings (Classic O), F1 help,
// Escape clears search or closes My Filing Cabinet. Settings and
// the Word Processor choice come from the same shared
// settings database as the launcher. The in-launcher File
// Manager applet stays until Kenneth proves this standalone
// app, then it is replaced. No program sounds.
public partial class FileManagerMainWindow : Window
{
    private readonly FilesModule _module;
    private readonly SettingsStorage _settingsStorage;
    private AppSettings _settings;

    public FileManagerMainWindow()
    {
        _settingsStorage = new SettingsStorage(
            NoteStorage.GetDefaultDatabasePath());
        _settings = LoadSettingsSafely();

        InitializeComponent();

        var choiceApps = new ChoiceAppService(
            owner: this,
            getSettings: () => _settings,
            updateSettings: UpdateSettings,
            announce: Announce);
        _module = new FilesModule(
            openDocument: path => choiceApps.Open(
                ChoiceAppCategory.WordProcessor, path),
            menuMode: () => _settings.IsClassicMode,
            fileListLabels: () => _settings.FileListLabels,
            setFileListLabels: value =>
                UpdateSettings(s => s.FileListLabels = value));

        Loaded += (_, _) => _module.Enter(
            FilesScreen.CurrentFolderTextControl,
            FilesScreen.FilesListControl,
            FilesScreen.SearchBoxControl,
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
                "My Filing Cabinet. Up and Down move through folders " +
                "and files, Enter opens the selected folder or " +
                "file, and .docx and .rtf files open in your " +
                "chosen Word Processor, Backspace goes up one " +
                "folder, Control N opens the text files folder, " +
                "Control D opens the Access Documents folder, " +
                "Control F searches this folder and its " +
                "subfolders, F6 switches between search box and " +
                "list, F5 refreshes, Delete twice moves to the " +
                "Recycle Bin, F2 renames, Control C copies, " +
                "Control X cuts, Control V pastes here, Control " +
                "Shift N creates a new folder, Control B " +
                "announces battery status, Control comma opens " +
                "My Filing Cabinet Settings (Classic O), Escape " +
                "clears search or closes My Filing Cabinet.");
            e.Handled = true;
            return;
        }

        if (_module.HandleInput(e.Key, Keyboard.Modifiers))
        {
            e.Handled = true;
            return;
        }

        // Escape the module did not use (not searching, search
        // box not focused) closes the standalone app, the way
        // Escape returned Home in the launcher.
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
