using System;
using System.Text.RegularExpressions;

namespace AccessLauncher;

// System Utilities (Dominic Wysokinski's idea, 2026-12-29):
// a section for looking after Windows itself. Its first
// item is a system scan with Windows' built-in SFC tool
// (sfc /scannow), run silently in the background, with the
// result announced when it finishes.
//
// Plain limits: SFC needs administrator permission, so
// Windows shows its permission prompt (UAC) before the scan
// starts; saying No there means no scan. A scan can take a
// long while -- often many minutes. SFC's own words are
// translated here into plain results; the full SFC output
// is saved so nothing is hidden by the translation.
public static class SystemScanResult
{
    // The plain-words result for one finished scan, from
    // SFC's output text. The known SFC verdicts, in the
    // order that keeps a repair from hiding behind the
    // healthy wording:
    public static string Interpret(string? sfcOutput, int exitCode)
    {
        var output = sfcOutput ?? string.Empty;

        if (Contains(output, "successfully repaired"))
        {
            return "System scan finished. Windows found damaged " +
                "system files and repaired them. Restarting the " +
                "computer is a good idea.";
        }

        if (Contains(output, "unable to fix some"))
        {
            return "System scan finished. Windows found damaged " +
                "system files but could not repair all of them. " +
                "The full scan report is saved in Documents, " +
                "BrailleMER files, System Utilities.";
        }

        if (Contains(output, "did not find any integrity violations"))
        {
            return "System scan finished. Windows did not find " +
                "any damaged system files. Your system files " +
                "are healthy.";
        }

        if (Contains(output, "could not perform the requested operation"))
        {
            return "System scan could not run. Windows said it " +
                "could not perform the requested operation. " +
                "Restarting the computer and trying again often " +
                "clears this.";
        }

        if (Contains(output, "another servicing or repair operation"))
        {
            return "System scan did not run. Windows is already " +
                "busy with another repair operation. Wait for " +
                "that to finish, then try again.";
        }

        if (Contains(output, "must be an administrator") ||
            Contains(output, "administrator running a console session"))
        {
            return "System scan did not run. Windows needs " +
                "administrator permission for this scan. Try " +
                "again and say Yes to the Windows permission prompt.";
        }

        // Unknown wording: say so plainly, with the exit
        // code, and point at the saved full output instead
        // of guessing a verdict.
        return "System scan finished, but its result was not " +
            $"one of the usual ones (exit code {exitCode}). " +
            "The full scan report is saved in Documents, " +
            "BrailleMER files, System Utilities.";
    }

    // Dominic's follow-up (2026-12-29): a progress window
    // after the permission prompt. SFC writes lines like
    // "Verification 42% complete." to its output file as it
    // goes; the last percentage in the file is how far it
    // has got. No percentage yet means unknown, not zero.
    public static int? ParseProgressPercent(string? sfcOutput)
    {
        if (string.IsNullOrEmpty(sfcOutput)) return null;
        var matches = Regex.Matches(sfcOutput, @"(\d{1,3})\s*%");
        if (matches.Count == 0) return null;
        var percent = int.Parse(matches[^1].Groups[1].Value);
        return Math.Clamp(percent, 0, 100);
    }

    // Whether the finished scan should land in an error
    // dialog rather than a plain report dialog: healthy
    // and repaired are success; everything else (could not
    // repair, could not run, busy, no permission, unknown
    // wording) is an error worth a dialog of its own.
    public static bool IsFailure(string? sfcOutput, int exitCode)
    {
        var output = sfcOutput ?? string.Empty;
        return !Contains(output, "successfully repaired") &&
               !Contains(output, "did not find any integrity violations");
    }

    private static bool Contains(string text, string phrase) =>
        text.Contains(phrase, StringComparison.OrdinalIgnoreCase);
}
