using System.Windows;

namespace AccessLauncher;

public partial class MainWindow
{
    private MainWindowCompositionInputs CreateCompositionInputs(string databasePath)
    {
        return new MainWindowCompositionInputs
        {
            Core = new MainWindowCoreInputs
            {
                Owner = this,
                DatabasePath = databasePath,
                SettingsSession = _settingsSession,
                Dispatcher = Dispatcher,
            },
            Shell = new MainWindowShellInputs
            {
                HomeScreenScreen = HomeScreenScreen,
                AppletScreens = new Dictionary<AppletId, FrameworkElement>
                {
                    { AppletId.Notes, NotesScreen },
                    { AppletId.Settings, SettingsScreen },
                    { AppletId.DateTime, DateTimeScreen },
                    { AppletId.Calculator, CalculatorScreen },
                    { AppletId.AppLauncher, AppLauncherScreen },
                    { AppletId.MediaPlayer, MediaPlayerScreen },
                    { AppletId.MidiPlayer, MidiPlayerScreen },
                    { AppletId.SystemMonitor, SystemMonitorScreen },
                    { AppletId.Contacts, ContactsScreen },
                    { AppletId.Calendar, CalendarScreen },
                    { AppletId.Files, FilesScreen },
                    { AppletId.Browser, BrowserScreen },
                    { AppletId.VoiceRecorder, VoiceRecorderScreen },
                    { AppletId.Chat, ChatScreen },
                    { AppletId.Mail, MailScreen },
                    { AppletId.Tools, ToolsScreen },
                    { AppletId.BrailleDisplayMode, BrailleScreen },
                },
                HomeScreenList = HomeScreenList,
                StatusRegion = StatusRegion,
                StatusText = StatusText,
                ShouldAnnounceStatusMessages = () => _settingsSession.Current.AnnounceStatusMessages,
                SpeechSettings = () => _settingsSession.Current,
            },
            Notes = new MainWindowNotesInputs
            {
                VisibleNotes = NotesScreen.VisibleNotes,
                NotesList = NotesScreen.NotesListControl,
                NoteSearchBox = NotesScreen.NoteSearchBoxControl,
                EditorTextBox = NotesScreen.EditorTextBoxControl,
                EditorTitleText = NotesScreen.EditorTitleTextControl,
                ShouldConfirmDeleteNote = () => _settingsSession.Current.ConfirmBeforeDeleteNote,
                GetStatusText = () => StatusText.Text,
            },
            Settings = new MainWindowSettingsInputs
            {
                SettingsCategories = _settingsCategories,
                VisibleSettingsOptions = SettingsScreen.VisibleSettingsOptions,
                SettingsCategoryList = SettingsScreen.SettingsCategoryListControl,
                SettingsOptionsList = SettingsScreen.SettingsOptionsListControl,
                SettingsCategoryTitleText = SettingsScreen.SettingsCategoryTitleTextControl,
                SettingsOptionHintText = SettingsScreen.SettingsOptionHintTextControl,
                SettingsSaveButton = SettingsScreen.SettingsSaveButtonControl,
                SettingsResetButton = SettingsScreen.SettingsResetButtonControl,
                SettingsBackButton = SettingsScreen.SettingsBackButtonControl,
            },
            MenuActions = new MainWindowMenuActionsInputs
            {
                OpenApplet = appletId => _navigationController.OpenApplet(appletId),
                ShowExitPrompt = () => _navigationController.ShowExitPrompt(),
            },
            Navigation = new MainWindowNavigationInputs
            {
                ShowHomeScreen = (index, announce) => _navigationController.ShowHomeScreen(index, announce),
                ReturnToHomeScreenFromSettings = () => _navigationController.ReturnToHomeScreenFromSettings(),
            },
            Startup = new MainWindowStartupInputs
            {
                GetStartScreen = () => _settingsSession.Current.StartScreen,
                TryLoadPersistedNotes = () => _notesEventController.TryLoadPersistedNotes(),
            },
            Exit = new MainWindowExitInputs
            {
                TryPersistNotes = () => _notesEventController.TryPersistNotes(),
                RestoreFocusForActiveScreen = () => _navigationController.RestoreFocusForActiveScreen(),
                CloseWindow = Close,
            },
            DateTime = new MainWindowDateTimeInputs
            {
                ScreenView = DateTimeScreen,
            },
            Calculator = new MainWindowCalculatorInputs
            {
                ScreenView = CalculatorScreen,
            },
            MediaPlayer = new MainWindowMediaPlayerInputs
            {
                ScreenView = MediaPlayerScreen,
            },
            MidiPlayer = new MainWindowMidiPlayerInputs
            {
                ScreenView = MidiPlayerScreen,
            },
            SystemMonitor = new MainWindowSystemMonitorInputs
            {
                ScreenView = SystemMonitorScreen,
            },
            Calendar = new MainWindowCalendarInputs
            {
                ScreenView = CalendarScreen,
            },
            AppLauncher = new MainWindowAppLauncherInputs
            {
                ScreenView = AppLauncherScreen,
            },
            Contacts = new MainWindowContactsInputs
            {
                ScreenView = ContactsScreen,
            },
            Files = new MainWindowFilesInputs
            {
                ScreenView = FilesScreen,
            },
            Browser = new MainWindowBrowserInputs
            {
                ScreenView = BrowserScreen,
            },
            VoiceRecorder = new MainWindowVoiceRecorderInputs
            {
                ScreenView = VoiceRecorderScreen,
            },
            Chat = new MainWindowChatInputs
            {
                ScreenView = ChatScreen,
            },
            Mail = new MainWindowMailInputs
            {
                ScreenView = MailScreen,
            },
            Tools = new MainWindowToolsInputs
            {
                ScreenView = ToolsScreen,
            },
            Braille = new MainWindowBrailleInputs
            {
                ScreenView = BrailleScreen,
            },
        };
    }
}
