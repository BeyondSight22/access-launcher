using System;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

// Bop It Audio Game (Kenneth, 2026-12-29): his Bop It NVDA
// add-on 0.4.0 as its own small Windows app, in the Games
// category. Same game: the voice says a command, answer
// with the key before time runs out, faster every round.
// Space bop, T twist, P pull; Extreme adds S spin and
// F flick. Sound set, mode, help-at-start, and high score
// are remembered in Documents\BrailleMER files\Bop It
// Game. Sounds are generated, not samples from an actual
// game, so nothing copyrighted rides along.
public partial class BopItGameMainWindow : Window
{
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "BrailleMER files", "Bop It Audio Game");
    private readonly DispatcherTimer _timer = new();
    private DispatcherTimer? _delay;
    private readonly Random _random = new();
    private bool _playing;
    private bool _loading = true;
    private int _score;
    private int _highScore;
    private BopItCommand? _current;
    private SoundPlayer? _player;
    private MemoryStream? _stream;

    public BopItGameMainWindow()
    {
        InitializeComponent();
        MigrateOldSettings();
        LoadSettings();
        _loading = false;
        BuildCommandButtons();
        UpdateScore();
        _timer.Tick += (_, _) => End("Too slow");
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) =>
        {
            StartButton.Focus();
            // Start is focused first, like the add-on; say
            // where the settings are so they are findable.
            Announce("Ready. Press Start. " +
                "Shift+Tab for settings: Sound set, Mode, " +
                "Speak help at start.");
        };
        Closed += (_, _) =>
        {
            _playing = false;
            _timer.Stop();
            _delay?.Stop();
            SaveSettings();
        };
    }

    private bool Extreme => ModeBox.SelectedIndex == 1;
    private string SoundSet =>
        SoundBox.SelectedIndex == 1 ? "realistic" : "default";
    private string SettingsPath =>
        Path.Combine(_folder, "settings.txt");

    // Renamed 2026-12-29 (was Bop It Game): settings and
    // high score saved under the old name carry over.
    private void MigrateOldSettings()
    {
        try
        {
            var oldSettings = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.MyDocuments),
                "BrailleMER files", "Bop It Game",
                "settings.txt");
            if (!File.Exists(SettingsPath) &&
                File.Exists(oldSettings))
            {
                Directory.CreateDirectory(_folder);
                File.Copy(oldSettings, SettingsPath);
            }
        }
        catch { /* Starting fresh beats not starting. */ }
    }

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
                            parts[1].Trim() == "extreme" ? 1 : 0;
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
                $"soundSet={SoundSet}\r\n" +
                $"mode={(Extreme ? "extreme" : "classic")}\r\n" +
                $"speakHelp={(HelpCheck.IsChecked == true ? "true" : "false")}\r\n");
        }
        catch { /* Remembering is a kindness, not a requirement. */ }
    }

    private void BuildCommandButtons()
    {
        CommandButtons.Children.Clear();
        var tabIndex = 4;
        foreach (var command in BopItGameLogic.Extreme)
        {
            var key = command.Key;
            var button = new Button
            {
                TabIndex = tabIndex++,
                Content = $"{command.Name} ({command.Key})",
                FontSize = 20,
                Padding = new Thickness(16, 6, 16, 6),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8)
            };
            AutomationProperties.SetName(button, button.Content.ToString());
            button.Click += (_, _) => Answer(key);
            CommandButtons.Children.Add(button);
        }
    }

    private void UpdateScore() =>
        ScoreText.Text =
            $"Score {_score}. High score {_highScore}.";

    private void OnStart(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
        _delay?.Stop();
        _playing = true;
        _current = null;
        _score = 0;
        UpdateScore();
        Play("start");
        CommandText.Text = "Get ready";
        Announce(HelpCheck.IsChecked == true
            ? "Get ready. " + BopItGameLogic.HelpText(Extreme)
            : "Get ready");
        _delay = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1200)
        };
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            Next();
        };
        _delay.Start();
    }

    private void Next()
    {
        if (!_playing) return;
        var commands = BopItGameLogic.Commands(Extreme);
        _current = commands[_random.Next(commands.Count)];
        CommandText.Text = _current.Name;
        Announce(_current.Name);
        _timer.Interval = TimeSpan.FromMilliseconds(
            BopItGameLogic.TimeLimitMilliseconds(_score, Extreme));
        _timer.Start();
    }

    private void Answer(string key)
    {
        if (!_playing || _current is null)
        {
            Announce("Press Start first");
            return;
        }
        _timer.Stop();
        if (key == _current.Key)
        {
            _score++;
            UpdateScore();
            // Command sound plays when the command is done
            // correctly, like a normal Bop It (Kenneth,
            // add-on 0.2.1).
            Play(_current.Sound);
            _delay = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(450)
            };
            _delay.Tick += (_, _) =>
            {
                _delay.Stop();
                Next();
            };
            _delay.Start();
        }
        else
        {
            End($"Wrong. That was {_current.Name}");
        }
    }

    private void End(string reason)
    {
        _timer.Stop();
        _delay?.Stop();
        _playing = false;
        _current = null;
        string text;
        if (_score > _highScore)
        {
            _highScore = _score;
            SaveSettings();
            Play("good");
            text = $"{reason}. Score {_score}. New high score.";
        }
        else
        {
            Play("bad");
            text = $"{reason}. Score {_score}. " +
                $"High score {_highScore}.";
        }
        CommandText.Text = text;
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
            OnHelp(sender, e);
            e.Handled = true;
            return;
        }
        if (!_playing) return;
        // Space would also press the focused button; during
        // play it is the bop key, as in the add-on.
        var key = e.Key switch
        {
            Key.Space => "Space",
            Key.T => "T",
            Key.P => "P",
            Key.S => "S",
            Key.F => "F",
            _ => null
        };
        if (key is not null)
        {
            Answer(key);
            e.Handled = true;
        }
    }

    private void OnSoundChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        Announce(SoundBox.SelectedIndex == 1
            ? "Realistic sounds" : "Default sounds");
        Play("bop");
    }

    private void OnModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        Announce(Extreme ? "Extreme mode" : "Classic mode");
    }

    private void OnHelpCheck(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        Announce(HelpCheck.IsChecked == true
            ? "Help at start on" : "Help at start off");
    }

    private void OnHelp(object sender, RoutedEventArgs e) =>
        Announce("Bop It Audio Game. Press Start, then answer each " +
            "command before time runs out. " +
            BopItGameLogic.HelpText(Extreme) +
            " Settings before Start: Sound set, Mode, " +
            "Speak help at start. Escape closes. " +
            "The bop it game for this launcher is not a " +
            "game by Hasbro, and Bop it is copyrighted by " +
            "Hasbro. This version is only a fan made " +
            "version, and is audio only, but not physical " +
            "in any way.");

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    private void Play(string name)
    {
        try
        {
            var assembly = typeof(BopItGameMainWindow).Assembly;
            var resource =
                $"AccessLauncher.Sounds.{SoundSet}.{name}.wav";
            using var stream =
                assembly.GetManifestResourceStream(resource);
            if (stream is null) return;
            var memory = new MemoryStream();
            stream.CopyTo(memory);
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
