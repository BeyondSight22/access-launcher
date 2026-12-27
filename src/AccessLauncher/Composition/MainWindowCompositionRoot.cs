using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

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
            new DateTimeAppletRegistration(
                screenView: inputs.DateTime.ScreenView,
                showHomeScreen: () => navigation.ShowHomeScreen(0, true)),
            new MediaPlayerAppletRegistration(
                screenView: inputs.MediaPlayer.ScreenView,
                getSettings: () => core.SettingsSession.Current,
                updateSettings: change => core.SettingsSession.UpdateAndSave(change)),
            new MidiPlayerAppletRegistration(screenView: inputs.MidiPlayer.ScreenView),
            new SystemMonitorAppletRegistration(screenView: inputs.SystemMonitor.ScreenView),
            new AppLauncherAppletRegistration(
                screenView: inputs.AppLauncher.ScreenView,
                storage: new FavoriteAppStorage(core.DatabasePath),
                owner: core.Owner),
            new FilesAppletRegistration(
                screenView: inputs.Files.ScreenView,
                openDocument: path => choiceApps.Open(ChoiceAppCategory.WordProcessor, path),
                menuMode: () => core.SettingsSession.Current.IsClassicMode,
                fileListLabels: () => core.SettingsSession.Current.FileListLabels,
                setFileListLabels: value => core.SettingsSession.UpdateAndSave(s => s.FileListLabels = value)),
            new ContactsAppletRegistration(
                screenView: inputs.Contacts.ScreenView,
                storage: new ContactStorage(core.DatabasePath),
                showHomeScreen: () => navigation.ShowHomeScreen(0, true)),
        };
        var pluginDirectoryPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AccessLauncher",
            "applets");
        var allowlistManifestPath = Path.Combine(pluginDirectoryPath, TrustedAppletRegistrationLoader.DefaultAllowlistFileName);
        var pluginLoader = new TrustedAppletRegistrationLoader();
        var pluginDiscoveryResult = pluginLoader.Discover(pluginDirectoryPath, allowlistManifestPath);
        var startupWarnings = new List<string>(pluginDiscoveryResult.Warnings);
        var registrationContext = new AppletRegistrationContext
        {
            ShellView = shellView,
            AnnounceHint = settingsState.AnnounceHint,
            Announce = statusAnnouncer.AnnounceAlways,
            Dispatcher = core.Dispatcher,
        };

        AppletRegistry appletRegistry;
        if (pluginDiscoveryResult.Registrations.Count == 0)
        {
            appletRegistry = AppletRegistrationComposer.CreateRegistry(
                registrations: builtInAppletRegistrations,
                context: registrationContext);
        }
        else
        {
            try
            {
                appletRegistry = AppletRegistrationComposer.CreateRegistry(
                    registrations: builtInAppletRegistrations.Concat(pluginDiscoveryResult.Registrations),
                    context: registrationContext);
            }
            catch (Exception ex)
            {
                startupWarnings.Add($"Plugin applet composition failed. Falling back to built-in applets only: {ex.Message}");
                appletRegistry = AppletRegistrationComposer.CreateRegistry(
                    registrations: builtInAppletRegistrations,
                    context: registrationContext);
            }
        }

        if (startupWarnings.Count > 0)
        {
            foreach (var warning in startupWarnings)
            {
                Trace.WriteLine($"[AppletPlugin] {warning}");
            }

            statusAnnouncer.Announce($"Some applet plugins were skipped. {startupWarnings.Count} issue(s) found.");
        }

        var mainMenuEntries = HomeScreenEntryBuilder.Build(appletRegistry);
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
