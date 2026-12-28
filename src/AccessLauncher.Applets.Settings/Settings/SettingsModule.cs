using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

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
        // Classic mode letter commands for the question
        // sections: T How should it talk, L How should it
        // look and feel, D Which apps should open (Default
        // apps), B Braille, O online, U updates, W Windows,
        // A About. A letter opens that section's options.
        if (_session.Current.IsClassicMode &&
            Keyboard.Modifiers == ModifierKeys.None)
        {
            var index = e.Key switch
            {
                Key.T => 0,
                Key.L => 1,
                Key.D => 2,
                Key.B => 3,
                Key.O => 4,
                Key.U => 5,
                Key.W => 6,
                Key.A => 7,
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
