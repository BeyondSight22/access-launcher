using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Threading;
using System.Threading.Tasks;

namespace AccessLauncher;

// Skeuomorphic audio icons (Kenneth, 2026-12-29): the sound
// plays like the icon would show visually. Every sound is
// synthesized here in code from noise and tones, so there
// are no downloaded files and nothing to license. Landing
// on a new entry cancels the sound still waiting for the
// last one, so arrowing quickly stays quiet.
internal sealed class AudioIconPlayer
{
    private readonly object _gate = new();
    private CancellationTokenSource? _pending;
    private SoundPlayer? _player;
    private MemoryStream? _stream;
    private readonly Dictionary<AudioIconKind, byte[]> _cache = new();

    public void Schedule(HomeScreenEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var isExternalChoice = !entry.IsBuiltIn;
        var kind = AudioIconPolicy.Resolve(
            entry.Label, entry.ChoiceCategory, isExternalChoice);
        var delay = AudioIconPolicy.DelayMilliseconds(
            entry.Label, isExternalChoice);

        CancellationToken token;
        lock (_gate)
        {
            _pending?.Cancel();
            _pending = new CancellationTokenSource();
            token = _pending.Token;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delay, token).ConfigureAwait(false);
                Play(kind);
            }
            catch (OperationCanceledException)
            {
                // Moved on before the icon sounded. Quiet.
            }
            catch
            {
                // A sound must never break the launcher.
            }
        }, token);
    }

    public void Cancel()
    {
        lock (_gate)
        {
            _pending?.Cancel();
            _pending = null;
        }
    }

    private void Play(AudioIconKind kind)
    {
        lock (_gate)
        {
            if (!_cache.TryGetValue(kind, out var wav))
            {
                wav = AudioIconSynth.Render(kind);
                _cache[kind] = wav;
            }

            _player?.Stop();
            _player?.Dispose();
            _stream?.Dispose();
            _stream = new MemoryStream(wav);
            _player = new SoundPlayer(_stream);
            _player.Play();
        }
    }
}

// Short synthesized sounds, one per app shape. 22050 Hz,
// 16-bit mono WAV built in memory. Deterministic noise so
// every launch sounds the same.
internal static class AudioIconSynth
{
    private const int SampleRate = 22050;

    public static byte[] Render(AudioIconKind kind)
    {
        var mix = new Mixer(seconds: 1.4);
        switch (kind)
        {
            case AudioIconKind.FilingCabinet:
                // Drawer slides out on its rails, then the
                // metal stop clunks.
                mix.Noise(0.00, 0.45, 0.35, lowPass: 0.08, swell: true);
                mix.Noise(0.42, 0.08, 0.5, lowPass: 0.25);
                mix.Tone(0.42, 0.18, 140, 0.45, decay: 14);
                break;
            case AudioIconKind.ReadingRoom:
                // A page turns.
                mix.Noise(0.00, 0.55, 0.4, lowPass: 0.35, swell: true);
                mix.Noise(0.50, 0.12, 0.18, lowPass: 0.5);
                break;
            case AudioIconKind.Mailbox:
                // Metal flap lifts, letter slides in, flap
                // clanks shut.
                mix.Tone(0.00, 0.12, 620, 0.22, decay: 18);
                mix.Noise(0.08, 0.30, 0.28, lowPass: 0.4, swell: true);
                mix.Tone(0.42, 0.20, 420, 0.35, decay: 16);
                mix.Noise(0.42, 0.05, 0.4, lowPass: 0.3);
                break;
            case AudioIconKind.WritingDesk:
                // Pen scratches across paper.
                mix.Noise(0.00, 0.28, 0.30, lowPass: 0.75);
                mix.Noise(0.34, 0.28, 0.30, lowPass: 0.75);
                mix.Noise(0.68, 0.20, 0.22, lowPass: 0.7);
                break;
            case AudioIconKind.UsefulApps:
                // Toolbox latch, tools clink inside.
                mix.Noise(0.00, 0.05, 0.5, lowPass: 0.4);
                mix.Tone(0.06, 0.25, 1560, 0.18, decay: 12);
                mix.Tone(0.16, 0.25, 2090, 0.14, decay: 12);
                mix.Tone(0.28, 0.30, 1240, 0.16, decay: 10);
                break;
            case AudioIconKind.AdditionalApps:
                // A spare drawer opens.
                mix.Noise(0.00, 0.35, 0.3, lowPass: 0.12, swell: true);
                mix.Tone(0.34, 0.15, 180, 0.35, decay: 14);
                break;
            case AudioIconKind.AppInstaller:
                // Tape rips off a package, box flaps open.
                mix.Noise(0.00, 0.22, 0.42, lowPass: 0.8);
                mix.Noise(0.26, 0.35, 0.3, lowPass: 0.25, swell: true);
                break;
            case AudioIconKind.ControlRoom:
                // Switches flip, a low hum settles.
                mix.Noise(0.00, 0.04, 0.5, lowPass: 0.5);
                mix.Noise(0.14, 0.04, 0.5, lowPass: 0.5);
                mix.Tone(0.22, 0.55, 110, 0.22, decay: 2.5);
                mix.Tone(0.22, 0.55, 220, 0.10, decay: 2.5);
                break;
            case AudioIconKind.PowerAndExit:
                // Power switch click, tone steps down.
                mix.Noise(0.00, 0.05, 0.55, lowPass: 0.45);
                mix.Tone(0.08, 0.22, 520, 0.28, decay: 6);
                mix.Tone(0.30, 0.35, 330, 0.28, decay: 5);
                break;
            case AudioIconKind.Calendar:
                // Calendar pages flip, twice.
                mix.Noise(0.00, 0.28, 0.38, lowPass: 0.45, swell: true);
                mix.Noise(0.34, 0.28, 0.38, lowPass: 0.45, swell: true);
                break;
            case AudioIconKind.CalculationMachine:
                // Chunky keys, then the total beep.
                mix.Click(0.00); mix.Click(0.16); mix.Click(0.32);
                mix.Tone(0.52, 0.25, 1180, 0.25, decay: 8);
                break;
            case AudioIconKind.People:
                // Two friendly doorbell notes.
                mix.Tone(0.00, 0.35, 659, 0.3, decay: 6);
                mix.Tone(0.28, 0.45, 523, 0.3, decay: 5);
                break;
            case AudioIconKind.Memos:
                // Record button clicks, tape hiss, soft beep.
                mix.Click(0.00);
                mix.Noise(0.08, 0.45, 0.12, lowPass: 0.85);
                mix.Tone(0.55, 0.18, 880, 0.2, decay: 9);
                break;
            case AudioIconKind.Notetastic:
                // Pencil scribbles a quick note.
                mix.Noise(0.00, 0.18, 0.26, lowPass: 0.8);
                mix.Noise(0.22, 0.18, 0.26, lowPass: 0.8);
                mix.Noise(0.44, 0.14, 0.2, lowPass: 0.8);
                break;
            case AudioIconKind.TravelDesk:
                // Suitcase latches snap, wheels roll a step.
                mix.Click(0.00); mix.Click(0.18);
                mix.Noise(0.30, 0.45, 0.28, lowPass: 0.15, swell: true);
                break;
            case AudioIconKind.ShoppingList:
                // Paper list, pencil checks an item off.
                mix.Noise(0.00, 0.30, 0.3, lowPass: 0.4, swell: true);
                mix.Noise(0.38, 0.12, 0.3, lowPass: 0.8);
                break;
            case AudioIconKind.BillKeeper:
                // Register bell dings, receipt tears.
                mix.Tone(0.00, 0.55, 1760, 0.3, decay: 7);
                mix.Tone(0.00, 0.55, 2637, 0.12, decay: 9);
                mix.Noise(0.30, 0.25, 0.3, lowPass: 0.7);
                break;
            case AudioIconKind.PasswordsNotebook:
                // Dial clicks, shackle clunks open.
                mix.Click(0.00); mix.Click(0.14); mix.Click(0.28);
                mix.Tone(0.44, 0.22, 240, 0.45, decay: 13);
                mix.Noise(0.44, 0.06, 0.45, lowPass: 0.3);
                break;
            case AudioIconKind.Weather:
                // Wind swells, rain patters.
                mix.Noise(0.00, 0.95, 0.32, lowPass: 0.06, swell: true);
                for (var i = 0; i < 14; i++)
                {
                    mix.Noise(0.10 + (i * 0.06), 0.02, 0.14, lowPass: 0.9);
                }
                break;
            case AudioIconKind.Player:
                // Play button, a short musical note.
                mix.Click(0.00);
                mix.Tone(0.10, 0.55, 440, 0.3, decay: 4);
                mix.Tone(0.10, 0.55, 660, 0.14, decay: 4);
                break;
            case AudioIconKind.DateAndTime:
                // Clock ticks, then a chime.
                mix.Click(0.00); mix.Click(0.25); mix.Click(0.50);
                mix.Tone(0.75, 0.45, 1046, 0.26, decay: 6);
                break;
            case AudioIconKind.Computer:
                // Fan hum and the ready beep.
                mix.Noise(0.00, 0.70, 0.14, lowPass: 0.05, swell: true);
                mix.Tone(0.45, 0.25, 784, 0.24, decay: 8);
                break;
            case AudioIconKind.BrowserExternal:
                // Mouse click, window whooshes open.
                mix.Click(0.00);
                mix.Noise(0.10, 0.40, 0.26, lowPass: 0.3, swell: true);
                break;
            case AudioIconKind.MailExternal:
                // Envelope slides across the desk.
                mix.Noise(0.00, 0.45, 0.3, lowPass: 0.35, swell: true);
                break;
            case AudioIconKind.WordProcessorExternal:
                // Typewriter keys and carriage return.
                mix.Click(0.00); mix.Click(0.15); mix.Click(0.30);
                mix.Noise(0.48, 0.25, 0.3, lowPass: 0.2, swell: true);
                mix.Tone(0.72, 0.3, 1560, 0.2, decay: 10);
                break;
            case AudioIconKind.RecorderExternal:
                mix.Click(0.00);
                mix.Tone(0.12, 0.2, 880, 0.2, decay: 9);
                break;
            case AudioIconKind.PlayerExternal:
                mix.Click(0.00);
                mix.Tone(0.10, 0.5, 523, 0.28, decay: 4);
                break;
            case AudioIconKind.EditorExternal:
                // Keyboard keys.
                mix.Click(0.00); mix.Click(0.13);
                mix.Click(0.26); mix.Click(0.39);
                break;
            default:
                mix.Click(0.00);
                break;
        }

        return mix.ToWav();
    }

    private sealed class Mixer
    {
        private readonly double[] _samples;
        private uint _noiseState = 0x2545F491;

        public Mixer(double seconds)
        {
            _samples = new double[(int)(seconds * SampleRate)];
        }

        private double NextNoise()
        {
            // xorshift: same sound every launch.
            _noiseState ^= _noiseState << 13;
            _noiseState ^= _noiseState >> 17;
            _noiseState ^= _noiseState << 5;
            return ((_noiseState >> 8) / 8388608.0) - 1.0;
        }

        public void Tone(
            double start, double duration, double frequency,
            double volume, double decay)
        {
            var from = (int)(start * SampleRate);
            var count = (int)(duration * SampleRate);
            for (var i = 0; i < count && from + i < _samples.Length; i++)
            {
                var t = i / (double)SampleRate;
                _samples[from + i] += volume *
                    Math.Sin(2 * Math.PI * frequency * t) *
                    Math.Exp(-decay * t);
            }
        }

        public void Noise(
            double start, double duration, double volume,
            double lowPass, bool swell = false)
        {
            var from = (int)(start * SampleRate);
            var count = (int)(duration * SampleRate);
            var filtered = 0.0;
            for (var i = 0; i < count && from + i < _samples.Length; i++)
            {
                filtered += lowPass * (NextNoise() - filtered);
                var envelope = swell
                    ? Math.Sin(Math.PI * i / Math.Max(1, count))
                    : Math.Exp(-6.0 * i / Math.Max(1, count));
                _samples[from + i] += volume * filtered * envelope * 2.2;
            }
        }

        public void Click(double start)
        {
            Noise(start, 0.035, 0.55, lowPass: 0.55);
            Tone(start, 0.05, 1900, 0.16, decay: 45);
        }

        public byte[] ToWav()
        {
            var peak = 0.0;
            foreach (var sample in _samples)
            {
                peak = Math.Max(peak, Math.Abs(sample));
            }

            var gain = peak > 0.85 ? 0.85 / peak : 1.0;
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            var dataBytes = _samples.Length * 2;
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + dataBytes);
            writer.Write("WAVE".ToCharArray());
            writer.Write("fmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);              // PCM
            writer.Write((short)1);              // mono
            writer.Write(SampleRate);
            writer.Write(SampleRate * 2);        // byte rate
            writer.Write((short)2);              // block align
            writer.Write((short)16);             // bits
            writer.Write("data".ToCharArray());
            writer.Write(dataBytes);
            foreach (var sample in _samples)
            {
                var value = Math.Clamp(sample * gain, -1.0, 1.0);
                writer.Write((short)(value * short.MaxValue));
            }

            writer.Flush();
            return stream.ToArray();
        }
    }
}
