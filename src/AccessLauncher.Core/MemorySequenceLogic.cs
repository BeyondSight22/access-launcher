using System;
using System.Collections.Generic;

namespace AccessLauncher;

// Memory Sequence logic (Kenneth, 2026-12-29; renamed
// from Audio Simon): its own small Windows app, in the
// Games category.
// Four pads, each with its own generated
// tone -- no samples from an actual game, so nothing
// copyrighted rides along. Listen to the sequence, then
// play it back on keys 1 to 4. The sequence grows by one
// every round, and the playback speeds
// up after several sequences (Kenneth, 2026-12-29).
public sealed record MemorySequencePad(
    int Number, string Name, string Key, double Frequency);

public static class MemorySequenceLogic
{
    // Four clearly separated pitches, high to low, so the
    // pads can be told apart by ear alone.
    public static IReadOnlyList<MemorySequencePad> Pads { get; } = new[]
    {
        new MemorySequencePad(1, "Green", "1", 392.00),
        new MemorySequencePad(2, "Red", "2", 329.63),
        new MemorySequencePad(3, "Yellow", "3", 261.63),
        new MemorySequencePad(4, "Blue", "4", 196.00)
    };

    public static MemorySequencePad Pad(int number) =>
        Pads[Math.Clamp(number, 1, Pads.Count) - 1];

    // Playback pace: each tone, then a short gap before the
    // next. The Speed setting (Normal or Fast) sets the
    // starting pace; playback then
    // speeds up in stages after several sequences -- at
    // sequence lengths 5, 9, 13, and 17 -- so a long game
    // gets quicker as it goes, whichever starting pace was
    // chosen. Stage 0 is the starting pace.
    public static int SpeedStage(int sequenceLength) =>
        sequenceLength >= 17 ? 4 :
        sequenceLength >= 13 ? 3 :
        sequenceLength >= 9 ? 2 :
        sequenceLength >= 5 ? 1 : 0;

    // True on the first round of a new, quicker stage, so
    // the game can say so out loud.
    public static bool IsSpeedUpRound(int sequenceLength) =>
        sequenceLength is 5 or 9 or 13 or 17;

    public static int ToneMilliseconds(bool fast) =>
        ToneMilliseconds(fast, 1);

    public static int ToneMilliseconds(
        bool fast, int sequenceLength) =>
        (fast, SpeedStage(sequenceLength)) switch
        {
            (false, 0) => 480,
            (false, 1) => 420,
            (false, 2) => 360,
            (false, 3) => 300,
            (false, _) => 260,
            (true, 0) => 300,
            (true, 1) => 260,
            (true, 2) => 225,
            (true, 3) => 190,
            (true, _) => 165
        };

    public static int GapMilliseconds(bool fast) =>
        GapMilliseconds(fast, 1);

    public static int GapMilliseconds(
        bool fast, int sequenceLength) =>
        (fast, SpeedStage(sequenceLength)) switch
        {
            (false, 0) => 160,
            (false, 1) => 140,
            (false, 2) => 120,
            (false, 3) => 100,
            (false, _) => 85,
            (true, 0) => 90,
            (true, 1) => 80,
            (true, 2) => 70,
            (true, 3) => 60,
            (true, _) => 50
        };

    // How long the spoken pad name gets before its tone.
    // This eases down with the stages too, so the speedup
    // is heard even with Speak pad names on, but never so
    // far that the name is cut off.
    public static int NameMilliseconds(int sequenceLength) =>
        SpeedStage(sequenceLength) switch
        {
            0 => 650,
            1 => 600,
            2 => 550,
            3 => 500,
            _ => 470
        };

    public static string HelpText() =>
        "Listen to the tones, then play them back. " +
        "1 Green, highest. 2 Red. 3 Yellow. 4 Blue, lowest. " +
        "R hears the sequence again. It speeds up after " +
        "several sequences, at rounds " +
        "5, 9, 13, and 17. F1 help. Escape closes.";
}
