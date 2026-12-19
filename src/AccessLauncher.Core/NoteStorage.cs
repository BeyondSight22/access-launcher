using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace AccessLauncher;

// Notes storage, rewritten for Kenneth: each note is a plain
// .txt file in Documents\Notes, so notes show up in the
// Files applet and can be opened anywhere. The old SQLite
// database is only read once, to migrate existing notes into files.
public sealed class NoteStorage : INoteStorage
{
    private readonly string _databasePath;
    private readonly string _notesFolder;

    public NoteStorage(string databasePath)
        : this(databasePath, GetDefaultNotesFolder())
    {
    }

    public NoteStorage(string databasePath, string notesFolder)
    {
        _databasePath = databasePath;
        _notesFolder = notesFolder;
    }

    public static string GetDefaultDatabasePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(appData, "AccessLauncher");
        return Path.Combine(dir, "access-note.db");
    }

    public static string GetDefaultNotesFolder()
    {
        var documents = LocalDocuments.Folder;
        return Path.Combine(documents, "Editor files");
    }

    public string NotesFolder => _notesFolder;

    public IReadOnlyList<NoteDocument> LoadNotes()
    {
        Directory.CreateDirectory(_notesFolder);
        // Editor rewrite: notes used to live in Access Notes.
        // Bring those .txt files into the Editor folder once,
        // keeping anything already there.
        try
        {
            foreach (var oldName in new[] { "Access Notes", "Editor" })
            {
                var oldFolder = Path.Combine(LocalDocuments.Folder, oldName);
                if (!Directory.Exists(oldFolder) ||
                    string.Equals(oldFolder, _notesFolder, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (var file in Directory.EnumerateFiles(oldFolder, "*.txt"))
                {
                    var destination = Path.Combine(_notesFolder, Path.GetFileName(file));
                    if (!File.Exists(destination))
                    {
                        File.Copy(file, destination);
                    }
                }
            }
        }
        catch
        {
            // Migration is best effort; Editor still opens.
        }
        // Access Launcher folders live in the local Documents
        // folder in Kenneth's user folder. Create them at startup
        // and copy anything left in the old OneDrive location.
        foreach (var folderName in new[]
                 {
                     "Access Notes", "Access Documents",
                     "Calendar data", "Recordings"
                 })
        {
            LocalDocuments.MigrateFolder(folderName);
        }

        LocalDocuments.RenameFolder("Access Calendar", "Calendar data");
        LocalDocuments.RenameFolder("Access Launcher Recordings", "Recordings");
        MigrateFromDatabaseIfNeeded();

        var notes = new List<NoteDocument>();
        foreach (var file in Directory.EnumerateFiles(_notesFolder, "*.txt"))
        {
            var title = Path.GetFileNameWithoutExtension(file);
            var content = File.ReadAllText(file);
            var modified = File.GetLastWriteTimeUtc(file);
            notes.Add(NoteDocument.FromPersisted(title, title, content, modified));
        }

        return notes.OrderByDescending(note => note.LastModifiedUtc).ToList();
    }

    public void SaveNotes(IEnumerable<NoteDocument> notes)
    {
        Directory.CreateDirectory(_notesFolder);
        // Editor rewrite: notes used to live in Access Notes.
        // Bring those .txt files into the Editor folder once,
        // keeping anything already there.
        try
        {
            foreach (var oldName in new[] { "Access Notes", "Editor" })
            {
                var oldFolder = Path.Combine(LocalDocuments.Folder, oldName);
                if (!Directory.Exists(oldFolder) ||
                    string.Equals(oldFolder, _notesFolder, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (var file in Directory.EnumerateFiles(oldFolder, "*.txt"))
                {
                    var destination = Path.Combine(_notesFolder, Path.GetFileName(file));
                    if (!File.Exists(destination))
                    {
                        File.Copy(file, destination);
                    }
                }
            }
        }
        catch
        {
            // Migration is best effort; Editor still opens.
        }

        var keptFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var note in notes)
        {
            var fileName = MakeUniqueFileName(note.PersistedTitle, keptFiles);
            keptFiles.Add(fileName);
            File.WriteAllText(Path.Combine(_notesFolder, fileName), note.PersistedContent);
        }

        foreach (var file in Directory.EnumerateFiles(_notesFolder, "*.txt"))
        {
            if (!keptFiles.Contains(Path.GetFileName(file)))
            {
                File.Delete(file);
            }
        }
    }

    private static string MakeUniqueFileName(string title, HashSet<string> used)
    {
        var safe = SanitizeFileName(title);
        var candidate = safe + ".txt";
        var counter = 2;
        while (used.Contains(candidate))
        {
            candidate = $"{safe} ({counter}).txt";
            counter++;
        }

        return candidate;
    }

    internal static string SanitizeFileName(string title)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = title.Trim().Select(c => invalid.Contains(c) ? '-' : c).ToArray();
        var safe = new string(chars).Trim().TrimEnd('.');
        return string.IsNullOrWhiteSpace(safe) ? "Untitled note" : safe;
    }

    private void MigrateFromDatabaseIfNeeded()
    {
        if (Directory.EnumerateFiles(_notesFolder, "*.txt").Any() ||
            !File.Exists(_databasePath))
        {
            return;
        }

        try
        {
            using var connection = new SqliteConnection(
                new SqliteConnectionStringBuilder
                {
                    DataSource = _databasePath,
                    Mode = SqliteOpenMode.ReadOnly
                }.ToString());
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT title, content FROM notes;";
            using var reader = command.ExecuteReader();
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read())
            {
                var fileName = MakeUniqueFileName(reader.GetString(0), used);
                used.Add(fileName);
                File.WriteAllText(Path.Combine(_notesFolder, fileName), reader.GetString(1));
            }
        }
        catch (SqliteException)
        {
            // No notes table yet; nothing to migrate.
        }
    }
}
