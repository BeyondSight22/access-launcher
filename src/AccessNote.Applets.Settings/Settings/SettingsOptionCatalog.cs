using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace AccessNote;

internal static class SettingsOptionCatalog
{
    // Kenneth's Access Launcher settings list, in his order.
    // Braille stays marked unavailable for now, until PC Braille
    // key input is figured out.
    public static IReadOnlyList<string> Categories { get; } =
    [
        "Speech Settings",
        "Braille (unavailable)",
        "Wi-Fi",
        "Bluetooth",
        "Airplane Mode",
        "Software Update",
        "Control Panel",
        "About Device"
    ];

    public static IEnumerable<SettingsOptionEntry> GetOptionsForCategory(
        int categoryIndex,
        AppSettings draft,
        Action resetToDefaults,
        IReadOnlyList<string>? availableThemeNames = null)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(resetToDefaults);

        return categoryIndex switch
        {
            0 => GetSpeechOptions(draft),
            1 => GetBrailleUnavailableOptions(),
            2 => [OpenWindowsSettingsOption("Open Wi-Fi settings", "ms-settings:network-wifi")],
            3 => [OpenWindowsSettingsOption("Open Bluetooth settings", "ms-settings:bluetooth")],
            4 => [OpenWindowsSettingsOption("Open airplane mode settings", "ms-settings:network-airplanemode")],
            5 => GetSoftwareUpdateOptions(),
            6 => GetControlPanelOptions(draft, resetToDefaults, availableThemeNames ?? DefaultThemeNames),
            7 => GetAboutDeviceOptions(),
            _ => Enumerable.Empty<SettingsOptionEntry>()
        };
    }

    private static readonly IReadOnlyList<string> DefaultThemeNames = new[] { "Dark", "Light", "High Contrast" };

    public static bool AreEqual(AppSettings left, AppSettings right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        return left.StartScreen == right.StartScreen &&
               left.NotesInitialFocus == right.NotesInitialFocus &&
               left.ConfirmBeforeDeleteNote == right.ConfirmBeforeDeleteNote &&
               left.NotesSortOrder == right.NotesSortOrder &&
               left.AnnounceStatusMessages == right.AnnounceStatusMessages &&
               left.AnnounceHintsOnScreenOpen == right.AnnounceHintsOnScreenOpen &&
               left.SoundsEnabled == right.SoundsEnabled &&
               string.Equals(left.ThemeName, right.ThemeName, StringComparison.Ordinal);
    }

    private static IEnumerable<SettingsOptionEntry> GetControlPanelAppOptions(AppSettings draft, IReadOnlyList<string> themeNames)
    {
        return
        [
            new SettingsOptionEntry
            {
                Label = "Start screen",
                Hint = "Left and Right to change startup destination.",
                GetValue = () => draft.StartScreen == StartScreenOption.Notes ? "Notes" : "Home Screen",
                ChangeBy = delta => draft.StartScreen = CycleEnum(draft.StartScreen, delta)
            },
            new SettingsOptionEntry
            {
                Label = "Sounds enabled",
                Hint = "Toggle startup and volume change sounds.",
                GetValue = () => draft.SoundsEnabled ? "On" : "Off",
                ChangeBy = _ => draft.SoundsEnabled = !draft.SoundsEnabled
            },
            new SettingsOptionEntry
            {
                Label = "Theme",
                Hint = "Left and Right to change application theme.",
                GetValue = () => draft.ThemeName,
                ChangeBy = delta => draft.ThemeName = CycleString(themeNames, draft.ThemeName, delta)
            }
        ];
    }

    private static IEnumerable<SettingsOptionEntry> GetNotesAppletOptions(AppSettings draft)
    {
        return
        [
            new SettingsOptionEntry
            {
                Label = "Auto focus in Notes",
                Hint = "Choose whether Notes opens on list or editor.",
                GetValue = () => draft.NotesInitialFocus == NotesInitialFocusOption.Editor ? "Editor" : "List",
                ChangeBy = delta => draft.NotesInitialFocus = CycleEnum(draft.NotesInitialFocus, delta)
            },
            new SettingsOptionEntry
            {
                Label = "Confirm before deleting note",
                Hint = "Toggle confirmation dialog for note deletion.",
                GetValue = () => draft.ConfirmBeforeDeleteNote ? "On" : "Off",
                ChangeBy = _ => draft.ConfirmBeforeDeleteNote = !draft.ConfirmBeforeDeleteNote
            },
            new SettingsOptionEntry
            {
                Label = "Notes sort order",
                Hint = "Choose how notes are sorted in the list.",
                GetValue = () => draft.NotesSortOrder switch
                {
                    NotesSortOrderOption.LastModifiedOldest => "Last modified (oldest)",
                    NotesSortOrderOption.TitleAscending => "Title (A-Z)",
                    _ => "Last modified (newest)"
                },
                ChangeBy = delta => draft.NotesSortOrder = CycleEnum(draft.NotesSortOrder, delta)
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
        // Built-in Windows speech lives in Windows Settings; Access
        // Launcher announcement toggles live here too.
        return new[] { OpenWindowsSettingsOption("Open Windows speech settings", "ms-settings:speech") }
            .Concat(GetSpeechAnnouncementOptions(draft));
    }

    private static IEnumerable<SettingsOptionEntry> GetSoftwareUpdateOptions()
    {
        // Updates for Access Launcher itself, not Windows. Windows
        // updates are reached through Control Panel, then Windows
        // Settings, as Kenneth specified.
        return
        [
            new SettingsOptionEntry
            {
                Label = "Check for Access Launcher updates",
                Hint = "Press Enter to check now. You will be prompted before an update is installed. Windows updates are in Control Panel, then Windows Settings.",
                GetValue = () => $"Version {UpdateChecker.CurrentVersion}. Press Enter to check",
                ChangeBy = delta => { _ = UpdateService.CheckAsync(manual: true); }
            }
        ];
    }

    private static IEnumerable<SettingsOptionEntry> GetControlPanelOptions(
        AppSettings draft,
        Action resetToDefaults,
        IReadOnlyList<string> themeNames)
    {
        return new[]
            {
                OpenWindowsSettingsOption("Open Windows Settings", "ms-settings:"),
                OpenProgramOption("Open classic Control Panel", "control.exe")
            }
            .Concat(GetControlPanelAppOptions(draft, themeNames))
            .Concat(GetNotesAppletOptions(draft))
            .Concat(GetAdvancedOptions(resetToDefaults));
    }

    private static IEnumerable<SettingsOptionEntry> GetAboutDeviceOptions()
    {
        var version = UpdateChecker.CurrentVersion.ToString();
        return
        [
            ReadOnlyOption("Access Launcher version", version),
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

    private static IEnumerable<SettingsOptionEntry> GetBrailleUnavailableOptions()
    {
        // Marked unavailable for now: values cannot be changed.
        return
        [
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
