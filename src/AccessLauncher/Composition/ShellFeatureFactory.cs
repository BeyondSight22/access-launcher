using System.Collections.Generic;

namespace AccessLauncher;

internal static class ShellFeatureFactory
{
    public static StatusAnnouncer CreateStatusAnnouncer(MainWindowShellInputs shell)
    {
        return new StatusAnnouncer(
            shell.StatusText,
            shell.ShouldAnnounceStatusMessages,
            shell.SpeechSettings);
    }

    public static ShellViewAdapter CreateShellView(
        MainWindowCoreInputs core,
        MainWindowShellInputs shell)
    {
        var adapter = new ShellViewAdapter(
            shell.HomeScreenScreen,
            shell.HomeScreenList,
            core.Dispatcher);
        // Register the existing applet screens
        foreach (var (appletId, screen) in shell.AppletScreens)
        {
            adapter.RegisterScreen(appletId, screen);
        }
        return adapter;
    }

    public static HomeScreenModule CreateHomeScreenModule(
        ShellViewAdapter shellView,
        IReadOnlyList<HomeScreenEntry> mainMenuEntries,
        MainWindowMenuActionsInputs menuActions,
        StatusAnnouncer statusAnnouncer,
        Func<bool>? menuMode = null,
        ChoiceAppService? choiceApps = null)
    {
        return new HomeScreenModule(
            shellView,
            mainMenuEntries,
            openApplet: menuActions.OpenApplet,
            showExitPrompt: menuActions.ShowExitPrompt,
            announce: statusAnnouncer.Announce,
            menuMode: menuMode,
            downloadSmallApps: () => _ =
                SmallAppsDownloadService.DownloadAndSetUpAllAsync(
                    statusAnnouncer.Announce),
            launchSmallApp: name =>
                SmallAppLaunchService.Launch(name, statusAnnouncer.Announce),
            openNotepad: choiceApps is null ? null : choiceApps.OpenNotepad,
            openChoiceApp: choiceApps is null ? null : category => choiceApps.Open(category),
            changeChoiceApp: choiceApps is null ? null : choiceApps.ChangeChoice);
    }
}
