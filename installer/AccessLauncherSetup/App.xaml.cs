using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace AccessLauncherSetup;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // A setup failure must never be silence: log it and
        // say it in a message box NVDA can read.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            ReportCrash(args.ExceptionObject as Exception);

        try
        {
            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            ReportCrash(ex);
            Shutdown(1);
        }
    }

    private void OnDispatcherUnhandledException(
        object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ReportCrash(e.Exception);
    }

    private static void ReportCrash(Exception? exception)
    {
        var logPath = LogCrash(exception);
        try
        {
            MessageBox.Show(
                "Network Launcher Setup could not run. " +
                $"{exception?.Message} " +
                $"Details were saved to {logPath}. " +
                "Please tell Leonardo what this message says.",
                "Network Launcher Setup",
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
        var logPath = Path.Combine(folder, "setup-crash.log");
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
