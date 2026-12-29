using System;

namespace AccessLauncher;

// Kenneth, 2026-12-29: skeuomorphism with audio. The sound
// plays like the icon would show visually: a filing cabinet
// drawer for My Filing Cabinet, a page for The Reading Room,
// and so on, for every app on the lists.
//
// Timing, in Kenneth's words: built-in apps play
// "immediately after the screen reader finishes reading the
// name I chose for the app"; apps not originally made for
// the launcher wait 5 seconds after they are landed on.
//
// Plain limit: the launcher cannot know exactly when NVDA
// (or any screen reader) finishes speaking, so the built-in
// delay is an estimate from the name's length. Kenneth's
// own NVDA test is the deciding evidence for the estimate.
public enum AudioIconKind
{
    FilingCabinet,
    ReadingRoom,
    Mailbox,
    WritingDesk,
    UsefulApps,
    Games,
    BopIt,
    Simon,
    AdditionalApps,
    AppInstaller,
    ControlRoom,
    PowerAndExit,
    Calendar,
    CalculationMachine,
    People,
    Memos,
    Notetastic,
    TravelDesk,
    ShoppingList,
    BillKeeper,
    PasswordsNotebook,
    Weather,
    Player,
    DateAndTime,
    Computer,
    SystemUtilities,
    SystemScan,
    BrowserExternal,
    MailExternal,
    WordProcessorExternal,
    RecorderExternal,
    PlayerExternal,
    EditorExternal,
    Generic
}

public static class AudioIconPolicy
{
    public const int ExternalChoiceDelayMilliseconds = 5000;

    // Estimate of screen-reader speech for the app name
    // alone: a short lead-in plus roughly 60 ms a character,
    // which is near a typical NVDA rate. Not exact; see the
    // plain limit above.
    public static int EstimateNameSpeechMilliseconds(string? label)
    {
        var length = string.IsNullOrWhiteSpace(label) ? 0 : label.Trim().Length;
        return Math.Clamp(350 + (60 * length), 600, 2500);
    }

    public static int DelayMilliseconds(string? label, bool isExternalChoice) =>
        isExternalChoice
            ? ExternalChoiceDelayMilliseconds
            : EstimateNameSpeechMilliseconds(label);

    // The sound for an entry. Choice entries whose chosen
    // app was not originally made for the launcher get the
    // plain shape of their kind (a browser window, an
    // envelope, typewriter keys); Kenneth's own built-in
    // choices get their named sounds.
    public static AudioIconKind Resolve(
        string? label,
        ChoiceAppCategory? choiceCategory,
        bool isExternalChoice)
    {
        if (isExternalChoice && choiceCategory is { } category)
        {
            return category switch
            {
                ChoiceAppCategory.Browser => AudioIconKind.BrowserExternal,
                ChoiceAppCategory.Mail => AudioIconKind.MailExternal,
                ChoiceAppCategory.WordProcessor => AudioIconKind.WordProcessorExternal,
                ChoiceAppCategory.Recorder => AudioIconKind.RecorderExternal,
                ChoiceAppCategory.Player => AudioIconKind.PlayerExternal,
                ChoiceAppCategory.Editor => AudioIconKind.EditorExternal,
                _ => AudioIconKind.Generic
            };
        }

        return (label ?? string.Empty).Trim() switch
        {
            "My Filing Cabinet" => AudioIconKind.FilingCabinet,
            "The Reading Room" => AudioIconKind.ReadingRoom,
            "My Mailbox" => AudioIconKind.Mailbox,
            "The Writing Desk" => AudioIconKind.WritingDesk,
            "Useful apps" => AudioIconKind.UsefulApps,
            "Games" => AudioIconKind.Games,
            "Bop It Audio Game" => AudioIconKind.BopIt,
            // Old names still resolve (renamed 2026-12-29).
            "Bop It Game" => AudioIconKind.BopIt,
            "Audio Simon" => AudioIconKind.Simon,
            "Simon Game" => AudioIconKind.Simon,
            "Additional apps" => AudioIconKind.AdditionalApps,
            "App installer" => AudioIconKind.AppInstaller,
            "The Control Room" => AudioIconKind.ControlRoom,
            "Power and Exit" => AudioIconKind.PowerAndExit,
            "When Is It" => AudioIconKind.Calendar,
            "The Calculation Machine" => AudioIconKind.CalculationMachine,
            "My People" => AudioIconKind.People,
            "My Memos" => AudioIconKind.Memos,
            "Notetastic" => AudioIconKind.Notetastic,
            "The Travel Desk" => AudioIconKind.TravelDesk,
            "My Shopping List" => AudioIconKind.ShoppingList,
            "The Bill Keeper" => AudioIconKind.BillKeeper,
            "My Passwords Notebook" => AudioIconKind.PasswordsNotebook,
            "Weather by Ear" => AudioIconKind.Weather,
            "My Player" => AudioIconKind.Player,
            "Date and Time" => AudioIconKind.DateAndTime,
            "How's My Computer" => AudioIconKind.Computer,
            "System Utilities" => AudioIconKind.SystemUtilities,
            "System scan" => AudioIconKind.SystemScan,
            _ => AudioIconKind.Generic
        };
    }
}
