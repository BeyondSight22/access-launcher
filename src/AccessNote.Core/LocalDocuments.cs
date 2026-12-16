using System;
using System.IO;

namespace AccessNote;

// Kenneth wants Access Launcher's folders in the local Documents
// folder inside his user folder, not the OneDrive-redirected
// Documents that Windows reports as MyDocuments.
public static class LocalDocuments
{
    public static string Folder =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Documents");

    // One-time move: copy anything from the old (possibly
    // OneDrive) location that is not already in the local folder.
    public static void MigrateFolder(string folderName)
    {
        try
        {
            var oldFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                folderName);
            var newFolder = Path.Combine(Folder, folderName);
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
                    File.Copy(file, destination);
                }
            }
        }
        catch
        {
            // Migration is best-effort; the local folder still works.
        }
    }
}
