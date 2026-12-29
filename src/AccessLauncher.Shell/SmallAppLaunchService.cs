using System;
using System.Diagnostics;

namespace AccessLauncher;

// Opens a proven small Windows app from its home screen entry.
// Calculator and My Memos live outside the launcher now;
// if one has not been set up yet, this says so plainly and
// names the App installer button instead of failing
// silently.
internal static class SmallAppLaunchService
{
    public static async void Launch(string name, Action<string> announce)
    {
        var app = SmallAppCatalog.Find(name);
        // App installer is standalone now: the launcher sets
        // it up or updates it first, then opens it.
        if (app is not null && SmallAppCatalog.IsAppInstaller(app))
        {
            if (!await SmallAppsDownloadService
                    .EnsureAppInstallerAsync(announce)
                    .ConfigureAwait(true))
            {
                return;
            }
        }
        var localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        if (app is null || !app.IsInstalled(localAppData))
        {
            announce(SmallAppCatalog.NotSetUpAnnouncement(name));
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = app.ExePath(localAppData),
                WorkingDirectory = app.InstallDirectory(localAppData),
                UseShellExecute = true
            });
            announce(SmallAppCatalog.OpeningAnnouncement(app.Name));
        }
        catch (Exception ex)
        {
            announce(SmallAppCatalog.CouldNotOpenAnnouncement(
                app.Name, ex.Message));
        }
    }
}
