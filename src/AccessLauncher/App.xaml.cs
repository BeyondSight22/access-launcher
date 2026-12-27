using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace AccessLauncher;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.Apply(ThemeDefinition.Dark(), Resources);

        // Never let an unexpected error close Access Launcher Network
        // without a word: log it and tell Kenneth what happened.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            LogCrash(args.ExceptionObject as Exception);
    }

    private void OnDispatcherUnhandledException(
        object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogCrash(e.Exception);
        e.Handled = true;
        MessageBox.Show(
            $"Something went wrong, but Access Launcher Network is still running. {e.Exception.Message}",
            "Access Launcher Network",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private static void LogCrash(Exception? exception)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AccessLauncher");
            Directory.CreateDirectory(folder);
            File.AppendAllText(
                Path.Combine(folder, "crash.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {exception}\r\n\r\n");
        }
        catch
        {
            // Logging must never cause a second crash.
        }
    }
}
