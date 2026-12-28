using System;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

// How's My Computer as its own small Windows app, eighth of
// the small apps. Kenneth directed 2026-12-28: make it its
// own thing, different from other apps like it; keep the
// functionality, make it unique to him. So it speaks a
// plain-language health summary first -- doing fine, or
// needs attention and why -- then battery, processor,
// memory, disk, uptime, and network details. Up and Down
// move through sections, R repeat status, S summary, B battery, C
// processor, M memory, D disk, U uptime, N network jump
// straight there, R repeats the status, F5 refresh, Control C copy the whole
// report, F1 help, Escape closes. No program sounds.
public partial class SystemMonitorMainWindow : Window
{
    private readonly DispatcherTimer _timer;
    private SystemHealthSnapshot _snapshot = Collect(first: true);
    private static ulong _lastIdle, _lastKernel, _lastUser;

    public SystemMonitorMainWindow()
    {
        InitializeComponent();
        Refresh(announceSummary: false);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += (_, _) => Refresh(announceSummary: false);
        _timer.Start();
        PreviewKeyDown += OnPreviewKeyDown;
        Closing += (_, _) => _timer.Stop();
        Loaded += (_, _) =>
        {
            SectionList.Focus();
            // Kenneth, 2026-12-28: NVDA did not have enough
            // time to read the status. Announce the summary
            // once, after focus lands, with a short delay so
            // the window title and first section do not talk
            // over it. R repeats it any time.
            var delay = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(900)
            };
            delay.Tick += (_, _) =>
            {
                delay.Stop();
                Announce("How's My Computer. " +
                    SystemHealth.Summary(_snapshot) +
                    " Press R to hear this again.");
            };
            delay.Start();
        };
    }

    private void Refresh(bool announceSummary)
    {
        var selected = SectionList.SelectedIndex;
        _snapshot = Collect(first: false);
        SectionList.ItemsSource = SystemHealth.Sections(_snapshot);
        SectionList.SelectedIndex = selected >= 0 ? selected : 0;
        if (announceSummary)
            Announce("How's My Computer. " + SystemHealth.Summary(_snapshot));
    }

    private void Jump(int index)
    {
        Refresh(announceSummary: false);
        SectionList.SelectedIndex = index;
        SectionList.Focus();
        Announce(SystemHealth.Sections(_snapshot)[index]);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        if (mods == ModifierKeys.Control && e.Key == Key.C)
        {
            try { Clipboard.SetText(SystemHealth.Report(_snapshot)); } catch { }
            Announce("Report copied.");
            e.Handled = true;
            return;
        }
        if (mods != ModifierKeys.None) return;
        switch (e.Key)
        {
            case Key.F1:
                Announce("How's My Computer. It tells you first whether your computer is doing fine or needs attention. Up and Down move through sections. R repeat status, S summary, B battery, C processor, M memory, D disk, U uptime, N network. F5 refresh, Control C copy report, Escape closes.");
                break;
            case Key.F5: Jump(Math.Max(0, SectionList.SelectedIndex)); break;
            case Key.R:
                Refresh(announceSummary: false);
                Announce("How's My Computer. " +
                    SystemHealth.Summary(_snapshot));
                break;
            case Key.S: Jump(0); break;
            case Key.B: Jump(1); break;
            case Key.C: Jump(2); break;
            case Key.M: Jump(3); break;
            case Key.D: Jump(4); break;
            case Key.U: Jump(5); break;
            case Key.N: Jump(6); break;
            case Key.Escape: Close(); break;
            default: return;
        }
        e.Handled = true;
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        try
        {
            AutomationProperties.SetName(AnnouncementText, message);
            var peer = FrameworkElementAutomationPeer.FromElement(AnnouncementText)
                       ?? FrameworkElementAutomationPeer.CreatePeerForElement(AnnouncementText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch { }
    }

    private static SystemHealthSnapshot Collect(bool first)
    {
        double? cpu = null, memPct = null, memUsed = null, memTotal = null;
        double? diskFreePct = null; string? diskDetail = null;
        int? battery = null; bool? charging = null, ac = null;
        bool? network = null; string? networkDetail = null;
        try
        {
            if (GetSystemTimes(out var idle, out var kernel, out var user))
            {
                if (!first && _lastKernel != 0)
                {
                    var total = (kernel - _lastKernel) + (user - _lastUser);
                    var idleDelta = idle - _lastIdle;
                    if (total > 0) cpu = Math.Clamp(100.0 * (total - idleDelta) / total, 0, 100);
                }
                _lastIdle = idle; _lastKernel = kernel; _lastUser = user;
            }
        }
        catch { }
        try
        {
            var m = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (GlobalMemoryStatusEx(ref m) && m.ullTotalPhys > 0)
            {
                memTotal = m.ullTotalPhys / 1073741824.0;
                memUsed = (m.ullTotalPhys - m.ullAvailPhys) / 1073741824.0;
                memPct = 100.0 * (m.ullTotalPhys - m.ullAvailPhys) / m.ullTotalPhys;
            }
        }
        catch { }
        try
        {
            var drive = DriveInfo.GetDrives()
                .FirstOrDefault(d => d.DriveType == DriveType.Fixed && d.IsReady);
            if (drive is not null && drive.TotalSize > 0)
            {
                diskFreePct = 100.0 * drive.TotalFreeSpace / drive.TotalSize;
                diskDetail = $"{drive.Name.TrimEnd('\\')} has {drive.TotalFreeSpace / 1073741824.0:F0} of {drive.TotalSize / 1073741824.0:F0} gigabytes free.";
            }
        }
        catch { }
        try
        {
            if (GetSystemPowerStatus(out var p))
            {
                ac = p.ACLineStatus == 1;
                charging = (p.BatteryFlag & 8) != 0;
                if (p.BatteryLifePercent <= 100) battery = p.BatteryLifePercent;
                if ((p.BatteryFlag & 128) != 0) battery = null;
            }
        }
        catch { }
        try
        {
            var up = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                            n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .ToList();
            network = up.Count > 0;
            if (up.Count > 0) networkDetail = $"Through {up[0].Name}.";
        }
        catch { }
        return new SystemHealthSnapshot(cpu, memPct, memUsed, memTotal,
            diskFreePct, diskDetail, battery, charging, ac,
            TimeSpan.FromMilliseconds(Environment.TickCount64),
            network, networkDetail);
    }

    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX b);
    [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);
    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength; public uint dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile,
            ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public uint BatteryLifeTime, BatteryFullLifeTime;
    }
}
