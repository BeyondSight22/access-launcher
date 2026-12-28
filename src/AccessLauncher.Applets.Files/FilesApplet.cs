using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class FilesApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly FilesModule _module;
    private readonly FilesScreenView _screenView;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public FilesApplet(
        ShellViewAdapter shellView,
        FilesModule module,
        FilesScreenView screenView,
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
        id: AppletId.Files,
        label: "My Filing Cabinet",
        screenHintText: "My Filing Cabinet.",
        helpText: "My Filing Cabinet. Up and Down move through folders and files, Enter opens the selected folder or file, and .docx and .rtf files open in your chosen Word Processor, Backspace goes up one folder, Control N opens the text files folder, Control D opens the Access Documents folder, Control F searches this folder and its subfolders, F6 switches between search box and list, F5 refreshes, Delete twice moves to the Recycle Bin, F2 renames, Control C copies, Control X cuts, Control V pastes here, Control Shift N creates a new folder, Control B announces battery status, Control comma opens My Filing Cabinet Settings (Classic O), Escape clears search or returns to the home screen.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Files);
        _module.Enter(
            _screenView.CurrentFolderTextControl,
            _screenView.FilesListControl,
            _screenView.SearchBoxControl,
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
