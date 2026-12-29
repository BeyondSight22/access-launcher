using System;
using System.Collections.Generic;
using System.IO;

namespace AccessLauncher;

internal static class MainWindowCompositionRoot
{
    public static MainWindowComposition Create(MainWindowCompositionInputs inputs)
    {
        var core = inputs.Core;
        var shell = inputs.Shell;
        var settings = inputs.Settings;
        var menuActions = inputs.MenuActions;
        var navigation = inputs.Navigation;
        var exit = inputs.Exit;

        var statusAnnouncer = ShellFeatureFactory.CreateStatusAnnouncer(shell);
        var errorNotifier = new ErrorNotifier(core.Owner, statusAnnouncer.Announce);
        var shellDialogs = new ShellDialogService(core.Owner);
        var settingsDialogs = new SettingsDialogService(core.Owner);
        var shellView = ShellFeatureFactory.CreateShellView(core, shell);
        var hintAnnouncementPolicy = new HintAnnouncementPolicy();
        var settingsState = new SettingsStateCoordinator(
            settingsSession: core.SettingsSession,
            hintAnnouncementPolicy: hintAnnouncementPolicy,
            errorNotifier: errorNotifier,
            announce: statusAnnouncer.Announce,
            announceAlways: statusAnnouncer.AnnounceAlways);
        var themesDirectory = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AccessLauncher", "themes");
        var availableThemes = ThemeLoader.LoadAllThemes(themesDirectory);
        Action applyTheme = () =>
        {
            var themeName = core.SettingsSession.Current.ThemeName;
            var theme = ThemeLoader.Resolve(availableThemes, themeName);
            ThemeManager.Apply(theme, System.Windows.Application.Current.Resources);
        };
        var choiceApps = new ChoiceAppService(
            owner: core.Owner,
            getSettings: () => core.SettingsSession.Current,
            updateSettings: change => core.SettingsSession.UpdateAndSave(change),
            announce: statusAnnouncer.Announce);
        var settingsModule = SettingsFeatureFactory.CreateModule(core, settings, navigation, statusAnnouncer, errorNotifier, settingsDialogs, applyTheme);
        IAppletRegistration[] builtInAppletRegistrations =
        {
            new SettingsAppletRegistration(settingsModule: settingsModule),
        };
        var registrationContext = new AppletRegistrationContext
        {
            ShellView = shellView,
            AnnounceHint = settingsState.AnnounceHint,
            Announce = statusAnnouncer.AnnounceAlways,
            Dispatcher = core.Dispatcher,
        };

        // No applet plugins (Kenneth, 2026-12-28: all applets
        // removed from the launcher). The Control Room is the
        // only in-launcher screen; everything else is a small
        // Windows app of its own.
        var appletRegistry = AppletRegistrationComposer.CreateRegistry(
            registrations: builtInAppletRegistrations,
            context: registrationContext);

        var mainMenuEntries = HomeScreenEntryBuilder.Build(
            appletRegistry,
            category => ChoiceAppCatalog.HomeLabel(
                category, core.SettingsSession.Current),
            category => ChoiceAppCatalog.ChosenIsBuiltIn(
                category, core.SettingsSession.Current));
        var helpTextProvider = new HelpTextProvider(appletRegistry);
        var mainMenuModule = ShellFeatureFactory.CreateHomeScreenModule(
            shellView, mainMenuEntries, menuActions, statusAnnouncer,
            menuMode: () => core.SettingsSession.Current.IsClassicMode,
            choiceApps: choiceApps);
        var screenRouter = FlowFeatureFactory.CreateScreenRouter(
            mainMenuModule,
            appletRegistry);
        var startupFlowCoordinator = FlowFeatureFactory.CreateStartupFlowCoordinator(
            shell,
            settings,
            mainMenuEntries,
            settingsState,
            screenRouter,
            settingsModule,
            applyTheme);
        var exitFlowCoordinator = FlowFeatureFactory.CreateExitFlowCoordinator(exit, statusAnnouncer, screenRouter, shellDialogs);
        var shellNavigationController = new ShellNavigationController(
            helpTextProvider: helpTextProvider,
            screenRouter: screenRouter,
            exitFlowCoordinator: exitFlowCoordinator);
        var shellInputController = InputFeatureFactory.CreateController(
            statusAnnouncer,
            screenRouter,
            mainMenuModule,
            shellNavigationController,
            shellDialogs);
        var settingsEventController = new SettingsEventController(
            settingsModule: settingsModule,
            getActiveAppletId: () => screenRouter.ActiveAppletId);

        return new MainWindowComposition(
            StartupFlowCoordinator: startupFlowCoordinator,
            InputController: shellInputController,
            NavigationController: shellNavigationController,
            SettingsEventController: settingsEventController);
    }
}

internal readonly record struct MainWindowComposition(
    StartupFlowCoordinator StartupFlowCoordinator,
    ShellInputController InputController,
    ShellNavigationController NavigationController,
    SettingsEventController SettingsEventController);
