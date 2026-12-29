using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace AccessLauncher;

// Opens the chosen screen reader's own settings, so Braille and
// other screen settings go to the relevant screen reader.
internal static class ScreenReaderSettings
{
    public static readonly string[] Choices = ["NVDA", "JAWS", "Narrator", "None"];

    // Returns a message to show, or null when the settings
    // dialog itself opened and will speak for itself.
    public static string? OpenSettings(string screenReader, bool braille)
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

    // Test seams: CI has no NVDA, no add-on, and nobody to
    // hear a real key press.
    internal static Func<bool>? NvdaRunningForTests;
    internal static Func<bool>? BrailleSettingsAddonInstalledForTests;
    internal static Func<bool>? SendBrailleSettingsKeysForTests;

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

    private static string? OpenNvdaSettings(bool braille)
    {
        if (!braille)
        {
            var started = NvdaLauncher.EnsureRunning();
            const string where =
                "Press NVDA plus N, then Preferences, then Settings.";
            return started is null
                ? $"NVDA settings. {where}"
                : $"{started} Then {where}";
        }

        // Kenneth, 2026-12-28: the What about Braille? option
        // should call the Braille Settings add-on to open
        // NVDA's Braille settings directly (NVDA+Alt+Shift+B),
        // not just speak the menu road.
        const string manualRoad =
            "Or press NVDA plus N, then Preferences, then Settings, then Braille.";
        var running = NvdaRunningForTests?.Invoke() ?? NvdaLauncher.IsRunning();
        if (!running)
        {
            var started = NvdaLauncher.EnsureRunning();
            return started is not null &&
                   started.Contains("not found", StringComparison.OrdinalIgnoreCase)
                ? started
                : "Starting NVDA. Wait a few seconds for it to load, " +
                  "then press Enter on Open Braille settings again.";
        }

        var addonInstalled = BrailleSettingsAddonInstalledForTests?.Invoke()
            ?? IsBrailleSettingsAddonInstalled();
        if (!addonInstalled)
        {
            return "The Braille Settings add-on is not installed, so " +
                   "Network Launcher cannot open NVDA Braille settings " +
                   "directly. Install the Braille Settings add-on, " +
                   "restart NVDA, then try again. " + manualRoad;
        }

        var sent = SendBrailleSettingsKeysForTests?.Invoke()
            ?? SendNvdaAltShiftB();
        return sent
            ? null
            : "Network Launcher could not send the Braille Settings " +
              "add-on its key. " + manualRoad;
    }

    private static bool IsBrailleSettingsAddonInstalled()
    {
        try
        {
            var addons = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "nvda", "addons");
            // A disabled add-on cannot answer its key.
            return File.Exists(Path.Combine(
                       addons, "brailleSettings", "manifest.ini")) &&
                   !Directory.Exists(Path.Combine(
                       addons, "brailleSettings.disabled"));
        }
        catch
        {
            return false;
        }
    }

    // Sends NVDA+Alt+Shift+B, the Braille Settings add-on's
    // key. Insert is the NVDA key here.
    private static bool SendNvdaAltShiftB()
    {
        const ushort vkInsert = 0x2D;
        const ushort vkMenu = 0x12;   // Alt
        const ushort vkShift = 0x10;
        const ushort vkB = 0x42;
        var inputs = new[]
        {
            KeyInput(vkInsert, keyUp: false),
            KeyInput(vkMenu, keyUp: false),
            KeyInput(vkShift, keyUp: false),
            KeyInput(vkB, keyUp: false),
            KeyInput(vkB, keyUp: true),
            KeyInput(vkShift, keyUp: true),
            KeyInput(vkMenu, keyUp: true),
            KeyInput(vkInsert, keyUp: true)
        };
        return SendInput(
            (uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == inputs.Length;
    }

    private static Input KeyInput(ushort virtualKey, bool keyUp) => new()
    {
        Type = 1, // INPUT_KEYBOARD
        Keyboard = new KeyboardInput
        {
            VirtualKey = virtualKey,
            // Insert is an extended key.
            Flags = (virtualKey == 0x2D ? 0x0001u : 0u) |
                    (keyUp ? 0x0002u : 0u)
        }
    };

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    // INPUT is 40 bytes on 64-bit Windows: a type, then a
    // union whose largest member is MOUSEINPUT. SendInput
    // rejects any other size.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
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
