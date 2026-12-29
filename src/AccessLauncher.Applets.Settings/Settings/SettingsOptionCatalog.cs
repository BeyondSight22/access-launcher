using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

internal static class SettingsOptionCatalog
{
    // Kenneth's Settings rewrite (2026-12-28): plain
    // questions, in the family naming style (How's My
    // Computer, When Is It). Same settings underneath;
    // Braille stays marked unavailable for now, until PC
    // Braille key input is figured out.
    public static IReadOnlyList<string> Categories { get; } =
    [
        "How should it talk?",
        "How should it look and feel?",
        "Which apps should open?",
        "What about Braille?",
        "How do I get online?",
        "Are there updates?",
        "What about Windows itself?",
        "About this computer"
    ];

    public static IEnumerable<SettingsOptionEntry> GetOptionsForCategory(
        int categoryIndex,
        AppSettings draft,
        Action resetToDefaults,
        IReadOnlyList<string>? availableThemeNames = null,
        Action? onlineOptionsLoaded = null)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(resetToDefaults);

        return categoryIndex switch
        {
            0 => GetTalkOptions(draft),
            1 => GetLookAndFeelOptions(draft, availableThemeNames ?? DefaultThemeNames),
            2 => GetDefaultAppsOptions(draft),
            3 => GetBrailleOptions(draft),
            4 => GetOnlineOptions(onlineOptionsLoaded),
            5 => GetSoftwareUpdateOptions(draft),
            6 => GetWindowsOptions(draft, resetToDefaults),
            7 => GetAboutOptions(),
            _ => Enumerable.Empty<SettingsOptionEntry>()
        };
    }

    private static readonly IReadOnlyList<string> DefaultThemeNames = new[] { "Dark", "Light", "High Contrast" };

    public static bool AreEqual(AppSettings left, AppSettings right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        return left.AnnounceStatusMessages == right.AnnounceStatusMessages &&
               left.AnnounceHintsOnScreenOpen == right.AnnounceHintsOnScreenOpen &&
               string.Equals(left.ThemeName, right.ThemeName, StringComparison.Ordinal) &&
               left.VoiceGuidanceEnabled == right.VoiceGuidanceEnabled &&
               string.Equals(left.SpeechVoice, right.SpeechVoice, StringComparison.Ordinal) &&
               left.SpeechRate == right.SpeechRate &&
               left.SpeechVolume == right.SpeechVolume &&
               string.Equals(left.ScreenReader, right.ScreenReader, StringComparison.Ordinal) &&
               string.Equals(left.InterfaceMode, right.InterfaceMode, StringComparison.Ordinal) &&
               string.Equals(left.UpdateCheckInterval, right.UpdateCheckInterval, StringComparison.Ordinal) &&
               string.Equals(left.FileListLabels, right.FileListLabels, StringComparison.Ordinal) &&
               left.MediaStartingVolume == right.MediaStartingVolume &&
               string.Equals(left.RecorderQuality, right.RecorderQuality, StringComparison.Ordinal) &&
               left.RecorderPlayAfter == right.RecorderPlayAfter &&
               left.RecorderConfirmDelete == right.RecorderConfirmDelete &&
               left.CalendarAnnounceToday == right.CalendarAnnounceToday &&
               left.CalendarConfirmDelete == right.CalendarConfirmDelete &&
               string.Equals(left.BrowserChoice, right.BrowserChoice, StringComparison.Ordinal) &&
               string.Equals(left.MailChoice, right.MailChoice, StringComparison.Ordinal) &&
               string.Equals(left.WordProcessorChoice, right.WordProcessorChoice, StringComparison.Ordinal) &&
               string.Equals(left.RecorderChoice, right.RecorderChoice, StringComparison.Ordinal) &&
               string.Equals(left.PlayerChoice, right.PlayerChoice, StringComparison.Ordinal) &&
               string.Equals(left.EditorChoice, right.EditorChoice, StringComparison.Ordinal) &&
               string.Equals(left.CalculatorDecimalPlaces, right.CalculatorDecimalPlaces, StringComparison.Ordinal);

    }

    private static IEnumerable<SettingsOptionEntry> GetControlPanelAppOptions(AppSettings draft, IReadOnlyList<string> themeNames)
    {
        return
        [
            new SettingsOptionEntry
            {
                Label = "Theme",
                Hint = "Left and Right to change application theme.",
                GetValue = () => draft.ThemeName,
                ChangeBy = delta => draft.ThemeName = CycleString(themeNames, draft.ThemeName, delta)
            }
        ];
    }

    private static IEnumerable<SettingsOptionEntry> GetSpeechAnnouncementOptions(AppSettings draft)
    {
        return
        [
            new SettingsOptionEntry
            {
                Label = "Announce status messages",
                Hint = "Toggle status region speech announcements.",
                GetValue = () => draft.AnnounceStatusMessages ? "On" : "Off",
                ChangeBy = _ => draft.AnnounceStatusMessages = !draft.AnnounceStatusMessages
            },
            new SettingsOptionEntry
            {
                Label = "Announce hints on screen open",
                Hint = "Toggle introductory hints when a screen opens.",
                GetValue = () => draft.AnnounceHintsOnScreenOpen ? "On" : "Off",
                ChangeBy = _ => draft.AnnounceHintsOnScreenOpen = !draft.AnnounceHintsOnScreenOpen
            }
        ];
    }

    private static IEnumerable<SettingsOptionEntry> GetAdvancedOptions(Action resetToDefaults)
    {
        return
        [
            new SettingsOptionEntry
            {
                Label = "Reset settings to defaults",
                Hint = "Use Enter, Right, or the Reset button to restore defaults.",
                GetValue = () => "Action",
                ChangeBy = _ => resetToDefaults()
            }
        ];
    }

    private static IEnumerable<SettingsOptionEntry> GetSpeechOptions(AppSettings draft)
    {
        // Speech settings live here in Access Launcher, using
        // built-in Windows speech. No Windows Settings trip.
        var voices = SpeechService.GetVoiceNames();
        var options = new List<SettingsOptionEntry>
        {
            new()
            {
                Label = "Voice guidance",
                Hint = "When on, built-in Windows speech speaks everything Network Launcher announces, without a screen reader. Save settings to apply.",
                GetValue = () => draft.VoiceGuidanceEnabled ? "On" : "Off",
                ChangeBy = _ => draft.VoiceGuidanceEnabled = !draft.VoiceGuidanceEnabled
            },
            new()
            {
                Label = "Speech voice",
                Hint = "Left and Right to choose the Windows voice. It speaks a sample as you change it.",
                GetValue = () => string.IsNullOrWhiteSpace(draft.SpeechVoice)
                    ? "Default voice"
                    : draft.SpeechVoice,
                ChangeBy = delta =>
                {
                    if (voices.Count == 0)
                    {
                        return;
                    }

                    var index = -1;
                    for (var i = 0; i < voices.Count; i++)
                    {
                        if (string.Equals(voices[i], draft.SpeechVoice, StringComparison.OrdinalIgnoreCase))
                        {
                            index = i;
                            break;
                        }
                    }

                    index = ((index + delta) % voices.Count + voices.Count) % voices.Count;
                    draft.SpeechVoice = voices[index];
                    SpeechService.Speak(
                        $"Voice guidance. {draft.SpeechVoice}.",
                        draft.SpeechVoice, draft.SpeechRate, draft.SpeechVolume);
                }
            },
            new()
            {
                Label = "Speech rate",
                Hint = "Left slower, Right faster. It speaks a sample as you change it.",
                GetValue = () => draft.SpeechRate.ToString(),
                ChangeBy = delta =>
                {
                    draft.SpeechRate = Math.Clamp(draft.SpeechRate + delta, -10, 10);
                    SpeechService.Speak(
                        $"Speech rate {draft.SpeechRate}.",
                        draft.SpeechVoice, draft.SpeechRate, draft.SpeechVolume);
                }
            },
            new()
            {
                Label = "Speech volume",
                Hint = "Left quieter, Right louder. It speaks a sample as you change it.",
                GetValue = () => $"{draft.SpeechVolume} percent",
                ChangeBy = delta =>
                {
                    draft.SpeechVolume = Math.Clamp(draft.SpeechVolume + delta * 10, 0, 100);
                    SpeechService.Speak(
                        $"Speech volume {draft.SpeechVolume} percent.",
                        draft.SpeechVoice, draft.SpeechRate, draft.SpeechVolume);
                }
            },
            new()
            {
                Label = "Test speech",
                Hint = "Press Enter to hear the greeting in the chosen voice.",
                GetValue = () => "Press Enter to test",
                ChangeBy = _ => SpeechService.Speak(
                    "Welcome to Braillemer. Network Launcher.",
                    draft.SpeechVoice, draft.SpeechRate, draft.SpeechVolume)
            }
        };
        options.AddRange(GetSpeechAnnouncementOptions(draft));
        return options;
    }

    private static IEnumerable<SettingsOptionEntry> GetWifiOptions(OnlineSnapshot? snapshot)
    {
        var options = new List<SettingsOptionEntry>
        {
            ReadOnlyOption("Wi-Fi status", snapshot?.WifiStatus ?? "Checking..."),
            new()
            {
                Label = "Disconnect from Wi-Fi",
                Hint = "Press Enter to disconnect.",
                GetValue = () => "Press Enter",
                ChangeBy = _ =>
                {
                    ShowResult("Wi-Fi", SystemSettings.WifiDisconnect());
                    InvalidateOnlineSnapshot();
                }
            }
        };

        if (snapshot is null)
        {
            options.Add(ReadOnlyOption("Available networks", "Checking..."));
            return options;
        }

        var networks = snapshot.Networks;
        if (networks.Count == 0)
        {
            options.Add(ReadOnlyOption("Available networks", "None found. Check Wi-Fi is on."));
        }

        foreach (var network in networks)
        {
            var captured = network;
            options.Add(new SettingsOptionEntry
            {
                Label = captured.Connected
                    ? $"{captured.Name}, connected"
                    : captured.Name,
                Hint = "Press Enter to connect. You will be asked for a password if one is needed.",
                GetValue = () => string.IsNullOrWhiteSpace(captured.Signal)
                    ? "Press Enter to connect"
                    : $"Signal {captured.Signal}. Press Enter to connect",
                ChangeBy = _ =>
                {
                    var result = SystemSettings.WifiConnect(captured.Name, null);
                    if (result.StartsWith("Could not", StringComparison.Ordinal))
                    {
                        var password = ShowPasswordDialog(captured.Name);
                        if (password is null)
                        {
                            return;
                        }

                        result = SystemSettings.WifiConnect(captured.Name, password);
                    }

                    ShowResult("Wi-Fi", result);
                    InvalidateOnlineSnapshot();
                }
            });
        }

        return options;
    }

    private static IEnumerable<SettingsOptionEntry> GetBluetoothOptions(OnlineSnapshot? snapshot)
    {
        var devices = snapshot?.BluetoothDevices;
        var options = new List<SettingsOptionEntry>
        {
            new()
            {
                Label = "Pair a new Bluetooth device",
                Hint = "Put the device in pairing mode first. Press Enter to scan, then arrow to the device and press Enter to pair.",
                GetValue = () => "Press Enter to scan",
                ChangeBy = _ =>
                {
                    // Never block the UI thread on Bluetooth:
                    // that freezes the whole launcher.
                    var pairing = PairBluetoothAsync();
                }
            },
            ReadOnlyOption(
                "Bluetooth devices",
                devices is null
                    ? "Checking..."
                    : devices.Count == 0 ? "None found" : $"{devices.Count} found. Enter on a device removes its pairing.")
        };
        foreach (var device in devices ?? Array.Empty<string>())
        {
            var captured = device;
            options.Add(new SettingsOptionEntry
            {
                Label = captured,
                Hint = "Press Enter to remove this device pairing.",
                GetValue = () => "Paired or nearby. Enter removes pairing",
                ChangeBy = _ => { var unpairing = UnpairBluetoothAsync(captured); }
            });
        }

        return options;
    }

    private static async System.Threading.Tasks.Task PairBluetoothAsync()
    {
        try
        {
            var result = await BluetoothPairing.PairNewDeviceAsync();
            InvalidateOnlineSnapshot();
            ShowResult("Bluetooth", result);
        }
        catch (Exception ex)
        {
            ShowResult("Bluetooth", $"Bluetooth scan failed. {ex.Message}");
        }
    }

    private static async System.Threading.Tasks.Task UnpairBluetoothAsync(string name)
    {
        try
        {
            var result = await BluetoothPairing.UnpairAsync(name);
            InvalidateOnlineSnapshot();
            ShowResult("Bluetooth", result);
        }
        catch (Exception ex)
        {
            ShowResult("Bluetooth", $"Removing the pairing failed. {ex.Message}");
        }
    }

    private static IEnumerable<SettingsOptionEntry> GetAirplaneModeOptions(OnlineSnapshot? snapshot)
    {
        return
        [
            ReadOnlyOption("Airplane mode", snapshot?.AirplaneModeStatus ?? "Checking..."),
            ReadOnlyOption(
                "About airplane mode",
                "Windows controls the radios. Turn airplane mode on or off with the keyboard radio key, or in Control Panel, Windows Settings.")
        ];
    }

    private static void ShowResult(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static string? ShowPasswordDialog(string networkName)
    {
        var box = new PasswordBox { FontSize = 18, Margin = new Thickness(12) };
        AutomationProperties.SetName(box, $"Password for {networkName}");
        var dialog = new Window
        {
            Title = $"Wi-Fi password for {networkName}",
            Width = 440,
            Height = 140,
            Content = box,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current?.MainWindow
        };
        string? result = null;
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                result = box.Password;
                dialog.DialogResult = true;
            }
            else if (e.Key == Key.Escape)
            {
                dialog.DialogResult = false;
            }
        };
        dialog.Loaded += (_, _) => box.Focus();
        return dialog.ShowDialog() == true ? result : null;
    }

    private static IEnumerable<SettingsOptionEntry> GetSoftwareUpdateOptions(AppSettings draft)
    {
        // Updates for Access Launcher itself, not Windows. Windows
        // updates are reached through Control Panel, then Windows
        // Settings, as Kenneth specified.
        return
        [
            new SettingsOptionEntry
            {
                Label = "Check for Network Launcher updates",
                Hint = "Press Enter to check now. You will be prompted before an update is installed. Windows updates are in Control Panel, then Windows Settings.",
                GetValue = () => $"Version {UpdateChecker.CurrentVersion}. Press Enter to check",
                ChangeBy = delta => { _ = UpdateService.CheckAsync(manual: true); }
            },
            new SettingsOptionEntry
            {
                Label = "Automatic update check",
                Hint = "Left and Right choose how often Network Launcher checks for updates on its own and prompts you: every hour, every day, or every week. It also checks at startup.",
                GetValue = () => draft.UpdateCheckInterval,
                ChangeBy = delta => draft.UpdateCheckInterval =
                    CycleString(["Hourly", "Daily", "Weekly"], draft.UpdateCheckInterval, delta)
            }
        ];
    }

    private static IEnumerable<SettingsOptionEntry> GetWindowsOptions(
        AppSettings draft,
        Action resetToDefaults)
    {
        return new[]
            {
                OpenWindowsSettingsOption("Open Windows Settings", "ms-settings:"),
                OpenProgramOption("Open classic Control Panel", "control.exe")
            }
            .Concat(GetAdvancedOptions(resetToDefaults));
    }

    // "How do I get online?" used to run three netsh calls
    // and a PowerShell Bluetooth scan on the UI thread every
    // time the section was entered, so arrowing from Braille
    // to online lagged for seconds before NVDA could speak
    // (Kenneth, 2026-12-28). The checks now run in the
    // background into a cached snapshot: entering the section
    // is instant, rows say Checking... the first time, then
    // fill in silently. A stale snapshot is shown while a
    // refresh runs, so selection never jumps.
    internal sealed record OnlineSnapshot(
        string WifiStatus,
        IReadOnlyList<SystemSettings.WifiNetwork> Networks,
        IReadOnlyList<string> BluetoothDevices,
        string AirplaneModeStatus);

    private static readonly object OnlineSnapshotLock = new();
    private static readonly TimeSpan OnlineSnapshotLifetime = TimeSpan.FromSeconds(30);
    private static OnlineSnapshot? _onlineSnapshot;
    private static DateTime _onlineSnapshotLoadedAt;
    private static bool _onlineSnapshotLoading;
    private static bool _onlineSnapshotRefreshRequested;
    private static Action? _onlineOptionsLoaded;

    // Test seam: lets tests prove entering the section does
    // not wait on the checks, without running netsh.
    internal static Func<OnlineSnapshot> OnlineSnapshotLoaderForTests { get; set; } =
        LoadOnlineSnapshot;

    internal static void ResetOnlineSnapshotForTests()
    {
        lock (OnlineSnapshotLock)
        {
            _onlineSnapshot = null;
            _onlineSnapshotLoading = false;
            _onlineSnapshotRefreshRequested = false;
            _onlineOptionsLoaded = null;
        }

        OnlineSnapshotLoaderForTests = LoadOnlineSnapshot;
    }

    private static IEnumerable<SettingsOptionEntry> GetOnlineOptions(Action? onLoaded)
    {
        OnlineSnapshot? snapshot;
        lock (OnlineSnapshotLock)
        {
            snapshot = _onlineSnapshot;
            var stale = snapshot is null ||
                        _onlineSnapshotRefreshRequested ||
                        DateTime.UtcNow - _onlineSnapshotLoadedAt > OnlineSnapshotLifetime;
            if (stale)
            {
                if (onLoaded is not null)
                {
                    _onlineOptionsLoaded = onLoaded;
                }

                if (!_onlineSnapshotLoading)
                {
                    _onlineSnapshotLoading = true;
                    _onlineSnapshotRefreshRequested = false;
                    _ = LoadOnlineSnapshotAsync();
                }
            }
        }

        return GetWifiOptions(snapshot)
            .Concat(GetBluetoothOptions(snapshot))
            .Concat(GetAirplaneModeOptions(snapshot))
            .ToList();
    }

    private static void InvalidateOnlineSnapshot()
    {
        lock (OnlineSnapshotLock)
        {
            _onlineSnapshotRefreshRequested = true;
        }
    }

    private static OnlineSnapshot LoadOnlineSnapshot() => new(
        SystemSettings.WifiStatus(),
        SystemSettings.WifiNetworks(),
        SystemSettings.BluetoothDevices(),
        SystemSettings.AirplaneModeStatus());

    private static async Task LoadOnlineSnapshotAsync()
    {
        OnlineSnapshot snapshot;
        try
        {
            snapshot = await Task.Run(() => OnlineSnapshotLoaderForTests());
        }
        catch
        {
            snapshot = new OnlineSnapshot(
                "Unknown", Array.Empty<SystemSettings.WifiNetwork>(),
                Array.Empty<string>(), "Unknown");
        }

        Action? onLoaded;
        bool loadAgain;
        lock (OnlineSnapshotLock)
        {
            _onlineSnapshot = snapshot;
            _onlineSnapshotLoadedAt = DateTime.UtcNow;
            loadAgain = _onlineSnapshotRefreshRequested;
            _onlineSnapshotRefreshRequested = false;
            _onlineSnapshotLoading = loadAgain;
            onLoaded = _onlineOptionsLoaded;
            if (!loadAgain)
            {
                _onlineOptionsLoaded = null;
            }
        }

        if (loadAgain)
        {
            _ = LoadOnlineSnapshotAsync();
        }
        else
        {
            onLoaded?.Invoke();
        }
    }

    private static IEnumerable<SettingsOptionEntry> GetAboutOptions()
    {
        var version = UpdateChecker.CurrentVersion.ToString();
        return
        [
            ReadOnlyOption("Network Launcher version", version),
            ReadOnlyOption("Device name", Environment.MachineName),
            ReadOnlyOption("Windows version", Environment.OSVersion.VersionString)
        ];
    }

    private static SettingsOptionEntry OpenWindowsSettingsOption(string label, string uri)
    {
        return new SettingsOptionEntry
        {
            Label = label,
            Hint = "Press Enter to open this page in Windows Settings.",
            GetValue = () => "Press Enter to open",
            ChangeBy = _ => OpenExternal(uri)
        };
    }

    private static SettingsOptionEntry OpenProgramOption(string label, string program)
    {
        return new SettingsOptionEntry
        {
            Label = label,
            Hint = "Press Enter to open.",
            GetValue = () => "Press Enter to open",
            ChangeBy = _ => OpenExternal(program)
        };
    }

    private static SettingsOptionEntry ReadOnlyOption(string label, string value)
    {
        return new SettingsOptionEntry
        {
            Label = label,
            Hint = "Read only.",
            GetValue = () => value,
            ChangeBy = null
        };
    }

    private static void OpenExternal(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch
        {
            // The option announcement repeats after activation; a
            // failed open leaves the user where they were.
        }
    }

    // "How should it talk?" Voice guidance, the Windows
    // voice, what gets announced, and the screen reader
    // whose settings Braille and speech open in.
    private static IEnumerable<SettingsOptionEntry> GetTalkOptions(AppSettings draft)
    {
        return GetSpeechOptions(draft).Concat(
        [
            new SettingsOptionEntry
            {
                Label = "Screen reader",
                Hint = "Which screen reader you use. Braille and other screen settings open in this screen reader's settings. Left and Right to choose. Save settings to apply.",
                GetValue = () => draft.ScreenReader,
                ChangeBy = delta =>
                    draft.ScreenReader = CycleString(ScreenReaderSettings.Choices, draft.ScreenReader, delta)
            },
            new SettingsOptionEntry
            {
                Label = "Open screen reader settings",
                Hint = "Opens the chosen screen reader's own settings. Press Enter.",
                GetValue = () => draft.ScreenReader,
                ChangeBy = _ =>
                {
                    var result = ScreenReaderSettings.OpenSettings(
                        draft.ScreenReader, braille: false);
                    if (result is not null)
                    {
                        ShowResult("Screen reader settings", result);
                    }
                }
            },
            new SettingsOptionEntry
            {
                Label = "Start screen reader",
                Hint = "Starts the chosen screen reader if it is not running. Press Enter.",
                GetValue = () => draft.ScreenReader,
                ChangeBy = _ => ShowResult(
                    "Screen reader",
                    ScreenReaderSettings.Start(draft.ScreenReader))
            }
        ]);
    }

    // "How should it look and feel?" Modern or Classic
    // keys, and the theme.
    private static IEnumerable<SettingsOptionEntry> GetLookAndFeelOptions(
        AppSettings draft,
        IReadOnlyList<string> themeNames)
    {
        return new[]
            {
                new SettingsOptionEntry
                {
                    Label = "Interface mode",
                    Hint = "Modern is lists you arrow through. Classic is like the old note takers: one menu at a time with letter commands. Left and Right to choose. Save settings to apply.",
                    GetValue = () => draft.IsClassicMode ? "Classic" : "Modern",
                    ChangeBy = delta =>
                        draft.InterfaceMode = CycleString(["Modern", "Classic"], draft.InterfaceMode, delta)
                }
            }
            .Concat(GetControlPanelAppOptions(draft, themeNames));
    }

    // "Which apps should open?" Kenneth, 2026-12-28: all
    // choose-your-apps live together under Default apps.
    private static IEnumerable<SettingsOptionEntry> GetDefaultAppsOptions(AppSettings draft)
    {
        return
        [
            new SettingsOptionEntry
            {
                Label = "Default apps",
                Hint = "Choose which app opens for each job: browser, mail, word processor, recorder, player, and editor. Left and Right or Enter on each choice below. Save settings to apply.",
                GetValue = () => "Browser, Mail, Word Processor, My Memos, My Player, Editor",
                ChangeBy = _ => { }
            },
            ChoiceAppOption(
                ChoiceAppCategory.Browser,
                () => draft.BrowserChoice,
                value => draft.BrowserChoice = value),
            ChoiceAppOption(
                ChoiceAppCategory.Mail,
                () => draft.MailChoice,
                value => draft.MailChoice = value),
            ChoiceAppOption(
                ChoiceAppCategory.WordProcessor,
                () => draft.WordProcessorChoice,
                value => draft.WordProcessorChoice = value),
            ChoiceAppOption(
                ChoiceAppCategory.Recorder,
                () => draft.RecorderChoice,
                value => draft.RecorderChoice = value),
            ChoiceAppOption(
                ChoiceAppCategory.Player,
                () => draft.PlayerChoice,
                value => draft.PlayerChoice = value),
            ChoiceAppOption(
                ChoiceAppCategory.Editor,
                () => draft.EditorChoice,
                value => draft.EditorChoice = value)
        ];
    }

    private static SettingsOptionEntry ChoiceAppOption(
        ChoiceAppCategory category,
        Func<string> getChoice,
        Action<string> setChoice)
    {
        var label = ChoiceAppCatalog.CategoryLabel(category) + " choice";
        return new SettingsOptionEntry
        {
            Label = label,
            Hint = "Left and Right to choose which app opens from the home screen. Free word processor options are marked, and The Writing Desk is recommended, free, and built in. Not chosen means the home screen asks on first use. If your choice is not installed, Network Launcher downloads and installs it with winget. Save settings to apply.",
            GetValue = () => ChoiceAppCatalog.Find(category, getChoice())?.DisplayLabel ?? "Not chosen",
            ChangeBy = delta =>
            {
                var ids = new[] { string.Empty }
                    .Concat(ChoiceAppCatalog.ForCategory(category).Select(app => app.Id))
                    .ToArray();
                setChoice(CycleString(ids, getChoice(), delta));
            }
        };
    }

    private static IEnumerable<SettingsOptionEntry> GetBrailleOptions(AppSettings draft)
    {
        // Braille settings live in the chosen screen reader.
        return
        [
            new SettingsOptionEntry
            {
                Label = "Open Braille settings",
                Hint = draft.ScreenReader == "NVDA"
                    ? "Press Enter to open NVDA Braille settings through the Braille Settings add-on. If the add-on is missing or disabled, Network Launcher downloads it and NVDA asks to install it."
                    : $"Press Enter to open Braille settings in {draft.ScreenReader}.",
                GetValue = () => draft.ScreenReader,
                ChangeBy = _ =>
                {
                    // Null means NVDA's Braille settings dialog
                    // opened itself; a message box on top of it
                    // would only get in NVDA's way.
                    var result = ScreenReaderSettings.OpenSettings(
                        draft.ScreenReader, braille: true,
                        notifyLater: message =>
                            Application.Current?.Dispatcher.BeginInvoke(
                                () => ShowResult("Braille settings", message)));
                    if (result is not null)
                    {
                        ShowResult("Braille settings", result);
                    }
                }
            },
            UnavailableOption("Braille typing"),
            UnavailableOption("Dot firmness"),
            UnavailableOption("Keyboard echo")
        ];
    }

    private static SettingsOptionEntry UnavailableOption(string label)
    {
        return new SettingsOptionEntry
        {
            Label = label,
            Hint = "Unavailable for now.",
            GetValue = () => "Unavailable",
            ChangeBy = _ => { }
        };
    }

    private static T CycleEnum<T>(T current, int delta) where T : struct, Enum
    {
        var values = (T[])Enum.GetValues(typeof(T));
        var currentIndex = Array.IndexOf(values, current);
        if (currentIndex < 0)
        {
            currentIndex = 0;
        }

        var nextIndex = ((currentIndex + delta) % values.Length + values.Length) % values.Length;
        return values[nextIndex];
    }

    private static string CycleString(IReadOnlyList<string> options, string current, int delta)
    {
        if (options.Count == 0)
        {
            return current;
        }

        var currentIndex = -1;
        for (var i = 0; i < options.Count; i++)
        {
            if (string.Equals(options[i], current, StringComparison.OrdinalIgnoreCase))
            {
                currentIndex = i;
                break;
            }
        }

        if (currentIndex < 0)
        {
            currentIndex = 0;
        }

        var nextIndex = ((currentIndex + delta) % options.Count + options.Count) % options.Count;
        return options[nextIndex];
    }
}
