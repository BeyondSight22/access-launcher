using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

// Braille Practice Mode, unlocked now that Kenneth has the NVDA
// PC Keyboard Braille Input add-on installed. NVDA+0 toggles
// braille input; the practice area is where braille typing
// lands, and Control S saves it as an Editor file.
internal sealed class BrailleModule
{
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public BrailleModule(
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    private TextBlock? _statusText;
    private TextBox? _practiceBox;
    private ListBox? _guideList;
    private Action<string> _announce = _ => { };

    private static readonly string[] Guide =
    [
        "Press NVDA plus Alt plus B with the Access Launcher Braille Input add-on, or NVDA plus 0 with PC Keyboard Braille Input.",
        "Like a Perkins keyboard, home row only: F D S are dots 1 2 3. J K L are dots 4 5 6.",
        "A and semicolon are dots 7 and 8. There is no top row in the Access Launcher add-on, so O stays free for options.",
        "Space, Backspace, and Enter work as normal.",
        "Dot 7 erases the last braille cell. Dot 8 translates and presses Enter.",
        "Dots 7 and 8 together translate without a space or Enter.",
        "The braille input table is chosen in NVDA Braille settings.",
        "Control S saves the practice area as an Editor file. Control L clears it.",
        "F6 switches between the practice area and this guide. O here, or Control comma anywhere, opens Braille Practice Mode Settings."
    ];

    public void Enter(TextBlock statusText, TextBox practiceBox, ListBox guideList,
        Action<string> announce)
    {
        _statusText = statusText;
        _practiceBox = practiceBox;
        _guideList = guideList;
        _announce = announce;
        if (_getSettings?.Invoke().BrailleClearOnOpen == true && _practiceBox != null)
        {
            _practiceBox.Text = string.Empty;
        }
        _guideList.ItemsSource = Guide;
        _guideList.SelectedIndex = 0;
        SetStatus("Braille Practice Mode. Press NVDA plus Alt plus B to turn braille input on with the Access Launcher add-on, " +
                  "then type in the practice area. F D S and J K L are dots 1 to 6.");
        FocusPractice();
    }

    public void RestoreFocus() => FocusPractice();

    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if ((key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control)) ||
            (key == Key.O && modifiers == ModifierKeys.None &&
             _guideList?.IsKeyboardFocusWithin == true))
        {
            ShowBrailleSettings();
            return true;
        }

        if (key == Key.F6)
        {
            if (_guideList?.IsKeyboardFocusWithin == true)
            {
                FocusPractice();
                _announce("Braille practice area.");
            }
            else
            {
                _guideList?.Focus();
                _announce("Braille key guide.");
            }

            return true;
        }

        if (modifiers.HasFlag(ModifierKeys.Control) && key == Key.S)
        {
            SavePractice();
            return true;
        }

        if (modifiers.HasFlag(ModifierKeys.Control) && key == Key.L)
        {
            if (_practiceBox is not null)
            {
                _practiceBox.Text = string.Empty;
            }

            SetStatus("Practice area cleared.");
            FocusPractice();
            return true;
        }

        return false;
    }

    private void SavePractice()
    {
        var text = _practiceBox?.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            SetStatus("Nothing to save yet. Type something in the practice area first.");
            return;
        }

        try
        {
            var folder = Path.Combine(LocalDocuments.Folder, "Editor files");
            Directory.CreateDirectory(folder);
            var name = $"Braille practice {DateTime.Now:yyyy-MM-dd HH-mm-ss}.txt";
            File.WriteAllText(Path.Combine(folder, name), text);
            SetStatus($"Saved as {name} in Editor files.");
        }
        catch (Exception ex)
        {
            SetStatus($"Could not save. {ex.Message}");
        }
    }

    private void SetStatus(string message)
    {
        if (_statusText is not null)
        {
            _statusText.Text = message;
        }

        _announce(message);
    }

    private void FocusPractice()
    {
        if (_practiceBox is null)
        {
            return;
        }

        _practiceBox.Dispatcher.BeginInvoke(
            () =>
            {
                _practiceBox.Focus();
                Keyboard.Focus(_practiceBox);
                _practiceBox.CaretIndex = _practiceBox.Text.Length;
            },
            DispatcherPriority.Input);
    }

    private void ShowBrailleSettings()
    {
        if (_getSettings == null || _updateSettings == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "Braille Practice Mode Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Clear practice area when opening",
                    Choices = new[] { "Off", "On" },
                    GetValue = () => _getSettings().BrailleClearOnOpen ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.BrailleClearOnOpen = value == "On")
                }
            },
            _announce);
        FocusPractice();
    }
}
