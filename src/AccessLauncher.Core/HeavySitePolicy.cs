using System;
using System.Collections.Generic;

namespace AccessLauncher;

// Kenneth, 2026-12-28: The Reading Room is for reading
// pages. Heavy video and social sites (YouTube and the
// like) open in the person's real browser instead, so
// people use an actual browser for those.
public static class HeavySitePolicy
{
    private static readonly IReadOnlyDictionary<string, string> HeavyDomains =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["youtube.com"] = "YouTube",
            ["youtu.be"] = "YouTube",
            ["facebook.com"] = "Facebook",
            ["fb.watch"] = "Facebook",
            ["instagram.com"] = "Instagram",
            ["tiktok.com"] = "TikTok",
            ["x.com"] = "X",
            ["twitter.com"] = "X",
            ["threads.net"] = "Threads",
            ["snapchat.com"] = "Snapchat",
            ["netflix.com"] = "Netflix",
            ["hulu.com"] = "Hulu",
            ["disneyplus.com"] = "Disney Plus",
            ["max.com"] = "Max",
            ["primevideo.com"] = "Prime Video",
            ["twitch.tv"] = "Twitch",
            ["vimeo.com"] = "Vimeo",
            ["dailymotion.com"] = "Dailymotion",
            ["discord.com"] = "Discord",
            ["spotify.com"] = "Spotify",
        };

    public static bool IsHeavySite(string? url) =>
        FriendlyName(url) is not null;

    public static string? FriendlyName(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            return null;
        }

        var host = uri.Host;
        foreach (var (domain, name) in HeavyDomains)
        {
            if (host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        return null;
    }
}
