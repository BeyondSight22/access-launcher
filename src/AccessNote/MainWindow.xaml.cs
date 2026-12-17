using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace AccessNote;

public partial class MainWindow : Window
{
    private readonly List<string> _settingsCategories = new(SettingsOptionCatalog.Categories);
    private readonly StartupFlowCoordinator _startupFlowCoordinator;
    private readonly ShellInputController _inputController;
    private readonly ShellNavigationController _navigationController;
    private readonly NotesEventController _notesEventController;
    private readonly SettingsEventController _settingsEventController;
    private readonly SettingsSession _settingsSession;

    public MainWindow()
    {
        var databasePath = NoteStorage.GetDefaultDatabasePath();
        _settingsSession = new SettingsSession(new SettingsStorage(databasePath));
        InitializeComponent();
        var composition = MainWindowCompositionRoot.Create(CreateCompositionInputs(databasePath));
        _startupFlowCoordinator = composition.StartupFlowCoordinator;
        _inputController = composition.InputController;
        _navigationController = composition.NavigationController;
        _notesEventController = composition.NotesEventController;
        _settingsEventController = composition.SettingsEventController;
        NotesScreen.SearchTextChanged = _notesEventController.HandleSearchTextChanged;
        NotesScreen.NotesSelectionChanged = _notesEventController.HandleSelectionChanged;
        NotesScreen.EditorTextChanged = _notesEventController.HandleEditorTextChanged;
        SettingsScreen.CategorySelectionChanged = _settingsEventController.HandleCategorySelectionChanged;
        SettingsScreen.OptionSelectionChanged = _settingsEventController.HandleOptionSelectionChanged;
        SettingsScreen.SaveClick = _settingsEventController.HandleSaveClick;
        SettingsScreen.ResetClick = _settingsEventController.HandleResetClick;
        SettingsScreen.BackClick = _settingsEventController.HandleBackClick;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        VoiceGuidanceListSpeaker.Attach(this, () => _settingsSession.Current);
        _startupFlowCoordinator.HandleLoaded();
        BringToFront();

        // After an update the app is relaunched by a helper
        // script and Windows may leave it behind other windows
        // without keyboard focus. Keep claiming focus for a few
        // seconds until this window is the active one.
        foreach (var delay in new[] { 0.5, 1.5, 3.0 })
        {
            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(delay)
            };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (!IsActive)
                {
                    BringToFront();
                }
            };
            timer.Start();
        }

        // Notify about Access Launcher updates at startup; the
        // user is prompted before anything is installed.
        // Check after the greeting so the update prompt does not
        // talk over it or open behind the main window.
        var updateTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(4)
        };
        updateTimer.Tick += (_, _) =>
        {
            updateTimer.Stop();
            _ = UpdateService.CheckAsync(manual: false);
        };
        updateTimer.Start();
    }

    private void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Topmost = true;
        Activate();
        Focus();
        Topmost = false;
        Activate();

        // Windows blocks a background process from taking the
        // foreground. Attaching to the foreground window's input
        // thread first is the reliable way through, which matters
        // when the update helper relaunches the app.
        try
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            var foreground = GetForegroundWindow();
            var foregroundThread = GetWindowThreadProcessId(foreground, IntPtr.Zero);
            var currentThread = GetCurrentThreadId();
            if (foregroundThread != currentThread)
            {
                AttachThreadInput(currentThread, foregroundThread, true);
                BringWindowToTop(handle);
                SetForegroundWindow(handle);
                SetActiveWindow(handle);
                SetFocus(handle);
                AttachThreadInput(currentThread, foregroundThread, false);
            }
            else
            {
                SetForegroundWindow(handle);
            }
        }
        catch
        {
            // Focus claiming is best effort.
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, IntPtr processId);

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attach, uint attachTo, bool attachFlag);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr handle);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr handle);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SetActiveWindow(IntPtr handle);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SetFocus(IntPtr handle);

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _navigationController.HandleClosing(e);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        _inputController.HandlePreviewKeyDown(e);
    }
}
