using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace AccessNote;

// Kenneth's idea: when voice guidance is on and web content needs
// reading (Access Browser, Access Mail), start NVDA if it is not
// already running, so the page can be read properly.
internal static class NvdaLauncher
{
    public static bool IsRunning()
    {
        try
        {
            return Process.GetProcessesByName("nvda").Length > 0;
        }
        catch
        {
            return false;
        }
    }

    // Returns a spoken result, or null when NVDA was already on.
    public static string? EnsureRunning()
    {
        if (IsRunning())
        {
            return null;
        }

        var path = FindNvdaPath();
        if (path is null)
        {
            return "NVDA was not found on this computer, so web content cannot be read aloud yet.";
        }

        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return "Starting NVDA to read web content.";
        }
        catch
        {
            return "NVDA could not be started.";
        }
    }

    private static string? FindNvdaPath()
    {
        var candidates = new[]
        {
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "NVDA", "nvda.exe"),
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "NVDA", "nvda.exe")
        };
        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\NVDA")
                ?? Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\NVDA");
            var installed = key?.GetValue(null) as string;
            if (!string.IsNullOrWhiteSpace(installed))
            {
                var path = Path.Combine(installed, "nvda.exe");
                if (File.Exists(path))
                {
                    return path;
                }
            }
        }
        catch
        {
            // Fall through to not found.
        }

        return null;
    }
}
