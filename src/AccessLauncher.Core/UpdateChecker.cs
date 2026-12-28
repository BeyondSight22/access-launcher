using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AccessLauncher;

// Checks GitHub Releases for a newer Network Launcher build.
// A release counts as an update when its tag (for example v0.3.0)
// is a higher version than the running app and it carries a .zip
// asset with the new build.
public sealed record UpdateInfo(Version Version, string DownloadUrl, string ReleaseName);

public static class UpdateChecker
{
    public const string Repository = "BeyondSight22/network-launcher";

    // Normalized to three parts: the assembly version carries a
    // fourth ".0" (0.20.19.0) while release tags are three parts
    // (v0.20.19). Comparing them raw makes equal versions look
    // different, so every comparison goes through Normalize.
    public static Version CurrentVersion => Normalize(
        System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version
        ?? new Version(0, 0, 0));

    public static Version Normalize(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0));

    public static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim().TrimStart('v', 'V');
        var dash = trimmed.IndexOf('-');
        if (dash >= 0)
        {
            trimmed = trimmed[..dash];
        }

        return Version.TryParse(trimmed, out version!);
    }

    public static bool IsNewer(Version candidate, Version current) =>
        Normalize(candidate) > Normalize(current);

    // Automatic prompts must never loop: a version the user
    // declined, or one whose install was already attempted and
    // did not take (the old build relaunched), is not prompted
    // again automatically. A manual check from Settings always
    // prompts, so the user can retry on purpose.
    public static bool ShouldPrompt(
        Version candidate,
        Version current,
        Version? declinedVersion,
        Version? attemptedVersion,
        bool manual)
    {
        if (!IsNewer(candidate, current))
        {
            return false;
        }

        if (manual)
        {
            return true;
        }

        var normalized = Normalize(candidate);
        if (declinedVersion is not null && Normalize(declinedVersion) >= normalized)
        {
            return false;
        }

        if (attemptedVersion is not null && Normalize(attemptedVersion) >= normalized)
        {
            return false;
        }

        return true;
    }

    // Returns null when no newer release is published.
    // Throws HttpRequestException when the check cannot be made.
    public static async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("AccessLauncher-UpdateCheck");
        client.Timeout = TimeSpan.FromSeconds(20);

        var url = $"https://api.github.com/repos/{Repository}/releases/latest";
        using var response = await client.GetAsync(url, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var tag = root.TryGetProperty("tag_name", out var tagElement)
            ? tagElement.GetString()
            : null;
        if (!TryParseVersion(tag, out var releaseVersion) ||
            !IsNewer(releaseVersion, CurrentVersion))
        {
            return null;
        }

        string? downloadUrl = null;
        if (root.TryGetProperty("assets", out var assets))
        {
            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.TryGetProperty("name", out var nameElement)
                    ? nameElement.GetString()
                    : null;
                if (name is not null &&
                    name.StartsWith("Access-Launcher-", StringComparison.OrdinalIgnoreCase) &&
                    name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                    !name.Contains("Setup", StringComparison.OrdinalIgnoreCase) &&
                    asset.TryGetProperty("browser_download_url", out var urlElement))
                {
                    downloadUrl = urlElement.GetString();
                    break;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(downloadUrl))
        {
            return null;
        }

        var releaseName = root.TryGetProperty("name", out var nameProp)
            ? nameProp.GetString()
            : null;
        return new UpdateInfo(releaseVersion, downloadUrl, releaseName ?? $"Network Launcher {releaseVersion}");
    }
}
