using System.Collections.Generic;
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

                // Context menu (Shift+F10 or the Applications
                // key): Help, The Control Room, Back to Home
                // Screen, Exit. No in-launcher applets remain
                // to carry their own actions (2026-12-28).
                var menuItems = new List<string> { "Help" };
                if (appletId != AppletId.Settings)
                {
                    menuItems.Add("The Control Room");
                }

                menuItems.Add("Back to Home Screen");
                menuItems.Add("Power and Exit");

                var selected = dialogService.ShowContextMenuDialog(appletName, menuItems, cmd => { });
                if (string.IsNullOrEmpty(selected)) return;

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
    private static string FriendlyName(AppletId id) => id switch
    {
        AppletId.Settings => "The Control Room",
        _ => id.ToString()
    };

}
