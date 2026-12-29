using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AccessLauncher;

// One bill in The Bill Keeper (Kenneth, 2026-12-28).
// Amount and due are plain words a person would say, like
// "$85" and "the 1st of the month", not formats the app
// argues about. Paid means paid this time around. The list
// exports to one plain text file to carry to the phone,
// same road as My Shopping List. Offline; it does not pay
// anything or talk to a bank.
public sealed class BillEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Amount { get; set; } = "";
    public string Due { get; set; } = "";
    public string HowOften { get; set; } = "";
    public string Note { get; set; } = "";
    public bool Paid { get; set; }

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Name) ? "Untitled bill" : Name.Trim();

    // Best-effort money reading for the still-to-pay total:
    // "$1,250.50", "85 dollars", and "85" all read. Words
    // that are not money simply do not join the total.
    public decimal? AmountValue
    {
        get
        {
            var cleaned = (Amount ?? "")
                .Replace("$", "").Replace(",", "")
                .Replace("dollars", "", StringComparison.OrdinalIgnoreCase)
                .Replace("dollar", "", StringComparison.OrdinalIgnoreCase)
                .Trim();
            return decimal.TryParse(cleaned,
                NumberStyles.Number, CultureInfo.InvariantCulture,
                out var value)
                ? value
                : null;
        }
    }

    public override string ToString()
    {
        var parts = new List<string> { DisplayName };
        if (!string.IsNullOrWhiteSpace(Amount))
            parts.Add(Amount.Trim());
        if (!string.IsNullOrWhiteSpace(Due))
            parts.Add("due " + Due.Trim());
        if (!string.IsNullOrWhiteSpace(HowOften))
            parts.Add(HowOften.Trim());
        if (!string.IsNullOrWhiteSpace(Note))
            parts.Add(Note.Trim());
        parts.Add(Paid ? "paid" : "not paid yet");
        return string.Join(", ", parts);
    }

    public string ToTextLine()
    {
        var line = new StringBuilder(Paid ? "[x] " : "[ ] ");
        line.Append(DisplayName);
        if (!string.IsNullOrWhiteSpace(Amount))
            line.Append(" — ").Append(Amount.Trim());
        if (!string.IsNullOrWhiteSpace(Due))
            line.Append(" — due ").Append(Due.Trim());
        if (!string.IsNullOrWhiteSpace(HowOften))
            line.Append(" — ").Append(HowOften.Trim());
        if (!string.IsNullOrWhiteSpace(Note))
            line.Append(" — ").Append(Note.Trim());
        return line.ToString();
    }
}

public static class BillKeeperText
{
    public static string Summary(IEnumerable<BillEntry> bills)
    {
        var list = bills.ToList();
        var unpaid = list.Where(b => !b.Paid).ToList();
        if (list.Count == 0)
            return "No bills yet.";
        if (unpaid.Count == 0)
            return $"All {list.Count} bill{(list.Count == 1 ? "" : "s")} paid.";
        var total = unpaid
            .Where(b => b.AmountValue.HasValue)
            .Sum(b => b.AmountValue!.Value);
        var summary =
            $"{unpaid.Count} of {list.Count} bill{(list.Count == 1 ? "" : "s")} still to pay";
        if (total > 0)
            summary += $", {total.ToString("C", CultureInfo.GetCultureInfo("en-US"))} in all";
        return summary + ".";
    }

    // The phone handoff: still-to-pay first, paid after, so
    // the top of the file is what still needs paying.
    public static string ToTextFile(IEnumerable<BillEntry> bills)
    {
        var list = bills.ToList();
        var text = new StringBuilder();
        text.AppendLine("The Bill Keeper");
        text.AppendLine("===============");
        text.AppendLine(Summary(list));
        text.AppendLine();
        foreach (var bill in list.Where(b => !b.Paid))
            text.AppendLine(bill.ToTextLine());
        var paid = list.Where(b => b.Paid).ToList();
        if (paid.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("Paid:");
            foreach (var bill in paid)
                text.AppendLine(bill.ToTextLine());
        }
        return text.ToString();
    }
}
