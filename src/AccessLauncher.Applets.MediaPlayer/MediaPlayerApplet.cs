using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class MediaPlayerApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly MediaPlayerModule _module;
    private readonly MediaPlayerScreenView _screenView;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public MediaPlayerApplet(
        ShellViewAdapter shellView,
        MediaPlayerModule module,
        MediaPlayerScreenView screenView,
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
        id: AppletId.MediaPlayer,
        label: "Media Player",
        screenHintText: "Media Player.",
        helpText: "Media Player. Tracks come from your Music folder and your Recordings folder. Enter or Space plays or pauses, N next, L previous, S stop, Left and Right seek 10 seconds, Plus and Minus volume, M mute, T track info, P play a file, O Media Player Settings (Control comma too), F5 refresh playlist, Escape returns to the home screen.",
        category: AppletCategory.TopLevel);

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.MediaPlayer);
        _module.Enter(
            _screenView.TrackTitleTextControl,
            _screenView.ArtistTextControl,
            _screenView.ProgressTextControl,
            _screenView.VolumeTextControl,
            _screenView.PlaybackStateTextControl,
            _screenView.PlaylistListControl,
            _announceHint);
    }

    public void RestoreFocus()
    {
        _dispatcher.BeginInvoke(_module.RestoreFocus, DispatcherPriority.Input);
    }

    public bool CanLeave()
    {
        _module.Stop();
        return _module.CanLeave();
    }

    public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers)
    {
        return _module.HandleInput(key, modifiers);
    }
}
