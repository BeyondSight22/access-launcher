namespace AccessLauncher.Tests;

// App installer is its own small app (Kenneth, 2026-12-28),
// thirteenth in catalog/manifest. Self-update happens from
// launcher Home before it opens, never while running.
public sealed class AppInstallerTests
{
    [Fact]
    public void Catalog_AppInstallerIsThirteenthSmallApp()
    {
        var app = SmallAppCatalog.All[12];
        Assert.Equal("App installer", app.Name);
        Assert.Equal("AppInstaller.exe", app.ExeName);
        Assert.Equal("0.20.44", app.AppVersion);
        Assert.Equal("App-installer-v0.20.44-win-x64.zip",
            app.AssetName());
        Assert.True(SmallAppCatalog.IsAppInstaller(app));
    }

    [Fact]
    public void Manifest_IncludesAppInstallerItself()
    {
        var entry = SmallAppManifest.BuiltIn().For(
            SmallAppCatalog.Find("App installer")!);
        Assert.Equal("0.20.44", entry.Version);
        Assert.Contains("releases/download/v0.20.44/",
            entry.DownloadUrl);
    }
}
