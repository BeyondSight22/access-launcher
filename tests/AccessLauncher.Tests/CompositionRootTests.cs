using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AccessLauncher.Tests;

public class CompositionRootTests
{
    [Fact]
    public void Create_WithValidInputs_DoesNotThrow()
    {
        StaTestRunner.Run(() =>
        {
            var tempPath = Path.Combine(Path.GetTempPath(), $"accessnote_test_{Guid.NewGuid()}");
            try
            {
                var inputs = new MainWindowCompositionInputs
                {
                    Core = new MainWindowCoreInputs
                    {
                        Owner = new Window(),
                        DatabasePath = tempPath,
                        SettingsSession = new SettingsSession(new SettingsStorage(tempPath)),
                        Dispatcher = Dispatcher.CurrentDispatcher,
                    },
                    Shell = new MainWindowShellInputs
                    {
                        HomeScreenScreen = new Grid(),
                        AppletScreens = new Dictionary<AppletId, FrameworkElement>
                        {
                            { AppletId.Settings, new UserControl() },
                            { AppletId.DateTime, new UserControl() },
                            { AppletId.SystemMonitor, new UserControl() },
                            { AppletId.Contacts, new UserControl() },
                            { AppletId.MediaPlayer, new UserControl() },
                            { AppletId.MidiPlayer, new UserControl() },
                            { AppletId.AppLauncher, new UserControl() },
                            { AppletId.Files, new UserControl() },
                        },
                        HomeScreenList = new ListBox(),
                        StatusRegion = new Border(),
                        StatusText = new TextBlock(),
                        ShouldAnnounceStatusMessages = () => false,
                    },
                    Settings = new MainWindowSettingsInputs
                    {
                        SettingsCategories = SettingsOptionCatalog.Categories,
                        VisibleSettingsOptions = new ObservableCollection<string>(),
                        SettingsCategoryList = new ListBox(),
                        SettingsOptionsList = new ListBox(),
                        SettingsCategoryTitleText = new TextBlock(),
                        SettingsOptionHintText = new TextBlock(),
                        SettingsSaveButton = new Button(),
                        SettingsResetButton = new Button(),
                        SettingsBackButton = new Button(),
                    },
                    MenuActions = new MainWindowMenuActionsInputs
                    {
                        OpenApplet = _ => { },
                        ShowExitPrompt = () => { },
                    },
                    Navigation = new MainWindowNavigationInputs
                    {
                        ShowHomeScreen = (_, _) => { },
                        ReturnToHomeScreenFromSettings = () => { },
                    },
                    Exit = new MainWindowExitInputs
                    {
                        RestoreFocusForActiveScreen = () => { },
                        CloseWindow = () => { },
                    },
                    DateTime = new MainWindowDateTimeInputs { ScreenView = new DateTimeScreenView() },
                    MediaPlayer = new MainWindowMediaPlayerInputs { ScreenView = new MediaPlayerScreenView() },
                    MidiPlayer = new MainWindowMidiPlayerInputs { ScreenView = new MidiPlayerScreenView() },
                    SystemMonitor = new MainWindowSystemMonitorInputs { ScreenView = new SystemMonitorScreenView() },
                    AppLauncher = new MainWindowAppLauncherInputs { ScreenView = new AppLauncherScreenView() },
                    Contacts = new MainWindowContactsInputs { ScreenView = new ContactsScreenView() },
                    Files = new MainWindowFilesInputs { ScreenView = new FilesScreenView() },
                };

                var ex = Record.Exception(() => MainWindowCompositionRoot.Create(inputs));
                Assert.Null(ex);
            }
            finally
            {
                if (Directory.Exists(tempPath))
                    Directory.Delete(tempPath, recursive: true);
            }
        });
    }
}
