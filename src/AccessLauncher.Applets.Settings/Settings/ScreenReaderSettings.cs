using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace AccessLauncher;

// Opens the chosen screen reader's own settings, so Braille and
// other screen settings go to the relevant screen reader.
internal static class ScreenReaderSettings
{
    public static readonly string[] Choices = ["NVDA", "JAWS", "Narrator", "None"];

    public static string OpenSettings(string screenReader, bool braille)
    {
        return screenReader switch
        {
            "JAWS" => OpenJawsSettings(braille),
            "Narrator" => OpenExternal(
                "ms-settings:easeofaccess-narrator",
                "Opening Narrator settings in Windows Settings."),
            "None" => "No screen reader is chosen. Choose one in General settings first.",
            _ => OpenNvdaSettings(braille)
        };
    }

    public static string Start(string screenReader)
    {
        return screenReader switch
        {
            "JAWS" => FindJaws() is { } jaws
                ? OpenExternal(jaws, "Starting JAWS.")
                : "JAWS was not found on this computer.",
            "Narrator" => OpenExternal(
                Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "Narrator.exe"),
                "Starting Narrator."),
            "None" => "No screen reader is chosen. Choose one in General settings first.",
            _ => NvdaLauncher.EnsureRunning() ?? "NVDA is already running."
        };
    }

    private static string OpenNvdaSettings(bool braille)
    {
        var started = NvdaLauncher.EnsureRunning();
        var where = braille
            ? "Press NVDA plus N, then Preferences, then Settings, then Braille."
            : "Press NVDA plus N, then Preferences, then Settings.";
        return started is null
            ? $"NVDA settings. {where}"
            : $"{started} Then {where}";
    }

    private static string OpenJawsSettings(bool braille)
    {
        var settingsCenter = FindJawsSettingsCenter();
        if (settingsCenter is not null)
        {
            return OpenExternal(
                settingsCenter,
                braille
                    ? "Opening JAWS Settings Center. Braille settings are in the Braille section."
                    : "Opening JAWS Settings Center.");
        }

        return FindJaws() is { } jaws
            ? OpenExternal(
                jaws,
                "Starting JAWS. Press Insert plus F2, then Settings Center" +
                (braille ? ", then Braille." : "."))
            : "JAWS was not found on this computer.";
    }

    private static string? FindJaws()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Freedom Scientific", "JAWS");
        return FindInVersionFolders(root, "jfw.exe");
    }

    private static string? FindJawsSettingsCenter()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Freedom Scientific", "JAWS");
        return FindInVersionFolders(root, "FsSettingsCenter.exe");
    }

    private static string? FindInVersionFolders(string root, string fileName)
    {
        try
        {
            if (!Directory.Exists(root))
            {
                return null;
            }

            return Directory.EnumerateDirectories(root)
                .OrderByDescending(folder => folder, StringComparer.OrdinalIgnoreCase)
                .Select(folder => Path.Combine(folder, fileName))
                .FirstOrDefault(File.Exists);
        }
        catch
        {
            return null;
        }
    }

    private static string OpenExternal(string target, string success)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return success;
        }
        catch
        {
            return $"Could not open {target}.";
        }
    }
}
