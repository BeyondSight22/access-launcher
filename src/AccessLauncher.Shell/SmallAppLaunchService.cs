using System;
using System.Diagnostics;

namespace AccessLauncher;

// Opens a proven small Windows app from its home screen entry.
// Calculator and Voice Recorder live outside the launcher now;
// if one has not been set up yet, this says so plainly and
// names the Download small apps button instead of failing
// silently.
internal static class SmallAppLaunchService
{
    public static void Launch(string name, Action<string> announce)
    {
        var app = SmallAppCatalog.Find(name);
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
