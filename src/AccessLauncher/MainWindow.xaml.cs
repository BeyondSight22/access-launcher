using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace AccessLauncher;

public partial class MainWindow : Window
{
    private readonly List<string> _settingsCategories = new(SettingsOptionCatalog.Categories);
    private readonly StartupFlowCoordinator _startupFlowCoordinator;
    private readonly ShellInputController _inputController;
    private readonly ShellNavigationController _navigationController;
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
        _settingsEventController = composition.SettingsEventController;
        SettingsScreen.CategorySelectionChanged = _settingsEventController.HandleCategorySelectionChanged;
        SettingsScreen.OptionSelectionChanged = _settingsEventController.HandleOptionSelectionChanged;
        SettingsScreen.SaveClick = _settingsEventController.HandleSaveClick;
        SettingsScreen.ResetClick = _settingsEventController.HandleResetClick;
        SettingsScreen.BackClick = _settingsEventController.HandleBackClick;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            VoiceGuidanceListSpeaker.Attach(this, () => _settingsSession.Current);
        }
        catch
        {
            // Voice guidance must never block startup.
        }

        try
        {
            _startupFlowCoordinator.HandleLoaded();
        }
        catch (Exception ex)
        {
            // A startup-step failure must not leave a dead
            // window: log it and keep the home screen usable.
            try
            {
                var folder = System.IO.Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "AccessLauncher");
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(folder, "crash.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Startup: {ex}\r\n\r\n");
            }
            catch
            {
                // Logging is best effort.
            }
        }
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
            // Stamp the startup check so the periodic timer does
            // not check (and prompt) again minutes later.
            try
            {
                var stampPath = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "AccessLauncher", "last-update-check.txt");
                System.IO.Directory.CreateDirectory(
                    System.IO.Path.GetDirectoryName(stampPath)!);
                System.IO.File.WriteAllText(stampPath, DateTime.Now.ToString("o"));
            }
            catch
            {
                // Stamp is best effort.
            }

            _ = UpdateService.CheckAsync(manual: false);
        };
        updateTimer.Start();

        // Automatic update checks on Kenneth's chosen schedule
        // (Settings, Software Update: Hourly, Daily, or Weekly),
        // not just at startup. A light timer wakes every ten
        // minutes and checks whether the chosen interval has
        // passed since the last automatic check; the prompt
        // itself is the same one startup uses.
        var periodicTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(10)
        };
        periodicTimer.Tick += (_, _) =>
        {
            var interval = _settingsSession.Current.UpdateCheckInterval switch
            {
                "Hourly" => TimeSpan.FromHours(1),
                "Weekly" => TimeSpan.FromDays(7),
                _ => TimeSpan.FromDays(1)
            };
            var stampPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AccessLauncher", "last-update-check.txt");
            var last = DateTime.MinValue;
            try
            {
                if (System.IO.File.Exists(stampPath))
                {
                    DateTime.TryParse(System.IO.File.ReadAllText(stampPath), out last);
                }
            }
            catch
            {
                // Unreadable stamp counts as due.
            }

            if (DateTime.Now - last < interval)
            {
                return;
            }

            try
            {
                System.IO.Directory.CreateDirectory(
                    System.IO.Path.GetDirectoryName(stampPath)!);
                System.IO.File.WriteAllText(stampPath, DateTime.Now.ToString("o"));
            }
            catch
            {
                // Stamp is best effort; the check still runs.
            }

            _ = UpdateService.CheckAsync(manual: false);
        };
        periodicTimer.Start();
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
