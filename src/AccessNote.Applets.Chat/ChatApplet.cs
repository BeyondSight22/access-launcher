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
        label: "Chat",
        screenHintText: "Chat.",
        helpText: "Chat. Services load inside Access Launcher. Up and Down move through services, Enter opens the selected service here, Control L pastes a chat or invite link, F6 cycles link box, services, and chat page, Alt Left and Right go back and forward, F5 reloads, Control Home returns to services, Escape returns to the main menu.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Chat);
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
