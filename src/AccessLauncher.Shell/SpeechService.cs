using System;
using System.Collections.Generic;

namespace AccessLauncher;

// Built-in Windows speech (SAPI) for voice guidance: speaks what
// Access Launcher announces, for use without a screen reader.
public static class SpeechService
{
    private static dynamic? _voice;
    private static string _lastMessage = string.Empty;
    private static DateTime _lastSpokenAt = DateTime.MinValue;

    private static dynamic? Voice
    {
        get
        {
            if (_voice is not null)
            {
                return _voice;
            }

            try
            {
                var type = Type.GetTypeFromProgID("SAPI.SpVoice");
                _voice = type is null ? null : Activator.CreateInstance(type);
            }
            catch
            {
                _voice = null;
            }

            return _voice;
        }
    }

    public static IReadOnlyList<string> GetVoiceNames()
    {
        var names = new List<string>();
        try
        {
            if (Voice is { } voice)
            {
                foreach (dynamic token in voice.GetVoices())
                {
                    names.Add((string)token.GetDescription());
                }
            }
        }
        catch
        {
            // No voices available.
        }

        return names;
    }

    public static void Speak(string message, string voiceName, int rate, int volume)
    {
        // The same item can arrive twice (announcement plus list
        // selection); speak it once.
        if (string.Equals(message, _lastMessage, StringComparison.Ordinal) &&
            DateTime.UtcNow - _lastSpokenAt < TimeSpan.FromMilliseconds(900))
        {
            return;
        }

        _lastMessage = message;
        _lastSpokenAt = DateTime.UtcNow;
        try
        {
            if (Voice is not { } voice)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(voiceName))
            {
                foreach (dynamic token in voice.GetVoices())
                {
                    if (string.Equals(
                            (string)token.GetDescription(),
                            voiceName,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        voice.Voice = token;
                        break;
                    }
                }
            }

            voice.Rate = Math.Clamp(rate, -10, 10);
            voice.Volume = Math.Clamp(volume, 0, 100);
            // 1 = asynchronous, 2 = purge queued speech first, so
            // the newest announcement interrupts the old one.
            voice.Speak(message, 1 | 2);
        }
        catch
        {
            // Speech must never break the app.
        }
    }

    public static void Stop()
    {
        try
        {
            Voice?.Speak(string.Empty, 1 | 2);
        }
        catch
        {
            // Ignore.
        }
    }
}
