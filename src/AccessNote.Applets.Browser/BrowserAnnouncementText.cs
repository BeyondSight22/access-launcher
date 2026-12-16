namespace AccessNote;

internal static class BrowserAnnouncementText
{
    public static string Opened(int siteCount, string? firstSite)
    {
        return firstSite == null
            ? "Access Browser. Type an address or search words, then press Enter."
            : $"Access Browser. {siteCount} quick sites. {firstSite} selected. Control L to type an address or search.";
    }

    public static string AddressPrompt()
    {
        return "Address. Type a website or search words, then press Enter.";
    }

    public static string OpeningSite(string siteName)
    {
        return $"Opening {siteName} in your web browser.";
    }

    public static string Searching(string query)
    {
        return $"Searching the web for {query}.";
    }

    public static string OpenFailed(string siteName)
    {
        return $"Could not open {siteName}.";
    }
}
