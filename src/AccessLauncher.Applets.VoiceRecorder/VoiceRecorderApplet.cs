using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class VoiceRecorderApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly VoiceRecorderModule _module;
    private readonly VoiceRecorderScreenView _screenView;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public VoiceRecorderApplet(
        ShellViewAdapter shellView,
        VoiceRecorderModule module,
        VoiceRecorderScreenView screenView,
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
        id: AppletId.VoiceRecorder,
        label: "Voice Recorder",
        screenHintText: "Voice Recorder.",
        helpText: "Voice Recorder. R starts and stops recording, Up and Down move through recordings, Space or P plays or stops the selected recording, O Voice Recorder Settings (Control comma too), Delete deletes it, F5 refreshes, Escape stops recording or playback, or returns to the main menu.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.VoiceRecorder);
        _module.Enter(
            _screenView.StatusTextControl,
            _screenView.RecordingsListControl,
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
