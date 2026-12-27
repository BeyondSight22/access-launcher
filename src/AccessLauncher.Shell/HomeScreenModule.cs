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
    private readonly Action _downloadSmallApps;
    private readonly Action<string> _launchSmallApp;
    private readonly Func<bool> _menuMode;

    private IReadOnlyList<HomeScreenEntry> _activeEntries;
    private bool _inSubmenu;
    private int _activeRootIndex;

    public HomeScreenModule(
        ShellViewAdapter shellView,
        IReadOnlyList<HomeScreenEntry> entries,
        Action<AppletId> openApplet,
        Action showExitPrompt,
        Action<string> announce,
        Func<bool>? menuMode = null,
        Action? downloadSmallApps = null,
        Action<string>? launchSmallApp = null)
    {
        _shellView = shellView ?? throw new ArgumentNullException(nameof(shellView));
        _rootEntries = entries ?? throw new ArgumentNullException(nameof(entries));
        _openApplet = openApplet ?? throw new ArgumentNullException(nameof(openApplet));
        _showExitPrompt = showExitPrompt ?? throw new ArgumentNullException(nameof(showExitPrompt));
        _announce = announce ?? throw new ArgumentNullException(nameof(announce));
        _downloadSmallApps = downloadSmallApps
            ?? (() => _announce("Download small apps is not available yet."));
        _launchSmallApp = launchSmallApp
            ?? (name => _announce(
                $"{name} is not set up yet. " +
                "Press Enter on Download small apps first, then try again."));
        _menuMode = menuMode ?? (() => false);
        _activeEntries = _rootEntries;
    }

    public void ShowHomeScreen(int focusIndex, bool shouldAnnounce)
    {
        _activeEntries = _rootEntries;
        _inSubmenu = false;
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

    public bool HandleInput(Key key)
    {
        if (_shellView.HomeScreenSelectedIndex < 0)
        {
            SetSelection(0, shouldAnnounce: false);
        }

        // Classic mode, like the old note takers: a letter opens
        // its item directly. N Notes, F Files, B Browser,
        // L Calendar, K Calculator, M Mail, V Voice
        // Recorder, P Media Player, T Tools, R Braille Display
        // Mode, S Settings, E Power and Exit.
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
                _showExitPrompt();
                return true;
            default:
                return false;
        }
    }

    private int? MenuLetterIndex(Key key)
    {
        var label = key switch
        {
            Key.E => "Editor",
            Key.F => "Files",
            Key.B => "Browser",
            Key.L => "Calendar",
            Key.K => "Calculator",
            Key.M => "Mail",
            Key.V => "Voice Recorder",
            Key.P => "Media Player",
            Key.T => "Tools",
            Key.R => "Braille Practice Mode",
            Key.D => "Download small apps",
            Key.S => "Settings",
            Key.X => "Power and Exit",
            _ => null
        };
        if (label is null)
        {
            return null;
        }

        for (var i = 0; i < _activeEntries.Count; i++)
        {
            if (string.Equals(_activeEntries[i].Label, label, StringComparison.OrdinalIgnoreCase))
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
    }

    private void ActivateSelection()
    {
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
            case HomeScreenEntryId.DownloadSmallApps:
                _downloadSmallApps();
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
        _shellView.UpdateHomeScreenItems(_activeEntries);
        _shellView.ShowHomeScreenScreen();
        SetSelection(0, shouldAnnounce: false);
        _announce($"{submenuEntry.Label}.");
    }

    private void ReturnToRootMenu()
    {
        _activeEntries = _rootEntries;
        _inSubmenu = false;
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
