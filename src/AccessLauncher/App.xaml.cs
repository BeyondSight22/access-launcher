using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace AccessLauncher;

public partial class App : Application
{
    // One launcher at a time: a second copy fighting the
    // first over settings and files can throw at startup.
    private static Mutex? _singleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Handlers first, before anything that can fail: a
        // startup failure must never be silence. Log it and
        // say it in a message box NVDA can read.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            ReportCrash(args.ExceptionObject as Exception,
                "Network Launcher hit a serious problem and may close.");
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogCrash(args.Exception);
            args.SetObserved();
        };

        try
        {
            _singleInstanceMutex = new Mutex(
                initiallyOwned: true,
                "NetworkLauncherSingleInstance",
                out var isFirstInstance);
            if (!isFirstInstance)
            {
                MessageBox.Show(
                    "Network Launcher is already running. " +
                    "Alt+Tab to it instead of opening a second copy.",
                    "Network Launcher",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                Shutdown(0);
                return;
            }

            base.OnStartup(e);
            ThemeManager.Apply(ThemeDefinition.Dark(), Resources);
            ShortcutRepairService.Repair();
            RetiredSmallAppCleanupService.CleanUp();
        }
        catch (Exception ex)
        {
            ReportCrash(ex,
                "Network Launcher could not start.");
            Shutdown(1);
        }
    }

    private void OnDispatcherUnhandledException(
        object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var logPath = LogCrash(e.Exception);
        e.Handled = true;
        try
        {
            MessageBox.Show(
                "Something went wrong, but Network Launcher is still running. " +
                $"{e.Exception.GetType().Name}: {e.Exception.Message} " +
                $"Details were saved to {logPath}. " +
                "Press Enter to close this message and keep using Network Launcher.",
                "Network Launcher",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch
        {
            // Even the report must not throw.
        }
    }

    private static void ReportCrash(Exception? exception, string headline)
    {
        var logPath = LogCrash(exception);
        try
        {
            MessageBox.Show(
                $"{headline} {exception?.Message} " +
                $"Details were saved to {logPath}. " +
                "Please tell Leonardo what this message says.",
                "Network Launcher",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch
        {
            // Even the report must not throw.
        }
    }

    private static string LogCrash(Exception? exception)
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "AccessLauncher");
        var logPath = Path.Combine(folder, "crash.log");
        try
        {
            Directory.CreateDirectory(folder);
            File.AppendAllText(
                logPath,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {exception}\r\n\r\n");
        }
        catch
        {
            // Logging must never cause a second crash.
        }

        return logPath;
    }
}
