using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace AccessLauncher;

internal sealed class ShellStartupBinder
{
    private readonly ListBox _mainMenuList;
    private readonly ListBox _settingsCategoryList;
    private readonly ListBox _settingsOptionsList;
    private readonly IEnumerable<HomeScreenEntry> _mainMenuEntries;
    private readonly IEnumerable<string> _settingsCategories;
    private readonly IEnumerable<string> _visibleSettingsOptions;
    private readonly Action _rebuildSettingsOptions;

    public ShellStartupBinder(
        ListBox mainMenuList,
        ListBox settingsCategoryList,
        ListBox settingsOptionsList,
        IEnumerable<HomeScreenEntry> mainMenuEntries,
        IEnumerable<string> settingsCategories,
        IEnumerable<string> visibleSettingsOptions,
        Action rebuildSettingsOptions)
    {
        _mainMenuList = mainMenuList;
        _settingsCategoryList = settingsCategoryList;
        _settingsOptionsList = settingsOptionsList;
        _mainMenuEntries = mainMenuEntries;
        _settingsCategories = settingsCategories;
        _visibleSettingsOptions = visibleSettingsOptions;
        _rebuildSettingsOptions = rebuildSettingsOptions;
    }

    public void PrepareShellUi()
    {
        _mainMenuList.ItemsSource = _mainMenuEntries;
        _settingsCategoryList.ItemsSource = _settingsCategories;
        _settingsOptionsList.ItemsSource = _visibleSettingsOptions;
        _rebuildSettingsOptions();
    }
}
