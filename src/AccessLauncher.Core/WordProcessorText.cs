using System;

namespace AccessLauncher;

// Pure text helpers for the Network Word Processor small app,
// kept in Core so they can be tested off Windows.
public static class WordProcessorText
{
    public static int CountWords(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Split(
                new[] { ' ', '\r', '\n', '\t' },
                StringSplitOptions.RemoveEmptyEntries).Length;

    // Next match at or after start, wrapping to the beginning.
    // Returns -1 when the query is empty or not found.
    public static int FindNext(string text, string query, int start)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(query))
        {
            return -1;
        }

        var from = Math.Clamp(start, 0, text.Length);
        var index = text.IndexOf(
            query, from, StringComparison.OrdinalIgnoreCase);
        return index >= 0
            ? index
            : text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
    }
}
