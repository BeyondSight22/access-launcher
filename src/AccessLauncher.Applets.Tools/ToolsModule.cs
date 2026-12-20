using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace AccessLauncher;

// Tools submenu on the main menu. First tool: Word Processor.
// Documents live in Documents\Access Documents as .docx files
// (RTF and text files there open too). Formatting, find and
// replace, word count, and the F7 spell checker live here;
// Notes is plain notes again.
internal sealed class ToolsModule
{
    private TextBlock? _header;
    private ListBox? _toolsList;
    private Grid? _wordPanel;
    private ListBox? _documentsList;
    private RichTextBox? _editor;
    private Action<string> _announce = _ => { };
    private bool _inWordProcessor;
    private bool _inWordProcessorMenu;
    private readonly Func<bool> _menuMode;

    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public ToolsModule(
        Func<bool>? menuMode = null,
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _menuMode = menuMode ?? (() => false);
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }
    private string? _currentPath;
    private string _currentName = "Untitled document";
    private bool _dirty;
    private readonly List<string> _documentPaths = new();

    private static string DocumentsFolder => Path.Combine(
        LocalDocuments.Folder,
        "Access Documents");

    public void Enter(
        TextBlock header,
        ListBox toolsList,
        Grid wordPanel,
        ListBox documentsList,
        RichTextBox editor,
        Action<string> announce)
    {
        _header = header;
        _toolsList = toolsList;
        _wordPanel = wordPanel;
        _documentsList = documentsList;
        _editor = editor;
        _announce = announce;
        _editor.TextChanged -= OnEditorTextChanged;
        _editor.TextChanged += OnEditorTextChanged;
        if (PendingDocument.Path is { } pending)
        {
            PendingDocument.Path = null;
            OpenWordProcessor(showMenu: false);
            OpenDocumentPath(pending);
            return;
        }

        ShowToolsList();
    }

    public void RestoreFocus()
    {
        if (_inWordProcessor)
        {
            _editor?.Focus();
        }
        else
        {
            _toolsList?.Focus();
        }
    }

    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if ((key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control)) ||
            (!_inWordProcessor && !_inWordProcessorMenu && _menuMode() &&
             key == Key.O && modifiers == ModifierKeys.None))
        {
            ShowToolsSettings();
            return true;
        }

        if (_inWordProcessorMenu)
        {
            return HandleWordProcessorMenuInput(key);
        }

        if (!_inWordProcessor)
        {
            if (key == Key.Enter || (_menuMode() && key == Key.W))
            {
                OpenWordProcessor();
                return true;
            }

            return false;
        }

        var control = modifiers.HasFlag(ModifierKeys.Control);
        var shift = modifiers.HasFlag(ModifierKeys.Shift);

        if (key == Key.Escape)
        {
            if (_menuMode())
            {
                ShowWordProcessorMenu();
            }
            else if (_documentsList?.IsKeyboardFocused == true)
            {
                ShowToolsList();
            }
            else
            {
                _documentsList?.Focus();
                _announce("Documents list. Escape again for Tools.");
            }

            return true;
        }

        if (key == Key.F6)
        {
            if (_editor?.IsKeyboardFocused == true)
            {
                _documentsList?.Focus();
            }
            else
            {
                _editor?.Focus();
            }

            return true;
        }

        if (key == Key.Enter && _documentsList?.IsKeyboardFocused == true)
        {
            OpenSelectedDocument();
            return true;
        }

        if (key == Key.F7)
        {
            CheckSpelling();
            return true;
        }

        if (!control)
        {
            return false;
        }

        switch (key)
        {
            case Key.N:
                NewDocument();
                return true;
            case Key.O:
                OpenDocumentDialog();
                return true;
            case Key.S:
                SaveDocument();
                return true;
            case Key.B:
                ToggleFormat(TextElement.FontWeightProperty, FontWeights.Bold, FontWeights.Normal, "Bold");
                return true;
            case Key.I:
                ToggleFormat(TextElement.FontStyleProperty, FontStyles.Italic, FontStyles.Normal, "Italic");
                return true;
            case Key.U:
                ToggleUnderline();
                return true;
            case Key.D1:
                SetHeading(1);
                return true;
            case Key.D2:
                SetHeading(2);
                return true;
            case Key.D3:
                SetHeading(3);
                return true;
            case Key.D0:
                SetHeading(0);
                return true;
            case Key.E:
                SetAlignment(TextAlignment.Center, "Centered");
                return true;
            case Key.L:
                SetAlignment(TextAlignment.Left, "Left aligned");
                return true;
            case Key.R:
                SetAlignment(TextAlignment.Right, "Right aligned");
                return true;
            case Key.J:
                SetAlignment(TextAlignment.Justify, "Justified");
                return true;
            case Key.F:
                FindText();
                return true;
            case Key.H:
                ReplaceText();
                return true;
            case Key.W when shift:
                AnnounceWordCount();
                return true;
            default:
                return false;
        }
    }

    private void ShowToolsList()
    {
        _inWordProcessor = false;
        _inWordProcessorMenu = false;
        if (_header is not null)
        {
            _header.Text = "Tools";
        }

        if (_wordPanel is not null)
        {
            _wordPanel.Visibility = Visibility.Collapsed;
        }

        if (_toolsList is not null)
        {
            _toolsList.Visibility = Visibility.Visible;
            _toolsList.ItemsSource = new[] { "Word Processor" };
            _toolsList.SelectedIndex = 0;
            _toolsList.Focus();
        }

        _announce("Tools. Press Enter to open the Word Processor.");
    }

    private void OpenWordProcessor(bool showMenu = true)
    {
        if (showMenu && _menuMode())
        {
            ShowWordProcessorMenu();
            return;
        }

        _inWordProcessorMenu = false;
        _inWordProcessor = true;
        if (_header is not null)
        {
            _header.Text = "Word Processor";
        }

        if (_toolsList is not null)
        {
            _toolsList.Visibility = Visibility.Collapsed;
        }

        if (_wordPanel is not null)
        {
            _wordPanel.Visibility = Visibility.Visible;
        }

        Directory.CreateDirectory(DocumentsFolder);
        RefreshDocuments();
        if (_currentPath is null && !_dirty)
        {
            _editor?.Focus();
        }

        _announce(
            $"Word Processor. {_currentName}. Control N new document, Control S save, " +
            "F6 switches between documents and editor, F7 spell checker.");
    }

    // Classic mode: the Word Processor asks what to do, like the
    // old note takers, instead of expecting shortcut keys.
    private static readonly string[] WordProcessorMenuItems =
    [
        "Write a new document",
        "Open a document",
        "Continue current document",
        "Spell check current document",
        "Save current document",
        "Word count"
    ];

    private void ShowWordProcessorMenu()
    {
        _inWordProcessor = false;
        _inWordProcessorMenu = true;
        if (_header is not null)
        {
            _header.Text = "Word Processor";
        }

        if (_wordPanel is not null)
        {
            _wordPanel.Visibility = Visibility.Collapsed;
        }

        if (_toolsList is not null)
        {
            _toolsList.Visibility = Visibility.Visible;
            _toolsList.ItemsSource = WordProcessorMenuItems;
            _toolsList.SelectedIndex = 0;
            _toolsList.Focus();
        }

        _announce(
            "Word Processor menu. " +
            "Arrow to choose, Enter to select, or press W write, O open, " +
            "C continue, K spell check, A save, D word count. " +
            "Escape for Tools.");
    }

    private bool HandleWordProcessorMenuInput(Key key)
    {
        var index = key switch
        {
            Key.W => 0,
            Key.O => 1,
            Key.C => 2,
            Key.K => 3,
            Key.A => 4,
            Key.D => 5,
            Key.Enter => _toolsList?.SelectedIndex ?? 0,
            Key.Escape => -2,
            _ => -1
        };
        if (index == -1)
        {
            return false;
        }

        if (index == -2)
        {
            ShowToolsList();
            return true;
        }

        switch (index)
        {
            case 0:
                OpenWordProcessor(showMenu: false);
                NewDocument();
                break;
            case 1:
                OpenWordProcessor(showMenu: false);
                _documentsList?.Focus();
                _announce("Documents list. Arrow to a document and press Enter to open it. Escape for the Word Processor menu.");
                break;
            case 2:
                OpenWordProcessor(showMenu: false);
                _editor?.Focus();
                break;
            case 3:
                OpenWordProcessor(showMenu: false);
                CheckSpelling();
                break;
            case 4:
                OpenWordProcessor(showMenu: false);
                SaveDocument();
                break;
            case 5:
                OpenWordProcessor(showMenu: false);
                AnnounceWordCount();
                break;
        }

        return true;
    }

    private void RefreshDocuments()
    {
        _documentPaths.Clear();
        try
        {
            _documentPaths.AddRange(Directory
                .EnumerateFiles(DocumentsFolder)
                .Where(path =>
                    path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase));
        }
        catch
        {
            // Folder may not exist yet; the list stays empty.
        }

        if (_documentsList is not null)
        {
            _documentsList.ItemsSource = _documentPaths
                .Select(path => Path.GetFileNameWithoutExtension(path))
                .ToList();
            _documentsList.SelectedIndex = _documentPaths.Count > 0 ? 0 : -1;
        }
    }

    private void NewDocument()
    {
        if (_editor is null)
        {
            return;
        }

        _editor.Document = new FlowDocument();
        _currentPath = null;
        _currentName = "Untitled document";
        _dirty = false;
        _editor.Focus();
        _announce("New document. Type, then press Control S to save it with a name.");
    }

    private void OpenDocumentDialog()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Open document",
            Filter = "Documents (*.docx;*.rtf;*.txt)|*.docx;*.rtf;*.txt|All files (*.*)|*.*",
            InitialDirectory = Directory.Exists(DocumentsFolder)
                ? DocumentsFolder
                : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };
        if (dialog.ShowDialog() == true)
        {
            OpenDocumentPath(dialog.FileName);
        }
        else
        {
            _announce("Open cancelled.");
            _editor?.Focus();
        }
    }

    private void OpenSelectedDocument()
    {
        var index = _documentsList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _documentPaths.Count || _editor is null)
        {
            _announce("No document selected. Press Control N for a new document.");
            return;
        }

        OpenDocumentPath(_documentPaths[index]);
    }

    private void OpenDocumentPath(string path)
    {
        if (_editor is null)
        {
            return;
        }

        try
        {
            if (path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            {
                _editor.Document = DocxConverter.Load(path);
            }
            else
            {
                var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
                using var stream = File.OpenRead(path);
                range.Load(stream, path.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase)
                    ? DataFormats.Rtf
                    : DataFormats.Text);
            }
            _currentPath = path;
            _currentName = Path.GetFileNameWithoutExtension(path);
            _dirty = false;
            _editor.Focus();
            _editor.CaretPosition = _editor.Document.ContentStart;
            _announce($"Opened {_currentName}.");
        }
        catch
        {
            _announce($"Could not open {Path.GetFileName(path)}.");
        }
    }

    private void SaveDocument()
    {
        if (_editor is null)
        {
            return;
        }

        if (_currentPath is null)
        {
            var name = ShowTextDialog("Save document", "Document name", "Untitled document");
            if (string.IsNullOrWhiteSpace(name))
            {
                _announce("Save cancelled.");
                _editor.Focus();
                return;
            }

            name = name.Trim();
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                _announce("That name has characters Windows does not allow. Save cancelled.");
                _editor.Focus();
                return;
            }

            Directory.CreateDirectory(DocumentsFolder);
            _currentPath = Path.Combine(DocumentsFolder, name + "." + (_getSettings?.Invoke().WordProcessorSaveFormat ?? "docx"));
            _currentName = name;
        }

        try
        {
            if (_currentPath.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            {
                DocxConverter.Save(_editor.Document, _currentPath);
            }
            else
            {
                var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
                using var stream = File.Create(_currentPath);
                range.Save(stream, _currentPath.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase)
                    ? DataFormats.Rtf
                    : DataFormats.Text);
            }
            _dirty = false;
            RefreshDocuments();
            if (_getSettings?.Invoke().WordProcessorWordCountOnSave == true)
            {
                var words = EditorText.Split(
                    new[] { ' ', '\r', '\n', '\t' },
                    StringSplitOptions.RemoveEmptyEntries).Length;
                _announce($"Saved {_currentName}. {words} words.");
            }
            else
            {
                _announce($"Saved {_currentName}.");
            }
        }
        catch
        {
            _announce($"Could not save {_currentName}.");
        }

        _editor.Focus();
    }

    private void OnEditorTextChanged(object sender, TextChangedEventArgs e)
    {
        _dirty = true;
    }

    private void ToggleFormat(DependencyProperty property, object onValue, object offValue, string label)
    {
        if (_editor is null)
        {
            return;
        }

        var selection = _editor.Selection;
        var current = selection.GetPropertyValue(property);
        var turningOn = !Equals(current, onValue);
        selection.ApplyPropertyValue(property, turningOn ? onValue : offValue);
        _announce($"{label} {(turningOn ? "on" : "off")}.");
        _editor.Focus();
    }

    private void ToggleUnderline()
    {
        if (_editor is null)
        {
            return;
        }

        var selection = _editor.Selection;
        var current = selection.GetPropertyValue(Inline.TextDecorationsProperty)
            as TextDecorationCollection;
        var turningOn = current is null || current.Count == 0;
        selection.ApplyPropertyValue(
            Inline.TextDecorationsProperty,
            turningOn ? TextDecorations.Underline : null);
        _announce($"Underline {(turningOn ? "on" : "off")}.");
        _editor.Focus();
    }

    private void SetHeading(int level)
    {
        if (_editor?.CaretPosition.Paragraph is not { } paragraph)
        {
            return;
        }

        var (size, weight, label) = level switch
        {
            1 => (32.0, FontWeights.Bold, "Heading 1"),
            2 => (26.0, FontWeights.Bold, "Heading 2"),
            3 => (22.0, FontWeights.Bold, "Heading 3"),
            _ => (22.0, FontWeights.Normal, "Normal text")
        };
        paragraph.FontSize = size;
        paragraph.FontWeight = weight;
        _announce($"{label}.");
        _editor.Focus();
    }

    private void SetAlignment(TextAlignment alignment, string label)
    {
        if (_editor?.CaretPosition.Paragraph is not { } paragraph)
        {
            return;
        }

        paragraph.TextAlignment = alignment;
        _announce($"{label}.");
        _editor.Focus();
    }

    private string EditorText =>
        _editor is null
            ? string.Empty
            : new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd).Text;

    private void AnnounceWordCount()
    {
        var words = EditorText.Split(
            new[] { ' ', '\r', '\n', '\t' },
            StringSplitOptions.RemoveEmptyEntries).Length;
        _announce($"{_currentName}: {words} words.");
        _editor?.Focus();
    }

    private void FindText()
    {
        if (_editor is null)
        {
            return;
        }

        var query = ShowTextDialog("Find", "Text to find", string.Empty);
        if (string.IsNullOrEmpty(query))
        {
            _announce("Find cancelled.");
            _editor.Focus();
            return;
        }

        var text = EditorText;
        var start = OffsetOf(_editor.CaretPosition);
        var index = text.IndexOf(query, Math.Min(start, text.Length), StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            index = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        }

        if (index < 0)
        {
            _announce($"Not found: {query}.");
            _editor.Focus();
            return;
        }

        SelectRange(index, query.Length);
        _announce($"Found {query}.");
    }

    private void ReplaceText()
    {
        if (_editor is null)
        {
            return;
        }

        var find = ShowTextDialog("Replace", "Text to find", string.Empty);
        if (string.IsNullOrEmpty(find))
        {
            _announce("Replace cancelled.");
            _editor.Focus();
            return;
        }

        var replacement = ShowTextDialog("Replace", $"Replace {find} with", string.Empty);
        if (replacement is null)
        {
            _announce("Replace cancelled.");
            _editor.Focus();
            return;
        }

        var count = 0;
        var searchFrom = _editor.Document.ContentStart;
        while (true)
        {
            var range = new TextRange(searchFrom, _editor.Document.ContentEnd);
            var index = range.Text.IndexOf(find, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                break;
            }

            var start = PositionAtOffset(searchFrom, index);
            var end = PositionAtOffset(start, find.Length);
            var match = new TextRange(start, end);
            match.Text = replacement;
            count++;
            searchFrom = match.End;
        }

        _announce(count == 0
            ? $"Not found: {find}. Nothing replaced."
            : $"Replaced {count} {(count == 1 ? "match" : "matches")} of {find}.");
        _editor.Focus();
    }

    // F7 spell checker, moved here from Notes: finds the
    // next misspelled word from the caret and offers suggestions.
    private void CheckSpelling()
    {
        if (_editor is null)
        {
            return;
        }

        var text = EditorText;
        if (string.IsNullOrWhiteSpace(text))
        {
            _announce("Spell checker. The document is empty.");
            return;
        }

        var caret = OffsetOf(_editor.CaretPosition);
        for (var pass = 0; pass < 2; pass++)
        {
            var from = pass == 0 ? caret : 0;
            var to = pass == 0 ? text.Length : caret;
            for (var i = from; i < to; i++)
            {
                var position = PositionAtOffset(_editor.Document.ContentStart, i);
                var error = _editor.GetSpellingError(position);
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

                var word = text[wordStart..wordEnd]
                    .Trim('.', ',', '!', '?', ';', ':', '"', '(', ')');
                var suggestions = error.Suggestions.Take(10).ToList();
                SelectRange(wordStart, wordEnd - wordStart);

                if (suggestions.Count == 0)
                {
                    _announce($"Spell checker. Misspelled: {word}. No suggestions.");
                    return;
                }

                var replacement = ShowSuggestionsDialog(word, suggestions);
                if (replacement is not null)
                {
                    _editor.Selection.Text = replacement;
                    _announce($"Replaced {word} with {replacement}. Press F7 for the next word.");
                }
                else
                {
                    _announce($"Kept {word}. Press F7 for the next word.");
                }

                _editor.Focus();
                return;
            }
        }

        _announce("Spell checker. No misspelled words found.");
        _editor.Focus();
    }

    private int OffsetOf(TextPointer position)
    {
        if (_editor is null)
        {
            return 0;
        }

        return new TextRange(_editor.Document.ContentStart, position).Text.Length;
    }

    private TextPointer PositionAtOffset(TextPointer start, int offset)
    {
        var position = start;
        var remaining = offset;
        while (remaining > 0 && position is not null)
        {
            var next = position.GetNextInsertionPosition(LogicalDirection.Forward);
            if (next is null)
            {
                break;
            }

            var step = new TextRange(position, next).Text.Length;
            if (step > remaining)
            {
                return position.GetPositionAtOffset(remaining, LogicalDirection.Forward) ?? next;
            }

            remaining -= step;
            position = next;
        }

        return position ?? start;
    }

    private void SelectRange(int start, int length)
    {
        if (_editor is null)
        {
            return;
        }

        var startPosition = PositionAtOffset(_editor.Document.ContentStart, start);
        var endPosition = PositionAtOffset(startPosition, length);
        _editor.Selection.Select(startPosition, endPosition);
        _editor.Focus();
    }

    private static string? ShowTextDialog(string title, string label, string initial)
    {
        var box = new TextBox { Text = initial, FontSize = 18, Margin = new Thickness(12) };
        AutomationProperties.SetName(box, label);
        var dialog = new Window
        {
            Title = title,
            Width = 440,
            Height = 140,
            Content = box,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current?.MainWindow
        };
        string? result = null;
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                result = box.Text;
                dialog.DialogResult = true;
            }
            else if (e.Key == Key.Escape)
            {
                dialog.DialogResult = false;
            }
        };
        dialog.Loaded += (_, _) =>
        {
            box.Focus();
            box.SelectAll();
        };
        return dialog.ShowDialog() == true ? result : null;
    }

    private static string? ShowSuggestionsDialog(string word, IReadOnlyList<string> suggestions)
    {
        var list = new ListBox
        {
            ItemsSource = suggestions,
            FontSize = 20,
            Margin = new Thickness(12)
        };
        AutomationProperties.SetName(list, $"Suggestions for {word}. Enter replaces, Escape keeps the word.");
        var dialog = new Window
        {
            Title = $"Spell checker: {word}",
            Width = 440,
            Height = 360,
            Content = list,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current?.MainWindow
        };
        string? result = null;
        list.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && list.SelectedItem is string chosen)
            {
                result = chosen;
                dialog.DialogResult = true;
            }
            else if (e.Key == Key.Escape)
            {
                dialog.DialogResult = false;
            }
        };
        dialog.Loaded += (_, _) =>
        {
            list.SelectedIndex = 0;
            list.Focus();
        };
        return dialog.ShowDialog() == true ? result : null;
    }

    private void ShowToolsSettings()
    {
        if (_getSettings == null || _updateSettings == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "Tools Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "New documents save as",
                    Choices = new[] { "docx", "rtf", "txt" },
                    GetValue = () => _getSettings().WordProcessorSaveFormat,
                    SetValue = value => _updateSettings(s => s.WordProcessorSaveFormat = value)
                },
                new AppletSettingOption
                {
                    Label = "Announce word count when saving",
                    Choices = new[] { "Off", "On" },
                    GetValue = () => _getSettings().WordProcessorWordCountOnSave ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.WordProcessorWordCountOnSave = value == "On")
                }
            },
            _announce);
        RestoreFocus();
    }
}
