using System;

namespace AccessNote;

// Turns what Kenneth types into something to open: an email address
// starts a new message to that person, a mail site name gets
// https:// added, and anything else searches Gmail for those words.
internal static class MailAddressResolver
{
    public static string? Resolve(string? input)
    {
        var text = input?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return null;
        }

        if (text.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        if (IsEmailAddress(text))
        {
            return $"https://mail.google.com/mail/?view=cm&fs=1&to={Uri.EscapeDataString(text)}";
        }

        var looksLikeDomain =
            !text.Contains(' ') &&
            text.Contains('.') &&
            !text.StartsWith('.') &&
            !text.EndsWith('.');

        if (looksLikeDomain)
        {
            return $"https://{text}";
        }

        return $"https://mail.google.com/mail/u/0/#search/{Uri.EscapeDataString(text)}";
    }

    public static bool IsEmailAddress(string? input)
    {
        var text = input?.Trim() ?? string.Empty;
        var at = text.IndexOf('@');
        return at > 0 &&
               at == text.LastIndexOf('@') &&
               at < text.Length - 1 &&
               !text.Contains(' ') &&
               text[(at + 1)..].Contains('.');
    }

    public static bool IsSearch(string? input)
    {
        var text = input?.Trim() ?? string.Empty;
        return text.Length > 0 &&
               !IsEmailAddress(text) &&
               !text.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) &&
               !text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
               !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
               (text.Contains(' ') || !text.Contains('.'));
    }
}
