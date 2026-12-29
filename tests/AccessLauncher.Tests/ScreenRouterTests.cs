using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

// The Control Room is the only in-launcher screen the router
// can open; all applets were removed (Kenneth, 2026-12-28).
public sealed class ScreenRouterTests
{
    [Fact]
    public void OpenApplet_Settings_SetsActiveAppletId_AndEnters()
    {
        var enterCalls = 0;
        var router = CreateRouter(enter: () => enterCalls++);

        router.OpenApplet(AppletId.Settings);

        Assert.Equal(AppletId.Settings, router.ActiveAppletId);
        Assert.Equal(1, enterCalls);
    }

    [Fact]
    public void ShowHomeScreen_ClearsActiveApplet_AndPassesArguments()
    {
        var focusIndex = -1;
        var shouldAnnounce = false;
        var router = CreateRouter(showHomeScreen: (index, announce) =>
        {
            focusIndex = index;
            shouldAnnounce = announce;
        });

        router.OpenApplet(AppletId.Settings);
        router.ShowHomeScreen(2, shouldAnnounce: true);

        Assert.Null(router.ActiveAppletId);
        Assert.Equal(2, focusIndex);
        Assert.True(shouldAnnounce);
    }

    [Fact]
    public void CanLeaveActiveScreen_UsesSettingsGuard_AndHomeAlwaysLeaves()
    {
        var canLeave = false;
        var router = CreateRouter(canLeave: () => canLeave);

        router.OpenApplet(AppletId.Settings);
        Assert.False(router.CanLeaveActiveScreen());

        canLeave = true;
        Assert.True(router.CanLeaveActiveScreen());

        router.ShowHomeScreen(0, shouldAnnounce: false);
        Assert.True(router.CanLeaveActiveScreen());
    }

    [Fact]
    public void RestoreFocusForActiveScreen_UsesMatchingCallback()
    {
        var restored = string.Empty;
        var router = CreateRouter(
            restoreFocus: () => restored = "settings",
            restoreHomeScreenFocus: () => restored = "main");

        router.ShowHomeScreen(0, shouldAnnounce: false);
        router.RestoreFocusForActiveScreen();
        Assert.Equal("main", restored);

        router.OpenApplet(AppletId.Settings);
        router.RestoreFocusForActiveScreen();
        Assert.Equal("settings", restored);
    }

    [Fact]
    public void HandleInputForActiveApplet_DelegatesToSettings()
    {
        var router = CreateRouter(handleInput: (_, key, _) => key == Key.F2);

        Assert.False(router.HandleInputForActiveApplet(null!, Key.F2, ModifierKeys.None));

        router.OpenApplet(AppletId.Settings);
        Assert.True(router.HandleInputForActiveApplet(null!, Key.F2, ModifierKeys.None));
        Assert.False(router.HandleInputForActiveApplet(null!, Key.F3, ModifierKeys.None));
    }

    private static ScreenRouter CreateRouter(
        Action? enter = null,
        Action? restoreFocus = null,
        Func<bool>? canLeave = null,
        Func<KeyEventArgs, Key, ModifierKeys, bool>? handleInput = null,
        Action<int, bool>? showHomeScreen = null,
        Action? restoreHomeScreenFocus = null)
    {
        var applet = new TestApplet(
            enter ?? (() => { }),
            restoreFocus ?? (() => { }),
            canLeave ?? (() => true),
            handleInput ?? ((_, _, _) => false));
        return new ScreenRouter(
            new AppletRegistry(new IApplet[] { applet }),
            showHomeScreen ?? ((_, _) => { }),
            restoreHomeScreenFocus ?? (() => { }));
    }

    private sealed class TestApplet : IApplet
    {
        private readonly Action _enter;
        private readonly Action _restoreFocus;
        private readonly Func<bool> _canLeave;
        private readonly Func<KeyEventArgs, Key, ModifierKeys, bool> _handleInput;

        public TestApplet(
            Action enter,
            Action restoreFocus,
            Func<bool> canLeave,
            Func<KeyEventArgs, Key, ModifierKeys, bool> handleInput)
        {
            _enter = enter;
            _restoreFocus = restoreFocus;
            _canLeave = canLeave;
            _handleInput = handleInput;
            Descriptor = new AppletDescriptor(AppletId.Settings, "The Control Room");
        }

        public AppletDescriptor Descriptor { get; }

        public void Enter() => _enter();

        public void RestoreFocus() => _restoreFocus();

        public bool CanLeave() => _canLeave();

        public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers) =>
            _handleInput(e, key, modifiers);
    }
}
