using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace AccessLauncher;

public partial class FileManagerApp : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Handlers first: a startup failure must never be
        // silence. Log it and say it in a message box NVDA
        // can read, same as Network Launcher.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            ReportCrash(args.ExceptionObject as Exception,
                "My Filing Cabinet hit a serious problem and may close.");
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogCrash(args.Exception);
            args.SetObserved();
        };

        try
        {
            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            ReportCrash(ex, "My Filing Cabinet could not start.");
            Shutdown(1);
        }
    }

    private void OnDispatcherUnhandledException(
        object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogCrash(e.Exception);
        e.Handled = true;
        MessageBox.Show(
            $"Something went wrong, but My Filing Cabinet is still running. {e.Exception.Message}",
            "My Filing Cabinet",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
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
                "My Filing Cabinet",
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
        var logPath = Path.Combine(folder, "file-manager-crash.log");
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
