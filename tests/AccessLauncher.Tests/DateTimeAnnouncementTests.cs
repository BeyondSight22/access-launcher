using System;
using System.Globalization;
using AccessLauncher;

namespace AccessLauncher.Tests;

public sealed class DateTimeAnnouncementTests
{
    [Fact]
    public void Format_SpeaksWeekdayDateAndTime()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            // Monday, December 28, 2026, 6:48 AM (Kenneth's morning).
            Assert.Equal(
                "Monday, December 28, 2026, 6:48 AM",
                DateTimeAnnouncement.Format(new DateTime(2026, 12, 28, 6, 48, 0)));
            Assert.Equal(
                "Friday, January 1, 2027, 9:00 PM",
                DateTimeAnnouncement.Format(new DateTime(2027, 1, 1, 21, 0, 0)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
