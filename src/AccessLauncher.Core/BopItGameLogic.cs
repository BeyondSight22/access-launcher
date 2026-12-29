using System;
using System.Collections.Generic;

namespace AccessLauncher;

// Bop It Audio Game logic (Kenneth, 2026-12-29): his Bop It
// NVDA add-on 0.4.0 as its own small Windows app. Same
// game he tested: Space bop, T twist, P pull; Extreme
// adds S spin and F flick and runs faster. Sounds are the
// generated ones from the add-on, not samples from an
// actual game, so nothing copyrighted rides along.
public sealed record BopItCommand(string Name, string Key, string Sound);

public static class BopItGameLogic
{
    public static IReadOnlyList<BopItCommand> Classic { get; } = new[]
    {
        new BopItCommand("Bop it", "Space", "bop"),
        new BopItCommand("Twist it", "T", "twist"),
        new BopItCommand("Pull it", "P", "pull")
    };

    public static IReadOnlyList<BopItCommand> Extreme { get; } = new[]
    {
        new BopItCommand("Bop it", "Space", "bop"),
        new BopItCommand("Twist it", "T", "twist"),
        new BopItCommand("Pull it", "P", "pull"),
        new BopItCommand("Spin it", "S", "spin"),
        new BopItCommand("Flick it", "F", "flick")
    };

    public static IReadOnlyList<BopItCommand> Commands(bool extreme) =>
        extreme ? Extreme : Classic;

    // Same speed-up Kenneth tested in the add-on: the
    // window to answer shrinks as the score climbs.
    public static int TimeLimitMilliseconds(int score, bool extreme) =>
        extreme
            ? Math.Max(700, 2400 - score * 80)
            : Math.Max(900, 3000 - score * 90);

    public static string HelpText(bool extreme) => extreme
        ? "Space bop, T twist, P pull, S spin, F flick."
        : "Space bop, T twist, P pull.";
}
