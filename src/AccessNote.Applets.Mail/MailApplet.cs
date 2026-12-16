using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessNote;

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
        label: "Access Mail",
        screenHintText: "Access Mail.",
        helpText: "Access Mail. Up and Down move through compose and mail services, Enter opens the selected choice, Control L types an email address to write to that person or words to search Gmail, F6 cycles email box, services list, and mail page, Alt Left goes back, Alt Right goes forward, F5 reloads, Control Home returns to the services list, Control T announces the page title, Escape returns to the main menu. Mail opens here in Access Mail, not in a separate browser.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Mail);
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
