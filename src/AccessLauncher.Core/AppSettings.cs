using System;

namespace AccessLauncher;

public enum StartScreenOption
{
    HomeScreen,
    Notes
}

public enum NotesInitialFocusOption
{
    List,
    Editor
}

public enum NotesSortOrderOption
{
    LastModifiedNewest,
    LastModifiedOldest,
    TitleAscending
}

public sealed class AppSettings
{
    public StartScreenOption StartScreen { get; set; }

    public NotesInitialFocusOption NotesInitialFocus { get; set; }

    public bool ConfirmBeforeDeleteNote { get; set; }

    public NotesSortOrderOption NotesSortOrder { get; set; }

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

    // How Files labels items: "Every item" (Folder: name /
    // File: name on each), "First of each kind" (only the
    // first folder and first file carry the label, marking
    // where each group begins), or "Never" (plain names, like
    // a normal file list).
    public string FileListLabels { get; set; } = "Every item";

    // Media Player volume when it opens, percent.
    public int MediaStartingVolume { get; set; } = 100;

    // Voice Recorder: "Standard" 44.1 kHz or "Voice" 16 kHz
    // (smaller files), play the recording back when it stops,
    // and confirm before deleting a recording.
    public string RecorderQuality { get; set; } = "Standard";
    public bool RecorderPlayAfter { get; set; }
    public bool RecorderConfirmDelete { get; set; } = true;

    // Braille Practice Mode: clear the practice area on open.
    public bool BrailleClearOnOpen { get; set; }

    // Browser: page to open on, and whether history is saved.
    public string BrowserStartPage { get; set; } = "Quick sites";
    public bool BrowserSaveHistory { get; set; } = true;


    // Calendar: announce today on open, confirm event delete.
    public bool CalendarAnnounceToday { get; set; } = true;
    public bool CalendarConfirmDelete { get; set; } = true;

    // Calculator answer decimal places: Full, 2, 4, or 6.
    public string CalculatorDecimalPlaces { get; set; } = "Full";

    // Mail: messages loaded per folder, confirm delete.
    public int MailMessagesPerFolder { get; set; } = 50;
    public bool MailConfirmDelete { get; set; } = true;

    // Tools / Word Processor: new document format, and
    // announce word count when saving.
    public string WordProcessorSaveFormat { get; set; } = "docx";
    public bool WordProcessorWordCountOnSave { get; set; }

    // ACN chat bridge options: registration source Test/Live,
    // and whether signed-in status is announced on open.
    public string AcnRegistrationSource { get; set; } = "Test";
    public bool AcnShowSignedInStatus { get; set; } = true;

    // Classic was first called Menu mode; accept the old saved
    // value so nobody's setting is lost in the rename.
    public bool IsClassicMode =>
        string.Equals(InterfaceMode, "Classic", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(InterfaceMode, "Menu", StringComparison.OrdinalIgnoreCase);

    public AppSettings Clone()
    {
        return new AppSettings
        {
            StartScreen = StartScreen,
            NotesInitialFocus = NotesInitialFocus,
            ConfirmBeforeDeleteNote = ConfirmBeforeDeleteNote,
            NotesSortOrder = NotesSortOrder,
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
            BrailleClearOnOpen = BrailleClearOnOpen,
            BrowserStartPage = BrowserStartPage,
            BrowserSaveHistory = BrowserSaveHistory,
            CalendarAnnounceToday = CalendarAnnounceToday,
            CalendarConfirmDelete = CalendarConfirmDelete,
            CalculatorDecimalPlaces = CalculatorDecimalPlaces,
            MailMessagesPerFolder = MailMessagesPerFolder,
            MailConfirmDelete = MailConfirmDelete,
            WordProcessorSaveFormat = WordProcessorSaveFormat,
            WordProcessorWordCountOnSave = WordProcessorWordCountOnSave,
            AcnRegistrationSource = AcnRegistrationSource,
            AcnShowSignedInStatus = AcnShowSignedInStatus
        };
    }

    public void ApplyFrom(AppSettings source)
    {
        ArgumentNullException.ThrowIfNull(source);
        StartScreen = source.StartScreen;
        NotesInitialFocus = source.NotesInitialFocus;
        ConfirmBeforeDeleteNote = source.ConfirmBeforeDeleteNote;
        NotesSortOrder = source.NotesSortOrder;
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
        BrailleClearOnOpen = source.BrailleClearOnOpen;
        BrowserStartPage = source.BrowserStartPage;
        BrowserSaveHistory = source.BrowserSaveHistory;
        CalendarAnnounceToday = source.CalendarAnnounceToday;
        CalendarConfirmDelete = source.CalendarConfirmDelete;
        CalculatorDecimalPlaces = source.CalculatorDecimalPlaces;
        MailMessagesPerFolder = source.MailMessagesPerFolder;
        MailConfirmDelete = source.MailConfirmDelete;
        WordProcessorSaveFormat = source.WordProcessorSaveFormat;
        WordProcessorWordCountOnSave = source.WordProcessorWordCountOnSave;
        AcnRegistrationSource = source.AcnRegistrationSource;
        AcnShowSignedInStatus = source.AcnShowSignedInStatus;
    }

    public static AppSettings CreateDefault()
    {
        return new AppSettings
        {
            StartScreen = StartScreenOption.HomeScreen,
            NotesInitialFocus = NotesInitialFocusOption.List,
            ConfirmBeforeDeleteNote = true,
            NotesSortOrder = NotesSortOrderOption.LastModifiedNewest,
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
            BrailleClearOnOpen = false,
            BrowserStartPage = "Quick sites",
            BrowserSaveHistory = true,
            CalendarAnnounceToday = true,
            CalendarConfirmDelete = true,
            CalculatorDecimalPlaces = "Full",
            MailMessagesPerFolder = 50,
            MailConfirmDelete = true,
            WordProcessorSaveFormat = "docx",
            WordProcessorWordCountOnSave = false,
            AcnRegistrationSource = "Test",
            AcnShowSignedInStatus = true
        };
    }
}
