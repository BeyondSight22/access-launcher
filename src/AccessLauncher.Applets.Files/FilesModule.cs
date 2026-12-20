using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Files v1: an easy-to-understand file manager.
// Up and Down move through folders first, then files.
// Enter opens a folder, or opens a file in its default app.
// Backspace goes up one folder, then to the list of drives.
// F5 refreshes. Control B announces battery status.
// Control F searches the current folder and its subfolders by name.
// F6 switches between the search box and the list. Escape clears
// search results and returns to the folder.
internal sealed class FilesModule
{
    private readonly Action<AppletId>? _openApplet;
    private readonly Func<bool> _menuMode;
    private readonly Func<string> _fileListLabels;
    private readonly Action<string>? _setFileListLabels;

    public FilesModule(
        Action<AppletId>? openApplet = null,
        Func<bool>? menuMode = null,
        Func<string>? fileListLabels = null,
        Action<string>? setFileListLabels = null)
    {
        _openApplet = openApplet;
        _menuMode = menuMode ?? (() => false);
        _fileListLabels = fileListLabels ?? (() => "Every item");
        _setFileListLabels = setFileListLabels;
    }

    private readonly ObservableCollection<string> _displayItems = new();
    private readonly List<FileEntry> _entries = new();

    private TextBlock? _currentFolderText;
    private ListBox? _filesList;
    private TextBox? _searchBox;
    private Action<string>? _announce;
    private bool _showingSearchResults;
    private string? _pendingDeletePath;
    private string? _clipboardPath;
    private bool _clipboardIsCut;

    // Null means the drives list is showing.
    private string? _currentFolder;

    public void Enter(TextBlock currentFolderText, ListBox filesList, TextBox searchBox, Action<string> announce)
    {
        _currentFolderText = currentFolderText;
        _filesList = filesList;
        _searchBox = searchBox;
        _announce = announce;
        _showingSearchResults = false;
        _filesList.ItemsSource = _displayItems;

        var startFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(startFolder) || !Directory.Exists(startFolder))
        {
            ShowDrives();
        }
        else
        {
            ShowFolder(startFolder);
        }
    }

    public void RestoreFocus()
    {
        _filesList?.Focus();
    }

    public bool CanLeave()
    {
        return true;
    }

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if (key != Key.Delete && !(_menuMode() && key == Key.D && modifiers == ModifierKeys.None))
        {
            _pendingDeletePath = null;
        }

        if (key == Key.D && modifiers.HasFlag(ModifierKeys.Control))
        {
            var documentsFolder = Path.Combine(
                LocalDocuments.Folder,
                "Access Documents");
            Directory.CreateDirectory(documentsFolder);
            ShowFolder(documentsFolder);
            return true;
        }

        if (key == Key.N && modifiers.HasFlag(ModifierKeys.Control) &&
            modifiers.HasFlag(ModifierKeys.Shift))
        {
            CreateFolderHere();
            return true;
        }

        if (key == Key.N && modifiers.HasFlag(ModifierKeys.Control))
        {
            // Jump straight to the Notes folder.
            var notesFolder = NoteStorage.GetDefaultNotesFolder();
            Directory.CreateDirectory(notesFolder);
            ShowFolder(notesFolder);
            return true;
        }

        if (key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control))
        {
            ShowFilesSettings();
            return true;
        }

        if (key == Key.F && modifiers.HasFlag(ModifierKeys.Control))
        {
            FocusSearchBox();
            return true;
        }

        if (key == Key.F6)
        {
            if (_searchBox?.IsKeyboardFocused == true)
            {
                _filesList?.Focus();
            }
            else
            {
                FocusSearchBox();
            }

            return true;
        }

        if (_searchBox?.IsKeyboardFocused == true)
        {
            if (key == Key.Enter)
            {
                RunSearch();
                return true;
            }

            if (key == Key.Escape)
            {
                ClearSearch();
                return true;
            }

            // Let typing, Backspace, and arrows edit the search text.
            return false;
        }

        // Classic mode letter actions from the file list, like
        // the old note takers: S search, R rename, D delete
        // (press twice), N new folder, C copy, X cut, V paste,
        // B battery, U up one folder, O Files settings.
        if (_menuMode() && modifiers == ModifierKeys.None)
        {
            switch (key)
            {
                case Key.S:
                    FocusSearchBox();
                    return true;
                case Key.R:
                    RenameSelected();
                    return true;
                case Key.D:
                    DeleteSelected();
                    return true;
                case Key.N:
                    CreateFolderHere();
                    return true;
                case Key.C:
                    CopySelected(cut: false);
                    return true;
                case Key.X:
                    CopySelected(cut: true);
                    return true;
                case Key.V:
                    PasteHere();
                    return true;
                case Key.B:
                    _announce?.Invoke(BatteryStatus.Describe());
                    return true;
                case Key.U:
                    GoUp();
                    return true;
                case Key.O:
                    ShowFilesSettings();
                    return true;
            }
        }

        // First-letter navigation: press a letter to jump to
        // the next file or folder starting with it. Pressing
        // again cycles through matches. In Classic mode the
        // action letters above take precedence; every other
        // letter navigates.
        if (modifiers == ModifierKeys.None && key >= Key.A && key <= Key.Z)
        {
            JumpToLetter((char)('A' + (key - Key.A)));
            return true;
        }

        if (key == Key.Escape && _showingSearchResults)
        {
            ClearSearch();
            return true;
        }

        if (key == Key.Delete)
        {
            DeleteSelected();
            return true;
        }

        if (key == Key.F2)
        {
            RenameSelected();
            return true;
        }

        if (key == Key.C && modifiers.HasFlag(ModifierKeys.Control))
        {
            CopySelected(cut: false);
            return true;
        }

        if (key == Key.X && modifiers.HasFlag(ModifierKeys.Control))
        {
            CopySelected(cut: true);
            return true;
        }

        if (key == Key.V && modifiers.HasFlag(ModifierKeys.Control))
        {
            PasteHere();
            return true;
        }

        if (key == Key.Enter)
        {
            OpenSelected();
            return true;
        }

        if (key == Key.Back)
        {
            GoUp();
            return true;
        }

        if (key == Key.F5)
        {
            Refresh();
            return true;
        }

        if (key == Key.B && modifiers.HasFlag(ModifierKeys.Control))
        {
            _announce?.Invoke(BatteryStatus.Describe());
            return true;
        }

        return false;
    }



    private void JumpToLetter(char letter)
    {
        if (_entries.Count == 0)
        {
            return;
        }

        var start = (_filesList?.SelectedIndex ?? -1) + 1;
        for (var offset = 0; offset < _entries.Count; offset++)
        {
            var index = (start + offset) % _entries.Count;
            if (_entries[index].Name.StartsWith(
                    letter.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                if (_filesList is not null)
                {
                    _filesList.SelectedIndex = index;
                    _filesList.ScrollIntoView(_displayItems[index]);
                    _filesList.Focus();
                }

                _announce?.Invoke(_displayItems[index]);
                return;
            }
        }

        _announce?.Invoke($"No file or folder starting with {letter}.");
    }

    private void CreateFolderHere()
    {
        if (_currentFolder == null)
        {
            _announce?.Invoke("Open a folder first, then create a new folder.");
            return;
        }

        var name = ShowRenameDialog("New folder");
        if (string.IsNullOrWhiteSpace(name))
        {
            _announce?.Invoke("New folder cancelled.");
            _filesList?.Focus();
            return;
        }

        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            _announce?.Invoke("That name has characters Windows does not allow.");
            _filesList?.Focus();
            return;
        }

        var path = Path.Combine(_currentFolder, name);
        if (Directory.Exists(path) || File.Exists(path))
        {
            _announce?.Invoke($"Something named {name} already exists here.");
            _filesList?.Focus();
            return;
        }

        try
        {
            Directory.CreateDirectory(path);
            _announce?.Invoke($"Folder {name} created.");
            RefreshKeepingPlace(name);
        }
        catch
        {
            _announce?.Invoke($"Could not create folder {name}.");
            _filesList?.Focus();
        }
    }

    private FileEntry? SelectedEntry()
    {
        var index = _filesList?.SelectedIndex ?? -1;
        return index >= 0 && index < _entries.Count ? _entries[index] : null;
    }

    private void DeleteSelected()
    {
        var entry = SelectedEntry();
        if (entry == null || _currentFolder == null)
        {
            _announce?.Invoke("Nothing to delete here.");
            return;
        }

        if (_pendingDeletePath != entry.FullPath)
        {
            _pendingDeletePath = entry.FullPath;
            _announce?.Invoke(
                $"Press Delete again to move {entry.Name} to the Recycle Bin. Any other key cancels.");
            return;
        }

        _pendingDeletePath = null;
        if (MoveToRecycleBin(entry.FullPath))
        {
            _announce?.Invoke($"{entry.Name} moved to the Recycle Bin.");
            RefreshKeepingPlace();
        }
        else
        {
            _announce?.Invoke($"Could not delete {entry.Name}. It may be in use.");
        }
    }

    private void RenameSelected()
    {
        var entry = SelectedEntry();
        if (entry == null || _currentFolder == null)
        {
            _announce?.Invoke("Nothing to rename here.");
            return;
        }

        var newName = ShowRenameDialog(entry.Name);
        if (string.IsNullOrWhiteSpace(newName) || newName == entry.Name)
        {
            _announce?.Invoke("Rename cancelled.");
            _filesList?.Focus();
            return;
        }

        if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            _announce?.Invoke("That name has characters Windows does not allow. Rename cancelled.");
            _filesList?.Focus();
            return;
        }

        var destination = Path.Combine(Path.GetDirectoryName(entry.FullPath)!, newName);
        if (File.Exists(destination) || Directory.Exists(destination))
        {
            _announce?.Invoke($"Something named {newName} already exists here. Rename cancelled.");
            _filesList?.Focus();
            return;
        }

        try
        {
            if (entry.IsFolder)
            {
                Directory.Move(entry.FullPath, destination);
            }
            else
            {
                File.Move(entry.FullPath, destination);
            }

            _announce?.Invoke($"Renamed to {newName}.");
            RefreshKeepingPlace(newName);
        }
        catch
        {
            _announce?.Invoke($"Could not rename {entry.Name}. It may be in use.");
            _filesList?.Focus();
        }
    }

    private static string? ShowRenameDialog(string currentName)
    {
        var box = new TextBox { Text = currentName, FontSize = 18, Margin = new Thickness(12) };
        AutomationProperties.SetName(box, "New name");
        var dialog = new Window
        {
            Title = "Rename",
            Width = 420,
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
                result = box.Text.Trim();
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
            var dot = currentName.LastIndexOf('.');
            box.Select(0, dot > 0 ? dot : currentName.Length);
        };
        return dialog.ShowDialog() == true ? result : null;
    }

    private void CopySelected(bool cut)
    {
        var entry = SelectedEntry();
        if (entry == null || _currentFolder == null)
        {
            _announce?.Invoke("Nothing to copy here.");
            return;
        }

        _clipboardPath = entry.FullPath;
        _clipboardIsCut = cut;
        try
        {
            var files = new System.Collections.Specialized.StringCollection { entry.FullPath };
            Clipboard.SetFileDropList(files);
        }
        catch
        {
            // Internal clipboard still works for paste in Files.
        }

        _announce?.Invoke(cut
            ? $"{entry.Name} cut. Go to a folder and press Control V to move it there."
            : $"{entry.Name} copied. Go to a folder and press Control V to paste it there.");
    }

    private void PasteHere()
    {
        if (_clipboardPath == null)
        {
            _announce?.Invoke("Nothing copied yet. Press Control C on a file or folder first.");
            return;
        }

        if (_currentFolder == null)
        {
            _announce?.Invoke("Open a folder first, then paste.");
            return;
        }

        var name = Path.GetFileName(_clipboardPath.TrimEnd(
            Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var destination = UniqueDestination(Path.Combine(_currentFolder, name));
        try
        {
            var isFolder = Directory.Exists(_clipboardPath);
            if (_clipboardIsCut)
            {
                if (isFolder)
                {
                    Directory.Move(_clipboardPath, destination);
                }
                else
                {
                    File.Move(_clipboardPath, destination);
                }

                _announce?.Invoke($"Moved {name} here.");
                _clipboardPath = null;
                _clipboardIsCut = false;
            }
            else
            {
                if (isFolder)
                {
                    CopyFolder(_clipboardPath, destination);
                }
                else
                {
                    File.Copy(_clipboardPath, destination);
                }

                _announce?.Invoke($"Pasted {Path.GetFileName(destination)} here.");
            }

            RefreshKeepingPlace(Path.GetFileName(destination));
        }
        catch
        {
            _announce?.Invoke($"Could not paste {name} here.");
        }
    }

    private static string UniqueDestination(string destination)
    {
        if (!File.Exists(destination) && !Directory.Exists(destination))
        {
            return destination;
        }

        var folder = Path.GetDirectoryName(destination)!;
        var stem = Path.GetFileNameWithoutExtension(destination);
        var extension = Path.GetExtension(destination);
        for (var i = 2; ; i++)
        {
            var candidate = Path.Combine(folder, $"{stem} ({i}){extension}");
            if (!File.Exists(candidate) && !Directory.Exists(candidate))
            {
                return candidate;
            }
        }
    }

    private static void CopyFolder(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        }

        foreach (var folder in Directory.EnumerateDirectories(source))
        {
            CopyFolder(folder, Path.Combine(destination, Path.GetFileName(folder)));
        }
    }

    private void RefreshKeepingPlace(string? selectName = null)
    {
        var index = _filesList?.SelectedIndex ?? 0;
        if (_currentFolder == null)
        {
            ShowDrives();
            return;
        }

        ShowFolder(_currentFolder, announce: false);
        if (_filesList == null || _entries.Count == 0)
        {
            return;
        }

        var target = selectName == null
            ? Math.Min(index, _entries.Count - 1)
            : Math.Max(0, _entries.FindIndex(e =>
                string.Equals(e.Name, selectName, StringComparison.OrdinalIgnoreCase)));
        _filesList.SelectedIndex = target;
        _filesList.Focus();
    }

    // Moves a file or folder to the Recycle Bin, like Windows Explorer.
    private static bool MoveToRecycleBin(string path)
    {
        var operation = new ShFileOpStruct
        {
            WFunc = 3, // FO_DELETE
            PFrom = path + '\0' + '\0',
            FFlags = 0x40 | 0x10 | 0x400 // allow undo, no confirmation, no error UI
        };
        return ShFileOperation(ref operation) == 0;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileOpStruct
    {
        public IntPtr Hwnd;
        public uint WFunc;
        [MarshalAs(UnmanagedType.LPWStr)] public string PFrom;
        [MarshalAs(UnmanagedType.LPWStr)] public string? PTo;
        public ushort FFlags;
        public bool FAnyOperationsAborted;
        public IntPtr HNameMappings;
        [MarshalAs(UnmanagedType.LPWStr)] public string? LpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHFileOperationW")]
    private static extern int ShFileOperation(ref ShFileOpStruct fileOp);

    private void OpenSelected()
    {
        var index = _filesList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _entries.Count)
        {
            return;
        }

        var entry = _entries[index];
        if (entry.IsFolder)
        {
            ShowFolder(entry.FullPath);
            return;
        }

        // Documents open in the Word Processor, not Microsoft Word.
        if (_openApplet is not null &&
            (entry.FullPath.EndsWith(".docx", StringComparison.OrdinalIgnoreCase) ||
             entry.FullPath.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase)))
        {
            PendingDocument.Path = entry.FullPath;
            _announce?.Invoke($"Opening {entry.Name} in the Word Processor.");
            _openApplet(AppletId.Tools);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(entry.FullPath) { UseShellExecute = true });
            _announce?.Invoke(FilesAnnouncementText.OpeningFile(entry.Name));
        }
        catch
        {
            _announce?.Invoke(FilesAnnouncementText.OpenFailed(entry.Name));
        }
    }

    private void FocusSearchBox()
    {
        if (_searchBox == null)
        {
            return;
        }

        _searchBox.Focus();
        _searchBox.SelectAll();
        _announce?.Invoke(FilesAnnouncementText.SearchPrompt());
    }

    private void RunSearch()
    {
        var query = _searchBox?.Text.Trim() ?? string.Empty;
        if (query.Length == 0)
        {
            _announce?.Invoke(FilesAnnouncementText.SearchPrompt());
            return;
        }

        if (_currentFolder == null)
        {
            _announce?.Invoke(FilesAnnouncementText.SearchNeedsFolder());
            return;
        }

        var results = SearchFolder(_currentFolder, query);
        _showingSearchResults = true;
        SetEntries(results);

        if (_currentFolderText != null)
        {
            _currentFolderText.Text = $"Search results for {query} in {_currentFolder}";
        }

        _announce?.Invoke(FilesAnnouncementText.SearchResults(
            query,
            _entries.Count,
            _displayItems.FirstOrDefault()));
    }

    private void ClearSearch()
    {
        if (_searchBox != null)
        {
            _searchBox.Text = string.Empty;
        }

        var wasShowingResults = _showingSearchResults;
        _showingSearchResults = false;

        if (_currentFolder == null)
        {
            ShowDrives();
            return;
        }

        ShowFolder(_currentFolder, announce: !wasShowingResults);
        if (wasShowingResults)
        {
            _announce?.Invoke(FilesAnnouncementText.SearchCleared(FolderDisplayName(_currentFolder)));
        }
    }

    private static List<FileEntry> SearchFolder(string folderPath, string query)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };

        var results = new List<FileEntry>();
        try
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(folderPath, "*", options))
            {
                var name = Path.GetFileName(path);
                if (!name.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var parentName = FolderDisplayName(Path.GetDirectoryName(path) ?? folderPath);
                var isFolder = Directory.Exists(path);
                var display = isFolder
                    ? $"Folder: {name}, in {parentName}"
                    : $"File: {name}, {FormatSize(path)}, in {parentName}";
                results.Add(new FileEntry(name, path, isFolder, display));

                if (results.Count >= 200)
                {
                    break;
                }
            }
        }
        catch
        {
            // Return whatever was found before the error.
        }

        return results
            .OrderByDescending(entry => entry.IsFolder)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void GoUp()
    {
        if (_showingSearchResults)
        {
            ClearSearch();
            return;
        }

        if (_currentFolder == null)
        {
            _announce?.Invoke(FilesAnnouncementText.AlreadyAtTop());
            return;
        }

        var parent = Directory.GetParent(_currentFolder);
        if (parent == null)
        {
            ShowDrives();
            return;
        }

        ShowFolder(parent.FullName);
    }

    private void Refresh()
    {
        if (_currentFolder == null)
        {
            ShowDrives();
        }
        else
        {
            ShowFolder(_currentFolder);
        }
    }

    private void ShowFolder(string folderPath, bool announce = true)
    {
        List<FileEntry> entries;
        try
        {
            entries = ReadFolder(folderPath);
        }
        catch
        {
            _announce?.Invoke(FilesAnnouncementText.FolderUnavailable(FolderDisplayName(folderPath)));
            return;
        }

        _currentFolder = folderPath;
        _showingSearchResults = false;
        SetEntries(entries);

        if (_currentFolderText != null)
        {
            _currentFolderText.Text = folderPath;
        }

        if (announce)
        {
            _announce?.Invoke(FilesAnnouncementText.FolderOpened(
                FolderDisplayName(folderPath),
                _entries.Count,
                _displayItems.FirstOrDefault()));
        }
    }

    private void ShowDrives()
    {
        _currentFolder = null;
        _showingSearchResults = false;

        var entries = DriveInfo.GetDrives()
            .Where(drive => drive.IsReady)
            .Select(drive => new FileEntry(
                Name: drive.Name,
                FullPath: drive.RootDirectory.FullName,
                IsFolder: true,
                DisplayText: $"Drive: {drive.Name}"))
            .ToList();

        SetEntries(entries);

        if (_currentFolderText != null)
        {
            _currentFolderText.Text = "Drives";
        }

        _announce?.Invoke(FilesAnnouncementText.DrivesOpened(
            _entries.Count,
            _displayItems.FirstOrDefault()));
    }

    private void SetEntries(List<FileEntry> entries)
    {
        _entries.Clear();
        _entries.AddRange(entries);
        _displayItems.Clear();
        var labels = _fileListLabels();
        var folderLabeled = false;
        var fileLabeled = false;
        foreach (var entry in entries)
        {
            // DisplayText carries "Folder: " / "File: " and, for
            // files, the size. The label setting decides whether
            // the word is spoken on every item, only on the
            // first folder and first file, or never.
            var text = entry.DisplayText;
            var prefix = entry.IsFolder ? "Folder: " : "File: ";
            var labeled = labels switch
            {
                "Never" => false,
                "First of each kind" => entry.IsFolder ? !folderLabeled : !fileLabeled,
                _ => true
            };
            if (entry.IsFolder)
            {
                folderLabeled = true;
            }
            else
            {
                fileLabeled = true;
            }

            if (!labeled && text.StartsWith(prefix, StringComparison.Ordinal))
            {
                text = text[prefix.Length..];
            }

            _displayItems.Add(text);
        }

        if (_filesList != null)
        {
            _filesList.SelectedIndex = _displayItems.Count > 0 ? 0 : -1;
            _filesList.Focus();
        }
    }

    private static List<FileEntry> ReadFolder(string folderPath)
    {
        var folders = new List<FileEntry>();
        foreach (var path in Directory.EnumerateDirectories(folderPath))
        {
            var name = Path.GetFileName(path);
            folders.Add(new FileEntry(name, path, IsFolder: true, $"Folder: {name}"));
        }

        var files = new List<FileEntry>();
        foreach (var path in Directory.EnumerateFiles(folderPath))
        {
            var name = Path.GetFileName(path);
            files.Add(new FileEntry(name, path, IsFolder: false, $"File: {name}, {FormatSize(path)}"));
        }

        return folders
            .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .Concat(files.OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase))
            .ToList();
    }

    private static string FolderDisplayName(string folderPath)
    {
        var name = Path.GetFileName(folderPath.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar));
        return string.IsNullOrWhiteSpace(name) ? folderPath : name;
    }

    private static string FormatSize(string filePath)
    {
        try
        {
            var bytes = new FileInfo(filePath).Length;
            if (bytes < 1024)
            {
                return $"{bytes} bytes";
            }

            if (bytes < 1024 * 1024)
            {
                return $"{bytes / 1024.0:0.#} kilobytes";
            }

            if (bytes < 1024L * 1024 * 1024)
            {
                return $"{bytes / (1024.0 * 1024):0.#} megabytes";
            }

            return $"{bytes / (1024.0 * 1024 * 1024):0.#} gigabytes";
        }
        catch
        {
            return "size unknown";
        }
    }

    private sealed record FileEntry(string Name, string FullPath, bool IsFolder, string DisplayText);

    // Files has its own settings, like every applet will:
    // Control comma in Modern mode, O in Classic. Left and
    // Right change an option, Control S saves, Escape cancels.
    private void ShowFilesSettings()
    {
        var choices = new[] { "Every item", "First of each kind", "Never" };
        var index = Math.Max(0, Array.IndexOf(choices, _fileListLabels()));

        var window = new Window
        {
            Title = "Files Settings",
            Width = 520,
            Height = 260,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current?.MainWindow
        };
        var list = new ListBox();
        AutomationProperties.SetName(list, "Files settings");
        void Refresh()
        {
            list.ItemsSource = new[]
            {
                $"File list labels: {choices[index]}"
            };
            list.SelectedIndex = 0;
        }
        Refresh();
        var panel = new StackPanel { Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock
        {
            Text = "Files Settings. Left and Right change an option. Control S saves. Escape cancels.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        });
        panel.Children.Add(list);
        window.Content = panel;
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Left || e.Key == Key.Right)
            {
                index = (index + (e.Key == Key.Right ? 1 : choices.Length - 1)) % choices.Length;
                Refresh();
                _announce?.Invoke($"File list labels: {choices[index]}");
                e.Handled = true;
            }
            else if (e.Key == Key.S && e.KeyboardDevice.Modifiers.HasFlag(ModifierKeys.Control))
            {
                _setFileListLabels?.Invoke(choices[index]);
                window.Close();
                _announce?.Invoke($"Files settings saved. File list labels: {choices[index]}.");
                if (_currentFolder != null)
                {
                    ShowFolder(_currentFolder);
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                window.Close();
                _announce?.Invoke("Files settings cancelled.");
                e.Handled = true;
            }
        };
        window.Loaded += (_, _) =>
        {
            list.Focus();
            _announce?.Invoke($"Files Settings. File list labels: {choices[index]}. Left and Right change, Control S saves, Escape cancels.");
        };
        window.ShowDialog();
        _filesList?.Focus();
    }
}
