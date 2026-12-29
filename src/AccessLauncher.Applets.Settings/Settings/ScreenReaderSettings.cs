using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace AccessLauncher;

// Opens the chosen screen reader's own settings, so Braille and
// other screen settings go to the relevant screen reader.
internal static class ScreenReaderSettings
{
    public static readonly string[] Choices = ["NVDA", "JAWS", "Narrator", "None"];

    // Returns a message to show, or null when the settings
    // dialog itself opened and will speak for itself.
    public static string? OpenSettings(
        string screenReader, bool braille, Action<string>? notifyLater = null)
    {
        return screenReader switch
        {
            "JAWS" => OpenJawsSettings(braille),
            "Narrator" => OpenExternal(
                "ms-settings:easeofaccess-narrator",
                "Opening Narrator settings in Windows Settings."),
            "None" => "No screen reader is chosen. Choose one in General settings first.",
            _ => OpenNvdaSettings(braille, notifyLater)
        };
    }

    // Test seams: CI has no NVDA, no add-on, and nobody to
    // hear a real key press.
    internal static Func<bool>? NvdaRunningForTests;
    internal static Func<bool>? BrailleSettingsAddonInstalledForTests;
    internal static Func<bool>? SendBrailleSettingsKeysForTests;
    // Returns an error message, or null when the downloaded
    // add-on was opened for NVDA to install.
    internal static Func<Task<string?>>? DownloadAndOpenAddonForTests;
    internal static Func<int[]>? NvdaProcessIdsForTests;
    internal static TimeSpan AddonWatchPollForTests = TimeSpan.FromSeconds(2);
    internal static TimeSpan AddonWatchSettleForTests = TimeSpan.FromSeconds(4);
    internal static TimeSpan AddonWatchTimeoutForTests = TimeSpan.FromMinutes(10);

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

    private static string? OpenNvdaSettings(
        bool braille, Action<string>? notifyLater)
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

        // Kenneth, 2026-12-29: if the add-on is missing or
        // disabled, download it when he tries to change
        // Braille settings from the launcher, instead of
        // only speaking the manual road.
        var addonInstalled = BrailleSettingsAddonInstalledForTests?.Invoke()
            ?? IsBrailleSettingsAddonInstalled();
        if (!addonInstalled)
        {
            if (Interlocked.Exchange(ref _addonDownloadInProgress, 1) == 1)
            {
                return "The Braille Settings add-on is already being " +
                       "downloaded. When NVDA asks, choose Install, " +
                       "then restart NVDA when it asks.";
            }

            _ = DownloadInstallAndRetryAsync(notifyLater);
            return "The Braille Settings add-on is not installed or " +
                   "is disabled, so Network Launcher is downloading " +
                   "it now. When NVDA asks, choose Install. Windows " +
                   "may ask permission first; say Yes. Restart NVDA " +
                   "when it asks, and Network Launcher will then try " +
                   "opening Braille settings again. If it does not " +
                   "open, press Enter on Open Braille settings again. " +
                   manualRoad;
        }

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

        var sent = SendBrailleSettingsKeysForTests?.Invoke()
            ?? SendNvdaAltShiftB();
        return sent
            ? null
            : "Network Launcher could not send the Braille Settings " +
              "add-on its key. " + manualRoad;
    }

    private static int _addonDownloadInProgress;

    internal static bool AddonDownloadInProgressForTests =>
        Volatile.Read(ref _addonDownloadInProgress) == 1;

    internal const string BrailleSettingsAddonDownloadUrl =
        "https://github.com/BeyondSight22/braille-settings-nvda/" +
        "releases/download/v0.1.0/brailleSettings-0.1.0.nvda-addon";

    // Downloads the add-on in the background, opens it so
    // NVDA's own installer prompt speaks, then watches for
    // the add-on to land enabled and NVDA to restart (a new
    // NVDA process), and retries the Braille settings key.
    // NVDA cannot use a new add-on until it restarts, so
    // sending the key before the restart would do nothing.
    private static async Task DownloadInstallAndRetryAsync(
        Action<string>? notifyLater)
    {
        const string manualRoad =
            "Or press NVDA plus N, then Preferences, then Settings, then Braille.";
        try
        {
            var nvdaBefore = NvdaProcessIdsForTests?.Invoke()
                ?? NvdaProcessIds();
            var error = DownloadAndOpenAddonForTests is not null
                ? await DownloadAndOpenAddonForTests().ConfigureAwait(false)
                : await DownloadAndOpenAddonAsync().ConfigureAwait(false);
            if (error is not null)
            {
                notifyLater?.Invoke(error + " " + manualRoad);
                return;
            }

            var deadline = DateTime.UtcNow + AddonWatchTimeoutForTests;
            while (DateTime.UtcNow < deadline)
            {
                await Task.Delay(AddonWatchPollForTests).ConfigureAwait(false);
                var installed = BrailleSettingsAddonInstalledForTests?.Invoke()
                    ?? IsBrailleSettingsAddonInstalled();
                if (!installed)
                {
                    continue;
                }

                var nvdaNow = NvdaProcessIdsForTests?.Invoke()
                    ?? NvdaProcessIds();
                var restarted = nvdaNow.Length > 0 &&
                    nvdaNow.Any(id => !nvdaBefore.Contains(id));
                if (!restarted)
                {
                    continue;
                }

                // Give the restarted NVDA time to load the
                // add-on before sending its key.
                await Task.Delay(AddonWatchSettleForTests).ConfigureAwait(false);
                var sent = SendBrailleSettingsKeysForTests?.Invoke()
                    ?? SendNvdaAltShiftB();
                if (!sent)
                {
                    notifyLater?.Invoke(
                        "The Braille Settings add-on is installed, but " +
                        "Network Launcher could not send it its key. " +
                        "Press Enter on Open Braille settings again. " +
                        manualRoad);
                }
                return;
            }

            notifyLater?.Invoke(
                "Network Launcher did not see the Braille Settings " +
                "add-on installed and NVDA restarted. If you " +
                "installed it, restart NVDA, make sure the add-on " +
                "is enabled in NVDA's Add-on Store, then press " +
                "Enter on Open Braille settings again. " + manualRoad);
        }
        catch (Exception ex)
        {
            notifyLater?.Invoke(
                "Downloading the Braille Settings add-on failed. " +
                ex.Message + " " + manualRoad);
        }
        finally
        {
            Interlocked.Exchange(ref _addonDownloadInProgress, 0);
        }
    }

    private static async Task<string?> DownloadAndOpenAddonAsync()
    {
        var folder = Path.Combine(
            Path.GetTempPath(), "NetworkLauncherBrailleSettings");
        var path = Path.Combine(folder, "brailleSettings-0.1.0.nvda-addon");
        try
        {
            Directory.CreateDirectory(folder);
            using var http = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(60)
            };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("NetworkLauncher");
            var bytes = await http.GetByteArrayAsync(
                BrailleSettingsAddonDownloadUrl).ConfigureAwait(false);
            // An .nvda-addon is a zip; anything else means the
            // download did not arrive as the add-on.
            if (bytes.Length < 4 || bytes[0] != (byte)'P' || bytes[1] != (byte)'K')
            {
                return "The Braille Settings add-on download did not " +
                       "arrive as an add-on file, so it was not opened.";
            }

            await File.WriteAllBytesAsync(path, bytes).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return "Downloading the Braille Settings add-on failed. " +
                   ex.Message;
        }

        try
        {
            // Opening the file hands it to NVDA's own add-on
            // installer, whose prompt NVDA speaks itself.
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
            return process is null
                ? $"The downloaded add-on could not be opened. It is saved at {path}."
                : null;
        }
        catch (Exception ex)
        {
            return "The downloaded add-on could not be opened for " +
                   $"NVDA to install. {ex.Message} It is saved at {path}.";
        }
    }

    private static int[] NvdaProcessIds()
    {
        try
        {
            return Process.GetProcessesByName("nvda")
                .Select(process => process.Id)
                .ToArray();
        }
        catch
        {
            return [];
        }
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
