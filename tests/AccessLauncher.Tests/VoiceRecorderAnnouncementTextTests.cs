using System;

namespace AccessLauncher.Tests;

public sealed class VoiceRecorderAnnouncementTextTests
{
    [Fact]
    public void Opened_NoRecordings_PromptsToRecord()
    {
        Assert.Equal(
            "Access Voice Recorder. No recordings yet. Press R to start recording.",
            VoiceRecorderAnnouncementText.Opened(0, null));
    }

    [Fact]
    public void RecordingSaved_AnnouncesNameAndDuration()
    {
        Assert.Equal(
            "Recording stopped and saved. Recording 2026-12-16 09-40-00.wav, 1 minute(s) 5 second(s).",
            VoiceRecorderAnnouncementText.RecordingSaved(
                "Recording 2026-12-16 09-40-00.wav",
                TimeSpan.FromSeconds(65)));
    }

    [Fact]
    public void FormatDuration_SecondsOnly()
    {
        Assert.Equal("9 second(s)", VoiceRecorderAnnouncementText.FormatDuration(TimeSpan.FromSeconds(9)));
    }
}
