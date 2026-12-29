using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Threading;
using System.Threading.Tasks;

namespace AccessLauncher;

// Skeuomorphic audio icons (Kenneth, 2026-12-29): the sound
// plays like the icon would show visually, and it is a real
// recording of the thing itself -- a filing cabinet drawer,
// a turning page, a letterbox -- not a synthesized imitation.
// Kenneth's verdict on the synthesized v0.20.42 sounds: "I
// don't think that sounds too like what I wanted. They're
// supposed to sound like what they are." Every recording is
// Creative Commons 0 (CC0) from Freesound, trimmed and
// loudness-matched, embedded below as AudioIcons/*.wav.
// Makers and sources: docs/audio-icon-sources.md. Landing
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
                wav = AudioIconSounds.Load(kind);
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

// The real recordings, embedded in this assembly as
// AudioIcons/<Kind>.wav (see the Shell project file).
// CC0 sources are credited in docs/audio-icon-sources.md.
internal static class AudioIconSounds
{
    public static byte[] Load(AudioIconKind kind)
    {
        var assembly = typeof(AudioIconSounds).Assembly;
        var resource = $"AccessLauncher.Shell.AudioIcons.{kind}.wav";
        using var stream = assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException(
                $"Missing audio icon recording: {resource}");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
