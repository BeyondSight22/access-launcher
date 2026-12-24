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
        helpText: "ACN chat bridge. Register or sign in first, test examples while registration is not live yet. Download Ability Corner Network stays hidden until registered and signed in. R registers, S signs in, T shows the signed-in test example, O opens the Network, D downloads it only when signed in, Control comma ACN chat bridge options, Escape returns home. Access Launcher never stores your Network password.");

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
