using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Win32;

namespace AccessLauncher;

// In-app system settings for Access Launcher, so Kenneth does not
// have to go into Windows Settings: Wi-Fi through netsh, Bluetooth
// device list through PowerShell, airplane mode status from the
// registry. Control Panel still opens Windows Settings, as asked.
internal static class SystemSettings
{
    public sealed record WifiNetwork(string Name, string Signal, bool Connected);

    public static string WifiStatus()
    {
        var output = Run("netsh", "wlan show interfaces");
        var state = FindValue(output, "State");
        var ssid = FindValue(output, "SSID");
        if (state is null)
        {
            return "No Wi-Fi adapter found";
        }

        return string.Equals(state, "connected", StringComparison.OrdinalIgnoreCase) &&
               !string.IsNullOrWhiteSpace(ssid)
            ? $"Connected to {ssid}"
            : state;
    }

    public static IReadOnlyList<WifiNetwork> WifiNetworks()
    {
        var connected = FindValue(Run("netsh", "wlan show interfaces"), "SSID");
        var output = Run("netsh", "wlan show networks mode=bssid");
        var networks = new List<WifiNetwork>();
        string? name = null;
        var signal = string.Empty;
        foreach (var rawLine in output.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("SSID ", StringComparison.OrdinalIgnoreCase) &&
                line.Contains(':'))
            {
                if (!string.IsNullOrWhiteSpace(name))
                {
                    networks.Add(new WifiNetwork(
                        name, signal,
                        string.Equals(name, connected, StringComparison.OrdinalIgnoreCase)));
                }

                name = line[(line.IndexOf(':') + 1)..].Trim();
                signal = string.Empty;
            }
            else if (line.StartsWith("Signal", StringComparison.OrdinalIgnoreCase) &&
                     line.Contains(':') && signal.Length == 0)
            {
                signal = line[(line.IndexOf(':') + 1)..].Trim();
            }
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            networks.Add(new WifiNetwork(
                name, signal,
                string.Equals(name, connected, StringComparison.OrdinalIgnoreCase)));
        }

        return networks
            .GroupBy(network => network.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderByDescending(network => network.Connected)
            .ToList();
    }

    // Connects using a saved profile, or creates one with the
    // password when given. Returns a spoken result.
    public static string WifiConnect(string name, string? password)
    {
        if (!string.IsNullOrEmpty(password))
        {
            var profile = $"""
                <?xml version="1.0"?>
                <WLANProfile xmlns="http://www.microsoft.com/networking/WLAN/profile/v1">
                  <name>{EscapeXml(name)}</name>
                  <SSIDConfig><SSID><name>{EscapeXml(name)}</name></SSID></SSIDConfig>
                  <connectionType>ESS</connectionType>
                  <connectionMode>auto</connectionMode>
                  <MSM><security>
                    <authEncryption>
                      <authentication>WPA2PSK</authentication>
                      <encryption>AES</encryption>
                      <useOneX>false</useOneX>
                    </authEncryption>
                    <sharedKey>
                      <keyType>passPhrase</keyType>
                      <protected>false</protected>
                      <keyMaterial>{EscapeXml(password)}</keyMaterial>
                    </sharedKey>
                  </security></MSM>
                </WLANProfile>
                """;
            var path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "access-launcher-wifi.xml");
            System.IO.File.WriteAllText(path, profile);
            Run("netsh", $"wlan add profile filename=\"{path}\" user=current");
            try { System.IO.File.Delete(path); } catch { }
        }

        var output = Run("netsh", $"wlan connect name=\"{name}\" ssid=\"{name}\"");
        return output.Contains("successfully", StringComparison.OrdinalIgnoreCase)
            ? $"Connecting to {name}."
            : $"Could not connect to {name}. It may need a password, or the password was wrong.";
    }

    public static string WifiDisconnect()
    {
        var output = Run("netsh", "wlan disconnect");
        return output.Contains("successfully", StringComparison.OrdinalIgnoreCase)
            ? "Disconnected from Wi-Fi."
            : "Could not disconnect. You may not be connected.";
    }

    public static IReadOnlyList<string> BluetoothDevices()
    {
        var output = Run(
            "powershell",
            "-NoProfile -Command \"Get-PnpDevice -Class Bluetooth -ErrorAction SilentlyContinue | " +
            "Where-Object { $_.FriendlyName } | Select-Object -ExpandProperty FriendlyName\"");
        return output
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string AirplaneModeStatus()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\RadioManagement");
            var value = key?.GetValue("SystemRadioState");
            return value is int state
                ? state == 1 ? "On" : "Off"
                : "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }

    private static string? FindValue(string output, string label)
    {
        foreach (var rawLine in output.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith(label, StringComparison.OrdinalIgnoreCase) &&
                line.Contains(':'))
            {
                var name = line[..line.IndexOf(':')].Trim();
                if (string.Equals(name, label, StringComparison.OrdinalIgnoreCase))
                {
                    return line[(line.IndexOf(':') + 1)..].Trim();
                }
            }
        }

        return null;
    }

    private static string EscapeXml(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string Run(string fileName, string arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });
            if (process is null)
            {
                return string.Empty;
            }

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(15000);
            return output;
        }
        catch
        {
            return string.Empty;
        }
    }
}
