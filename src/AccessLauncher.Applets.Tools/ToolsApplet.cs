using System;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

internal sealed class ToolsApplet : IApplet
{
    private readonly ShellViewAdapter _shellView;
    private readonly ToolsModule _module;
    private readonly ToolsScreenView _screenView;
    private readonly Action<string> _announceHint;
    private readonly Dispatcher _dispatcher;

    public ToolsApplet(
        ShellViewAdapter shellView,
        ToolsModule module,
        ToolsScreenView screenView,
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
        id: AppletId.Tools,
        label: "Tools",
        screenHintText: "Tools.",
        helpText: "Tools. Enter opens the Word Processor, O Tools Settings in Classic, Control comma anywhere in Tools. In the Word Processor: Control N new document, Control O open a document from anywhere, Control S save, F6 documents and editor, Control B bold, Control I italic, Control U underline, Control 1 2 3 headings, Control 0 normal text, Control E center, Control L left, Control R right, Control J justify, Control F find, Control H replace, Control Shift W word count, F7 spell checker, Escape back to documents, then Tools, then main menu. New documents save in the format chosen in Tools Settings, in Documents, Access Documents, and .docx, RTF, and text files there can be opened.");

    public void Enter()
    {
        _shellView.ShowAppletScreen(AppletId.Tools);
        _module.Enter(
            _screenView.HeaderTextControl,
            _screenView.ToolsListControl,
            _screenView.WordProcessorPanelControl,
            _screenView.DocumentsListControl,
            _screenView.EditorControl,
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
