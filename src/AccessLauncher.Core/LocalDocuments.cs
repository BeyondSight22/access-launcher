using System;
using System.IO;

namespace AccessLauncher;

// Kenneth wants Access Launcher's folders together inside a
// "BrailleMER files" folder in the local Documents folder in his
// user folder, not scattered through Documents and not in the
// OneDrive-redirected Documents Windows reports as MyDocuments.
public static class LocalDocuments
{
    public static string Folder =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Documents",
            "BrailleMER files");

    // Move a launcher folder into BrailleMER files from wherever
    // it lived before: directly in local Documents, or in the
    // OneDrive-redirected Documents. Files already in the new
    // home are kept; moved files leave the old folder, and the
    // old folder is removed once empty.
    public static void MigrateFolder(string folderName)
    {
        try
        {
            var newFolder = Path.Combine(Folder, folderName);
            Directory.CreateDirectory(newFolder);

            var sources = new[]
            {
                Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Documents", folderName),
                Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    folderName)
            };

            foreach (var oldFolder in sources)
            {
                if (!Directory.Exists(oldFolder) ||
                    string.Equals(oldFolder, newFolder, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (var file in Directory.EnumerateFiles(oldFolder))
                {
                    var destination = Path.Combine(newFolder, Path.GetFileName(file));
                    if (!File.Exists(destination))
                    {
                        File.Move(file, destination);
                    }
                }

                // Remove the old folder once it holds nothing.
                if (Directory.GetFileSystemEntries(oldFolder).Length == 0)
                {
                    Directory.Delete(oldFolder);
                }
            }
        }
        catch
        {
            // Migration is best-effort; the new folder still works.
        }
    }

    // Rename a folder inside BrailleMER files, moving its files
    // into the new name and removing the old folder once empty.
    public static void RenameFolder(string oldName, string newName)
    {
        try
        {
            var oldFolder = Path.Combine(Folder, oldName);
            var newFolder = Path.Combine(Folder, newName);
            Directory.CreateDirectory(newFolder);
            if (!Directory.Exists(oldFolder) ||
                string.Equals(oldFolder, newFolder, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            foreach (var file in Directory.EnumerateFiles(oldFolder))
            {
                var destination = Path.Combine(newFolder, Path.GetFileName(file));
                if (!File.Exists(destination))
                {
                    File.Move(file, destination);
                }
            }

            if (Directory.GetFileSystemEntries(oldFolder).Length == 0)
            {
                Directory.Delete(oldFolder);
            }
        }
        catch
        {
            // Rename is best-effort; the new folder still works.
        }
    }
}
