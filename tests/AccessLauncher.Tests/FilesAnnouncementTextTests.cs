namespace AccessLauncher.Tests;

public sealed class FilesAnnouncementTextTests
{
    [Fact]
    public void FolderOpened_AnnouncesCountAndFirstItem()
    {
        Assert.Equal(
            "My Filing Cabinet. Documents. 3 items. Folder: Work selected.",
            FilesAnnouncementText.FolderOpened("Documents", 3, "Folder: Work"));
    }

    [Fact]
    public void FolderOpened_EmptyFolder_SaysSo()
    {
        Assert.Equal(
            "My Filing Cabinet. Empty. 0 items. Folder is empty.",
            FilesAnnouncementText.FolderOpened("Empty", 0, null));
    }

    [Fact]
    public void SearchResults_AnnouncesCountAndFirstItem()
    {
        Assert.Equal(
            "Search results for report. 2 found. File: report.txt, 1 kilobytes, in Documents selected.",
            FilesAnnouncementText.SearchResults("report", 2, "File: report.txt, 1 kilobytes, in Documents"));
    }

    [Fact]
    public void SearchResults_NoneFound_SaysSo()
    {
        Assert.Equal(
            "Search results for zzz. Nothing found.",
            FilesAnnouncementText.SearchResults("zzz", 0, null));
    }

    [Fact]
    public void Battery_WithPercentAndCharging_AnnouncesBoth()
    {
        Assert.Equal(
            "Battery 82 percent. Charging.",
            FilesAnnouncementText.Battery(82, isCharging: true, hasBattery: true));
    }

    [Fact]
    public void Battery_NoBattery_SaysPluggedIn()
    {
        Assert.Equal(
            "No battery found. This device is running on plugged-in power.",
            FilesAnnouncementText.Battery(null, isCharging: true, hasBattery: false));
    }
}
