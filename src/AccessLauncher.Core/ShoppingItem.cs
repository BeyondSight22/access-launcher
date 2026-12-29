using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AccessLauncher;

// One item on My Shopping List (Kenneth, 2026-12-28).
// Quantity is plain words a person would say, like "2" or
// "2 bags", not a number the app argues about. Checked
// means already got it. The list exports to one plain text
// file to carry to the phone, same road as The Travel Desk.
public sealed class ShoppingItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Quantity { get; set; } = "";
    public string Note { get; set; } = "";
    public bool Checked { get; set; }

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Name) ? "Untitled item" : Name.Trim();

    public override string ToString()
    {
        var parts = new List<string> { DisplayName };
        if (!string.IsNullOrWhiteSpace(Quantity))
            parts.Add("quantity " + Quantity.Trim());
        if (!string.IsNullOrWhiteSpace(Note))
            parts.Add(Note.Trim());
        parts.Add(Checked ? "checked, already got it" : "not checked");
        return string.Join(", ", parts);
    }

    public string ToTextLine()
    {
        var line = new StringBuilder(Checked ? "[x] " : "[ ] ");
        line.Append(DisplayName);
        if (!string.IsNullOrWhiteSpace(Quantity))
            line.Append(" — quantity ").Append(Quantity.Trim());
        if (!string.IsNullOrWhiteSpace(Note))
            line.Append(" — ").Append(Note.Trim());
        return line.ToString();
    }
}

public static class ShoppingListText
{
    // The phone handoff: one plain text file that opens
    // everywhere and reads with every screen reader.
    // Still-to-get items first, checked items after, so
    // the top of the file is what is left to buy.
    public static string ToTextFile(IEnumerable<ShoppingItem> items)
    {
        var list = items.ToList();
        var text = new StringBuilder();
        text.AppendLine("My Shopping List");
        text.AppendLine("================");
        var toGet = list.Where(i => !i.Checked).ToList();
        var got = list.Where(i => i.Checked).ToList();
        text.AppendLine(toGet.Count == 0
            ? "Nothing left to get."
            : $"{toGet.Count} item{(toGet.Count == 1 ? "" : "s")} still to get.");
        text.AppendLine();
        foreach (var item in toGet)
            text.AppendLine(item.ToTextLine());
        if (got.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("Already got:");
            foreach (var item in got)
                text.AppendLine(item.ToTextLine());
        }
        return text.ToString();
    }
}
