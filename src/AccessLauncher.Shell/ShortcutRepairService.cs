using System;
using System.Diagnostics;
using System.IO;

namespace AccessLauncher;

// Repairs Network Launcher's own shortcuts on every startup:
// creates/refreshes "Network Launcher" on the Desktop and in
// the Start menu pointing at this exe, and removes the old
// "Access Launcher" shortcuts left by the rename. Best
// effort only: a shortcut problem must never stop the app
// opening, so failures are logged and swallowed.
internal static class ShortcutRepairService
{
    public static void Repair()
    {
        try
        {
            var exePath = Process.GetCurrentProcess()
                .MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(exePath) ||
                !File.Exists(exePath))
            {
                return;
            }

            var desktop = Environment.GetFolderPath(
                Environment.SpecialFolder.DesktopDirectory);
            var programs = Environment.GetFolderPath(
                Environment.SpecialFolder.Programs);
            var workingDirectory =
                Path.GetDirectoryName(exePath) ?? AppContext.BaseDirectory;

            foreach (var shortcut in
                     ShortcutRepairPlan.ShortcutsToCreate(
                         desktop, programs))
            {
                CreateShortcut(shortcut, exePath, workingDirectory);
            }

            foreach (var shortcut in
                     ShortcutRepairPlan.ShortcutsToRemove(
                         desktop, programs))
            {
                if (File.Exists(shortcut))
                {
                    File.Delete(shortcut);
                }
            }
        }
        catch (Exception ex)
        {
            Log(ex);
        }
    }

    private static void CreateShortcut(
        string shortcutPath, string targetPath,
        string workingDirectory)
    {
        Directory.CreateDirectory(
            Path.GetDirectoryName(shortcutPath)!);
        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException(
                "Windows shortcut service is not available.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetPath;
        shortcut.WorkingDirectory = workingDirectory;
        shortcut.Description = ShortcutRepairPlan.CurrentShortcutName;
        shortcut.Save();
    }

    private static void Log(Exception exception)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "AccessLauncher");
            Directory.CreateDirectory(folder);
            File.AppendAllText(
                Path.Combine(folder, "shortcut-repair.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {exception}\r\n\r\n");
        }
        catch
        {
            // Logging must never cause a second failure.
        }
    }
}
