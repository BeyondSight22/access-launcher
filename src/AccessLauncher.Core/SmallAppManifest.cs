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
    string Asset,
    // Exe and shortcut names ride in the manifest so a
    // standalone App installer built before an app existed
    // can still list and install it (Kenneth, 2026-12-28:
    // My Shopping List never showed in his App installer,
    // whose compiled-in catalog predated it).
    string? ExeName = null,
    string? ShortcutName = null,
    // Category rides along too (Kenneth, 2026-12-29), so an
    // older App installer can still sort a new game under
    // Games. Missing reads as Utilities.
    string? Category = null)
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
                app.AssetName(), app.ExeName, app.ShortcutName,
                app.Category);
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
                var exeName = Text(item, "exeName");
                if (name is null ||
                    SmallAppCatalog.IsRetired(name) ||
                    version is null ||
                    tag is null || asset is null ||
                    (SmallAppCatalog.Find(name) is null &&
                     exeName is null) ||
                    !System.Version.TryParse(version, out _))
                {
                    continue;
                }

                // A manifest from before a rename names the
                // old app; file it under the current name so
                // it does not list twice beside the renamed
                // app, and its shortcut is the new name.
                var canonical =
                    SmallAppCatalog.CanonicalName(name);
                entries[canonical] =
                    new SmallAppManifestEntry(
                        canonical, version, tag, asset, exeName,
                        string.Equals(canonical, name,
                            StringComparison.OrdinalIgnoreCase)
                            ? Text(item, "shortcutName")
                            : canonical,
                        Text(item, "category"));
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

    // Every app this manifest knows, as installable
    // definitions: built-in catalog order first, then any
    // app the manifest names that this build predates.
    // App installer lists these, not just its compiled-in
    // catalog, so a new small app shows up there without
    // waiting for App installer itself to be rebuilt.
    public IReadOnlyList<SmallAppDefinition> Definitions()
    {
        var definitions = new List<SmallAppDefinition>();
        var seen = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);
        foreach (var app in SmallAppCatalog.All)
        {
            var entry = For(app);
            definitions.Add(app with
            {
                AppVersion = entry.Version,
                ExeName = entry.ExeName ?? app.ExeName,
                ShortcutName =
                    entry.ShortcutName ?? app.ShortcutName,
                Category = SmallAppCategories.Normalize(
                    entry.Category ?? app.Category)
            });
            seen.Add(app.Name);
        }

        foreach (var entry in _entries.Values)
        {
            if (seen.Contains(entry.Name) ||
                entry.ExeName is null)
            {
                continue;
            }

            definitions.Add(new SmallAppDefinition(
                entry.Name, entry.ExeName,
                entry.ShortcutName ?? entry.Name,
                entry.Version,
                SmallAppCategories.Normalize(entry.Category)));
            seen.Add(entry.Name);
        }

        return definitions;
    }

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
