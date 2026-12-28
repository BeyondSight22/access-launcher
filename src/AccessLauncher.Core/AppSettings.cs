using System;

namespace AccessLauncher;

public sealed class AppSettings
{

    public bool AnnounceStatusMessages { get; set; }

    public bool AnnounceHintsOnScreenOpen { get; set; }


    public string ThemeName { get; set; } = "Dark";

    // Voice guidance: built-in Windows speech speaks everything
    // Access Launcher announces, for use without a screen reader.
    public bool VoiceGuidanceEnabled { get; set; }

    public string SpeechVoice { get; set; } = string.Empty;

    public int SpeechRate { get; set; }

    public int SpeechVolume { get; set; } = 100;

    public string ScreenReader { get; set; } = "NVDA";

    // "Modern" (lists and panes) or "Classic" (old note taker style:
    // one menu at a time, letter commands, prompts).
    public string InterfaceMode { get; set; } = "Modern";

    // How often Access Launcher automatically checks for its own
    // updates and prompts: "Hourly", "Daily", or "Weekly".
    public string UpdateCheckInterval { get; set; } = "Daily";

    // How My Filing Cabinet labels items: "Every item" (Folder: name /
    // File: name on each), "First of each kind" (only the
    // first folder and first file carry the label, marking
    // where each group begins), or "Never" (plain names, like
    // a normal file list).
    public string FileListLabels { get; set; } = "Every item";

    // My Player volume when it opens, percent.
    public int MediaStartingVolume { get; set; } = 100;

    // My Memos: "Standard" 44.1 kHz or "Voice" 16 kHz
    // (smaller files), play the recording back when it stops,
    // and confirm before deleting a recording.
    public string RecorderQuality { get; set; } = "Standard";
    public bool RecorderPlayAfter { get; set; }
    public bool RecorderConfirmDelete { get; set; } = true;


    // Choice apps: ids from ChoiceAppCatalog. Empty means
    // Kenneth has not chosen yet, so the home entry asks.
    public string BrowserChoice { get; set; } = string.Empty;
    public string MailChoice { get; set; } = string.Empty;
    public string WordProcessorChoice { get; set; } = string.Empty;
    public string RecorderChoice { get; set; } = string.Empty;
    public string PlayerChoice { get; set; } = string.Empty;
    public string EditorChoice { get; set; } = string.Empty;


    // Calendar: announce today on open, confirm event delete.
    public bool CalendarAnnounceToday { get; set; } = true;
    public bool CalendarConfirmDelete { get; set; } = true;

    // Calculator answer decimal places: Full, 2, 4, or 6.
    public string CalculatorDecimalPlaces { get; set; } = "Full";




    // Classic was first called Menu mode; accept the old saved
    // value so nobody's setting is lost in the rename.
    public bool IsClassicMode =>
        string.Equals(InterfaceMode, "Classic", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(InterfaceMode, "Menu", StringComparison.OrdinalIgnoreCase);

    public AppSettings Clone()
    {
        return new AppSettings
        {
            AnnounceStatusMessages = AnnounceStatusMessages,
            AnnounceHintsOnScreenOpen = AnnounceHintsOnScreenOpen,
            ThemeName = ThemeName,
            VoiceGuidanceEnabled = VoiceGuidanceEnabled,
            SpeechVoice = SpeechVoice,
            SpeechRate = SpeechRate,
            SpeechVolume = SpeechVolume,
            ScreenReader = ScreenReader,
            InterfaceMode = InterfaceMode,
            UpdateCheckInterval = UpdateCheckInterval,
            FileListLabels = FileListLabels,
            MediaStartingVolume = MediaStartingVolume,
            RecorderQuality = RecorderQuality,
            RecorderPlayAfter = RecorderPlayAfter,
            RecorderConfirmDelete = RecorderConfirmDelete,
            BrowserChoice = BrowserChoice,
            MailChoice = MailChoice,
            WordProcessorChoice = WordProcessorChoice,
            RecorderChoice = RecorderChoice,
            PlayerChoice = PlayerChoice,
            EditorChoice = EditorChoice,
            CalendarAnnounceToday = CalendarAnnounceToday,
            CalendarConfirmDelete = CalendarConfirmDelete,
            CalculatorDecimalPlaces = CalculatorDecimalPlaces
        };
    }

    public void ApplyFrom(AppSettings source)
    {
        ArgumentNullException.ThrowIfNull(source);
        AnnounceStatusMessages = source.AnnounceStatusMessages;
        AnnounceHintsOnScreenOpen = source.AnnounceHintsOnScreenOpen;
        ThemeName = source.ThemeName;
        VoiceGuidanceEnabled = source.VoiceGuidanceEnabled;
        SpeechVoice = source.SpeechVoice;
        SpeechRate = source.SpeechRate;
        SpeechVolume = source.SpeechVolume;
        ScreenReader = source.ScreenReader;
        InterfaceMode = source.InterfaceMode;
        UpdateCheckInterval = source.UpdateCheckInterval;
        FileListLabels = source.FileListLabels;
        MediaStartingVolume = source.MediaStartingVolume;
        RecorderQuality = source.RecorderQuality;
        RecorderPlayAfter = source.RecorderPlayAfter;
        RecorderConfirmDelete = source.RecorderConfirmDelete;
        BrowserChoice = source.BrowserChoice;
        MailChoice = source.MailChoice;
        WordProcessorChoice = source.WordProcessorChoice;
        RecorderChoice = source.RecorderChoice;
        PlayerChoice = source.PlayerChoice;
        EditorChoice = source.EditorChoice;
        CalendarAnnounceToday = source.CalendarAnnounceToday;
        CalendarConfirmDelete = source.CalendarConfirmDelete;
        CalculatorDecimalPlaces = source.CalculatorDecimalPlaces;
    }

    public static AppSettings CreateDefault()
    {
        return new AppSettings
        {
            AnnounceStatusMessages = true,
            AnnounceHintsOnScreenOpen = true,
            ThemeName = "Dark",
            VoiceGuidanceEnabled = false,
            SpeechVoice = string.Empty,
            SpeechRate = 0,
            SpeechVolume = 100,
            ScreenReader = "NVDA",
            InterfaceMode = "Modern",
            UpdateCheckInterval = "Daily",
            FileListLabels = "Every item",
            MediaStartingVolume = 100,
            RecorderQuality = "Standard",
            RecorderPlayAfter = false,
            RecorderConfirmDelete = true,
            BrowserChoice = string.Empty,
            MailChoice = string.Empty,
            WordProcessorChoice = string.Empty,
            RecorderChoice = string.Empty,
            PlayerChoice = string.Empty,
            EditorChoice = string.Empty,
            CalendarAnnounceToday = true,
            CalendarConfirmDelete = true,
            CalculatorDecimalPlaces = "Full"
        };
    }
}
