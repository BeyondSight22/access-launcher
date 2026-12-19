namespace AccessLauncher;

internal static class SettingsFeatureFactory
{
    public static SettingsModule CreateModule(
        MainWindowCoreInputs core,
        MainWindowSettingsInputs settings,
        MainWindowNavigationInputs navigation,
        StatusAnnouncer statusAnnouncer,
        ErrorNotifier errorNotifier,
        ISettingsDialogService settingsDialogs,
        Action applyTheme)
    {
        return new SettingsModule(
            dialogs: settingsDialogs,
            session: core.SettingsSession,
            categories: settings.SettingsCategories,
            visibleOptionRows: settings.VisibleSettingsOptions,
            categoryList: settings.SettingsCategoryList,
            optionsList: settings.SettingsOptionsList,
            categoryTitleText: settings.SettingsCategoryTitleText,
            optionHintText: settings.SettingsOptionHintText,
            saveButton: settings.SettingsSaveButton,
            resetButton: settings.SettingsResetButton,
            backButton: settings.SettingsBackButton,
            dispatcher: core.Dispatcher,
            returnToHomeScreen: navigation.ReturnToHomeScreenFromSettings,
            handleSaveError: errorNotifier.ShowSettingsSaveError,
            announce: statusAnnouncer.Announce,
            applyTheme: applyTheme);
    }
}
