using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class MailApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly MailModule _module;
    private readonly MailScreenView _screenView;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public MailApplet(
        ShellViewAdapter shellView,
        MailModule module,
        MailScreenView screenView,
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
        id: AppletId.Mail,
        label: "Mail",
        screenHintText: "Mail.",
        helpText: "Mail, a real mail client. F6 cycles folders, messages, and message text. Enter on a folder loads it, Enter on a message reads it. Control N compose, Control R reply, Control A save attachments, Control F search this folder, Delete deletes, F5 refresh, Control comma Mail Settings (Classic O). In Classic mode: C compose, R reply, A save attachments, F search, D delete, E refresh, S account setup. In the compose window, Control A attaches files. Escape returns to the main menu.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Mail);
        _module.Enter(
            _screenView.FoldersListControl,
            _screenView.MessagesListControl,
            _screenView.BodyBoxControl,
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
