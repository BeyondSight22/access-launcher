using System;

namespace AccessLauncher;

internal sealed class HelpTextProvider
{
    private readonly AppletRegistry _appletRegistry;

    public HelpTextProvider(AppletRegistry appletRegistry)
    {
        _appletRegistry = appletRegistry ?? throw new ArgumentNullException(nameof(appletRegistry));
    }

    public string GetScreenHelpText(AppletId? activeAppletId)
    {
        if (!activeAppletId.HasValue)
        {
            return "Home screen. Use Up and Down to move, Enter to activate, Escape to return or exit. Browser, Mail, Word Processor, My Memos, My Player, and the editor entry under Useful apps open your chosen app and ask on first use; Control comma on one of them, or O in Classic mode, changes the choice, so Control comma on the editor entry in Useful apps switches between Notetastic and Notepad. Choices also live in The Control Room, Which apps should open. Useful apps holds When Is It, The Calculation Machine, My People, My Memos, Notetastic, The Travel Desk, My Shopping List, The Bill Keeper, My Passwords Notebook, and Weather by Ear, each with a description of what it is really for. Games holds Response and Memory Sequence. Response: answer each command before time runs out, Space Tap, T Twist, U Tug, Advanced adds W Twirl and G Toggle. Additional apps holds My Player, Date and Time, and How's My Computer. Enter on Date and Time announces the current date and time. System Utilities, Dominic Wysokinski's idea, holds System scan: Enter runs Windows' SFC check, Windows asks permission first, then a progress window with a progress bar opens, it can take many minutes, and a dialog with the final report, or an error dialog, appears when it finishes. Escape returns to the Home screen from a submenu.";
        }

        if (_appletRegistry.TryGetDescriptor(activeAppletId.Value, out var descriptor))
        {
            return descriptor.HelpText;
        }

        return "Help is not available.";
    }
}
