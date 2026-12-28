using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class SettingsApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly SettingsModule _settingsModule;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public SettingsApplet(
        ShellViewAdapter shellView,
        SettingsModule settingsModule,
        Action<string> announceHint,
        Dispatcher dispatcher)
    {
        _shellView = shellView ?? throw new ArgumentNullException(nameof(shellView));
        _settingsModule = settingsModule ?? throw new ArgumentNullException(nameof(settingsModule));
        _announceHint = announceHint ?? throw new ArgumentNullException(nameof(announceHint));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
    }

    public AppletDescriptor Descriptor { get; } = new(
        id: AppletId.Settings,
        label: "The Control Room",
        screenHintText: "The Control Room. The questions are: How should it talk? How should it look and feel? Which apps should open? What about Braille? How do I get online? Are there updates? What about Windows itself? About this computer. Arrow through the questions, Enter opens one, Left and Right or Enter changes an option, Control S saves, Escape goes back.",
        helpText: "The Control Room. Up and Down move, Enter opens a question, Left and Right or Enter or Space changes an option and speaks its new value, Tab changes region, Control S saves, Escape goes back to the Home screen.");

    public void Enter()
    {
        _shellView.ShowSettingsScreen();
        _settingsModule.PrepareScreen();
        _dispatcher.BeginInvoke(_settingsModule.FocusRegion, DispatcherPriority.Input);
        _announceHint(Descriptor.ScreenHintText);
    }

    public void RestoreFocus()
    {
        _dispatcher.BeginInvoke(_settingsModule.FocusRegion, DispatcherPriority.Input);
    }

    public bool CanLeave()
    {
        return _settingsModule.EnsureCanLeaveSettings();
    }

    public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers)
    {
        return _settingsModule.HandleInput(e);
    }
}
