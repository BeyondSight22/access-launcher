using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessNote;

// Access Files v1: an easy-to-understand file manager.
// Up and Down move through folders first, then files.
// Enter opens a folder, or opens a file in its default app.
// Backspace goes up one folder, then to the list of drives.
// F5 refreshes. Control B announces battery status.
// Control F searches the current folder and its subfolders by name.
// F6 switches between the search box and the list. Escape clears
// search results and returns to the folder.
internal sealed class FilesModule
{
    private readonly ObservableCollection<string> _displayItems = new();
    private readonly List<FileEntry> _entries = new();

    private TextBlock? _currentFolderText;
    private ListBox? _filesList;
    private TextBox? _searchBox;
    private Action<string>? _announce;
    private bool _showingSearchResults;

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
        if (key == Key.N && modifiers.HasFlag(ModifierKeys.Control))
        {
            // Jump straight to the Access Notes folder.
            var notesFolder = NoteStorage.GetDefaultNotesFolder();
            Directory.CreateDirectory(notesFolder);
            ShowFolder(notesFolder);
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

        if (key == Key.Escape && _showingSearchResults)
        {
            ClearSearch();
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
        foreach (var entry in entries)
        {
            _displayItems.Add(entry.DisplayText);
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
}
