using System.Collections.Generic;

namespace AccessLauncher;

internal static class FlowFeatureFactory
{
    public static ScreenRouter CreateScreenRouter(
        HomeScreenModule mainMenuModule,
        AppletRegistry appletRegistry,
        System.Action<AppletId>? onAppletOpened = null)
    {
        return new ScreenRouter(
            appletRegistry: appletRegistry,
            showHomeScreen: mainMenuModule.ShowHomeScreen,
            restoreHomeScreenFocus: mainMenuModule.RestoreFocus,
            onAppletOpened: onAppletOpened);
    }

    public static StartupFlowCoordinator CreateStartupFlowCoordinator(
        MainWindowShellInputs shell,
        MainWindowSettingsInputs settings,
        IReadOnlyList<HomeScreenEntry> mainMenuEntries,
        SettingsStateCoordinator settingsState,
        ScreenRouter screenRouter,
        SettingsModule settingsModule,
        Action applyTheme)
    {
        var shellStartupBinder = new ShellStartupBinder(
            mainMenuList: shell.HomeScreenList,
            settingsCategoryList: settings.SettingsCategoryList,
            settingsOptionsList: settings.SettingsOptionsList,
            mainMenuEntries: mainMenuEntries,
            settingsCategories: settings.SettingsCategories,
            visibleSettingsOptions: settings.VisibleSettingsOptions,
            rebuildSettingsOptions: settingsModule.RebuildOptions);
        var host = new StartupHost(
            loadSettings: settingsState.TryLoadSettings,
            applyTheme: applyTheme,
            prepareShellUi: shellStartupBinder.PrepareShellUi,
            showHomeScreen: () => screenRouter.ShowHomeScreen(0, shouldAnnounce: false),
            announceHomeScreenHint: () => settingsState.AnnounceGreeting(GetHomeScreenDefaultHint(mainMenuEntries)));
        return new StartupFlowCoordinator(host);
    }

    public static ExitFlowCoordinator CreateExitFlowCoordinator(
        MainWindowExitInputs exit,
        StatusAnnouncer statusAnnouncer,
        ScreenRouter screenRouter,
        ShellDialogService shellDialogs)
    {
        var host = new ExitHost(
            canLeaveActiveScreen: screenRouter.CanLeaveActiveScreen,
            restoreFocusForActiveScreen: exit.RestoreFocusForActiveScreen,
            announce: statusAnnouncer.Announce,
            showExitOptionsDialog: shellDialogs.ShowExitOptionsDialog,
            shutDownComputer: shellDialogs.ShutDownComputer,
            lockComputer: shellDialogs.LockComputer,
            closeWindow: exit.CloseWindow);
        return new ExitFlowCoordinator(host);
    }

    private static string GetHomeScreenDefaultHint(IReadOnlyList<HomeScreenEntry> mainMenuEntries)
    {
        // Kenneth's startup greeting for Network Launcher on Braillemer.
        if (mainMenuEntries.Count > 0)
        {
            return $"Welcome to Braillemer. Network Launcher. {mainMenuEntries[0].Label} selected.";
        }

        return "Welcome to Braillemer. Network Launcher.";
    }
}
