using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using Microsoft.Win32;

namespace AccessLauncher;

// Notetastic (Kenneth's name, 2026-12-28): his own plain
// text files editor, brought back editor-like as a small
// app under Useful apps. New, open, save, and save-as
// plain .txt files in Documents\BrailleMER files; the
// last file reopens on start. Control N new, Control O
// open, Control S save, Control Shift S save as, Control
// F find, Control W word count, F1 help, Escape closes
// with an unsaved-changes prompt. No program sounds.
public partial class NotetasticMainWindow : Window
{
    private string? _path;
    private bool _dirty;
    private string _findText = string.Empty;

    public NotetasticMainWindow()
    {
        InitializeComponent();
        Editor.TextChanged += (_, _) => _dirty = true;
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) =>
        {
            var last = LastFilePath();
            if (last is not null && File.Exists(last))
            {
                LoadFile(last);
            }
            else
            {
                Announce("Notetastic. New file. Type to write. Control S saves.");
            }
            Editor.Focus();
        };
    }

    private static string FilesFolder()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "BrailleMER files");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static string StatePath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AccessLauncher", "notetastic-last-file.txt");

    private static string? LastFilePath()
    {
        try
        {
            var state = StatePath();
            return File.Exists(state)
                ? File.ReadAllText(state).Trim()
                : null;
        }
        catch { return null; }
    }

    private void RememberLastFile()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StatePath())!);
            File.WriteAllText(StatePath(), _path ?? string.Empty);
        }
        catch { }
    }

    private string DisplayName =>
        _path is null ? "Untitled" : Path.GetFileName(_path);

    private void UpdateTitle() => Title = $"Notetastic - {DisplayName}";

    private void LoadFile(string path)
    {
        try
        {
            Editor.Text = File.ReadAllText(path);
            _path = path;
            _dirty = false;
            UpdateTitle();
            RememberLastFile();
            Announce($"Notetastic. {DisplayName} open. " +
                $"{WordCount()} words.");
        }
        catch (Exception ex)
        {
            Announce($"That file could not be opened. {ex.Message}");
        }
    }

    private bool SaveTo(string path)
    {
        try
        {
            File.WriteAllText(path, Editor.Text);
            _path = path;
            _dirty = false;
            UpdateTitle();
            RememberLastFile();
            Announce($"Saved {DisplayName}.");
            return true;
        }
        catch (Exception ex)
        {
            Announce($"That file could not be saved. {ex.Message}");
            return false;
        }
    }

    private bool Save()
    {
        if (_path is not null) return SaveTo(_path);
        return SaveAs();
    }

    private bool SaveAs()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save file",
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            InitialDirectory = FilesFolder(),
            FileName = _path is null ? "Untitled.txt" : DisplayName
        };
        return dialog.ShowDialog(this) == true && SaveTo(dialog.FileName);
    }

    // True when it is safe to leave the current text behind.
    private bool ConfirmDiscard()
    {
        if (!_dirty) return true;
        var answer = MessageBox.Show(
            $"{DisplayName} has unsaved changes. Save before continuing?",
            "Notetastic",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);
        return answer switch
        {
            MessageBoxResult.Yes => Save(),
            MessageBoxResult.No => true,
            _ => false
        };
    }

    private int WordCount() => Editor.Text
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .Length;

    private void OnNew(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard()) return;
        Editor.Text = string.Empty;
        _path = null;
        _dirty = false;
        UpdateTitle();
        Announce("Notetastic. New file. Type to write.");
        Editor.Focus();
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard()) return;
        var dialog = new OpenFileDialog
        {
            Title = "Open file",
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            InitialDirectory = FilesFolder()
        };
        if (dialog.ShowDialog(this) == true)
        {
            LoadFile(dialog.FileName);
            Editor.Focus();
        }
    }

    private void OnSave(object sender, RoutedEventArgs e) => Save();

    private void OnSaveAs(object sender, RoutedEventArgs e) => SaveAs();

    private void OnWordCount(object sender, RoutedEventArgs e) =>
        Announce($"{DisplayName} has {WordCount()} words, " +
            $"{Editor.Text.Length} characters.");

    private void OnFind(object sender, RoutedEventArgs e)
    {
        var prompt = new NotetasticFindDialog(_findText) { Owner = this };
        if (prompt.ShowDialog() != true ||
            string.IsNullOrEmpty(prompt.FindText))
        {
            Announce("Find canceled.");
            Editor.Focus();
            return;
        }
        _findText = prompt.FindText;
        var start = Editor.SelectionStart + Editor.SelectionLength;
        var index = Editor.Text.IndexOf(
            _findText, Math.Min(start, Editor.Text.Length),
            StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            index = Editor.Text.IndexOf(
                _findText, StringComparison.OrdinalIgnoreCase);
        }
        if (index < 0)
        {
            Announce($"{_findText} was not found.");
        }
        else
        {
            Editor.Select(index, _findText.Length);
            Announce($"Found {_findText}.");
        }
        Editor.Focus();
    }

    private void OnHelp(object sender, RoutedEventArgs e) =>
        Announce("Notetastic. Plain text files editor. " +
            "Control N new file, Control O open, Control S save, " +
            "Control Shift S save as, Control F find, Control W " +
            "word count, Alt F File menu, Alt E Edit menu, " +
            "F1 help, Escape closes.");

    private void OnAbout(object sender, RoutedEventArgs e)
    {
        var version = typeof(NotetasticMainWindow).Assembly
            .GetName().Version;
        Announce($"Notetastic version {version?.ToString(3)}. " +
            "Kenneth's plain text files editor.");
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(
        System.ComponentModel.CancelEventArgs e)
    {
        if (!ConfirmDiscard()) e.Cancel = true;
        base.OnClosing(e);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        if (mods == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.N: OnNew(sender, e); break;
                case Key.O: OnOpen(sender, e); break;
                case Key.S: Save(); break;
                case Key.F: OnFind(sender, e); break;
                case Key.W: OnWordCount(sender, e); break;
                default: return;
            }
            e.Handled = true;
            return;
        }
        if (mods == (ModifierKeys.Control | ModifierKeys.Shift) &&
            e.Key == Key.S)
        {
            SaveAs();
            e.Handled = true;
            return;
        }
        if (mods == ModifierKeys.None && e.Key == Key.F1)
        {
            OnHelp(sender, e);
            e.Handled = true;
        }
        else if (mods == ModifierKeys.None && e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        try
        {
            AutomationProperties.SetName(AnnouncementText, message);
            var peer = FrameworkElementAutomationPeer
                .FromElement(AnnouncementText)
                ?? FrameworkElementAutomationPeer
                    .CreatePeerForElement(AnnouncementText);
            peer?.RaiseAutomationEvent(
                AutomationEvents.LiveRegionChanged);
        }
        catch { }
    }
}

// Small accessible find prompt: type, Enter finds, Escape
// cancels.
internal sealed class NotetasticFindDialog : Window
{
    private readonly System.Windows.Controls.TextBox _box;

    public NotetasticFindDialog(string initial)
    {
        Title = "Find";
        Width = 500;
        Height = 200;
        AutomationProperties.SetName(this, "Find");
        _box = new System.Windows.Controls.TextBox
        {
            Text = initial,
            FontSize = 22,
            Margin = new Thickness(12)
        };
        AutomationProperties.SetName(_box, "Text to find");
        Content = _box;
        Loaded += (_, _) =>
        {
            _box.Focus();
            _box.SelectAll();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                FindText = _box.Text;
                DialogResult = true;
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                DialogResult = false;
                e.Handled = true;
            }
        };
    }

    public string FindText { get; private set; } = string.Empty;
}
