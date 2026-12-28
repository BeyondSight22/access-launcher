using System;
using System.Collections.Generic;

namespace AccessLauncher;

// Kenneth's own take on a system monitor (2026-12-28): not
// the normal blueprint of gauges first. It answers in plain
// language first -- is this computer doing fine, or does it
// need attention -- and only then gives the numbers. Same
// functionality as other monitors, his own thing.
public sealed record SystemHealthSnapshot(
    double? CpuPercent,
    double? MemoryPercent,
    double? MemoryUsedGb,
    double? MemoryTotalGb,
    double? DiskFreePercent,
    string? DiskDetail,
    int? BatteryPercent,
    bool? BatteryCharging,
    bool? OnAcPower,
    TimeSpan? Uptime,
    bool? NetworkConnected,
    string? NetworkDetail);

public static class SystemHealth
{
    public static string Summary(SystemHealthSnapshot s)
    {
        var concerns = new List<string>();
        if (s.BatteryPercent is <= 20 && s.BatteryCharging != true)
            concerns.Add($"battery is low at {s.BatteryPercent} percent");
        if (s.DiskFreePercent is < 10)
            concerns.Add("disk space is nearly full");
        if (s.MemoryPercent is > 90)
            concerns.Add("memory is nearly full");
        if (s.CpuPercent is > 90)
            concerns.Add("the processor is working very hard");
        if (s.NetworkConnected == false)
            concerns.Add("there is no network connection");

        if (concerns.Count == 0)
            return "Your computer is doing fine. Nothing needs attention right now.";
        return "Your computer needs attention: " +
               string.Join("; ", concerns) + ".";
    }

    public static IReadOnlyList<string> Sections(SystemHealthSnapshot s)
    {
        return new[]
        {
            "Summary. " + Summary(s),
            Battery(s), Cpu(s), Memory(s), Disk(s), Uptime(s), Network(s)
        };
    }

    public static string Report(SystemHealthSnapshot s) =>
        "How's My Computer report. " + string.Join(" ", Sections(s));

    private static string Battery(SystemHealthSnapshot s)
    {
        if (s.BatteryPercent is null)
            return s.OnAcPower == true
                ? "Battery. No battery reported; running on plug-in power."
                : "Battery. Not reported on this computer.";
        var state = s.BatteryCharging == true ? "charging"
            : s.OnAcPower == true ? "plugged in" : "running on battery";
        return $"Battery. {s.BatteryPercent} percent, {state}.";
    }

    private static string Cpu(SystemHealthSnapshot s) =>
        s.CpuPercent is null
            ? "Processor. Not reported right now."
            : $"Processor. Working at {s.CpuPercent:F0} percent.";

    private static string Memory(SystemHealthSnapshot s) =>
        s.MemoryPercent is null
            ? "Memory. Not reported right now."
            : $"Memory. {s.MemoryUsedGb:F1} of {s.MemoryTotalGb:F1} gigabytes used, {s.MemoryPercent:F0} percent.";

    private static string Disk(SystemHealthSnapshot s) =>
        s.DiskDetail is null
            ? "Disk. Not reported right now."
            : $"Disk. {s.DiskDetail}";

    private static string Uptime(SystemHealthSnapshot s)
    {
        if (s.Uptime is null) return "Uptime. Not reported right now.";
        var u = s.Uptime.Value;
        var text = u.TotalDays >= 1
            ? $"{(int)u.TotalDays} days, {u.Hours} hours"
            : u.TotalHours >= 1
                ? $"{(int)u.TotalHours} hours, {u.Minutes} minutes"
                : $"{u.Minutes} minutes";
        return $"Uptime. This computer has been on for {text}.";
    }

    private static string Network(SystemHealthSnapshot s) =>
        s.NetworkConnected is null
            ? "Network. Not reported right now."
            : s.NetworkConnected == true
                ? $"Network. Connected. {s.NetworkDetail}".TrimEnd()
                : "Network. Not connected.";
}
