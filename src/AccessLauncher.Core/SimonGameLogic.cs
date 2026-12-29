using System;
using System.Collections.Generic;

namespace AccessLauncher;

// Simon Game logic (Kenneth, 2026-12-29): an audio Simon
// game as its own small Windows app, in the Games category,
// after Bop It Game. Four pads, each with its own generated
// tone -- no samples from an actual game, so nothing
// copyrighted rides along. Listen to the sequence, then
// play it back on keys 1 to 4. The sequence grows by one
// every round.
public sealed record SimonPad(
    int Number, string Name, string Key, double Frequency);

public static class SimonGameLogic
{
    // Four clearly separated pitches, high to low, so the
    // pads can be told apart by ear alone.
    public static IReadOnlyList<SimonPad> Pads { get; } = new[]
    {
        new SimonPad(1, "Green", "1", 392.00),
        new SimonPad(2, "Red", "2", 329.63),
        new SimonPad(3, "Yellow", "3", 261.63),
        new SimonPad(4, "Blue", "4", 196.00)
    };

    public static SimonPad Pad(int number) =>
        Pads[Math.Clamp(number, 1, Pads.Count) - 1];

    // Playback pace: each tone, then a short gap before the
    // next. Fast is for when Normal feels slow.
    public static int ToneMilliseconds(bool fast) =>
        fast ? 300 : 480;

    public static int GapMilliseconds(bool fast) =>
        fast ? 90 : 160;

    public static string HelpText() =>
        "Listen to the tones, then play them back. " +
        "1 Green, highest. 2 Red. 3 Yellow. 4 Blue, lowest. " +
        "R hears the sequence again. F1 help. Escape closes.";
}
