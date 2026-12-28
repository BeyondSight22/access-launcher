using System;
using System.Collections.Generic;
using System.Text;

namespace AccessLauncher;

// One trip at The Travel Desk. Plain fields a person would
// say out loud; booking itself stays in Uber, the airline,
// or whichever app the person books with (Kenneth,
// 2026-12-28). ExactWords holds the words to paste or read
// in that booking app, and travels to the phone in the
// exported text file.
public sealed class TripPlan
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Destination { get; set; } = "";
    public string Date { get; set; } = "";
    public string Time { get; set; } = "";
    public string Transport { get; set; } = "";
    public string Hotel { get; set; } = "";
    public string Notes { get; set; } = "";
    public string ExactWords { get; set; } = "";

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Title)
            ? (string.IsNullOrWhiteSpace(Destination) ? "Untitled trip" : Destination.Trim())
            : Title.Trim();

    public override string ToString()
    {
        var parts = new List<string> { DisplayName };
        if (!string.IsNullOrWhiteSpace(Date)) parts.Add(Date.Trim());
        if (!string.IsNullOrWhiteSpace(Destination) &&
            !string.Equals(Destination.Trim(), DisplayName, StringComparison.OrdinalIgnoreCase))
            parts.Add(Destination.Trim());
        return string.Join(", ", parts);
    }

    // The phone handoff: one plain text file that opens
    // everywhere and reads with every screen reader.
    public string ToTextFile()
    {
        var text = new StringBuilder();
        text.AppendLine(DisplayName);
        text.AppendLine(new string('=', Math.Max(3, DisplayName.Length)));
        Append(text, "Destination", Destination);
        Append(text, "Date", Date);
        Append(text, "Time", Time);
        Append(text, "Ride or flight", Transport);
        Append(text, "Hotel", Hotel);
        Append(text, "Notes", Notes);
        if (!string.IsNullOrWhiteSpace(ExactWords))
        {
            text.AppendLine();
            text.AppendLine("Exact words for the booking app:");
            text.AppendLine(ExactWords.Trim());
        }
        text.AppendLine();
        text.AppendLine("Booking is done in the app you book with. The Travel Desk holds the plan.");
        return text.ToString();
    }

    private static void Append(StringBuilder text, string label, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            text.AppendLine($"{label}: {value.Trim()}");
    }

    public static string SafeFileName(string name)
    {
        foreach (var c in System.IO.Path.GetInvalidFileNameChars())
            name = name.Replace(c, '-');
        name = name.Trim();
        return string.IsNullOrWhiteSpace(name) ? "Trip" : name;
    }
}
