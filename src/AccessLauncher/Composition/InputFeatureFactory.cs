using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace AccessLauncher;

internal static class InputFeatureFactory
{
    public static ShellInputController CreateController(
        StatusAnnouncer statusAnnouncer,
        ScreenRouter screenRouter,
        HomeScreenModule mainMenuModule,
        ShellNavigationController navigationController,
        ShellDialogService dialogService)
    {
        return new ShellInputController(
            getActiveAppletId: () => screenRouter.ActiveAppletId,
            handleHomeScreen: mainMenuModule.HandleInput,
            handleActiveAppletInput: screenRouter.HandleInputForActiveApplet,
            showExitPrompt: navigationController.ShowExitPrompt,
            getHelpText: navigationController.GetHelpText,
            announce: statusAnnouncer.Announce,
            returnToHomeScreen: () => navigationController.ShowHomeScreen(0, shouldAnnounce: true),
            showContextMenu: () =>
            {
                var appletId = screenRouter.ActiveAppletId;
                var appletName = appletId.HasValue ? FriendlyName(appletId.Value) : "Home Screen";
                var helpText = navigationController.GetHelpText();

                // Every applet gets a context menu (Shift+F10 or
                // the Applications key) with its own actions,
                // plus Help, Settings, Back to Home Screen, Exit.
                var actions = AppletActions(appletId);
                var menuItems = actions.Select(action => action.Label).ToList();
                menuItems.Add("Help");
                if (appletId != AppletId.Settings)
                {
                    menuItems.Add("The Control Room");
                }

                menuItems.Add("Back to Home Screen");
                menuItems.Add("Power and Exit");

                var selected = dialogService.ShowContextMenuDialog(appletName, menuItems, cmd => { });
                if (string.IsNullOrEmpty(selected)) return;

                var action = actions.FirstOrDefault(a => a.Label == selected);
                if (action.Label is not null)
                {
                    screenRouter.RestoreFocusForActiveScreen();
                    screenRouter.SendKey(action.Key, action.Modifiers);
                    return;
                }

                switch (selected)
                {
                    case "The Control Room":
                        screenRouter.OpenApplet(AppletId.Settings);
                        break;
                    case "Help":
                        statusAnnouncer.Announce(helpText);
                        break;
                    case "Back to Home Screen":
                        navigationController.ShowHomeScreen(0, shouldAnnounce: true);
                        break;
                    case "Power and Exit":
                        navigationController.ShowExitPrompt();
                        break;
                }
            });
    }
    private record struct ContextAction(string Label, Key Key, ModifierKeys Modifiers);

    private static string FriendlyName(AppletId id) => id switch
    {
        AppletId.Files => "My Filing Cabinet",
        AppletId.Calendar => "When Is It",
        AppletId.Calculator => "The Calculation Machine",
        AppletId.VoiceRecorder => "My Memos",
        AppletId.Settings => "The Control Room",
        _ => id.ToString()
    };

    private static List<ContextAction> AppletActions(AppletId? id)
    {
        const ModifierKeys ctrl = ModifierKeys.Control;
        const ModifierKeys none = ModifierKeys.None;
        return id switch
        {
            AppletId.Files =>
            [
                new("Search this folder", Key.F, ctrl),
                new("New folder", Key.N, ctrl | ModifierKeys.Shift),
                new("Rename", Key.F2, none),
                new("Copy", Key.C, ctrl),
                new("Cut", Key.X, ctrl),
                new("Paste", Key.V, ctrl),
                new("Delete", Key.Delete, none),
                new("Battery status", Key.B, ctrl),
                new("Refresh", Key.F5, none)
            ],
            _ => []
        };
    }
}
