namespace AccessNote;

internal static class MailAnnouncementText
{
    public static string Opened(int siteCount, string? firstSite)
    {
        return firstSite == null
            ? "Access Mail. Press Control L to type an email address."
            : $"Access Mail. {siteCount} choices. {firstSite} selected. Control L to type an email address.";
    }

    public static string AddressPrompt()
    {
        return "Email address. Type an address to write to that person, or words to search Gmail, then press Enter.";
    }

    public static string OpeningSite(string siteName)
    {
        return $"Opening {siteName}.";
    }

    public static string Composing(string address)
    {
        return $"Starting a new email to {address}.";
    }

    public static string Searching(string query)
    {
        return $"Searching Gmail for {query}.";
    }

    public static string OpenFailed(string siteName)
    {
        return $"Could not open {siteName}.";
    }
}
