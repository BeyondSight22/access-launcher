using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class MainWindowCompositionInputs
{
    public required MainWindowCoreInputs Core { get; init; }
    public required MainWindowShellInputs Shell { get; init; }
    public required MainWindowSettingsInputs Settings { get; init; }
    public required MainWindowMenuActionsInputs MenuActions { get; init; }
    public required MainWindowNavigationInputs Navigation { get; init; }
    public required MainWindowExitInputs Exit { get; init; }
    public required MainWindowDateTimeInputs DateTime { get; init; }
    public required MainWindowMediaPlayerInputs MediaPlayer { get; init; }
    public required MainWindowMidiPlayerInputs MidiPlayer { get; init; }
    public required MainWindowSystemMonitorInputs SystemMonitor { get; init; }
    public required MainWindowAppLauncherInputs AppLauncher { get; init; }
    public required MainWindowContactsInputs Contacts { get; init; }
    public required MainWindowFilesInputs Files { get; init; }
}

internal sealed class MainWindowCoreInputs
{
    public required Window Owner { get; init; }
    public required string DatabasePath { get; init; }
    public required SettingsSession SettingsSession { get; init; }
    public required Dispatcher Dispatcher { get; init; }
}

internal sealed class MainWindowShellInputs
{
    public required FrameworkElement HomeScreenScreen { get; init; }
    public required Dictionary<AppletId, FrameworkElement> AppletScreens { get; init; }
    public required ListBox HomeScreenList { get; init; }
    public required FrameworkElement StatusRegion { get; init; }
    public required TextBlock StatusText { get; init; }
    public required Func<bool> ShouldAnnounceStatusMessages { get; init; }
    public Func<AppSettings?>? SpeechSettings { get; init; }
}

internal sealed class MainWindowSettingsInputs
{
    public required IReadOnlyList<string> SettingsCategories { get; init; }
    public required ObservableCollection<string> VisibleSettingsOptions { get; init; }
    public required ListBox SettingsCategoryList { get; init; }
    public required ListBox SettingsOptionsList { get; init; }
    public required TextBlock SettingsCategoryTitleText { get; init; }
    public required TextBlock SettingsOptionHintText { get; init; }
    public required Button SettingsSaveButton { get; init; }
    public required Button SettingsResetButton { get; init; }
    public required Button SettingsBackButton { get; init; }
}

internal sealed class MainWindowMenuActionsInputs
{
    public required Action<AppletId> OpenApplet { get; init; }
    public required Action ShowExitPrompt { get; init; }
}

internal sealed class MainWindowNavigationInputs
{
    public required Action<int, bool> ShowHomeScreen { get; init; }
    public required Action ReturnToHomeScreenFromSettings { get; init; }
}

internal sealed class MainWindowExitInputs
{
    public required Action RestoreFocusForActiveScreen { get; init; }
    public required Action CloseWindow { get; init; }
}

internal sealed class MainWindowDateTimeInputs
{
    public required DateTimeScreenView ScreenView { get; init; }
}

internal sealed class MainWindowMediaPlayerInputs
{
    public required MediaPlayerScreenView ScreenView { get; init; }
}

internal sealed class MainWindowMidiPlayerInputs
{
    public required MidiPlayerScreenView ScreenView { get; init; }
}

internal sealed class MainWindowSystemMonitorInputs
{
    public required SystemMonitorScreenView ScreenView { get; init; }
}

internal sealed class MainWindowAppLauncherInputs
{
    public required AppLauncherScreenView ScreenView { get; init; }
}

internal sealed class MainWindowContactsInputs
{
    public required ContactsScreenView ScreenView { get; init; }
}

internal sealed class MainWindowFilesInputs
{
    public required FilesScreenView ScreenView { get; init; }
}
