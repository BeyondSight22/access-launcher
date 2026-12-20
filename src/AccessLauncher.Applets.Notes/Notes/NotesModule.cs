using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class NotesModule
{
    private readonly NotesSession _session;
    private readonly NotesViewAdapter _view;
    private readonly NotesViewStateCoordinator _state;
    private readonly NotesFocusCoordinator _focus;
    private readonly NotesActionsCoordinator _actions;
    private readonly NotesFlowCoordinator _flow;
    private readonly Func<IEnumerable<NoteDocument>, NoteDocument?> _preferredSelection;
    private readonly Action<string> _announce;
    private readonly Action<Exception> _handlePersistError;
    private readonly Dispatcher _dispatcher;
    private readonly Func<bool> _menuMode;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public NotesModule(
        INotesDialogService dialogs,
        NotesSession session,
        Func<IEnumerable<NoteDocument>, IEnumerable<NoteDocument>> applySort,
        Func<IEnumerable<NoteDocument>, NoteDocument?> preferredSelection,
        Func<bool> shouldConfirmDelete,
        IList<NoteDocument> visibleNotes,
        ListBox notesList,
        TextBox searchBox,
        TextBox editorTextBox,
        TextBlock editorTitleText,
        FrameworkElement statusRegion,
        FrameworkElement statusText,
        Dispatcher dispatcher,
        Func<string> getStatusText,
        Action showHomeScreen,
        Action<Exception> handlePersistError,
        Action<string> announce,
        Func<bool>? menuMode = null,
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _menuMode = menuMode ?? (() => false);
        _getSettings = getSettings;
        _updateSettings = updateSettings;
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _preferredSelection = preferredSelection ?? throw new ArgumentNullException(nameof(preferredSelection));
        _announce = announce ?? throw new ArgumentNullException(nameof(announce));
        _handlePersistError = handlePersistError ?? throw new ArgumentNullException(nameof(handlePersistError));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));

        _view = new NotesViewAdapter(
            notesList,
            searchBox,
            editorTextBox,
            editorTitleText,
            statusRegion,
            statusText);
        _state = new NotesViewStateCoordinator(
            _session,
            _view,
            visibleNotes,
            applySort,
            announce);
        _focus = new NotesFocusCoordinator(
            _view,
            _state,
            refreshVisibleNotes: () => _state.RefreshVisibleNotes(announceCount: false),
            ensureCanLeaveActiveNote: () => _actions!.EnsureCanLeaveActiveNote(),
            showHomeScreen: showHomeScreen,
            getStatusText: getStatusText,
            announce: announce);
        _actions = new NotesActionsCoordinator(
            dialogs: dialogs,
            session: _session,
            state: _state,
            preferredSelection: _preferredSelection,
            shouldConfirmDelete: shouldConfirmDelete,
            refreshVisibleNotes: () => _state.RefreshVisibleNotes(announceCount: false),
            focusEditor: _focus.FocusEditor,
            focusNotesList: _focus.FocusNotesList,
            restoreNotesFocus: _focus.RestoreNotesFocus,
            tryPersistNotes: TryPersistNotesInternal,
            handlePersistError: handlePersistError,
            announce: announce);
        _flow = new NotesFlowCoordinator(
            focusList: _focus.FocusNotesList,
            focusEditor: _focus.FocusEditor,
            createNewNote: _actions.CreateNewNote,
            saveActiveNote: () => { _actions.SaveActiveNote(announce: true); },
            focusSearch: _focus.FocusSearchBox,
            cycleFocus: _focus.CycleNotesFocus,
            renameActiveNote: _actions.RenameActiveNote,
            deleteActiveNote: _actions.DeleteActiveNote,
            handleEscape: _focus.HandleEscape);
    }

    public Exception? LoadPersistedNotes()
    {
        return _session.Load(_preferredSelection);
    }

    public bool TryPersistNotes()
    {
        return TryPersistNotesInternal();
    }

    public void EnterWorkspace(NotesInitialFocusOption initialFocus)
    {
        if (_session.EnsureAtLeastOneNote())
        {
            _state.SetSearchText(string.Empty);
            _state.RefreshVisibleNotes(announceCount: false);
            _state.LoadEditorFromActiveNote();
            var noteTitle = _session.ActiveNote?.Title ?? "";
            _dispatcher.BeginInvoke(() => _focus.FocusEditorWithNote(noteTitle), DispatcherPriority.Input);
            return;
        }

        _state.SetSearchText(string.Empty);
        _state.RefreshVisibleNotes(announceCount: false);
        _session.EnsureActiveNoteIsValid(_preferredSelection);
        _state.SelectActiveNoteInList();
        _state.LoadEditorFromActiveNote();
        if (_menuMode())
        {
            _dispatcher.BeginInvoke(
                () =>
                {
                    _focus.FocusNotesList();
                    _announce(
                        "Editor. Arrow through your files, Enter or E to edit, " +
                        "N new file, D delete, R rename, S search. Escape for the home screen.");
                },
                DispatcherPriority.Input);
            return;
        }

        _dispatcher.BeginInvoke(
            () =>
            {
                if (initialFocus == NotesInitialFocusOption.Editor)
                {
                    var noteTitle = _session.ActiveNote?.Title ?? "";
                    _focus.FocusEditorWithNote(noteTitle);
                    return;
                }

                _focus.FocusNotesList();
            },
            DispatcherPriority.Input);
    }

    public void HandleSearchTextChanged(bool isNotesScreen)
    {
        if (!isNotesScreen || _state.IsSearchTextChangeSuppressed)
        {
            return;
        }

        _state.RefreshVisibleNotes(announceCount: true);
    }

    public void HandleSelectionChanged(bool isNotesScreen)
    {
        if (!isNotesScreen || _state.IsSelectionChangeSuppressed)
        {
            return;
        }

        var selected = _view.GetSelectedNote();
        if (selected == null || selected == _session.ActiveNote)
        {
            return;
        }

        if (!_actions.EnsureCanLeaveActiveNote())
        {
            _state.RevertSelectionToActiveNote();
            return;
        }

        _session.SetActiveNote(selected);
        _state.LoadEditorFromActiveNote();
        _announce(NotesAnnouncementText.NoteSelected(selected.Title));
    }

    public void HandleEditorTextChanged(bool isNotesScreen)
    {
        if (!isNotesScreen || _state.IsEditorTextChangeSuppressed)
        {
            return;
        }

        _state.SyncEditorTextToActiveNote();
    }

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if (key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control))
        {
            ShowEditorSettings();
            return true;
        }

        // Classic mode letter commands from the notes list, like
        // the old note takers: N new note, E edit selected,
        // D delete, R rename, S search, O Editor settings.
        if (_menuMode() && modifiers == ModifierKeys.None && _focus.IsFocusInListRegion())
        {
            switch (key)
            {
                case Key.N:
                    _actions.CreateNewNote();
                    return true;
                case Key.E:
                    _focus.FocusEditor();
                    return true;
                case Key.D:
                    _actions.DeleteActiveNote();
                    return true;
                case Key.R:
                    _actions.RenameActiveNote();
                    return true;
                case Key.S:
                    _focus.FocusSearchBox();
                    return true;
                case Key.O:
                    ShowEditorSettings();
                    return true;
            }
        }

        return _flow.HandleInput(key, modifiers, _focus.IsFocusInListRegion());
    }

    public bool EnsureCanLeaveActiveNote()
    {
        return _actions.EnsureCanLeaveActiveNote();
    }

    public void RestoreFocus()
    {
        _focus.RestoreNotesFocus();
    }

    private bool TryPersistNotesInternal()
    {
        var error = _session.Persist();
        if (error == null)
        {
            return true;
        }

        _handlePersistError(error);
        return false;
    }

    // Editor has its own settings: Control comma in Modern
    // mode, O in Classic.
    private void ShowEditorSettings()
    {
        if (_getSettings == null || _updateSettings == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "Editor Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Open Editor on",
                    Choices = new[] { "List", "Editor" },
                    GetValue = () => _getSettings().NotesInitialFocus == NotesInitialFocusOption.Editor ? "Editor" : "List",
                    SetValue = value => _updateSettings(s => s.NotesInitialFocus =
                        value == "Editor" ? NotesInitialFocusOption.Editor : NotesInitialFocusOption.List)
                },
                new AppletSettingOption
                {
                    Label = "Confirm before deleting a file",
                    Choices = new[] { "On", "Off" },
                    GetValue = () => _getSettings().ConfirmBeforeDeleteNote ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.ConfirmBeforeDeleteNote = value == "On")
                },
                new AppletSettingOption
                {
                    Label = "File sort order",
                    Choices = new[] { "Last modified (newest)", "Last modified (oldest)", "Title (A-Z)" },
                    GetValue = () => _getSettings().NotesSortOrder switch
                    {
                        NotesSortOrderOption.LastModifiedOldest => "Last modified (oldest)",
                        NotesSortOrderOption.TitleAscending => "Title (A-Z)",
                        _ => "Last modified (newest)"
                    },
                    SetValue = value => _updateSettings(s => s.NotesSortOrder = value switch
                    {
                        "Last modified (oldest)" => NotesSortOrderOption.LastModifiedOldest,
                        "Title (A-Z)" => NotesSortOrderOption.TitleAscending,
                        _ => NotesSortOrderOption.LastModifiedNewest
                    })
                }
            },
            _announce);
        _focus.RestoreNotesFocus();
    }
}
