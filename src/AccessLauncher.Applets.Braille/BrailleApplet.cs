using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class BrailleApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly BrailleModule _module;
    private readonly BrailleScreenView _screenView;
    private readonly Action<string> _announce;
    private readonly Dispatcher _dispatcher;

    public BrailleApplet(
        ShellViewAdapter shellView,
        BrailleModule module,
        BrailleScreenView screenView,
        Action<string> announce,
        Dispatcher dispatcher)
    {
        _shellView = shellView ?? throw new ArgumentNullException(nameof(shellView));
        _module = module ?? throw new ArgumentNullException(nameof(module));
        _screenView = screenView ?? throw new ArgumentNullException(nameof(screenView));
        _announce = announce ?? throw new ArgumentNullException(nameof(announce));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
    }

    public AppletDescriptor Descriptor { get; } = new(
        id: AppletId.BrailleDisplayMode,
        label: "Braille Practice Mode",
        screenHintText: "Braille Practice Mode.",
        helpText: "Braille Practice Mode. Press NVDA plus Alt plus B to turn the Access Launcher Braille Input add-on on or off, or NVDA plus 0 for PC Keyboard Braille Input. F D S and J K L are dots 1 to 6, A and semicolon are dots 7 and 8. Type in the practice area, Control S saves it as an Editor file, Control L clears, F6 switches to the key guide, O in the guide or Control comma opens Braille Practice Mode Settings, Escape returns to the home screen.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.BrailleDisplayMode);
        _module.Enter(
            _screenView.StatusTextControl,
            _screenView.PracticeBoxControl,
            _screenView.GuideListControl,
            _announce);
    }

    public void RestoreFocus()
    {
        _dispatcher.BeginInvoke(_module.RestoreFocus, DispatcherPriority.Input);
    }

    public bool CanLeave() => _module.CanLeave();

    public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers)
    {
        return _module.HandleInput(key, modifiers);
    }
}
