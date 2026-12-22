using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace AccessLauncher;

// Bridge to Ability Corner Network, per Devlin's walk-through
// (2026-12-18): hand-off only. Access Launcher detects the
// Network's own Windows app, launches it or brings it forward,
// or directs the person to the download. Sign-in happens only
// inside the Network's own surfaces; Access Launcher never
// sees, asks for, stores, or passes a username or password.
internal static class NetworkBridge
{
    private const string UninstallKey =
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{85655448-43D7-4602-8A05-9C9FFA590CD3}_is1";
    private const string ExeName = "Ability Corner Network.exe";
    public const string DownloadUrl =
        "https://abilitycorner.blindcommunityradio.org/static/windows/AbilityCornerNetworkSetup.exe";

    public static string? InstalledExePath()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(UninstallKey);
            var location = key?.GetValue("InstallLocation") as string;
            if (!string.IsNullOrWhiteSpace(location))
            {
                var fromRegistry = Path.Combine(location, ExeName);
                if (File.Exists(fromRegistry))
                {
                    return fromRegistry;
                }
            }
        }
        catch
        {
            // Fall through to the standard folder.
        }

        var standard = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "Ability Corner Network", ExeName);
        return File.Exists(standard) ? standard : null;
    }

    public static bool IsInstalled() => InstalledExePath() is not null;

    // Returns a spoken result.
    public static string OpenNetworkApp()
    {
        // Already running? Bring that window forward instead of
        // starting a second copy (the client has no
        // single-instance mechanism).
        try
        {
            var running = Process.GetProcessesByName("Ability Corner Network")
                .FirstOrDefault(process => process.MainWindowHandle != IntPtr.Zero);
            if (running is not null)
            {
                ShowWindow(running.MainWindowHandle, 9); // SW_RESTORE
                SetForegroundWindow(running.MainWindowHandle);
                return "Ability Corner Network is already running. Brought it forward. Sign in there if it asks.";
            }
        }
        catch
        {
            // Fall through to launching.
        }

        var exe = InstalledExePath();
        if (exe is null)
        {
            return "Ability Corner Network is not installed on this device yet. Choose Download Ability Corner Network to get it.";
        }

        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            return "Opening Ability Corner Network. Sign in there with your Network account; Access Launcher never handles your password.";
        }
        catch (Exception ex)
        {
            return $"Could not open Ability Corner Network. {ex.Message}";
        }
    }

    public static string OpenDownload()
    {
        try
        {
            Process.Start(new ProcessStartInfo(DownloadUrl) { UseShellExecute = true });
            return "Opening the Ability Corner Network download in your browser. Install it, then come back to ACN chat bridge and open the Network from here.";
        }
        catch (Exception ex)
        {
            return $"Could not open the download. {ex.Message}";
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
