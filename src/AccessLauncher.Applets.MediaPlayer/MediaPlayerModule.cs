using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using NAudio.Wave;

namespace AccessLauncher;

// Media Player, rewritten for Kenneth: plays audio from the
// Music folder and Recordings, plus files opened
// with P. O opens Media Player Settings. Everything is announced.
internal sealed class MediaPlayerModule
{
    private static readonly string[] AudioExtensions =
        [".mp3", ".wav", ".wma", ".m4a", ".aac", ".flac", ".ogg"];

    private TextBlock? _titleText;
    private TextBlock? _artistText;
    private TextBlock? _progressText;
    private TextBlock? _volumeText;
    private TextBlock? _stateText;
    private ListBox? _playlist;
    private Action<string> _announce = _ => { };

    private readonly List<string> _tracks = new();
    private WaveOutEvent? _output;
    private AudioFileReader? _reader;
    private int _currentIndex = -1;
    private float _volume = 1.0f;
    private bool _muted;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public MediaPlayerModule(
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _getSettings = getSettings;
        _updateSettings = updateSettings;
        _timer.Tick += (_, _) => UpdateProgress();
    }

    public void Enter(
        TextBlock titleText,
        TextBlock artistText,
        TextBlock progressText,
        TextBlock volumeText,
        TextBlock stateText,
        ListBox playlist,
        Action<string> announce)
    {
        _titleText = titleText;
        _artistText = artistText;
        _progressText = progressText;
        _volumeText = volumeText;
        _stateText = stateText;
        _playlist = playlist;
        _announce = announce;
        if (_getSettings != null)
        {
            _volume = Math.Clamp(_getSettings().MediaStartingVolume, 0, 100) / 100f;
            ApplyVolume();
        }
        RefreshPlaylist();
        UpdateVolumeText();
        _playlist.Focus();
        if (_playlist.Items.Count > 0)
        {
            _playlist.SelectedIndex = Math.Max(0, _currentIndex);
        }
    }

    public void RestoreFocus() => _playlist?.Focus();

    public bool CanLeave() => true;

    public void Stop()
    {
        _timer.Stop();
        _output?.Stop();
        _output?.Dispose();
        _reader?.Dispose();
        _output = null;
        _reader = null;
        SetState("Stopped");
    }

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if (key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control))
        {
            ShowMediaPlayerSettings();
            return true;
        }

        switch (key)
        {
            case Key.Space:
            case Key.Enter:
                TogglePlay();
                return true;
            case Key.S:
                Stop();
                _announce("Stopped.");
                return true;
            case Key.N:
                PlayIndex(_currentIndex + 1);
                return true;
            case Key.L:
                PlayIndex(_currentIndex - 1);
                return true;
            case Key.P:
                OpenFile();
                return true;
            case Key.Left:
                Seek(-10);
                return true;
            case Key.Right:
                Seek(10);
                return true;
            case Key.OemPlus:
            case Key.Add:
                ChangeVolume(0.1f);
                return true;
            case Key.OemMinus:
            case Key.Subtract:
                ChangeVolume(-0.1f);
                return true;
            case Key.M:
                _muted = !_muted;
                ApplyVolume();
                _announce(_muted ? "Muted." : $"Volume {(int)(_volume * 100)} percent.");
                return true;
            case Key.T:
                AnnouncePosition();
                return true;
            case Key.O:
                ShowMediaPlayerSettings();
                return true;
            case Key.F5:
                RefreshPlaylist();
                _announce($"Playlist refreshed. {_tracks.Count} tracks.");
                return true;
            default:
                return false;
        }
    }

    private void RefreshPlaylist()
    {
        _tracks.Clear();
        var music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
        var recordings = Path.Combine(
            LocalDocuments.Folder,
            "Recordings");
        foreach (var folder in new[] { music, recordings })
        {
            if (!Directory.Exists(folder))
            {
                continue;
            }

            try
            {
                _tracks.AddRange(Directory
                    .EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
                    .Where(file => AudioExtensions.Contains(
                        Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)));
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        _tracks.Sort(StringComparer.OrdinalIgnoreCase);
        if (_playlist is not null)
        {
            _playlist.ItemsSource = _tracks
                .Select(Path.GetFileNameWithoutExtension)
                .ToList();
        }

        if (_titleText is not null && _currentIndex < 0)
        {
            _titleText.Text = _tracks.Count == 0
                ? "No audio found in Music"
                : $"{_tracks.Count} tracks. Enter plays the selected track.";
        }
    }

    private void TogglePlay()
    {
        if (_output is not null && _reader is not null)
        {
            if (_output.PlaybackState == PlaybackState.Playing)
            {
                _output.Pause();
                SetState("Paused");
                _announce($"Paused. {CurrentTitle()}");
            }
            else
            {
                _output.Play();
                _timer.Start();
                SetState("Playing");
                _announce($"Playing. {CurrentTitle()}");
            }

            return;
        }

        var index = _playlist?.SelectedIndex ?? 0;
        PlayIndex(index < 0 ? 0 : index);
    }

    private void PlayIndex(int index)
    {
        if (_tracks.Count == 0)
        {
            _announce("No tracks. Press O to open an audio file.");
            return;
        }

        index = ((index % _tracks.Count) + _tracks.Count) % _tracks.Count;
        Stop();
        _currentIndex = index;
        try
        {
            _reader = new AudioFileReader(_tracks[index]);
            _output = new WaveOutEvent();
            _output.Init(_reader);
            ApplyVolume();
            _output.PlaybackStopped += OnPlaybackStopped;
            _output.Play();
            _timer.Start();
            if (_playlist is not null)
            {
                _playlist.SelectedIndex = index;
            }

            if (_titleText is not null)
            {
                _titleText.Text = CurrentTitle();
            }

            if (_artistText is not null)
            {
                _artistText.Text = Path.GetDirectoryName(_tracks[index]) ?? string.Empty;
            }

            SetState("Playing");
            UpdateProgress();
            _announce($"Playing track {index + 1} of {_tracks.Count}. {CurrentTitle()}, {FormatTime(_reader.TotalTime)}.");
        }
        catch (Exception ex)
        {
            Stop();
            _announce($"Could not play that track. {ex.Message}");
        }
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (_reader is not null && _reader.Position >= _reader.Length - 1024)
            {
                PlayIndex(_currentIndex + 1);
            }
        });
    }

    private void Seek(int seconds)
    {
        if (_reader is null)
        {
            _announce("Nothing is playing.");
            return;
        }

        var target = _reader.CurrentTime + TimeSpan.FromSeconds(seconds);
        if (target < TimeSpan.Zero)
        {
            target = TimeSpan.Zero;
        }

        if (target > _reader.TotalTime)
        {
            target = _reader.TotalTime;
        }

        _reader.CurrentTime = target;
        UpdateProgress();
        _announce($"{FormatTime(_reader.CurrentTime)} of {FormatTime(_reader.TotalTime)}.");
    }

    private void ChangeVolume(float delta)
    {
        _volume = Math.Clamp(_volume + delta, 0f, 1f);
        _muted = false;
        ApplyVolume();
        UpdateVolumeText();
        _announce($"Volume {(int)(_volume * 100)} percent.");
    }

    private void ApplyVolume()
    {
        if (_reader is not null)
        {
            _reader.Volume = _muted ? 0f : _volume;
        }
    }

    private void UpdateVolumeText()
    {
        if (_volumeText is not null)
        {
            _volumeText.Text = _muted ? "Volume: muted" : $"Volume: {(int)(_volume * 100)}%";
        }
    }

    private void AnnouncePosition()
    {
        if (_reader is null)
        {
            _announce(_tracks.Count == 0
                ? "No tracks in the playlist."
                : $"{_tracks.Count} tracks. Nothing is playing.");
            return;
        }

        _announce($"{CurrentTitle()}. {FormatTime(_reader.CurrentTime)} of {FormatTime(_reader.TotalTime)}. Volume {(int)(_volume * 100)} percent.");
    }

    private void OpenFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Play a file",
            Filter = "Audio files|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac;*.ogg|All files|*.*"
        };
        if (dialog.ShowDialog() == true)
        {
            _tracks.Insert(0, dialog.FileName);
            if (_playlist is not null)
            {
                _playlist.ItemsSource = _tracks
                    .Select(Path.GetFileNameWithoutExtension)
                    .ToList();
                _playlist.SelectedIndex = 0;
                _playlist.Focus();
            }

            PlayIndex(0);
        }
    }

    private string CurrentTitle() =>
        _currentIndex >= 0 && _currentIndex < _tracks.Count
            ? Path.GetFileNameWithoutExtension(_tracks[_currentIndex])
            : "No track";

    private void SetState(string state)
    {
        if (_stateText is not null)
        {
            _stateText.Text = state;
        }
    }

    private void UpdateProgress()
    {
        if (_progressText is not null && _reader is not null)
        {
            _progressText.Text = $"{FormatTime(_reader.CurrentTime)} / {FormatTime(_reader.TotalTime)}";
        }
    }

    private static string FormatTime(TimeSpan time) =>
        time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes}:{time.Seconds:00}";

    private void ShowMediaPlayerSettings()
    {
        if (_getSettings == null || _updateSettings == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "Media Player Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Starting volume",
                    Choices = new[] { "25 percent", "50 percent", "75 percent", "100 percent" },
                    GetValue = () => $"{_getSettings().MediaStartingVolume} percent",
                    SetValue = value =>
                    {
                        var percent = int.Parse(value.Split(' ')[0]);
                        _updateSettings(s => s.MediaStartingVolume = percent);
                        _volume = percent / 100f;
                        ApplyVolume();
                        UpdateVolumeText();
                    }
                }
            },
            _announce);
        _playlist?.Focus();
    }
}
