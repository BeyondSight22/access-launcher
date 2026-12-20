using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using NAudio.Wave;

namespace AccessLauncher;

// Voice Recorder v1.
// R starts and stops recording. Space, Enter, or P plays or stops
// the selected recording. O opens Voice Recorder Settings
// (Control comma too). Delete deletes. F5 refreshes.
// Recordings are WAV files in Documents, BrailleMER files, Recordings.
internal sealed class VoiceRecorderModule
{
    private readonly ObservableCollection<string> _displayItems = new();
    private readonly List<string> _recordingPaths = new();
    private readonly string _recordingsFolder;

    private TextBlock? _statusText;
    private ListBox? _recordingsList;
    private Action<string>? _announce;

    private WaveInEvent? _waveIn;
    private WaveFileWriter? _writer;
    private string? _currentRecordingPath;
    private DateTime _recordingStartedAt;

    private WaveOutEvent? _waveOut;
    private AudioFileReader? _reader;
    private string? _pendingDeletePath;

    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public VoiceRecorderModule(
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
        : this(Path.Combine(
            LocalDocuments.Folder,
            "Recordings"), getSettings, updateSettings)
    {
    }

    internal VoiceRecorderModule(
        string recordingsFolder,
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _recordingsFolder = recordingsFolder;
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    public bool IsRecording => _waveIn != null;

    public void Enter(TextBlock statusText, ListBox recordingsList, Action<string> announce)
    {
        _statusText = statusText;
        _recordingsList = recordingsList;
        _announce = announce;
        _recordingsList.ItemsSource = _displayItems;

        Directory.CreateDirectory(_recordingsFolder);
        RefreshRecordings();
        SetStatus(IsRecording ? "Recording" : "Ready");
        _recordingsList.Focus();
        _announce(VoiceRecorderAnnouncementText.Opened(
            _recordingPaths.Count,
            _displayItems.FirstOrDefault()));
    }

    public void RestoreFocus()
    {
        _recordingsList?.Focus();
    }

    public bool CanLeave()
    {
        StopPlayback(announce: false);
        if (IsRecording)
        {
            StopRecording();
        }

        return true;
    }

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if ((key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control)) ||
            (key == Key.O && modifiers == ModifierKeys.None))
        {
            ShowRecorderSettings();
            return true;
        }

        if (key == Key.R && modifiers == ModifierKeys.None)
        {
            if (IsRecording)
            {
                StopRecording();
            }
            else
            {
                StartRecording();
            }

            return true;
        }

        if (key == Key.Space || key == Key.Enter || key == Key.P)
        {
            TogglePlayback();
            return true;
        }

        if (key == Key.Delete)
        {
            DeleteSelected();
            return true;
        }

        if (key == Key.F5)
        {
            RefreshRecordings();
            _announce?.Invoke(VoiceRecorderAnnouncementText.Opened(
                _recordingPaths.Count,
                _displayItems.FirstOrDefault()));
            return true;
        }

        if (key == Key.Escape && (IsRecording || _waveOut != null))
        {
            if (IsRecording)
            {
                StopRecording();
            }
            else
            {
                StopPlayback(announce: true);
            }

            return true;
        }

        return false;
    }

    private void StartRecording()
    {
        StopPlayback(announce: false);
        _pendingDeletePath = null;

        try
        {
            Directory.CreateDirectory(_recordingsFolder);
            _currentRecordingPath = Path.Combine(
                _recordingsFolder,
                $"Recording {DateTime.Now:yyyy-MM-dd HH-mm-ss}.wav");

            _waveIn = new WaveInEvent
            {
                WaveFormat = new WaveFormat(
                    _getSettings?.Invoke().RecorderQuality == "Voice" ? 16000 : 44100, 16, 1)
            };
            _writer = new WaveFileWriter(_currentRecordingPath, _waveIn.WaveFormat);
            _waveIn.DataAvailable += OnDataAvailable;
            _waveIn.RecordingStopped += OnRecordingStopped;
            _recordingStartedAt = DateTime.Now;
            _waveIn.StartRecording();

            SetStatus("Recording");
            _announce?.Invoke(VoiceRecorderAnnouncementText.RecordingStarted());
        }
        catch
        {
            CleanupRecording();
            SetStatus("Ready");
            _announce?.Invoke(VoiceRecorderAnnouncementText.RecordingFailed());
        }
    }

    private void StopRecording()
    {
        // Saving and announcing happen in OnRecordingStopped.
        _waveIn?.StopRecording();
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        _writer?.Write(e.Buffer, 0, e.BytesRecorded);
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        var path = _currentRecordingPath;
        var duration = DateTime.Now - _recordingStartedAt;
        CleanupRecording();
        SetStatus("Ready");
        RefreshRecordings(selectPath: path);

        if (path != null)
        {
            _announce?.Invoke(VoiceRecorderAnnouncementText.RecordingSaved(
                Path.GetFileName(path),
                duration));
            if (_getSettings?.Invoke().RecorderPlayAfter == true)
            {
                TogglePlayback();
            }
        }
    }

    private void CleanupRecording()
    {
        if (_waveIn != null)
        {
            _waveIn.DataAvailable -= OnDataAvailable;
            _waveIn.RecordingStopped -= OnRecordingStopped;
            _waveIn.Dispose();
            _waveIn = null;
        }

        _writer?.Dispose();
        _writer = null;
        _currentRecordingPath = null;
    }

    private void TogglePlayback()
    {
        if (_waveOut != null)
        {
            StopPlayback(announce: true);
            return;
        }

        var index = _recordingsList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _recordingPaths.Count)
        {
            return;
        }

        var path = _recordingPaths[index];
        try
        {
            _reader = new AudioFileReader(path);
            _waveOut = new WaveOutEvent();
            _waveOut.PlaybackStopped += OnPlaybackStopped;
            _waveOut.Init(_reader);
            _waveOut.Play();
            SetStatus($"Playing {Path.GetFileName(path)}");
            _announce?.Invoke(VoiceRecorderAnnouncementText.Playing(Path.GetFileName(path)));
        }
        catch
        {
            CleanupPlayback();
            SetStatus("Ready");
            _announce?.Invoke(VoiceRecorderAnnouncementText.RecordingFailed());
        }
    }

    private void StopPlayback(bool announce)
    {
        if (_waveOut == null)
        {
            return;
        }

        _waveOut.Stop();
        CleanupPlayback();
        SetStatus(IsRecording ? "Recording" : "Ready");
        if (announce)
        {
            _announce?.Invoke(VoiceRecorderAnnouncementText.PlaybackStopped());
        }
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        CleanupPlayback();
        SetStatus(IsRecording ? "Recording" : "Ready");
    }

    private void CleanupPlayback()
    {
        if (_waveOut != null)
        {
            _waveOut.PlaybackStopped -= OnPlaybackStopped;
            _waveOut.Dispose();
            _waveOut = null;
        }

        _reader?.Dispose();
        _reader = null;
    }

    private void DeleteSelected()
    {
        var index = _recordingsList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _recordingPaths.Count)
        {
            return;
        }

        var path = _recordingPaths[index];
        if ((_getSettings?.Invoke().RecorderConfirmDelete ?? true) &&
            !string.Equals(_pendingDeletePath, path, StringComparison.OrdinalIgnoreCase))
        {
            _pendingDeletePath = path;
            _announce?.Invoke(VoiceRecorderAnnouncementText.ConfirmDelete(Path.GetFileName(path)));
            return;
        }

        _pendingDeletePath = null;
        StopPlayback(announce: false);
        try
        {
            File.Delete(path);
            RefreshRecordings();
            _announce?.Invoke(VoiceRecorderAnnouncementText.Deleted(Path.GetFileName(path)));
        }
        catch
        {
            _announce?.Invoke(VoiceRecorderAnnouncementText.RecordingFailed());
        }
    }

    private void RefreshRecordings(string? selectPath = null)
    {
        _recordingPaths.Clear();
        _displayItems.Clear();

        if (Directory.Exists(_recordingsFolder))
        {
            var files = Directory.EnumerateFiles(_recordingsFolder, "*.wav")
                .OrderByDescending(path => File.GetLastWriteTime(path))
                .ToList();

            foreach (var path in files)
            {
                _recordingPaths.Add(path);
                _displayItems.Add(DisplayText(path));
            }
        }

        if (_recordingsList != null)
        {
            var selectIndex = selectPath == null
                ? 0
                : _recordingPaths.FindIndex(path =>
                    string.Equals(path, selectPath, StringComparison.OrdinalIgnoreCase));
            _recordingsList.SelectedIndex =
                _displayItems.Count == 0 ? -1 : Math.Max(0, selectIndex);
        }
    }

    private static string DisplayText(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        try
        {
            using var reader = new AudioFileReader(path);
            return $"{name}, {VoiceRecorderAnnouncementText.FormatDuration(reader.TotalTime)}";
        }
        catch
        {
            return name;
        }
    }

    private void SetStatus(string status)
    {
        if (_statusText != null)
        {
            _statusText.Text = status;
        }
    }

    private void ShowRecorderSettings()
    {
        if (_getSettings == null || _updateSettings == null || _announce == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "Voice Recorder Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Recording quality",
                    Choices = new[] { "Standard", "Voice" },
                    GetValue = () => _getSettings().RecorderQuality,
                    SetValue = value => _updateSettings(s => s.RecorderQuality = value)
                },
                new AppletSettingOption
                {
                    Label = "Play recording when it stops",
                    Choices = new[] { "Off", "On" },
                    GetValue = () => _getSettings().RecorderPlayAfter ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.RecorderPlayAfter = value == "On")
                },
                new AppletSettingOption
                {
                    Label = "Confirm before deleting",
                    Choices = new[] { "On", "Off" },
                    GetValue = () => _getSettings().RecorderConfirmDelete ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.RecorderConfirmDelete = value == "On")
                }
            },
            _announce);
        _recordingsList?.Focus();
    }
}
