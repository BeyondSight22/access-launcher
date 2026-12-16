using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace AccessNote;

// Access Calendar storage, rewritten for Kenneth: events live in a
// plain text file in Documents\Access Calendar, one event per line:
// 2026-12-25 | 6:00 PM | Christmas dinner | description
// The old SQLite database is read once to migrate existing events.
public sealed class CalendarEventStorage : ICalendarEventStorage
{
    private readonly string _databasePath;
    private readonly string _eventsFile;

    public CalendarEventStorage(string databasePath)
        : this(databasePath, Path.Combine(GetDefaultCalendarFolder(), "events.txt"))
    {
    }

    public CalendarEventStorage(string databasePath, string eventsFile)
    {
        _databasePath = databasePath;
        _eventsFile = eventsFile;
    }

    public static string GetDefaultCalendarFolder()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Path.Combine(documents, "Access Calendar");
    }

    public IReadOnlyList<CalendarEvent> GetEventsForDate(DateTime date) =>
        LoadAll()
            .Where(e => e.Date.Date == date.Date)
            .OrderBy(e => e.Time ?? TimeSpan.MaxValue)
            .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public IReadOnlyList<CalendarEvent> GetEventsForMonth(int year, int month) =>
        LoadAll()
            .Where(e => e.Date.Year == year && e.Date.Month == month)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Time ?? TimeSpan.MaxValue)
            .ToList();

    public void AddEvent(CalendarEvent calendarEvent)
    {
        ArgumentNullException.ThrowIfNull(calendarEvent);
        var events = LoadAll().ToList();
        calendarEvent.Id = events.Count == 0 ? 1 : events.Max(e => e.Id) + 1;
        events.Add(calendarEvent);
        SaveAll(events);
    }

    public void UpdateEvent(CalendarEvent calendarEvent)
    {
        ArgumentNullException.ThrowIfNull(calendarEvent);
        var events = LoadAll().ToList();
        var index = events.FindIndex(e => e.Id == calendarEvent.Id);
        if (index >= 0)
        {
            events[index] = calendarEvent;
            SaveAll(events);
        }
    }

    public void DeleteEvent(int id)
    {
        var events = LoadAll().Where(e => e.Id != id).ToList();
        SaveAll(events);
    }

    private List<CalendarEvent> LoadAll()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_eventsFile)!);
        MigrateFromDatabaseIfNeeded();
        if (!File.Exists(_eventsFile))
        {
            return new List<CalendarEvent>();
        }

        var events = new List<CalendarEvent>();
        var id = 1;
        foreach (var line in File.ReadAllLines(_eventsFile))
        {
            if (TryParseLine(line, out var calendarEvent))
            {
                calendarEvent.Id = id++;
                events.Add(calendarEvent);
            }
        }

        return events;
    }

    private void SaveAll(List<CalendarEvent> events)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_eventsFile)!);
        var lines = events
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Time ?? TimeSpan.MaxValue)
            .Select(FormatLine);
        File.WriteAllLines(_eventsFile, lines);
    }

    internal static string FormatLine(CalendarEvent e)
    {
        var date = e.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var time = e.Time.HasValue
            ? DateTime.Today.Add(e.Time.Value).ToString("h:mm tt", CultureInfo.InvariantCulture)
            : string.Empty;
        var title = e.Title.Replace('|', '-').Trim();
        var description = (e.Description ?? string.Empty).Replace('|', '-').Trim();
        return description.Length == 0
            ? $"{date} | {time} | {title}"
            : $"{date} | {time} | {title} | {description}";
    }

    internal static bool TryParseLine(string line, out CalendarEvent calendarEvent)
    {
        calendarEvent = new CalendarEvent();
        var parts = line.Split('|').Select(p => p.Trim()).ToArray();
        if (parts.Length < 3 ||
            !DateTime.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
        {
            return false;
        }

        calendarEvent.Date = date;
        if (parts[1].Length > 0 &&
            DateTime.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            calendarEvent.Time = time.TimeOfDay;
        }

        calendarEvent.Title = parts[2];
        calendarEvent.Description = parts.Length > 3 ? parts[3] : null;
        return calendarEvent.Title.Length > 0;
    }

    private void MigrateFromDatabaseIfNeeded()
    {
        if (File.Exists(_eventsFile) || !File.Exists(_databasePath))
        {
            return;
        }

        try
        {
            using var connection = new SqliteConnection(
                new SqliteConnectionStringBuilder
                {
                    DataSource = _databasePath,
                    Mode = SqliteOpenMode.ReadOnly
                }.ToString());
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = "SELECT title, date, time, description FROM calendar_events ORDER BY date;";
            using var reader = command.ExecuteReader();
            var events = new List<CalendarEvent>();
            while (reader.Read())
            {
                var e = new CalendarEvent
                {
                    Title = reader.GetString(0),
                    Date = DateTime.ParseExact(reader.GetString(1), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Description = reader.IsDBNull(3) ? null : reader.GetString(3)
                };
                if (!reader.IsDBNull(2) &&
                    TimeSpan.TryParseExact(reader.GetString(2), @"hh\:mm", CultureInfo.InvariantCulture, out var time))
                {
                    e.Time = time;
                }

                events.Add(e);
            }

            if (events.Count > 0)
            {
                SaveAll(events);
            }
        }
        catch (SqliteException)
        {
        }
    }
}
