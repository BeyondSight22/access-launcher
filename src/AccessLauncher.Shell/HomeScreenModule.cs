using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace AccessLauncher;

internal sealed class HomeScreenModule
{
    private readonly ShellViewAdapter _shellView;
    private readonly IReadOnlyList<HomeScreenEntry> _rootEntries;
    private readonly Action<AppletId> _openApplet;
    private readonly Action _showExitPrompt;
    private readonly Action<string> _announce;
    private readonly Action<string> _launchSmallApp;
    private readonly Action _openNotepad;
    private readonly Action<ChoiceAppCategory> _openChoiceApp;
    private readonly Action<ChoiceAppCategory> _changeChoiceApp;
    private readonly Func<bool> _menuMode;
    private readonly Func<DateTime> _now;
    private readonly Action? _runSystemScan;
    private readonly Action<HomeScreenEntry>? _landedOnEntry;
    private readonly Action? _cancelAudioIcon;

    private IReadOnlyList<HomeScreenEntry> _activeEntries;
    private bool _inSubmenu;
    private string? _activeSubmenuLabel;
    private int _activeRootIndex;

    public HomeScreenModule(
        ShellViewAdapter shellView,
        IReadOnlyList<HomeScreenEntry> entries,
        Action<AppletId> openApplet,
        Action showExitPrompt,
        Action<string> announce,
        Func<bool>? menuMode = null,
        Action<string>? launchSmallApp = null,
        Action? openNotepad = null,
        Action<ChoiceAppCategory>? openChoiceApp = null,
        Action<ChoiceAppCategory>? changeChoiceApp = null,
        Func<DateTime>? now = null,
        Action? runSystemScan = null,
        Action<HomeScreenEntry>? landedOnEntry = null,
        Action? cancelAudioIcon = null)
    {
        _shellView = shellView ?? throw new ArgumentNullException(nameof(shellView));
        _rootEntries = entries ?? throw new ArgumentNullException(nameof(entries));
        _openApplet = openApplet ?? throw new ArgumentNullException(nameof(openApplet));
        _showExitPrompt = showExitPrompt ?? throw new ArgumentNullException(nameof(showExitPrompt));
        _announce = announce ?? throw new ArgumentNullException(nameof(announce));
        _launchSmallApp = launchSmallApp
            ?? (name => _announce(
                $"{name} is not set up yet. " +
                "Press Enter on App installer first, then try again."));
        _openNotepad = openNotepad
            ?? (() => _announce("Notepad is not available yet."));
        _openChoiceApp = openChoiceApp
            ?? (category => _announce(
                $"{ChoiceAppCatalog.CategoryLabel(category)} is not available yet."));
        _changeChoiceApp = changeChoiceApp ?? _openChoiceApp;
        _menuMode = menuMode ?? (() => false);
        _now = now ?? (() => DateTime.Now);
        _runSystemScan = runSystemScan;
        _landedOnEntry = landedOnEntry;
        _cancelAudioIcon = cancelAudioIcon;
        _activeEntries = _rootEntries;
    }

    public void ShowHomeScreen(int focusIndex, bool shouldAnnounce)
    {
        _activeEntries = _rootEntries;
        _inSubmenu = false;
        _activeSubmenuLabel = null;
        _activeRootIndex = focusIndex;
        _shellView.UpdateHomeScreenItems(_activeEntries);
        _shellView.ShowHomeScreenScreen();
        SetSelection(focusIndex, shouldAnnounce: false);

        if (shouldAnnounce && _shellView.HomeScreenSelectedIndex >= 0)
        {
            // The selected item itself is read by the screen
            // reader (and by voice guidance); announcing it here
            // too made every item read twice.
            _announce(_menuMode()
                ? "Home screen. Press a letter to open an item."
                : "Home screen.");
        }
    }

    public void RestoreFocus()
    {
        var index = _shellView.HomeScreenSelectedIndex < 0 ? 0 : _shellView.HomeScreenSelectedIndex;
        SetSelection(index, shouldAnnounce: false);
    }

    public bool HandleInput(Key key, ModifierKeys modifiers = ModifierKeys.None)
    {
        if (_shellView.HomeScreenSelectedIndex < 0)
        {
            SetSelection(0, shouldAnnounce: false);
        }

        // Control comma (Modern) or O (Classic) on any choice
        // entry (Browser, Mail, Word Processor,
        // My Memos, My Player) changes Kenneth's choice.
        if (_shellView.HomeScreenSelectedIndex >= 0 &&
            _shellView.HomeScreenSelectedIndex < _activeEntries.Count &&
            _activeEntries[_shellView.HomeScreenSelectedIndex].ChoiceCategory is { } choiceCategory &&
            ((key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control)) ||
             (_menuMode() && key == Key.O && modifiers == ModifierKeys.None)))
        {
            _changeChoiceApp(choiceCategory);
            _shellView.UpdateHomeScreenItems(_activeEntries);
            return true;
        }

        // Classic mode, like the old note takers: a letter opens
        // its item directly. F My Filing Cabinet,
        // B Browser, M Mail, W Word
        // Processor, U Useful apps, A Additional apps,
        // I App installer, S Settings, X Power and
        // Exit. Inside Useful apps: L Calendar, K Calculator,
        // C Contacts, V My Memos. Inside Additional
        // apps: P My Player,
        // T Date and Time, H How's My Computer.
        if (_menuMode() && MenuLetterIndex(key) is { } letterIndex &&
            letterIndex < _activeEntries.Count)
        {
            SetSelection(letterIndex, shouldAnnounce: false);
            ActivateSelection();
            return true;
        }

        if (!InputCommandRouter.TryGetHomeScreenCommand(key, out var command))
        {
            return false;
        }

        switch (command)
        {
            case HomeScreenInputCommand.MoveUp:
                SetSelection(_shellView.HomeScreenSelectedIndex - 1);
                return true;
            case HomeScreenInputCommand.MoveDown:
                SetSelection(_shellView.HomeScreenSelectedIndex + 1);
                return true;
            case HomeScreenInputCommand.MoveHome:
                SetSelection(0);
                return true;
            case HomeScreenInputCommand.MoveEnd:
                SetSelection(_activeEntries.Count - 1);
                return true;
            case HomeScreenInputCommand.ActivateSelection:
                ActivateSelection();
                return true;
            case HomeScreenInputCommand.ShowExitPrompt:
                if (_inSubmenu)
                {
                    ReturnToRootMenu();
                    return true;
                }
                _cancelAudioIcon?.Invoke();
                _showExitPrompt();
                return true;
            default:
                return false;
        }
    }

    private int? MenuLetterIndex(Key key)
    {
        var label = _activeSubmenuLabel switch
        {
            "Useful apps" => key switch
            {
                Key.L => "When Is It",
                Key.K => "The Calculation Machine",
                Key.C => "My People",
                Key.V => "My Memos",
                Key.T => "Editor",
                Key.R => "The Travel Desk",
                Key.S => "My Shopping List",
                Key.B => "The Bill Keeper",
                Key.P => "My Passwords Notebook",
                Key.W => "Weather by Ear",
                _ => null
            },
            "Games" => key switch
            {
                Key.R => "Response",
                // M for Memory Sequence; S kept from its
                // Audio Simon days.
                Key.M => "Memory Sequence",
                Key.S => "Memory Sequence",
                _ => null
            },
            "Additional apps" => key switch
            {
                Key.P => "My Player",
                Key.T => "Date and Time",
                Key.H => "How's My Computer",
                _ => null
            },
            "System Utilities" => key switch
            {
                Key.S => "System scan",
                _ => null
            },
            _ => key switch
            {
                Key.F => "My Filing Cabinet",
                Key.B => "Browser",
                Key.M => "Mail",
                Key.W => "Word Processor",
                Key.U => "Useful apps",
                Key.G => "Games",
                Key.A => "Additional apps",
                Key.Y => "System Utilities",
                Key.I => "App installer",
                Key.C => "The Control Room",
                Key.S => "The Control Room",
                Key.X => "Power and Exit",
                _ => null
            }
        };
        if (label is null)
        {
            return null;
        }

        for (var i = 0; i < _activeEntries.Count; i++)
        {
            var entry = _activeEntries[i];
            // Choice entries rename to the chosen app, but
            // Classic letters still match the generic name:
            // B opens Google Chrome, M opens QuickMail.
            if (string.Equals(entry.Label, label, StringComparison.OrdinalIgnoreCase) ||
                (entry.ChoiceCategory is { } category &&
                 string.Equals(
                     ChoiceAppCatalog.CategoryLabel(category), label,
                     StringComparison.OrdinalIgnoreCase)))
            {
                return i;
            }
        }

        return null;
    }

    private void SetSelection(int index, bool shouldAnnounce = true)
    {
        var selectedIndex = _shellView.SetHomeScreenSelection(index, _activeEntries);
        if (selectedIndex < 0)
        {
            return;
        }

        // No announcement on arrow movement: the screen reader
        // reads the newly selected item, and voice guidance
        // speaks it with its position. Announcing here as well
        // read every item twice.
        //
        // Audio icon (Kenneth, 2026-12-29): landing on an
        // entry schedules its skeuomorphic sound. Built-in
        // apps sound after the name is read (estimated);
        // outside choice apps wait 5 seconds. Moving again
        // replaces the waiting sound.
        if (selectedIndex < _activeEntries.Count)
        {
            _landedOnEntry?.Invoke(_activeEntries[selectedIndex]);
        }
    }

    private void ActivateSelection()
    {
        // Opening something cancels its waiting audio icon.
        _cancelAudioIcon?.Invoke();
        var selectedIndex = _shellView.HomeScreenSelectedIndex < 0 ? 0 : _shellView.HomeScreenSelectedIndex;
        var selectedEntry = _activeEntries[selectedIndex];

        if (selectedEntry.Id == HomeScreenEntryId.Applet && selectedEntry.AppletId.HasValue)
        {
            _openApplet(selectedEntry.AppletId.Value);
            return;
        }

        switch (selectedEntry.Id)
        {
            case HomeScreenEntryId.Submenu:
                EnterSubmenu(selectedEntry);
                return;
            case HomeScreenEntryId.SmallApp:
                _launchSmallApp(selectedEntry.SmallAppName ?? selectedEntry.Label);
                return;
            case HomeScreenEntryId.ExternalApp:
                _openNotepad();
                return;
            case HomeScreenEntryId.ChoiceApp:
                if (selectedEntry.ChoiceCategory is { } category)
                {
                    _openChoiceApp(category);
                    _shellView.UpdateHomeScreenItems(_activeEntries);
                }
                return;
            case HomeScreenEntryId.SystemScan:
                // Dominic's scan: runs silently in the
                // background, result announced when done,
                // and the list stays where it is.
                if (_runSystemScan is null)
                {
                    _announce("System scan is not available yet.");
                }
                else
                {
                    _runSystemScan();
                }
                return;
            case HomeScreenEntryId.AnnounceDateTime:
                // Shortcut, not an applet: announce and stay.
                _announce(DateTimeAnnouncement.Format(_now()));
                return;
            case HomeScreenEntryId.Exit:
                _showExitPrompt();
                return;
            case HomeScreenEntryId.Utilities:
                _announce("Utilities is not implemented yet.");
                return;
            case HomeScreenEntryId.Placeholder:
                _announce(selectedEntry.AnnouncementText ?? $"{selectedEntry.Label} is not available yet.");
                return;
            default:
                _announce("Unknown menu action.");
                return;
        }
    }

    private void EnterSubmenu(HomeScreenEntry submenuEntry)
    {
        var selectedIndex = _shellView.HomeScreenSelectedIndex;
        if (selectedIndex >= 0)
        {
            _activeRootIndex = selectedIndex;
        }

        _activeEntries = submenuEntry.Children;
        _inSubmenu = true;
        _activeSubmenuLabel = submenuEntry.Label;
        _shellView.UpdateHomeScreenItems(_activeEntries);
        _shellView.ShowHomeScreenScreen();
        SetSelection(0, shouldAnnounce: false);
        _announce($"{submenuEntry.Label}.");
    }

    private void ReturnToRootMenu()
    {
        _activeEntries = _rootEntries;
        _inSubmenu = false;
        _activeSubmenuLabel = null;
        _shellView.UpdateHomeScreenItems(_activeEntries);
        _shellView.ShowHomeScreenScreen();

        var rootIndex = _activeRootIndex;
        if (rootIndex < 0 || rootIndex >= _rootEntries.Count)
        {
            rootIndex = 0;
        }

        SetSelection(rootIndex, shouldAnnounce: false);
        _announce("Home screen.");
    }
}
