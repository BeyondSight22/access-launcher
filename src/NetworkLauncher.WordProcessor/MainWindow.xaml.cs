using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace AccessLauncher;

// The Writing Desk: Kenneth's own word processor small
// app, sixth of the small apps Network Launcher downloads and
// sets up. Built 2026-12-27 after QUILL for All installed but
// did not work for him: "make that wordprocessor small app."
// Reuses the old in-launcher The Writing Desk's docx converter
// and spell/find logic from git history. Keyboard-first, no
// program sounds. Documents live in Documents\BrailleMER
// files; the last document reopens on start (continue
// current). A file path passed on the command line (File
// Manager opening a .docx or .rtf) opens that document.
//
// Keys: Control N new, Control O open, Control S save,
// Control Shift S save as, Control F find, F7 spell check,
// Control W word count, Control B bold, Control I italic,
// Control U underline, Control 1/2/3 headings, Control 0
// normal text, F1 help, Escape closes (asks about unsaved
// changes first).
public partial class WordProcessorMainWindow : Window
{
    private string? _currentPath;
    private string _currentName = "Untitled document";
    private bool _dirty;
    private bool _loading;

    public WordProcessorMainWindow()
    {
        InitializeComponent();
        Editor.TextChanged += (_, _) =>
        {
            if (!_loading)
            {
                _dirty = true;
            }
        };
        PreviewKeyDown += OnPreviewKeyDown;
        Closing += OnClosing;
        Loaded += OnLoaded;
    }

    private static string DocumentsFolder => LocalDocuments.Folder;

    private static string LastDocumentMarker => Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "AccessLauncher", "word-processor-last-document.txt");

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(DocumentsFolder);
        var args = Environment.GetCommandLineArgs().Skip(1)
            .FirstOrDefault(arg => File.Exists(arg));
        var path = args ?? ReadLastDocument();
        if (path is not null && File.Exists(path))
        {
            OpenDocumentPath(path);
        }
        else
        {
            Announce(
                "The Writing Desk. New document. Type to write. " +
                "Control S saves, F1 hears the keys.");
        }

        Editor.Focus();
    }

    private string? ReadLastDocument()
    {
        try
        {
            return File.Exists(LastDocumentMarker)
                ? File.ReadAllText(LastDocumentMarker).Trim()
                : null;
        }
        catch
        {
            return null;
        }
    }

    private void RememberLastDocument()
    {
        try
        {
            Directory.CreateDirectory(
                Path.GetDirectoryName(LastDocumentMarker)!);
            File.WriteAllText(LastDocumentMarker, _currentPath ?? string.Empty);
        }
        catch
        {
            // Continue-current is best effort.
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        var handled = true;
        switch (e.Key)
        {
            case Key.F1 when !control:
                Announce(
                    "The Writing Desk. Control N new document, " +
                    "Control O open, Control S save, Control " +
                    "Shift S save as, Control F find, F7 spell " +
                    "check, Control W word count, Control B " +
                    "bold, Control I italic, Control U " +
                    "underline, Control 1, 2, or 3 heading, " +
                    "Control 0 normal text, Alt F File menu, " +
                    "Alt E Edit menu, Escape closes.");
                break;
            case Key.F7 when !control:
                CheckSpelling();
                break;
            case Key.Escape when !control:
                // Escape inside a menu closes the menu only;
                // Escape in the document closes the app.
                if (e.OriginalSource is MenuItem ||
                    Keyboard.FocusedElement is MenuItem)
                {
                    handled = false;
                    break;
                }

                Close();
                break;
            case Key.N when control:
                NewDocument();
                break;
            case Key.O when control:
                OpenDocumentDialog();
                break;
            case Key.S when control && shift:
                SaveAs();
                break;
            case Key.S when control:
                SaveDocument();
                break;
            case Key.F when control:
                FindText();
                break;
            case Key.W when control:
                Announce(
                    $"{_currentName}: " +
                    $"{WordProcessorText.CountWords(EditorText)} words.");
                break;
            case Key.B when control:
                ToggleFormat(
                    TextElement.FontWeightProperty,
                    FontWeights.Bold, FontWeights.Normal, "Bold");
                break;
            case Key.I when control:
                ToggleFormat(
                    TextElement.FontStyleProperty,
                    FontStyles.Italic, FontStyles.Normal, "Italic");
                break;
            case Key.U when control:
                ToggleUnderline();
                break;
            case Key.D1 when control:
                SetHeading(1);
                break;
            case Key.D2 when control:
                SetHeading(2);
                break;
            case Key.D3 when control:
                SetHeading(3);
                break;
            case Key.D0 when control:
                SetHeading(0);
                break;
            default:
                handled = false;
                break;
        }

        if (handled)
        {
            e.Handled = true;
        }
    }

    private void OnClosing(
        object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_dirty)
        {
            return;
        }

        var result = MessageBox.Show(
            $"{_currentName} has unsaved changes. " +
            "Yes saves and closes. No closes without saving. " +
            "Cancel stays in The Writing Desk.",
            "The Writing Desk",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);
        if (result == MessageBoxResult.Cancel)
        {
            e.Cancel = true;
            Editor.Focus();
            return;
        }

        if (result == MessageBoxResult.Yes)
        {
            SaveDocument();
            if (_dirty)
            {
                // Save was canceled; stay open.
                e.Cancel = true;
                Editor.Focus();
            }
        }
    }

    private string EditorText => new TextRange(
        Editor.Document.ContentStart, Editor.Document.ContentEnd).Text;

    private void NewDocument()
    {
        if (_dirty && !ConfirmDiscard())
        {
            return;
        }

        _loading = true;
        Editor.Document = new FlowDocument(new Paragraph());
        _loading = false;
        _currentPath = null;
        _currentName = "Untitled document";
        _dirty = false;
        Title = "The Writing Desk";
        Announce("New document. Type to write.");
        Editor.Focus();
    }

    private bool ConfirmDiscard()
    {
        var result = MessageBox.Show(
            $"{_currentName} has unsaved changes. " +
            "Yes throws them away. No keeps writing.",
            "The Writing Desk",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
        {
            Announce("Kept writing.");
            Editor.Focus();
            return false;
        }

        return true;
    }

    private void OpenDocumentDialog()
    {
        if (_dirty && !ConfirmDiscard())
        {
            return;
        }

        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Open document",
            InitialDirectory = DocumentsFolder,
            Filter =
                "Documents (*.docx;*.rtf;*.txt)|*.docx;*.rtf;*.txt|" +
                "All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) == true)
        {
            OpenDocumentPath(dialog.FileName);
        }
        else
        {
            Announce("Open canceled.");
            Editor.Focus();
        }
    }

    private void OpenDocumentPath(string path)
    {
        try
        {
            _loading = true;
            if (path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            {
                Editor.Document = DocxConverter.Load(path);
            }
            else if (path.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase))
            {
                var document = new FlowDocument();
                using var stream = File.OpenRead(path);
                new TextRange(document.ContentStart, document.ContentEnd)
                    .Load(stream, DataFormats.Rtf);
                Editor.Document = document;
            }
            else
            {
                Editor.Document = new FlowDocument(
                    new Paragraph(new Run(File.ReadAllText(path))));
            }

            _loading = false;
            _currentPath = path;
            _currentName = Path.GetFileName(path);
            _dirty = false;
            Title = $"The Writing Desk - {_currentName}";
            RememberLastDocument();
            Announce(
                $"Opened {_currentName}. " +
                $"{WordProcessorText.CountWords(EditorText)} words.");
        }
        catch (Exception ex)
        {
            _loading = false;
            Announce($"Could not open {Path.GetFileName(path)}. {ex.Message}");
        }

        Editor.Focus();
    }

    private void SaveDocument()
    {
        if (_currentPath is null)
        {
            SaveAs();
            return;
        }

        WriteDocument(_currentPath);
    }

    private void SaveAs()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save document as",
            InitialDirectory = DocumentsFolder,
            FileName = _currentPath is null
                ? "Untitled document.docx"
                : Path.GetFileName(_currentPath),
            Filter =
                "Word document (*.docx)|*.docx|" +
                "Rich text (*.rtf)|*.rtf|" +
                "Plain text (*.txt)|*.txt"
        };
        if (dialog.ShowDialog(this) != true)
        {
            Announce("Save canceled.");
            Editor.Focus();
            return;
        }

        _currentPath = dialog.FileName;
        _currentName = Path.GetFileName(dialog.FileName);
        WriteDocument(dialog.FileName);
    }

    private void WriteDocument(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            {
                DocxConverter.Save(Editor.Document, path);
            }
            else if (path.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase))
            {
                using var stream = File.Create(path);
                new TextRange(
                        Editor.Document.ContentStart,
                        Editor.Document.ContentEnd)
                    .Save(stream, DataFormats.Rtf);
            }
            else
            {
                File.WriteAllText(path, EditorText);
            }

            _dirty = false;
            Title = $"The Writing Desk - {_currentName}";
            RememberLastDocument();
            Announce(
                $"Saved {_currentName}. " +
                $"{WordProcessorText.CountWords(EditorText)} words.");
        }
        catch (Exception ex)
        {
            Announce($"Could not save {_currentName}. {ex.Message}");
        }

        Editor.Focus();
    }

    private void ToggleFormat(
        DependencyProperty property, object onValue,
        object offValue, string label)
    {
        var selection = Editor.Selection;
        var turningOn = !Equals(selection.GetPropertyValue(property), onValue);
        selection.ApplyPropertyValue(
            property, turningOn ? onValue : offValue);
        _dirty = true;
        Announce($"{label} {(turningOn ? "on" : "off")}.");
        Editor.Focus();
    }

    private void ToggleUnderline()
    {
        var selection = Editor.Selection;
        var current = selection.GetPropertyValue(
            Inline.TextDecorationsProperty) as TextDecorationCollection;
        var turningOn = current is null || current.Count == 0;
        selection.ApplyPropertyValue(
            Inline.TextDecorationsProperty,
            turningOn ? TextDecorations.Underline : null);
        _dirty = true;
        Announce($"Underline {(turningOn ? "on" : "off")}.");
        Editor.Focus();
    }

    private void SetHeading(int level)
    {
        if (Editor.CaretPosition.Paragraph is not { } paragraph)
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
        _dirty = true;
        Announce($"{label}.");
        Editor.Focus();
    }

    private void FindText()
    {
        var query = ShowTextDialog("Find", "Text to find", string.Empty);
        if (string.IsNullOrEmpty(query))
        {
            Announce("Find canceled.");
            Editor.Focus();
            return;
        }

        var index = WordProcessorText.FindNext(
            EditorText, query, OffsetOf(Editor.CaretPosition));
        if (index < 0)
        {
            Announce($"Not found: {query}.");
            Editor.Focus();
            return;
        }

        SelectRange(index, query.Length);
        Announce($"Found {query}.");
    }

    // F7 spell checker from the old The Writing Desk: finds the
    // next misspelled word from the caret and offers
    // suggestions. WPF's built-in spell check does the work.
    private void CheckSpelling()
    {
        var text = EditorText;
        if (string.IsNullOrWhiteSpace(text))
        {
            Announce("Spell checker. The document is empty.");
            Editor.Focus();
            return;
        }

        var caret = OffsetOf(Editor.CaretPosition);
        for (var pass = 0; pass < 2; pass++)
        {
            var from = pass == 0 ? caret : 0;
            var to = pass == 0 ? text.Length : caret;
            for (var i = from; i < to; i++)
            {
                var position = PositionAtOffset(
                    Editor.Document.ContentStart, i);
                var error = Editor.GetSpellingError(position);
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
                    Announce(
                        $"Spell checker. Misspelled: {word}. " +
                        "No suggestions.");
                    return;
                }

                var replacement = ShowSuggestionsDialog(word, suggestions);
                if (replacement is not null)
                {
                    Editor.Selection.Text = replacement;
                    _dirty = true;
                    Announce(
                        $"Replaced {word} with {replacement}. " +
                        "Press F7 for the next word.");
                }
                else
                {
                    Announce($"Kept {word}. Press F7 for the next word.");
                }

                Editor.Focus();
                return;
            }
        }

        Announce("Spell checker. No misspelled words found.");
        Editor.Focus();
    }

    private int OffsetOf(TextPointer position) =>
        new TextRange(Editor.Document.ContentStart, position).Text.Length;

    private TextPointer PositionAtOffset(TextPointer start, int offset)
    {
        var position = start;
        var remaining = offset;
        while (remaining > 0 && position is not null)
        {
            var next = position.GetNextInsertionPosition(
                LogicalDirection.Forward);
            if (next is null)
            {
                break;
            }

            var step = new TextRange(position, next).Text.Length;
            if (step > remaining)
            {
                return position.GetPositionAtOffset(
                    remaining, LogicalDirection.Forward) ?? next;
            }

            remaining -= step;
            position = next;
        }

        return position ?? start;
    }

    private void SelectRange(int start, int length)
    {
        var startPosition = PositionAtOffset(
            Editor.Document.ContentStart, start);
        var endPosition = PositionAtOffset(startPosition, length);
        Editor.Selection.Select(startPosition, endPosition);
        Editor.Focus();
    }

    private string? ShowTextDialog(string title, string label, string initial)
    {
        var box = new TextBox
        {
            Text = initial, FontSize = 18, Margin = new Thickness(12)
        };
        AutomationProperties.SetName(box, label);
        var dialog = new Window
        {
            Title = title,
            Width = 440,
            Height = 140,
            Content = box,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this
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

    private string? ShowSuggestionsDialog(
        string word, IReadOnlyList<string> suggestions)
    {
        var list = new ListBox
        {
            ItemsSource = suggestions,
            FontSize = 20,
            Margin = new Thickness(12)
        };
        AutomationProperties.SetName(
            list,
            $"Suggestions for {word}. Enter replaces, Escape keeps the word.");
        var dialog = new Window
        {
            Title = $"Spell checker: {word}",
            Width = 440,
            Height = 360,
            Content = list,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this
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


    // Menu bar and context menu handlers: same actions as the
    // keys, focus returns to the document afterwards.
    private void OnMenuNew(object sender, RoutedEventArgs e) => NewDocument();
    private void OnMenuOpen(object sender, RoutedEventArgs e) => OpenDocumentDialog();
    private void OnMenuSave(object sender, RoutedEventArgs e) => SaveDocument();
    private void OnMenuSaveAs(object sender, RoutedEventArgs e) => SaveAs();
    private void OnMenuExit(object sender, RoutedEventArgs e) => Close();
    private void OnMenuFind(object sender, RoutedEventArgs e) => FindText();
    private void OnMenuSpellCheck(object sender, RoutedEventArgs e) => CheckSpelling();

    private void OnMenuWordCount(object sender, RoutedEventArgs e)
    {
        Announce(
            $"{_currentName}: " +
            $"{WordProcessorText.CountWords(EditorText)} words.");
        Editor.Focus();
    }

    private void OnMenuUndo(object sender, RoutedEventArgs e)
    {
        Editor.Undo();
        Announce("Undo.");
        Editor.Focus();
    }

    private void OnMenuRedo(object sender, RoutedEventArgs e)
    {
        Editor.Redo();
        Announce("Redo.");
        Editor.Focus();
    }

    private void OnMenuCut(object sender, RoutedEventArgs e)
    {
        Editor.Cut();
        Announce("Cut.");
        Editor.Focus();
    }

    private void OnMenuCopy(object sender, RoutedEventArgs e)
    {
        Editor.Copy();
        Announce("Copied.");
        Editor.Focus();
    }

    private void OnMenuPaste(object sender, RoutedEventArgs e)
    {
        Editor.Paste();
        Announce("Pasted.");
        Editor.Focus();
    }

    private void OnMenuSelectAll(object sender, RoutedEventArgs e)
    {
        Editor.SelectAll();
        Announce("All selected.");
        Editor.Focus();
    }

    private void OnMenuBold(object sender, RoutedEventArgs e) =>
        ToggleFormat(TextElement.FontWeightProperty,
            FontWeights.Bold, FontWeights.Normal, "Bold");

    private void OnMenuItalic(object sender, RoutedEventArgs e) =>
        ToggleFormat(TextElement.FontStyleProperty,
            FontStyles.Italic, FontStyles.Normal, "Italic");

    private void OnMenuUnderline(object sender, RoutedEventArgs e) =>
        ToggleUnderline();

    private void OnMenuHeading1(object sender, RoutedEventArgs e) => SetHeading(1);
    private void OnMenuHeading2(object sender, RoutedEventArgs e) => SetHeading(2);
    private void OnMenuHeading3(object sender, RoutedEventArgs e) => SetHeading(3);
    private void OnMenuNormalText(object sender, RoutedEventArgs e) => SetHeading(0);

    private void OnMenuKeyboardHelp(object sender, RoutedEventArgs e)
    {
        Announce(
            "The Writing Desk. Alt F File menu, Alt E Edit menu, " +
            "Alt O Format menu, Alt T Tools menu, Alt H Help " +
            "menu. Control N new, Control O open, Control S " +
            "save, Control Shift S save as, Control F find, F7 " +
            "spell check, Control W word count, Control B bold, " +
            "Control I italic, Control U underline, Control 1, " +
            "2, or 3 heading, Control 0 normal text, Escape " +
            "closes.");
        Editor.Focus();
    }

    private void OnMenuAbout(object sender, RoutedEventArgs e)
    {
        var version = System.Reflection.Assembly
            .GetExecutingAssembly().GetName().Version;
        Announce(
            $"The Writing Desk version {version?.ToString(3)}. " +
            "A small, useful app in Network Launcher.");
        Editor.Focus();
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        try
        {
            AutomationProperties.SetName(AnnouncementText, message);
            var peer = FrameworkElementAutomationPeer.FromElement(
                           AnnouncementText)
                       ?? FrameworkElementAutomationPeer
                           .CreatePeerForElement(AnnouncementText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch
        {
            // Announcement automation is best effort; never crash.
        }
    }
}
