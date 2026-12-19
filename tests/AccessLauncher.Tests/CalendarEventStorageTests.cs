using System;
using Xunit;

namespace AccessLauncher.Tests;

public sealed class CalendarEventStorageTests
{
    [Fact]
    public void FormatAndParse_RoundTrips()
    {
        var e = new CalendarEvent
        {
            Title = "Christmas dinner",
            Date = new DateTime(2026, 12, 25),
            Time = new TimeSpan(18, 0, 0),
            Description = "At home"
        };
        var line = CalendarEventStorage.FormatLine(e);
        Assert.True(CalendarEventStorage.TryParseLine(line, out var parsed));
        Assert.Equal("Christmas dinner", parsed.Title);
        Assert.Equal(new DateTime(2026, 12, 25), parsed.Date);
        Assert.Equal(new TimeSpan(18, 0, 0), parsed.Time);
        Assert.Equal("At home", parsed.Description);
    }

    [Fact]
    public void TryParseLine_RejectsBadLines()
    {
        Assert.False(CalendarEventStorage.TryParseLine("not an event", out _));
        Assert.False(CalendarEventStorage.TryParseLine("", out _));
    }
}
