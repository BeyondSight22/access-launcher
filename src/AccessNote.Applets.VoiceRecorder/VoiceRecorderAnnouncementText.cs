using System;

namespace AccessNote;

internal static class VoiceRecorderAnnouncementText
{
    public static string Opened(int count, string? firstItem)
    {
        if (count == 0)
        {
            return "Access Voice Recorder. No recordings yet. Press R to start recording.";
        }

        var recordings = count == 1 ? "1 recording" : $"{count} recordings";
        return $"Access Voice Recorder. {recordings}. {firstItem} selected. Press R to record, Space to play.";
    }

    public static string RecordingStarted()
    {
        return "Recording. Press R again to stop.";
    }

    public static string RecordingSaved(string fileName, TimeSpan duration)
    {
        return $"Recording stopped and saved. {fileName}, {FormatDuration(duration)}.";
    }

    public static string RecordingFailed()
    {
        return "Could not start recording. Check that a microphone is connected.";
    }

    public static string Playing(string fileName)
    {
        return $"Playing {fileName}. Press Space to stop.";
    }

    public static string PlaybackStopped()
    {
        return "Playback stopped.";
    }

    public static string ConfirmDelete(string fileName)
    {
        return $"Press Delete again to delete {fileName}.";
    }

    public static string Deleted(string fileName)
    {
        return $"Deleted {fileName}.";
    }

    public static string FormatDuration(TimeSpan duration)
    {
        if (duration.TotalHours >= 1)
        {
            return $"{(int)duration.TotalHours} hour(s) {duration.Minutes} minute(s) {duration.Seconds} second(s)";
        }

        if (duration.TotalMinutes >= 1)
        {
            return $"{duration.Minutes} minute(s) {duration.Seconds} second(s)";
        }

        return $"{Math.Max(1, duration.Seconds)} second(s)";
    }
}
