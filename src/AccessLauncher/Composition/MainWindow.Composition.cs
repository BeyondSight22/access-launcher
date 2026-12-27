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
                    { AppletId.Settings, SettingsScreen },
                    { AppletId.DateTime, DateTimeScreen },
                    { AppletId.AppLauncher, AppLauncherScreen },
                    { AppletId.MediaPlayer, MediaPlayerScreen },
                    { AppletId.MidiPlayer, MidiPlayerScreen },
                    { AppletId.SystemMonitor, SystemMonitorScreen },
                    { AppletId.Contacts, ContactsScreen },
                    { AppletId.Files, FilesScreen },
                },
                HomeScreenList = HomeScreenList,
                StatusRegion = StatusRegion,
                StatusText = StatusText,
                ShouldAnnounceStatusMessages = () => _settingsSession.Current.AnnounceStatusMessages,
                SpeechSettings = () => _settingsSession.Current,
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
            Exit = new MainWindowExitInputs
            {
                RestoreFocusForActiveScreen = () => _navigationController.RestoreFocusForActiveScreen(),
                CloseWindow = Close,
            },
            DateTime = new MainWindowDateTimeInputs
            {
                ScreenView = DateTimeScreen,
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
        };
    }
}
