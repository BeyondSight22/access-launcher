using System;
using System.IO;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

// Response (Kenneth, 2026-12-29): Kenneth's own reaction
// game, reworked from scratch to be copyright free --
// its own name, commands, and modes. The game calls a
// command, the player answers with the matching key
// before time runs out, and the time allowed shrinks as
// the score climbs. Basic: Tap (Space), Twist (T),
// Tug (U). Advanced adds Twirl (W) and Toggle (G) and
// starts quicker. Sound set, mode, help-at-start, and
// high score are remembered in
// Documents\BrailleMER files\Response. Every sound is
// generated in code, so nothing copyrighted rides along.
public partial class ResponseMainWindow : Window
{
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "BrailleMER files", "Response");
    private readonly Random _random = new();
    private readonly DispatcherTimer _deadline = new();
    private bool _playing;
    private bool _waiting;
    private bool _loading = true;
    private int _score;
    private int _highScore;
    private int _generation;
    private ResponseCommand? _current;
    private SoundPlayer? _player;
    private MemoryStream? _stream;

    public ResponseMainWindow()
    {
        InitializeComponent();
        LoadSettings();
        _loading = false;
        BuildCommandButtons();
        UpdateScore();
        _deadline.Tick += OnDeadline;
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) =>
        {
            StartButton.Focus();
            Announce("Ready. Press Start. " +
                "Shift+Tab for settings: Sound set, Mode, " +
                "Speak help at start.");
        };
        Closed += (_, _) =>
        {
            _playing = false;
            _generation++;
            _deadline.Stop();
            SaveSettings();
        };
    }

    private bool Realistic => SoundBox.SelectedIndex == 1;
    private bool Advanced => ModeBox.SelectedIndex == 1;
    private string SettingsPath =>
        Path.Combine(_folder, "settings.txt");

    private void LoadSettings()
    {
        SoundBox.SelectedIndex = 0;
        ModeBox.SelectedIndex = 0;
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
                    case "soundSet":
                        SoundBox.SelectedIndex =
                            parts[1].Trim() == "realistic" ? 1 : 0;
                        break;
                    case "mode":
                        ModeBox.SelectedIndex =
                            parts[1].Trim() ==
                                ResponseGameLogic.AdvancedMode
                                ? 1 : 0;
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
                $"soundSet={(Realistic ? "realistic" : "default")}\r\n" +
                $"mode={(Advanced ? ResponseGameLogic.AdvancedMode : ResponseGameLogic.BasicMode)}\r\n" +
                $"speakHelp={(HelpCheck.IsChecked == true ? "true" : "false")}\r\n");
        }
        catch { /* Remembering is a kindness, not a requirement. */ }
    }

    private void BuildCommandButtons()
    {
        CommandButtons.Children.Clear();
        var tabIndex = 4;
        foreach (var command in
                 ResponseGameLogic.CommandsFor(Advanced))
        {
            var captured = command;
            var button = new Button
            {
                TabIndex = tabIndex++,
                Content = $"{command.Name} ({command.KeyName})",
                FontSize = 20,
                Padding = new Thickness(16, 6, 16, 6),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8)
            };
            AutomationProperties.SetName(button,
                $"{command.Name}, key {command.KeyName}");
            button.Click += (_, _) => Answer(captured);
            CommandButtons.Children.Add(button);
        }
    }

    private void UpdateScore() =>
        ScoreText.Text =
            $"Score {_score}. High score {_highScore}.";

    private async void OnStart(object sender, RoutedEventArgs e)
    {
        var generation = ++_generation;
        _deadline.Stop();
        _playing = true;
        _waiting = false;
        _score = 0;
        UpdateScore();
        StatusText.Text = "Get ready";
        Announce(HelpCheck.IsChecked == true
            ? "Get ready. " +
              ResponseGameLogic.HelpText(Advanced)
            : "Get ready");
        await Task.Delay(1200);
        if (!Current(generation)) return;
        NextCommand(generation);
    }

    private bool Current(int generation) =>
        _playing && generation == _generation;

    private void NextCommand(int generation)
    {
        if (!Current(generation)) return;
        var commands = ResponseGameLogic.CommandsFor(Advanced);
        _current = commands[_random.Next(commands.Count)];
        _waiting = true;
        StatusText.Text = _current.Name;
        Announce(_current.Name);
        _deadline.Interval = TimeSpan.FromMilliseconds(
            ResponseGameLogic.AnswerMilliseconds(
                Advanced, _score));
        _deadline.Start();
    }

    private async void Answer(ResponseCommand command)
    {
        if (!_playing)
        {
            // Outside a game the buttons still sound, so the
            // commands can be learned before starting.
            PlayCommandSound(command);
            Announce($"{command.Name}, key {command.KeyName}. " +
                "Press Start to play.");
            return;
        }
        if (!_waiting || _current is null) return;

        _deadline.Stop();
        _waiting = false;
        if (command.Name != _current.Name)
        {
            End($"Wrong. That was {_current.Name}");
            return;
        }

        PlayCommandSound(command);
        _score++;
        UpdateScore();
        var generation = _generation;
        await Task.Delay(450);
        NextCommand(generation);
    }

    private void OnDeadline(object? sender, EventArgs e)
    {
        _deadline.Stop();
        if (!_playing || !_waiting || _current is null) return;
        _waiting = false;
        End($"Too slow. That was {_current.Name}");
    }

    private void End(string reason)
    {
        _playing = false;
        _waiting = false;
        _generation++;
        _deadline.Stop();
        PlayTone(110, 110, 700);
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
            Announce("Response. " +
                ResponseGameLogic.HelpText(Advanced) +
                " Settings before Start: Sound set, Mode, " +
                "Speak help at start. Escape closes.");
            e.Handled = true;
            return;
        }
        if (!_playing) return;
        // Command keys are the game, but not while a
        // settings combo box has focus and might want them.
        if (Keyboard.FocusedElement is ComboBox) return;
        var keyName = e.Key switch
        {
            Key.Space => "Space",
            Key.T => "T",
            Key.U => "U",
            Key.W => "W",
            Key.G => "G",
            _ => null
        };
        if (keyName is null) return;
        var command = ResponseGameLogic.CommandForKey(
            Advanced, keyName);
        if (command is null)
        {
            // A command from the other mode: say so plainly
            // instead of ending the game on a stray key.
            Announce(Advanced
                ? "Not a command"
                : "That command is Advanced mode");
            e.Handled = true;
            return;
        }
        Answer(command);
        e.Handled = true;
    }

    private void OnSoundChanged(
        object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        Announce(Realistic
            ? "Realistic sounds" : "Default sounds");
        // A sample Tap, so the set can be heard right away.
        PlayCommandSound(
            ResponseGameLogic.BasicCommands[0]);
    }

    private void OnModeChanged(
        object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        BuildCommandButtons();
        Announce(Advanced ? "Advanced mode" : "Basic mode");
    }

    private void OnHelpCheck(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        Announce(HelpCheck.IsChecked == true
            ? "Help at start on" : "Help at start off");
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    // Each command has its own generated sound. Default is
    // a plain tone at the command's pitch; Realistic shapes
    // it like the action -- Tap a low thump, Twist sweeping
    // up, Tug sweeping down, Twirl two quick notes, Toggle
    // a click-clack. No samples, nothing copyrighted.
    private void PlayCommandSound(ResponseCommand command)
    {
        if (!Realistic)
        {
            PlayTone(command.Frequency, command.Frequency, 220);
            return;
        }

        switch (command.Name)
        {
            case "Tap":
                PlayTone(140, 70, 200);
                break;
            case "Twist":
                PlayTone(300, 620, 260);
                break;
            case "Tug":
                PlayTone(420, 150, 280);
                break;
            case "Twirl":
                PlayTwoTones(520, 780, 110);
                break;
            case "Toggle":
                PlayTwoTones(900, 600, 70);
                break;
            default:
                PlayTone(command.Frequency, command.Frequency, 220);
                break;
        }
    }

    private void PlayTwoTones(
        double first, double second, int eachMilliseconds)
    {
        PlaySamples((sampleRate, samples) =>
        {
            var half = samples / 2;
            return i =>
            {
                var frequency = i < half ? first : second;
                var local = i < half ? i : i - half;
                var envelope = Math.Min(1.0,
                    Math.Min(local, half - local) /
                    (sampleRate * 0.015));
                return Math.Sin(2 * Math.PI * frequency *
                                i / sampleRate) * 0.55 * envelope;
            };
        }, eachMilliseconds * 2);
    }

    private void PlayTone(
        double fromFrequency, double toFrequency, int milliseconds)
    {
        PlaySamples((sampleRate, samples) =>
        {
            var phase = 0.0;
            return i =>
            {
                var fraction = samples <= 1
                    ? 0.0 : (double)i / (samples - 1);
                var frequency = fromFrequency +
                    (toFrequency - fromFrequency) * fraction;
                phase += 2 * Math.PI * frequency / sampleRate;
                var envelope = Math.Min(1.0,
                    Math.Min(i, samples - i) /
                    (sampleRate * 0.02));
                return Math.Sin(phase) * 0.55 * envelope;
            };
        }, milliseconds);
    }

    // Generated WAV in memory from a sample function.
    private void PlaySamples(
        Func<int, int, Func<int, double>> makeSample,
        int milliseconds)
    {
        try
        {
            const int sampleRate = 22050;
            var samples = sampleRate * milliseconds / 1000;
            var sampleAt = makeSample(sampleRate, samples);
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
                    var value = Math.Clamp(sampleAt(i), -1.0, 1.0);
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
        catch { /* A sound must never break the game. */ }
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
