using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Chat is its own thing: conversations and messages stored on
// the device in Documents\BrailleMER files\Chat, one text file
// per conversation. No links into other chat apps. A network
// can be added later; the UI and storage stay.
internal sealed class ChatModule
{
    private readonly Func<bool> _menuMode;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public ChatModule(
        Func<bool>? menuMode = null,
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _menuMode = menuMode ?? (() => false);
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    private int BridgeCount =>
        (_getSettings?.Invoke().ChatShowBridge ?? true) ? BridgeItems.Length : 0;

    private ListBox? _conversationsList;
    private TextBox? _messagesBox;
    private TextBox? _composeBox;
    private TextBlock? _statusText;
    private Action<string> _announce = _ => { };
    private List<string> _conversations = new();
    private static readonly string[] BridgeItems =
    [
        "Open Ability Corner Network",
        "Download Ability Corner Network"
    ];
    private string? _openConversation;
    private bool _confirmingDelete;
    private bool _viewMode = true;

    private static string ChatFolder => Path.Combine(LocalDocuments.Folder, "Chat");

    public void Enter(
        ListBox conversationsList,
        TextBox messagesBox,
        TextBox composeBox,
        TextBlock statusText,
        Action<string> announce)
    {
        _conversationsList = conversationsList;
        _messagesBox = messagesBox;
        _composeBox = composeBox;
        _statusText = statusText;
        _announce = announce;
        Directory.CreateDirectory(ChatFolder);
        LoadConversations();
        _conversationsList.Focus();
        var installed = NetworkBridge.IsInstalled();
        SetStatus(BridgeCount == 0
            ? "Chat. Local conversations. Control N starts a new one."
            : installed
            ? "Chat. Enter on Open Ability Corner Network to go to Message Central in the Network app. Local conversations are below it."
            : "Chat. Ability Corner Network is not installed yet. Enter on Download Ability Corner Network to get it, then open it from here. Local conversations are below.");
    }

    public void RestoreFocus() => _conversationsList?.Focus();

    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        var classic = _menuMode() && modifiers == ModifierKeys.None &&
                      _composeBox?.IsKeyboardFocused != true;

        if ((key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control)) ||
            (classic && key == Key.O && _conversationsList?.IsKeyboardFocusWithin == true))
        {
            ShowChatSettings();
            return true;
        }

        if (key == Key.F6)
        {
            CycleFocus();
            return true;
        }

        if ((key == Key.N && modifiers.HasFlag(ModifierKeys.Control)) ||
            (classic && key == Key.N && _conversationsList?.IsKeyboardFocusWithin == true))
        {
            NewConversation();
            return true;
        }

        if (_composeBox?.IsKeyboardFocused == true && key == Key.Enter)
        {
            AddMessage();
            return true;
        }

        if (key == Key.Enter && _conversationsList?.IsKeyboardFocusWithin == true)
        {
            OpenSelected();
            return true;
        }

        if ((key == Key.Delete && _conversationsList?.IsKeyboardFocusWithin == true) ||
            (classic && key == Key.D && _conversationsList?.IsKeyboardFocusWithin == true))
        {
            DeleteSelected();
            return true;
        }

        _confirmingDelete = false;

        // View mode in the messages box: arrows read line by
        // line, typing changes nothing. Control V toggles.
        if (_messagesBox?.IsKeyboardFocusWithin == true &&
            key == Key.V && modifiers.HasFlag(ModifierKeys.Control))
        {
            _viewMode = !_viewMode;
            _announce(_viewMode
                ? "View mode. Arrows read line by line."
                : "Edit mode. Changes here are not saved to the conversation file.");
            return true;
        }

        if (_viewMode && _messagesBox?.IsKeyboardFocusWithin == true &&
            modifiers == ModifierKeys.None)
        {
            switch (key)
            {
                case Key.Down: MoveViewLine(1); return true;
                case Key.Up: MoveViewLine(-1); return true;
                case Key.Home: MoveViewLine(int.MinValue); return true;
                case Key.End: MoveViewLine(int.MaxValue); return true;
                case Key.PageDown: MoveViewLine(10); return true;
                case Key.PageUp: MoveViewLine(-10); return true;
            }

            if (key >= Key.A && key <= Key.Z || key == Key.Space ||
                key == Key.Back || key == Key.Delete)
            {
                return true;
            }
        }

        return false;
    }

    private void LoadConversations(string? select = null)
    {
        Directory.CreateDirectory(ChatFolder);
        _conversations = Directory.EnumerateFiles(ChatFolder, "*.txt")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToList();
        if (_conversationsList is not null)
        {
            var display = BridgeItems.Take(BridgeCount).Concat(_conversations).ToList();
            _conversationsList.ItemsSource = display;
            var index = select is null ? 0 : BridgeCount + _conversations.IndexOf(select);
            _conversationsList.SelectedIndex = Math.Max(0, index);
        }
    }

    private string? SelectedConversation()
    {
        var index = (_conversationsList?.SelectedIndex ?? -1) - BridgeCount;
        return index >= 0 && index < _conversations.Count ? _conversations[index] : null;
    }

    private int SelectedBridgeItem() =>
        (_conversationsList?.SelectedIndex ?? -1) is var i && i >= 0 && i < BridgeCount
            ? i
            : -1;

    private void OpenSelected()
    {
        var bridge = SelectedBridgeItem();
        if (bridge == 0)
        {
            SetStatus(NetworkBridge.OpenNetworkApp());
            return;
        }

        if (bridge == 1)
        {
            SetStatus(NetworkBridge.OpenDownload());
            return;
        }

        var name = SelectedConversation();
        if (name is null)
        {
            SetStatus("No conversation selected. Press Control N to start one.");
            return;
        }

        _openConversation = name;
        _viewMode = true;
        ShowMessages();
        _messagesBox?.Focus();
        if (_messagesBox is not null)
        {
            _messagesBox.CaretIndex = _messagesBox.Text.Length;
            _messagesBox.ScrollToEnd();
        }

        var count = MessageLines(name).Count;
        SetStatus($"{name}. {count} message{(count == 1 ? "" : "s")}. View mode: arrows read line by line, F6 to the message box to add one.");
    }

    private List<string> MessageLines(string name)
    {
        var path = Path.Combine(ChatFolder, name + ".txt");
        return File.Exists(path)
            ? File.ReadAllLines(path).Where(line => line.Trim().Length > 0).ToList()
            : new List<string>();
    }

    private void ShowMessages()
    {
        if (_messagesBox is null || _openConversation is null)
        {
            return;
        }

        var lines = MessageLines(_openConversation)
            .Select(FormatLine)
            .ToList();
        _messagesBox.Text = lines.Count == 0
            ? "No messages yet."
            : string.Join("\r\n", lines);
    }

    private static string FormatLine(string line)
    {
        var parts = line.Split('|', 3);
        return parts.Length == 3
            ? $"{parts[1]}, {parts[0]}: {parts[2]}"
            : line;
    }

    private void AddMessage()
    {
        var text = _composeBox?.Text.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            SetStatus("Type a message first, then press Enter.");
            return;
        }

        _openConversation ??= SelectedConversation();
        if (_openConversation is null)
        {
            SetStatus("Start a conversation first with Control N.");
            return;
        }

        var stamp = DateTime.Now.ToString("MMM d, h:mm tt");
        var path = Path.Combine(ChatFolder, _openConversation + ".txt");
        File.AppendAllText(path, $"{stamp}|Kenneth|{text.Replace("|", "/")}\r\n");
        if (_composeBox is not null)
        {
            _composeBox.Text = string.Empty;
        }

        ShowMessages();
        LoadConversations(_openConversation);
        SetStatus($"Added to {_openConversation}: {text}");
        _composeBox?.Focus();
    }

    private void NewConversation()
    {
        var name = PromptForName();
        if (string.IsNullOrWhiteSpace(name))
        {
            SetStatus("New conversation cancelled.");
            _conversationsList?.Focus();
            return;
        }

        name = Sanitize(name.Trim());
        var path = Path.Combine(ChatFolder, name + ".txt");
        if (!File.Exists(path))
        {
            File.WriteAllText(path, string.Empty);
        }

        _openConversation = name;
        LoadConversations(name);
        ShowMessages();
        SetStatus($"Conversation {name} started. Type in the message box and press Enter to add a message.");
        _composeBox?.Focus();
    }

    private void DeleteSelected()
    {
        if (SelectedBridgeItem() >= 0)
        {
            SetStatus("That is the Ability Corner Network bridge. It cannot be deleted.");
            return;
        }

        var name = SelectedConversation();
        if (name is null)
        {
            return;
        }

        if ((_getSettings?.Invoke().ChatConfirmDelete ?? true) && !_confirmingDelete)
        {
            _confirmingDelete = true;
            SetStatus($"Press Delete again to delete the conversation {name} and all its messages.");
            return;
        }

        _confirmingDelete = false;
        try
        {
            File.Delete(Path.Combine(ChatFolder, name + ".txt"));
        }
        catch
        {
            // Best effort; list reload shows the truth.
        }

        if (_openConversation == name)
        {
            _openConversation = null;
            if (_messagesBox is not null)
            {
                _messagesBox.Text = string.Empty;
            }
        }

        LoadConversations();
        SetStatus($"Deleted conversation {name}.");
        _conversationsList?.Focus();
    }

    private static string Sanitize(string name)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '-');
        }

        return name.Length == 0 ? "Conversation" : name;
    }

    private string? PromptForName()
    {
        var dialog = new Window
        {
            Title = "New Conversation",
            Width = 520,
            Height = 220,
            WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock
        {
            Text = "Name the conversation, for example a person or a topic, then press Enter.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        });
        var box = new TextBox { FontSize = 20 };
        AutomationProperties.SetName(box, "Conversation name");
        panel.Children.Add(box);
        var button = new Button
        {
            Content = "Start conversation",
            Margin = new Thickness(0, 12, 0, 0),
            IsDefault = true
        };
        panel.Children.Add(button);
        dialog.Content = panel;
        string? result = null;
        button.Click += (_, _) =>
        {
            result = box.Text;
            dialog.DialogResult = true;
        };
        dialog.Loaded += (_, _) => box.Focus();
        return dialog.ShowDialog() == true ? result : null;
    }

    private void MoveViewLine(int delta)
    {
        if (_messagesBox is null || _messagesBox.LineCount == 0)
        {
            return;
        }

        var current = _messagesBox.GetLineIndexFromCharacterIndex(_messagesBox.CaretIndex);
        var target = delta == int.MinValue ? 0
            : delta == int.MaxValue ? _messagesBox.LineCount - 1
            : Math.Clamp(current + delta, 0, _messagesBox.LineCount - 1);
        _messagesBox.CaretIndex = _messagesBox.GetCharacterIndexFromLineIndex(target);
        _messagesBox.ScrollToLine(target);
        var line = _messagesBox.GetLineText(target).Trim();
        _announce(string.IsNullOrWhiteSpace(line) ? "Blank line." : line);
    }

    private void CycleFocus()
    {
        if (_conversationsList?.IsKeyboardFocusWithin == true)
        {
            _messagesBox?.Focus();
            _announce("Messages.");
        }
        else if (_messagesBox?.IsKeyboardFocusWithin == true)
        {
            _composeBox?.Focus();
            _announce("Message box. Type and press Enter to add a message.");
        }
        else
        {
            _conversationsList?.Focus();
            _announce("Conversations.");
        }
    }

    private void SetStatus(string message)
    {
        if (_statusText is not null)
        {
            _statusText.Text = message;
            AutomationProperties.SetName(_statusText, message);
            var peer = FrameworkElementAutomationPeer.FromElement(_statusText)
                       ?? FrameworkElementAutomationPeer.CreatePeerForElement(_statusText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        _announce(message);
    }

    private void ShowChatSettings()
    {
        if (_getSettings == null || _updateSettings == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "Chat Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Show Ability Corner Network bridge",
                    Choices = new[] { "On", "Off" },
                    GetValue = () => _getSettings().ChatShowBridge ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.ChatShowBridge = value == "On")
                },
                new AppletSettingOption
                {
                    Label = "Confirm before deleting a conversation",
                    Choices = new[] { "On", "Off" },
                    GetValue = () => _getSettings().ChatConfirmDelete ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.ChatConfirmDelete = value == "On")
                }
            },
            _announce);
        LoadConversations();
        _conversationsList?.Focus();
    }
}
