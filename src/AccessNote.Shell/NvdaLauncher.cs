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

    // NVDA can be running with speech turned off (synth set to
    // noSpeech in its config). Voice guidance prompts about that.
    public static bool IsSpeechOff()
    {
        try
        {
            var config = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "nvda", "nvda.ini");
            if (!File.Exists(config))
            {
                return false;
            }

            foreach (var line in File.ReadLines(config))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("synth", StringComparison.OrdinalIgnoreCase) &&
                    trimmed.Contains("noSpeech", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        catch
        {
            // Treat unknown as speech on.
        }

        return false;
    }

    // Returns a spoken result, or null when NVDA was already on.
    public static string? EnsureRunning()
    {
        if (IsRunning())
        {
            return IsSpeechOff()
                ? "NVDA is running but its speech is off. Press NVDA plus S to turn speech on, so web content can be read."
                : null;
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
