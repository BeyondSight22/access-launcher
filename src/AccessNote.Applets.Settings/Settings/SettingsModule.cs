using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessNote;

internal sealed class SettingsModule
{
    private readonly SettingsViewAdapter _view;
    private readonly SettingsViewStateCoordinator _state;
    private readonly SettingsFocusCoordinator _focus;
    private readonly SettingsActionsCoordinator _actions;
    private readonly SettingsFlowCoordinator _flow;
    private readonly SettingsSession _session;

    public SettingsModule(
        ISettingsDialogService dialogs,
        SettingsSession session,
        IReadOnlyList<string> categories,
        ObservableCollection<string> visibleOptionRows,
        ListBox categoryList,
        ListBox optionsList,
        TextBlock categoryTitleText,
        TextBlock optionHintText,
        Button saveButton,
        Button resetButton,
        Button backButton,
        Dispatcher dispatcher,
        Action returnToHomeScreen,
        Action<Exception> handleSaveError,
        Action<string> announce,
        Action applyTheme)
    {
        _session = session;
        var controller = new SettingsInteractionController(categories.Count);
        _view = new SettingsViewAdapter(
            categoryList,
            optionsList,
            categoryTitleText,
            optionHintText,
            saveButton,
            resetButton,
            backButton,
            dispatcher);
        _state = new SettingsViewStateCoordinator(
            controller,
            _view,
            session,
            categories,
            visibleOptionRows,
            resetSettingsFromCatalog: () => _actions!.ResetSettingsDraft(announce: true),
            announce: announce);
        _focus = new SettingsFocusCoordinator(
            controller,
            _view,
            categories,
            getOptionCount: () => _state.OptionCount,
            announceSelectedOption: _state.AnnounceSelectedOption,
            announce: announce);
        _actions = new SettingsActionsCoordinator(
            dialogs: dialogs,
            session: session,
            dispatcher: dispatcher,
            rebuildOptions: () => _state.RebuildOptions(announceSelection: false),
            focusSettingsRegion: _focus.FocusRegion,
            returnToHomeScreen: returnToHomeScreen,
            handleSaveError: handleSaveError,
            announce: announce,
            applyTheme: applyTheme);
        _flow = new SettingsFlowCoordinator(
            controller,
            _view,
            moveSelection: MoveSelection,
            moveAction: _focus.MoveAction,
            changeOption: _state.ChangeSelectedOption,
            focusRegion: _focus.FocusRegion,
            moveFocusToOptions: _focus.MoveFocusToOptions,
            attemptReturnToHomeScreen: _actions.AttemptReturnToHomeScreen,
            saveSettings: shouldAnnounce => { _actions.SaveSettingsDraft(shouldAnnounce); },
            resetSettings: shouldAnnounce => { _actions.ResetSettingsDraft(shouldAnnounce); });
    }

    public void RebuildOptions()
    {
        _state.RebuildOptions(announceSelection: false);
    }

    public void PrepareScreen()
    {
        _state.PrepareScreen();
    }

    public void HandleCategorySelectionChanged(bool isSettingsScreen)
    {
        if (!isSettingsScreen || _state.IsCategorySelectionChangeSuppressed)
        {
            return;
        }

        _state.HandleCategorySelectionChangedFromUi(_view.CategorySelectedIndex);
    }

    public void HandleOptionSelectionChanged(bool isSettingsScreen)
    {
        if (!isSettingsScreen || _state.IsOptionSelectionChangeSuppressed)
        {
            return;
        }

        _state.HandleOptionSelectionChangedFromUi(_view.OptionSelectedIndex);
    }

    public void HandleSaveClick()
    {
        _flow.HandleSaveClick();
    }

    public void HandleResetClick()
    {
        _flow.HandleResetClick();
    }

    public bool HandleInput(KeyEventArgs e)
    {
        // Menu mode letter commands for the categories:
        // G General, S Speech, B Braille, W Wi-Fi, T Bluetooth,
        // A Airplane Mode, U Software Update, C Control Panel,
        // D About Device. A letter opens that category's options.
        if (string.Equals(_session.Current.InterfaceMode, "Menu", StringComparison.OrdinalIgnoreCase) &&
            Keyboard.Modifiers == ModifierKeys.None)
        {
            var index = e.Key switch
            {
                Key.G => 0,
                Key.S => 1,
                Key.B => 2,
                Key.W => 3,
                Key.T => 4,
                Key.A => 5,
                Key.U => 6,
                Key.C => 7,
                Key.D => 8,
                _ => -1
            };
            if (index >= 0 && _state.TryJumpToCategory(index))
            {
                _focus.FocusOptions();
                return true;
            }
        }

        return _flow.HandleInput(e);
    }

    public void FocusRegion()
    {
        _focus.FocusRegion();
    }

    public void AttemptReturnToHomeScreen()
    {
        _actions.AttemptReturnToHomeScreen();
    }

    public bool EnsureCanLeaveSettings()
    {
        return _actions.EnsureCanLeaveSettings();
    }

    private void MoveSelection(int delta)
    {
        if (_state.TryMoveCategorySelection(delta))
        {
            return;
        }

        if (_state.TryMoveOptionSelection(delta))
        {
            return;
        }

        _focus.MoveAction(delta);
    }
}
