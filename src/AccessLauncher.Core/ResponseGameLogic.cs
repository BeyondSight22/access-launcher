using System;
using System.Collections.Generic;

namespace AccessLauncher;

// Response (Kenneth, 2026-12-29): Kenneth's own reaction
// game, reworked from scratch to be copyright free -- its
// own name, its own commands, its own modes. The game
// calls a command and the player answers with the matching
// key before time runs out; each right answer scores and
// the time allowed shrinks as the score climbs. Basic
// mode calls Tap, Twist, and Tug; Advanced adds Twirl and
// Toggle and starts quicker. Sounds are generated in
// code, so nothing copyrighted rides along.
public sealed record ResponseCommand(
    string Name, string KeyName, double Frequency);

public static class ResponseGameLogic
{
    public const string BasicMode = "basic";
    public const string AdvancedMode = "advanced";

    // Keys chosen clear of each other: Space for Tap (the
    // big easy key), then the command's own letter where
    // it is free -- T Twist, U Tug, W Twirl (tWirl), and
    // G Toggle (toGgle).
    public static IReadOnlyList<ResponseCommand> BasicCommands { get; } =
        new[]
        {
            new ResponseCommand("Tap", "Space", 220.00),
            new ResponseCommand("Twist", "T", 329.63),
            new ResponseCommand("Tug", "U", 164.81)
        };

    public static IReadOnlyList<ResponseCommand> AdvancedCommands { get; } =
        new[]
        {
            new ResponseCommand("Tap", "Space", 220.00),
            new ResponseCommand("Twist", "T", 329.63),
            new ResponseCommand("Tug", "U", 164.81),
            new ResponseCommand("Twirl", "W", 440.00),
            new ResponseCommand("Toggle", "G", 261.63)
        };

    public static IReadOnlyList<ResponseCommand> CommandsFor(
        bool advanced) =>
        advanced ? AdvancedCommands : BasicCommands;

    public static ResponseCommand? CommandForKey(
        bool advanced, string keyName)
    {
        foreach (var command in CommandsFor(advanced))
        {
            if (string.Equals(command.KeyName, keyName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return command;
            }
        }

        return null;
    }

    // Time to answer, shrinking as the score climbs so a
    // long game gets tense. Advanced starts quicker and
    // bottoms out quicker than Basic.
    public static int AnswerMilliseconds(bool advanced, int score) =>
        advanced
            ? Math.Max(800, 2600 - (90 * score))
            : Math.Max(1000, 3200 - (100 * score));

    public static string HelpText(bool advanced) =>
        advanced
            ? "Answer each command before time runs out. " +
              "Space Tap. T Twist. U Tug. W Twirl. " +
              "G Toggle. Advanced mode is quicker. " +
              "F1 help. Escape closes."
            : "Answer each command before time runs out. " +
              "Space Tap. T Twist. U Tug. " +
              "F1 help. Escape closes.";
}
