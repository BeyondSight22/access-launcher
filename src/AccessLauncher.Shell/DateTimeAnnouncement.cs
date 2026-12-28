using System;
using System.Globalization;

namespace AccessLauncher;

// Spoken form for the Date and Time shortcut entry
// (Kenneth, 2026-12-28): "Monday, December 28, 2026, 6:48 AM".
internal static class DateTimeAnnouncement
{
    public static string Format(DateTime now)
    {
        return now.ToString(
            "dddd, MMMM d, yyyy, h:mm tt",
            CultureInfo.CurrentCulture);
    }
}
