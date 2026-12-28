using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AccessLauncher;

// Per-app update manifest (Kenneth, 2026-12-27: small apps
// update independently from the launcher). Every release
// carries small-apps-manifest.json naming each app's own
// version and the release tag holding its zip. Download
// small apps fetches the manifest from the latest release,
// compares each app's installed marker to that app's own
// version, and downloads only the apps that changed -- not
// all seven every time the launcher moves. If the manifest
// cannot be fetched, the built-in catalog versions are the
// fallback, and each zip is fetched from the release tagged
// with that app's own version.
public sealed record SmallAppManifestEntry(
    string Name,
    string Version,
    string ReleaseTag,
    string Asset)
{
    public string DownloadUrl =>
        $"https://github.com/{UpdateChecker.Repository}/releases/download/" +
        $"{ReleaseTag}/{Asset}";
}

public sealed class SmallAppManifest
{
    public const string AssetName = "small-apps-manifest.json";

    public static string LatestUrl =>
        $"https://github.com/{UpdateChecker.Repository}/releases/latest/" +
        $"download/{AssetName}";

    private readonly Dictionary<string, SmallAppManifestEntry> _entries;

    private SmallAppManifest(Dictionary<string, SmallAppManifestEntry> entries) =>
        _entries = entries;

    // What this build knows without the network: each app's
    // own catalog version, zip in the matching release.
    public static SmallAppManifest BuiltIn()
    {
        var entries = new Dictionary<string, SmallAppManifestEntry>(
            StringComparer.OrdinalIgnoreCase);
        foreach (var app in SmallAppCatalog.All)
        {
            entries[app.Name] = new SmallAppManifestEntry(
                app.Name, app.AppVersion, "v" + app.AppVersion,
                app.AssetName());
        }

        return new SmallAppManifest(entries);
    }

    public static SmallAppManifest? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("apps", out var apps) ||
                apps.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var entries = new Dictionary<string, SmallAppManifestEntry>(
                StringComparer.OrdinalIgnoreCase);
            foreach (var item in apps.EnumerateArray())
            {
                var name = Text(item, "name");
                var version = Text(item, "version");
                var tag = Text(item, "releaseTag");
                var asset = Text(item, "asset");
                if (name is null || version is null ||
                    tag is null || asset is null ||
                    SmallAppCatalog.Find(name) is null ||
                    !System.Version.TryParse(version, out _))
                {
                    continue;
                }

                entries[name] = new SmallAppManifestEntry(
                    name, version, tag, asset);
            }

            return entries.Count > 0 ? new SmallAppManifest(entries) : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? Text(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // The manifest's word for an app, or the built-in catalog
    // version when the manifest does not name it.
    public SmallAppManifestEntry For(SmallAppDefinition app) =>
        _entries.TryGetValue(app.Name, out var entry)
            ? entry
            : new SmallAppManifestEntry(
                app.Name, app.AppVersion, "v" + app.AppVersion,
                app.AssetName());

    // Only the apps whose own version moved (or that are not
    // set up yet) need downloading.
    public IReadOnlyList<SmallAppDefinition> ChangedApps(
        string localApplicationData)
    {
        var changed = new List<SmallAppDefinition>();
        foreach (var app in SmallAppCatalog.All)
        {
            if (!app.IsCurrentVersion(localApplicationData, For(app).Version))
            {
                changed.Add(app);
            }
        }

        return changed;
    }
}
