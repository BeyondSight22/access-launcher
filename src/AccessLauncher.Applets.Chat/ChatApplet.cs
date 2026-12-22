using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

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
        label: "ACN chat bridge",
        screenHintText: "ACN chat bridge.",
        helpText: "ACN chat bridge. This is strictly the bridge to Ability Corner Network Message Central. Enter on Open Ability Corner Network to go to Message Central in the Network app, signing in there; Access Launcher never handles your Network password. If the Network app is not installed, Enter on Download Ability Corner Network. O opens the Network, D downloads it, Escape returns to the home screen.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Chat);
        _module.Enter(
            _screenView.BridgeListControl,
            _screenView.StatusTextControl,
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
