namespace AccessNote;

internal static class ChatAnnouncementText
{
    public static string Opened(int siteCount, string? firstSite)
    {
        return firstSite == null
            ? "Access Chat. Press Control L to paste a chat link."
            : $"Access Chat. {siteCount} chat services. {firstSite} selected. Control L to paste a chat link.";
    }

    public static string AddressPrompt()
    {
        return "Chat link. Paste or type a chat or invite link, then press Enter.";
    }

    public static string OpeningSite(string siteName)
    {
        return $"Opening {siteName} in your web chat.";
    }

    public static string Searching(string query)
    {
        return $"Opening chat link {query}.";
    }

    public static string OpenFailed(string siteName)
    {
        return $"Could not open {siteName}.";
    }
}
