using System;

namespace AccessNote;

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

    public bool SoundsEnabled { get; set; }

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
            SoundsEnabled = SoundsEnabled,
            ThemeName = ThemeName,
            VoiceGuidanceEnabled = VoiceGuidanceEnabled,
            SpeechVoice = SpeechVoice,
            SpeechRate = SpeechRate,
            SpeechVolume = SpeechVolume,
            ScreenReader = ScreenReader,
            InterfaceMode = InterfaceMode,
            UpdateCheckInterval = UpdateCheckInterval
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
        SoundsEnabled = source.SoundsEnabled;
        ThemeName = source.ThemeName;
        VoiceGuidanceEnabled = source.VoiceGuidanceEnabled;
        SpeechVoice = source.SpeechVoice;
        SpeechRate = source.SpeechRate;
        SpeechVolume = source.SpeechVolume;
        ScreenReader = source.ScreenReader;
        InterfaceMode = source.InterfaceMode;
        UpdateCheckInterval = source.UpdateCheckInterval;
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
            SoundsEnabled = true,
            ThemeName = "Dark",
            VoiceGuidanceEnabled = false,
            SpeechVoice = string.Empty,
            SpeechRate = 0,
            SpeechVolume = 100,
            ScreenReader = "NVDA",
            InterfaceMode = "Modern",
            UpdateCheckInterval = "Daily"
        };
    }
}
