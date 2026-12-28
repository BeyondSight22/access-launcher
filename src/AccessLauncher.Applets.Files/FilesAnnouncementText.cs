namespace AccessLauncher;

internal static class FilesAnnouncementText
{
    public static string FolderOpened(string folderName, int itemCount, string? firstItem)
    {
        var items = itemCount == 1 ? "1 item" : $"{itemCount} items";
        return firstItem == null
            ? $"My Filing Cabinet. {folderName}. {items}. Folder is empty."
            : $"My Filing Cabinet. {folderName}. {items}. {firstItem} selected.";
    }

    public static string DrivesOpened(int driveCount, string? firstItem)
    {
        return firstItem == null
            ? "My Filing Cabinet. Drives. No drives found."
            : $"My Filing Cabinet. Drives. {driveCount} drive(s). {firstItem} selected.";
    }

    public static string OpeningFile(string fileName)
    {
        return $"Opening {fileName}.";
    }

    public static string OpenFailed(string fileName)
    {
        return $"Could not open {fileName}.";
    }

    public static string FolderUnavailable(string folderName)
    {
        return $"Could not open folder {folderName}.";
    }

    public static string AlreadyAtTop()
    {
        return "Already at the top. Press Escape to return to the main menu.";
    }

    public static string SearchPrompt()
    {
        return "Search. Type a name, then press Enter.";
    }

    public static string SearchResults(string query, int count, string? firstItem)
    {
        if (count == 0)
        {
            return $"Search results for {query}. Nothing found.";
        }

        var found = count == 1 ? "1 found" : $"{count} found";
        return $"Search results for {query}. {found}. {firstItem} selected.";
    }

    public static string SearchNeedsFolder()
    {
        return "Open a drive or folder first, then search.";
    }

    public static string SearchCleared(string folderName)
    {
        return $"Search cleared. Back in {folderName}.";
    }

    public static string Battery(int? percent, bool? isCharging, bool hasBattery)
    {
        if (!hasBattery)
        {
            return "No battery found. This device is running on plugged-in power.";
        }

        if (percent == null)
        {
            return "Battery status is not available.";
        }

        var charging = isCharging == true ? " Charging." : " Not charging.";
        return $"Battery {percent} percent.{charging}";
    }
}
