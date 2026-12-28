using System;
using System.IO;
using System.Text.Json;

namespace AccessLauncher;

// The Reading Room local settings: start page and whether
// history is saved, same two settings the old Browser
// applet had. Stored per-user, nothing leaves the machine.
public sealed class ReadingRoomSettings
{
    public string StartPage { get; set; } = "Quick sites";
    public bool SaveHistory { get; set; } = true;

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "AccessLauncher", "the-reading-room-settings.json");

    public static ReadingRoomSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                return JsonSerializer.Deserialize<ReadingRoomSettings>(
                           File.ReadAllText(SettingsPath))
                       ?? new ReadingRoomSettings();
            }
        }
        catch
        {
            // Bad settings file: defaults, never a crash.
        }

        return new ReadingRoomSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(
                Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath,
                JsonSerializer.Serialize(this));
        }
        catch
        {
            // Saving settings must never crash the app.
        }
    }
}
