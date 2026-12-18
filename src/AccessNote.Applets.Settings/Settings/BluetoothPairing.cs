using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace AccessNote;

// Bluetooth pairing inside Access Launcher through the Windows
// device APIs: scan for unpaired Bluetooth and Bluetooth LE
// devices, pair with PIN confirmation handled in an accessible
// dialog, and unpair paired devices. No Windows Settings trip.
internal static class BluetoothPairing
{
    public static async Task<string> PairNewDeviceAsync()
    {
        var devices = await FindUnpairedAsync();
        if (devices.Count == 0)
        {
            return "No unpaired Bluetooth devices found. Put the device in pairing mode, keep it close, and try again.";
        }

        var chosen = ChooseDevice(devices);
        if (chosen is null)
        {
            return "Pairing cancelled.";
        }

        return await PairAsync(chosen);
    }

    private static async Task<List<DeviceInformation>> FindUnpairedAsync()
    {
        var found = new Dictionary<string, DeviceInformation>();
        foreach (var selector in new[]
                 {
                     BluetoothDevice.GetDeviceSelectorFromPairingState(false),
                     BluetoothLEDevice.GetDeviceSelectorFromPairingState(false)
                 })
        {
            try
            {
                var results = await DeviceInformation.FindAllAsync(selector);
                foreach (var device in results)
                {
                    if (!string.IsNullOrWhiteSpace(device.Name) &&
                        device.Pairing.CanPair && !device.Pairing.IsPaired)
                    {
                        found[device.Id] = device;
                    }
                }
            }
            catch
            {
                // One selector failing should not stop the other.
            }
        }

        return found.Values
            .OrderBy(device => device.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static DeviceInformation? ChooseDevice(List<DeviceInformation> devices)
    {
        var list = new ListBox
        {
            FontSize = 20,
            ItemsSource = devices.Select(device => device.Name).ToList(),
            SelectedIndex = 0
        };
        AutomationProperties.SetName(list, "Unpaired Bluetooth devices. Arrow to a device and press Enter to pair.");
        var dialog = new Window
        {
            Title = "Pair Bluetooth Device",
            Width = 520,
            Height = 380,
            Content = list,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current?.MainWindow
        };
        DeviceInformation? result = null;
        list.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && list.SelectedIndex >= 0)
            {
                result = devices[list.SelectedIndex];
                dialog.DialogResult = true;
            }
            else if (e.Key == Key.Escape)
            {
                dialog.DialogResult = false;
            }
        };
        dialog.Loaded += (_, _) => list.Focus();
        return dialog.ShowDialog() == true ? result : null;
    }

    private static async Task<string> PairAsync(DeviceInformation device)
    {
        try
        {
            var custom = device.Pairing.Custom;
            custom.PairingRequested += (_, args) =>
            {
                var deferral = args.GetDeferral();
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    try
                    {
                        switch (args.PairingKind)
                        {
                            case DevicePairingKinds.ConfirmOnly:
                                if (Confirm($"Pair with {device.Name}?"))
                                {
                                    args.Accept();
                                }
                                break;
                            case DevicePairingKinds.ConfirmPinMatch:
                                if (Confirm($"Does the code {args.Pin} match the code on {device.Name}?"))
                                {
                                    args.Accept();
                                }
                                break;
                            case DevicePairingKinds.DisplayPin:
                                MessageBox.Show(
                                    $"Enter this code on {device.Name}: {args.Pin}",
                                    "Bluetooth Pairing", MessageBoxButton.OK);
                                args.Accept();
                                break;
                            case DevicePairingKinds.ProvidePin:
                                var pin = PromptPin(device.Name);
                                if (!string.IsNullOrWhiteSpace(pin))
                                {
                                    args.Accept(pin);
                                }
                                break;
                            default:
                                args.Accept();
                                break;
                        }
                    }
                    finally
                    {
                        deferral.Complete();
                    }
                });
            };

            var result = await custom.PairAsync(
                DevicePairingKinds.ConfirmOnly |
                DevicePairingKinds.DisplayPin |
                DevicePairingKinds.ProvidePin |
                DevicePairingKinds.ConfirmPinMatch);
            return result.Status == DevicePairingResultStatus.Paired
                ? $"Paired with {device.Name}."
                : $"Pairing with {device.Name} did not finish: {result.Status}. Put it in pairing mode and try again.";
        }
        catch (Exception ex)
        {
            return $"Pairing with {device.Name} failed. {ex.Message}";
        }
    }

    public static async Task<string> UnpairAsync(string name)
    {
        foreach (var selector in new[]
                 {
                     BluetoothDevice.GetDeviceSelectorFromPairingState(true),
                     BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)
                 })
        {
            try
            {
                var results = await DeviceInformation.FindAllAsync(selector);
                var device = results.FirstOrDefault(d =>
                    string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));
                if (device is null)
                {
                    continue;
                }

                if (!Confirm($"Remove the pairing for {name}?"))
                {
                    return "Unpairing cancelled.";
                }

                var result = await device.Pairing.UnpairAsync();
                return result.Status == DeviceUnpairingResultStatus.Unpaired
                    ? $"Removed pairing for {name}."
                    : $"Could not remove pairing for {name}: {result.Status}.";
            }
            catch
            {
                // Try the next selector.
            }
        }

        return $"{name} was not found among paired devices. It may be a built-in Bluetooth component.";
    }

    private static bool Confirm(string message) =>
        MessageBox.Show(message, "Bluetooth Pairing",
            MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private static string? PromptPin(string deviceName)
    {
        var box = new TextBox { FontSize = 20, Margin = new Thickness(12) };
        AutomationProperties.SetName(box, $"PIN for {deviceName}");
        var dialog = new Window
        {
            Title = $"PIN for {deviceName}",
            Width = 440,
            Height = 140,
            Content = box,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current?.MainWindow
        };
        string? result = null;
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                result = box.Text;
                dialog.DialogResult = true;
            }
            else if (e.Key == Key.Escape)
            {
                dialog.DialogResult = false;
            }
        };
        dialog.Loaded += (_, _) => box.Focus();
        return dialog.ShowDialog() == true ? result : null;
    }
}
