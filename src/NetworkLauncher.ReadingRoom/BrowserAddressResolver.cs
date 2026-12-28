using System;

namespace AccessLauncher;

// Turns what Kenneth types into a web address: a full address opens
// as-is, a site name like youtube.com gets https:// added, and
// anything else becomes a Google search.
internal static class BrowserAddressResolver
{
    public static string? Resolve(string? input)
    {
        var text = input?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return null;
        }

        if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return text;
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

        return $"https://www.google.com/search?q={Uri.EscapeDataString(text)}";
    }

    public static bool IsSearch(string? input)
    {
        var text = input?.Trim() ?? string.Empty;
        return text.Length > 0 &&
               !text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
               !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
               (text.Contains(' ') || !text.Contains('.'));
    }
}
