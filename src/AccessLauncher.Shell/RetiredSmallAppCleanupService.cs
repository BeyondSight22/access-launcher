using System;
using System.IO;

namespace AccessLauncher;

// Kenneth, 2026-12-29: Bop It Audio Game is removed from
// Network Launcher and is a separate full Windows app
// instead, not included here. On startup, remove the copy
// the launcher had set up: its small-apps install folders
// and any Desktop/Start shortcut pointing into them.
// A shortcut pointing at the separate app's own install
// folder is left alone. Settings/high-score data in
// Documents is kept; the separate app carries it over.
// Best effort: failure (game still open) retries next start.
internal static class RetiredSmallAppCleanupService
{
    public static void CleanUp()
    {
        try
        {
            var localAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            var smallApps = Path.Combine(localAppData,
                "Programs", "Network Launcher Small Apps");
            foreach (var name in SmallAppCatalog.RetiredNames)
            {
                var dir = Path.Combine(smallApps, name);
                try
                {
                    if (Directory.Exists(dir))
                        Directory.Delete(dir, recursive: true);
                }
                catch { /* Still open; next startup retries. */ }
            }

            foreach (var folder in new[]
                     {
                         Environment.GetFolderPath(
                             Environment.SpecialFolder.DesktopDirectory),
                         Environment.GetFolderPath(
                             Environment.SpecialFolder.Programs)
                     })
            {
                foreach (var name in SmallAppCatalog.RetiredNames)
                {
                    var shortcut = Path.Combine(
                        folder, name + ".lnk");
                    try
                    {
                        if (File.Exists(shortcut) &&
                            PointsInto(shortcut, smallApps))
                        {
                            File.Delete(shortcut);
                        }
                    }
                    catch { /* Best effort only. */ }
                }
            }
        }
        catch { /* Cleanup must never stop startup. */ }
    }

    private static bool PointsInto(string shortcut, string folder)
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null) return false;
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic link = shell.CreateShortcut(shortcut);
            string target = link.TargetPath ?? string.Empty;
            return target.StartsWith(
                folder + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
