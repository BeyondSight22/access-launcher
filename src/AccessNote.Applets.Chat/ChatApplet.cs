using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessNote;

internal sealed class ChatApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly ChatModule _module;
    private readonly ChatScreenView _screenView;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public ChatApplet(
        ShellViewAdapter shellView,
        ChatModule module,
        ChatScreenView screenView,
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
        id: AppletId.Chat,
        label: "Access Chat",
        screenHintText: "Access Chat.",
        helpText: "Access Chat. Up and Down move through quick sites, Enter opens the selected site, Control L types an address or search words, F6 switches between address box and list, Escape returns to the main menu. Pages open in your web chat.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Chat);
        _module.Enter(
            _screenView.AddressBoxControl,
            _screenView.SitesListControl,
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
