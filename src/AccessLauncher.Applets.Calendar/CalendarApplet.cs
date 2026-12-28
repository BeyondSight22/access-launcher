using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class CalendarApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly CalendarModule _module;
    private readonly CalendarScreenView _screenView;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public CalendarApplet(
        ShellViewAdapter shellView,
        CalendarModule module,
        CalendarScreenView screenView,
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
        id: AppletId.Calendar,
        label: "When Is It",
        screenHintText: "When Is It.",
        helpText: "When Is It. Left and Right move a day, Up and Down move a week, Page Up and Page Down change month, Home goes to today, Enter views events, Control N adds an event, Delete removes an event, Control comma When Is It Settings (Classic O), F6 switches between days and events, T announces today, Escape returns to the home screen. Events are saved in Documents, BrailleMER files, Calendar data.",
        category: AppletCategory.Utility);

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Calendar);
        _module.Enter(
            _screenView.MonthYearHeaderControl,
            _screenView.DayCellsListControl,
            _screenView.SelectedDateTextControl,
            _screenView.EventsListControl,
            _screenView.EventDetailTextControl,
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
