using System.Collections.Generic;
using System.IO;

namespace AccessLauncher;

// Which shortcuts Network Launcher owns. The product was
// renamed from Access Launcher (briefly Access Launcher
// Network) to Network Launcher, but the exe and install
// folder kept the old name so updates land in place. Old
// shortcuts therefore pointed at the right exe under the
// wrong name, and nothing repaired them. This plan is the
// single source of truth used by the installer, by startup
// repair, and by the update helper: create/repair the
// Network Launcher shortcuts, remove the old-named ones.
public static class ShortcutRepairPlan
{
    public const string CurrentShortcutName = "Network Launcher";

    public static IReadOnlyList<string> OldShortcutNames { get; } = new[]
    {
        "Access Launcher",
        "Access Launcher Network",
        // Renamed small apps (Kenneth, 2026-12-28).
        "Voice Recorder",
        "Media Player",
        "Word Processor",
        "File Manager",
        "Contacts",
        "Calendar",
        "Calculator",
        // Renamed games (Kenneth, 2026-12-29).
        "Bop It Game",
        "Simon Game",
        "Audio Simon"
    };

    public static IReadOnlyList<string> ShortcutsToCreate(
        string desktopDirectory, string programsDirectory) => new[]
    {
        Path.Combine(desktopDirectory, CurrentShortcutName + ".lnk"),
        Path.Combine(programsDirectory, CurrentShortcutName + ".lnk")
    };

    public static IReadOnlyList<string> ShortcutsToRemove(
        string desktopDirectory, string programsDirectory)
    {
        var paths = new List<string>();
        foreach (var name in OldShortcutNames)
        {
            paths.Add(Path.Combine(desktopDirectory, name + ".lnk"));
            paths.Add(Path.Combine(programsDirectory, name + ".lnk"));
        }

        return paths;
    }
}
