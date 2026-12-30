using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Memory Sequence (Kenneth, 2026-12-29; renamed from
// Audio Simon): its own small Windows app, in the Games
// category. Listen to the tones, then play them back on
// keys 1 to 4; the sequence grows by one every round, and
// the playback speeds up after several sequences
// (rounds 5, 9, 13, and 17; the Speed setting is the
// starting pace). No time limit on your
// turn, and R hears the sequence again. Speed, speak pad
// names, help-at-start, and high score are remembered in
// Documents\BrailleMER files\Memory Sequence (settings
// from the Audio Simon / Simon Game folders carry over).
// Tones are
// generated in code, not samples from an actual game, so
// nothing copyrighted rides along.
public partial class MemorySequenceMainWindow : Window
{
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "BrailleMER files", "Memory Sequence");
    private readonly Random _random = new();
    private readonly List<int> _sequence = new();
    private bool _playing;
    private bool _listening;
    private bool _loading = true;
    private int _inputIndex;
    private int _score;
    private int _highScore;
    private int _generation;
    private SoundPlayer? _player;
    private MemoryStream? _stream;

    public MemorySequenceMainWindow()
    {
        InitializeComponent();
        MigrateOldSettings();
        LoadSettings();
        _loading = false;
        BuildPadButtons();
        UpdateScore();
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) =>
        {
            StartButton.Focus();
            Announce("Ready. Press Start. " +
                "Shift+Tab for settings: Speed, " +
                "Speak pad names, Speak help at start.");
        };
        Closed += (_, _) =>
        {
            _playing = false;
            _generation++;
            SaveSettings();
        };
    }

    private bool Fast => SpeedBox.SelectedIndex == 1;
    private bool SpeakPads => SpeakPadsCheck.IsChecked == true;
    private string SettingsPath =>
        Path.Combine(_folder, "settings.txt");

    // Renamed 2026-12-29 (Simon Game, then Audio Simon,
    // now Memory Sequence): settings and high score saved
    // under either old name carry over, newest first.
    private void MigrateOldSettings()
    {
        try
        {
            if (File.Exists(SettingsPath)) return;
            foreach (var oldName in
                new[] { "Audio Simon", "Simon Game" })
            {
                var oldSettings = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.MyDocuments),
                    "BrailleMER files", oldName,
                    "settings.txt");
                if (File.Exists(oldSettings))
                {
                    Directory.CreateDirectory(_folder);
                    File.Copy(oldSettings, SettingsPath);
                    return;
                }
            }
        }
        catch { /* Starting fresh beats not starting. */ }
    }

    private void LoadSettings()
    {
        SpeedBox.SelectedIndex = 0;
        SpeakPadsCheck.IsChecked = true;
        HelpCheck.IsChecked = true;
        try
        {
            if (!File.Exists(SettingsPath)) return;
            foreach (var line in File.ReadAllLines(SettingsPath))
            {
                var parts = line.Split('=', 2);
                if (parts.Length != 2) continue;
                switch (parts[0].Trim())
                {
                    case "highScore":
                        int.TryParse(parts[1], out _highScore);
                        break;
                    case "speed":
                        SpeedBox.SelectedIndex =
                            parts[1].Trim() == "fast" ? 1 : 0;
                        break;
                    case "speakPads":
                        SpeakPadsCheck.IsChecked =
                            !parts[1].Trim().Equals("false",
                                StringComparison.OrdinalIgnoreCase);
                        break;
                    case "speakHelp":
                        HelpCheck.IsChecked =
                            !parts[1].Trim().Equals("false",
                                StringComparison.OrdinalIgnoreCase);
                        break;
                }
            }
        }
        catch { /* A bad settings file just means start fresh. */ }
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(SettingsPath,
                $"highScore={_highScore}\r\n" +
                $"speed={(Fast ? "fast" : "normal")}\r\n" +
                $"speakPads={(SpeakPads ? "true" : "false")}\r\n" +
                $"speakHelp={(HelpCheck.IsChecked == true ? "true" : "false")}\r\n");
        }
        catch { /* Remembering is a kindness, not a requirement. */ }
    }

    private void BuildPadButtons()
    {
        PadButtons.Children.Clear();
        var tabIndex = 4;
        foreach (var pad in MemorySequenceLogic.Pads)
        {
            var number = pad.Number;
            var button = new Button
            {
                TabIndex = tabIndex++,
                Content = $"{pad.Number} {pad.Name}",
                FontSize = 20,
                Padding = new Thickness(16, 6, 16, 6),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8)
            };
            AutomationProperties.SetName(button,
                $"{pad.Number} {pad.Name}");
            button.Click += (_, _) => PressPad(number);
            PadButtons.Children.Add(button);
        }
    }

    private void UpdateScore() =>
        ScoreText.Text =
            $"Score {_score}. High score {_highScore}.";

    private async void OnStart(object sender, RoutedEventArgs e)
    {
        var generation = ++_generation;
        _playing = true;
        _sequence.Clear();
        _score = 0;
        UpdateScore();
        StatusText.Text = "Get ready";
        Announce(HelpCheck.IsChecked == true
            ? "Get ready. " + MemorySequenceLogic.HelpText()
            : "Get ready");
        await Task.Delay(1200);
        if (!Current(generation)) return;
        await NextRound(generation);
    }

    private bool Current(int generation) =>
        _playing && generation == _generation;

    private async Task NextRound(int generation)
    {
        _sequence.Add(_random.Next(1, MemorySequenceLogic.Pads.Count + 1));
        await PlaySequence(generation,
            $"Round {_sequence.Count}. Listen." +
            (MemorySequenceLogic.IsSpeedUpRound(_sequence.Count)
                ? " Speeding up." : ""));
    }

    private async Task PlaySequence(int generation, string lead)
    {
        _listening = true;
        _inputIndex = 0;
        StatusText.Text = lead;
        Announce(lead);
        // Give the announcement a moment before the tones,
        // so speech and tones do not talk over each other.
        await Task.Delay(SpeakPads ? 1100 : 700);
        foreach (var number in _sequence)
        {
            if (!Current(generation)) return;
            var pad = MemorySequenceLogic.Pad(number);
            if (SpeakPads)
            {
                // Name first, then its tone, so speech does
                // not talk over the tone it names.
                StatusText.Text = $"{pad.Number} {pad.Name}";
                Announce($"{pad.Number} {pad.Name}");
                await Task.Delay(MemorySequenceLogic
                    .NameMilliseconds(_sequence.Count));
                if (!Current(generation)) return;
            }
            PlayTone(pad.Frequency,
                MemorySequenceLogic.ToneMilliseconds(
                    Fast, _sequence.Count));
            await Task.Delay(
                MemorySequenceLogic.ToneMilliseconds(
                    Fast, _sequence.Count) +
                MemorySequenceLogic.GapMilliseconds(
                    Fast, _sequence.Count));
        }
        if (!Current(generation)) return;
        _listening = false;
        StatusText.Text = "Your turn";
        Announce($"Your turn. {_sequence.Count} " +
            (_sequence.Count == 1 ? "tone." : "tones."));
    }

    private async void PressPad(int number)
    {
        if (!_playing)
        {
            // Outside a game the pads still sound, so the
            // tones can be learned before starting.
            var pad = MemorySequenceLogic.Pad(number);
            PlayTone(pad.Frequency,
                MemorySequenceLogic.ToneMilliseconds(Fast));
            Announce($"{pad.Number} {pad.Name}. Press Start to play.");
            return;
        }
        if (_listening)
        {
            Announce("Listen first");
            return;
        }

        var pressed = MemorySequenceLogic.Pad(number);
        PlayTone(pressed.Frequency,
            MemorySequenceLogic.ToneMilliseconds(
                Fast, _sequence.Count));
        if (number != _sequence[_inputIndex])
        {
            var expected = MemorySequenceLogic.Pad(_sequence[_inputIndex]);
            End($"Wrong. That was {expected.Number} {expected.Name}");
            return;
        }

        _inputIndex++;
        if (_inputIndex < _sequence.Count)
        {
            if (SpeakPads)
            {
                Announce($"{pressed.Number} {pressed.Name}. " +
                    $"{_sequence.Count - _inputIndex} to go.");
            }
            return;
        }

        // Whole sequence played back: score is the longest
        // sequence finished.
        _score = _sequence.Count;
        UpdateScore();
        var generation = _generation;
        _listening = true;
        StatusText.Text = "Right";
        Announce($"Right. Score {_score}.");
        await Task.Delay(900);
        if (!Current(generation)) return;
        await NextRound(generation);
    }

    private void End(string reason)
    {
        _playing = false;
        _listening = false;
        _generation++;
        PlayTone(110, 700);
        string text;
        if (_score > _highScore)
        {
            _highScore = _score;
            SaveSettings();
            text = $"{reason}. Score {_score}. New high score.";
        }
        else
        {
            text = $"{reason}. Score {_score}. " +
                $"High score {_highScore}.";
        }
        StatusText.Text = text;
        UpdateScore();
        Announce(text);
        StartButton.Focus();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.F1)
        {
            Announce("Memory Sequence. " + MemorySequenceLogic.HelpText() +
                " Settings before Start: Speed, Speak pad names, " +
                "Speak help at start. Escape closes.");
            e.Handled = true;
            return;
        }
        // Number keys are the pads, but not while a settings
        // control has focus and might want them.
        if (Keyboard.FocusedElement is ComboBox) return;
        var number = e.Key switch
        {
            Key.D1 or Key.NumPad1 => 1,
            Key.D2 or Key.NumPad2 => 2,
            Key.D3 or Key.NumPad3 => 3,
            Key.D4 or Key.NumPad4 => 4,
            _ => 0
        };
        if (number > 0)
        {
            PressPad(number);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.R && _playing && !_listening)
        {
            var generation = _generation;
            _ = PlaySequence(generation, "Listen again.");
            e.Handled = true;
        }
    }

    private void OnSpeedChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        Announce(Fast ? "Fast speed" : "Normal speed");
    }

    private void OnSpeakPadsCheck(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        Announce(SpeakPads
            ? "Speak pad names on" : "Speak pad names off");
    }

    private void OnHelpCheck(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        Announce(HelpCheck.IsChecked == true
            ? "Help at start on" : "Help at start off");
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    // Generated sine tone with a soft envelope, built as a
    // WAV in memory. No samples, nothing copyrighted.
    private void PlayTone(double frequency, int milliseconds)
    {
        try
        {
            const int sampleRate = 22050;
            var samples = sampleRate * milliseconds / 1000;
            var memory = new MemoryStream();
            using (var writer = new BinaryWriter(memory,
                       System.Text.Encoding.ASCII, leaveOpen: true))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + samples * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(samples * 2);
                for (var i = 0; i < samples; i++)
                {
                    var t = (double)i / sampleRate;
                    var envelope = Math.Min(1.0,
                        Math.Min(i, samples - i) / (sampleRate * 0.02));
                    var value = Math.Sin(2 * Math.PI * frequency * t) *
                                0.55 * envelope;
                    writer.Write((short)(value * short.MaxValue));
                }
            }
            memory.Position = 0;
            _player?.Stop();
            _player?.Dispose();
            _stream?.Dispose();
            _stream = memory;
            _player = new SoundPlayer(_stream);
            _player.Play();
        }
        catch { /* A tone must never break the game. */ }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        try
        {
            AutomationProperties.SetName(AnnouncementText, message);
            var peer = FrameworkElementAutomationPeer
                .FromElement(AnnouncementText)
                ?? FrameworkElementAutomationPeer
                    .CreatePeerForElement(AnnouncementText);
            peer?.RaiseAutomationEvent(
                AutomationEvents.LiveRegionChanged);
        }
        catch { }
    }
}
