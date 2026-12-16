using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessNote;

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
        Action<string> announce)
    {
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
            checkSpelling: CheckSpelling,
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

    // F7 spell checker: finds the next misspelled word from the
    // caret, offers suggestions, and replaces it on Enter.
    private void CheckSpelling()
    {
        var editor = _view.EditorTextBox;
        var text = editor.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            _announce("Spell checker. The note is empty.");
            return;
        }

        var start = Math.Min(editor.CaretIndex, text.Length);
        for (var pass = 0; pass < 2; pass++)
        {
            var from = pass == 0 ? start : 0;
            var to = pass == 0 ? text.Length : start;
            for (var i = from; i < to; i++)
            {
                var error = editor.GetSpellingError(i);
                if (error is null)
                {
                    continue;
                }

                var wordStart = i;
                while (wordStart > 0 && !char.IsWhiteSpace(text[wordStart - 1]))
                {
                    wordStart--;
                }

                var wordEnd = i;
                while (wordEnd < text.Length && !char.IsWhiteSpace(text[wordEnd]))
                {
                    wordEnd++;
                }

                var word = text[wordStart..wordEnd].Trim('.', ',', '!', '?', ';', ':', '"', '(', ')');
                var suggestions = error.Suggestions.Take(10).ToList();
                editor.Focus();
                editor.Select(wordStart, wordEnd - wordStart);

                if (suggestions.Count == 0)
                {
                    _announce($"Spell checker. Misspelled: {word}. No suggestions.");
                    return;
                }

                var dialog = new SpellCheckDialog(word, suggestions)
                {
                    Owner = Window.GetWindow(editor)
                };
                dialog.ShowDialog();

                if (dialog.Replacement is { } replacement)
                {
                    editor.SelectedText = replacement;
                    editor.CaretIndex = wordStart + replacement.Length;
                    _announce($"Replaced {word} with {replacement}. Press F7 for the next word.");
                }
                else
                {
                    editor.CaretIndex = wordEnd;
                    _announce($"Kept {word}. Press F7 for the next word.");
                }

                editor.Focus();
                return;
            }
        }

        _announce("Spell checker. No misspelled words found.");
    }

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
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
}
