using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class BrowserApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly BrowserModule _module;
    private readonly BrowserScreenView _screenView;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public BrowserApplet(
        ShellViewAdapter shellView,
        BrowserModule module,
        BrowserScreenView screenView,
        Action<string> announceHint,
        Dispatcher dispatcher)
    {
        _shellView = shellView ?? throw new ArgumentNullException(nameof(shellView));
        _module = module ?? throw new ArgumentNullException(nameof(module));
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _announceHint = announceHint ?? throw new ArgumentNullException(nameof(announceHint));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
    }

    public AppletDescriptor Descriptor { get; } = new(
        id: AppletId.Browser,
        label: "Browser",
        screenHintText: "Browser.",
        helpText: "Browser. Pages load inside Access Launcher Network. Up and Down move through quick sites, Enter opens the selected site here, Control L types an address or search words, F6 cycles address box, quick sites, and page, Alt Left goes back, Alt Right goes forward, F5 reloads, Control Home goes to quick sites, Control D bookmarks the page, Control B opens bookmarks, Control H opens history, Delete removes a bookmark or history entry, Control T announces the page title, Control comma Browser Settings (Classic O), Escape returns to the main menu.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Browser);
        _module.Enter(
            _screenView.AddressBoxControl,
            _screenView.SitesListControl,
            _screenView.StatusTextControl,
            _screenView.WebViewControl,
            _announceHint);
    }

    public void RestoreFocus()
    {
        _dispatcher.BeginInvoke(_module.RestoreFocus, DispatcherPriority.Input);
    }

    public bool CanLeave()
    {
        return _module.CanLeave();
    }

    public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers)
    {
        return _module.HandleInput(key, modifiers);
    }
}
