using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using AccessLauncher;

namespace AccessLauncher.Tests;

public sealed class HomeScreenModuleTests
{
    [Fact]
    public void HandleInput_Enter_ActivatesTypedHomeScreenEntries()
    {
        StaTestRunner.Run(
            () =>
            {
                var utilityChild = HomeScreenEntry.ForApplet(new AppletDescriptor(AppletId.Files, "Placeholder Utility"));
                var entries = new List<HomeScreenEntry>
                {
                    HomeScreenEntry.ForApplet(new AppletDescriptor(AppletId.Files, "My Filing Cabinet")),
                    HomeScreenEntry.ForApplet(new AppletDescriptor(AppletId.Settings, "The Control Room")),
                    HomeScreenEntry.Submenu("Utilities", new[] { utilityChild }),
                    HomeScreenEntry.Exit(),
                };

                var shellView = CreateShellView(entries, out var mainMenuList);
                var notesOpenCount = 0;
                var settingsOpenCount = 0;
                var exitPromptCount = 0;
                var announcements = new List<string>();

                var module = new HomeScreenModule(
                    shellView: shellView,
                    entries: entries,
                    openApplet: appletId =>
                    {
                        if (appletId == AppletId.Files)
                        {
                            notesOpenCount++;
                        }
                        else if (appletId == AppletId.Settings)
                        {
                            settingsOpenCount++;
                        }
                    },
                    showExitPrompt: () => exitPromptCount++,
                    announce: announcements.Add);

                // Activate My Filing Cabinet
                module.ShowHomeScreen(0, shouldAnnounce: false);
                Assert.True(module.HandleInput(Key.Enter));

                // Activate Settings
                module.ShowHomeScreen(1, shouldAnnounce: false);
                Assert.True(module.HandleInput(Key.Enter));

                // Activate Utilities submenu (enters submenu)
                module.ShowHomeScreen(2, shouldAnnounce: false);
                Assert.True(module.HandleInput(Key.Enter));

                // Activate Exit
                module.ShowHomeScreen(3, shouldAnnounce: false);
                Assert.True(module.HandleInput(Key.Enter));

                Assert.Equal(1, notesOpenCount);
                Assert.Equal(1, settingsOpenCount);
                Assert.Equal(1, exitPromptCount);
                Assert.Contains(announcements, a => a.Contains("Utilities"));
            });
    }

    private static ShellViewAdapter CreateShellView(
        IReadOnlyList<HomeScreenEntry> entries,
        out ListBox mainMenuList)
    {
        var mainMenuScreen = new Grid();
        mainMenuList = new ListBox
        {
            ItemsSource = entries,
        };

        return new ShellViewAdapter(
            homeScreen: mainMenuScreen,
            homeScreenList: mainMenuList,
            dispatcher: Dispatcher.CurrentDispatcher);
    }
}
