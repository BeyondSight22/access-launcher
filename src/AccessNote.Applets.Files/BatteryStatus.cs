using System.Runtime.InteropServices;

namespace AccessNote;

// Reads Windows battery state through GetSystemPowerStatus so Kenneth
// can check battery from Access Files, as his direction asks.
internal static class BatteryStatus
{
    public static string Describe()
    {
        if (!GetSystemPowerStatus(out var status))
        {
            return FilesAnnouncementText.Battery(percent: null, isCharging: null, hasBattery: true);
        }

        // BatteryFlag 128 means no system battery; 255 means unknown.
        var hasBattery = status.BatteryFlag != 128;
        int? percent = status.BatteryLifePercent == 255 ? null : status.BatteryLifePercent;
        // ACLineStatus: 0 offline, 1 online, 255 unknown.
        bool? isCharging = status.ACLineStatus switch
        {
            1 => true,
            0 => false,
            _ => null
        };

        return FilesAnnouncementText.Battery(percent, isCharging, hasBattery);
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }
}
