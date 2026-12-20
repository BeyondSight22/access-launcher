using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Mail: a real mail client. Folders, messages, reading,
// replying, composing, deleting over IMAP and SMTP. No links to
// mail services. Setup asks for email and app password once;
// the password is stored encrypted by Windows.
internal sealed class MailModule
{
    private readonly Func<bool> _menuMode;
    private ListBox? _foldersList;
    private ListBox? _messagesList;
    private TextBox? _bodyBox;
    private TextBlock? _statusText;
    private Action<string> _announce = _ => { };
    private MailAccount? _account;
    private MailService? _service;
    private List<MailFolderInfo> _folders = [];
    private List<MailMessageSummary> _messages = [];
    private bool _busy;
    private bool _confirmingDelete;
    private bool _viewMode = true;

    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public MailModule(
        Func<bool>? menuMode = null,
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null)
    {
        _menuMode = menuMode ?? (() => false);
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    public void Enter(
        ListBox foldersList, ListBox messagesList, TextBox bodyBox,
        TextBlock statusText, Action<string> announce)
    {
        _foldersList = foldersList;
        _messagesList = messagesList;
        _bodyBox = bodyBox;
        _statusText = statusText;
        _announce = announce;
        _account = MailAccount.Load();
        if (_account is null || string.IsNullOrWhiteSpace(_account.Email))
        {
            SetStatus("Mail setup. Press Enter to set up your mail account.");
            _foldersList.ItemsSource = new[] { "Set up mail account" };
            _foldersList.SelectedIndex = 0;
            _foldersList.Focus();
            _announce("Mail setup. Press Enter to set up your mail account. " +
                      "You will need your email address and an app password.");
            return;
        }

        _service = new MailService(_account);
        _ = LoadFoldersAsync();
    }

    public void RestoreFocus() => _messagesList?.Focus();

    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if ((key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control)) ||
            (_menuMode() && key == Key.O && modifiers == ModifierKeys.None &&
             (_foldersList?.IsKeyboardFocusWithin == true ||
              _messagesList?.IsKeyboardFocusWithin == true ||
              _bodyBox?.IsKeyboardFocusWithin == true)))
        {
            ShowMailSettings();
            return true;
        }

        if (_account is null)
        {
            if (key == Key.Enter)
            {
                SetupAccount();
                return true;
            }

            return false;
        }

        // View mode: reading a message, arrows read line by
        // line and typing cannot change anything. V toggles
        // between view mode and edit mode.
        if (_bodyBox?.IsKeyboardFocusWithin == true && key == Key.V &&
            modifiers.HasFlag(ModifierKeys.Control))
        {
            _viewMode = !_viewMode;
            _announce(_viewMode
                ? "View mode. Arrows read line by line."
                : "Edit mode. You can change this local copy; the email itself is untouched.");
            return true;
        }

        if (_viewMode && _bodyBox?.IsKeyboardFocusWithin == true &&
            modifiers == ModifierKeys.None)
        {
            switch (key)
            {
                case Key.Down:
                    MoveViewLine(1);
                    return true;
                case Key.Up:
                    MoveViewLine(-1);
                    return true;
                case Key.Home:
                    MoveViewLine(int.MinValue);
                    return true;
                case Key.End:
                    MoveViewLine(int.MaxValue);
                    return true;
                case Key.PageDown:
                    MoveViewLine(10);
                    return true;
                case Key.PageUp:
                    MoveViewLine(-10);
                    return true;
            }

            // In view mode, plain typing does nothing, except
            // Classic action letters still work.
            var classicAction = _menuMode() &&
                key is Key.R or Key.C or Key.F or Key.S or Key.A or Key.E or Key.O;
            if (!classicAction &&
                (key >= Key.A && key <= Key.Z || key == Key.Space ||
                 key == Key.Back || key == Key.Delete))
            {
                return true;
            }
        }

        var classic = _menuMode() && modifiers == ModifierKeys.None;
        if (key == Key.F6)
        {
            CycleFocus();
            return true;
        }

        if (key == Key.F5 || (classic && key == Key.E))
        {
            _ = LoadMessagesAsync();
            return true;
        }

        if ((modifiers.HasFlag(ModifierKeys.Control) && key == Key.N) || (classic && key == Key.C))
        {
            Compose(null, null, null);
            return true;
        }

        if ((modifiers.HasFlag(ModifierKeys.Control) && key == Key.R) || (classic && key == Key.R))
        {
            Reply();
            return true;
        }

        if (key == Key.Enter && _foldersList?.IsKeyboardFocusWithin == true)
        {
            _ = LoadMessagesAsync();
            return true;
        }

        if (key == Key.Enter && _bodyBox?.IsKeyboardFocusWithin != true)
        {
            _ = ReadSelectedAsync();
            return true;
        }

        if (key == Key.Delete || (classic && key == Key.D))
        {
            _ = DeleteSelectedAsync();
            return true;
        }

        if (classic && key == Key.S)
        {
            SetupAccount();
            return true;
        }

        if ((modifiers.HasFlag(ModifierKeys.Control) && key == Key.F) ||
            (classic && key == Key.F))
        {
            SearchMail();
            return true;
        }

        if ((modifiers.HasFlag(ModifierKeys.Control) && key == Key.A) ||
            (classic && key == Key.A))
        {
            _ = SaveAttachmentsAsync();
            return true;
        }

        return false;
    }

    private void MoveViewLine(int delta)
    {
        if (_bodyBox is null || _bodyBox.LineCount == 0)
        {
            return;
        }

        var current = _bodyBox.GetLineIndexFromCharacterIndex(_bodyBox.CaretIndex);
        var target = delta == int.MinValue ? 0
            : delta == int.MaxValue ? _bodyBox.LineCount - 1
            : Math.Clamp(current + delta, 0, _bodyBox.LineCount - 1);
        var start = _bodyBox.GetCharacterIndexFromLineIndex(target);
        _bodyBox.CaretIndex = start;
        _bodyBox.ScrollToLine(target);
        var line = _bodyBox.GetLineText(target).Trim();
        _announce(string.IsNullOrWhiteSpace(line) ? "Blank line." : line);
    }

    private void CycleFocus()
    {
        if (_foldersList?.IsKeyboardFocusWithin == true)
        {
            _messagesList?.Focus();
            _announce("Messages.");
        }
        else if (_messagesList?.IsKeyboardFocusWithin == true)
        {
            _bodyBox?.Focus();
            _announce("Message text.");
        }
        else
        {
            _foldersList?.Focus();
            _announce("Folders.");
        }
    }

    private async System.Threading.Tasks.Task LoadFoldersAsync()
    {
        if (_service is null || _busy)
        {
            return;
        }

        _busy = true;
        SetStatus($"Connecting to {_account!.Email}...");
        try
        {
            _folders = await _service.GetFoldersAsync();
            if (_foldersList is not null)
            {
                _foldersList.ItemsSource = _folders.Select(f => f.Name).ToList();
                _foldersList.SelectedIndex = 0;
            }

            _busy = false;
            await LoadMessagesAsync();
        }
        catch (Exception ex)
        {
            _busy = false;
            SetStatus($"Could not connect. {ex.Message}");
            _announce($"Could not connect to mail. {ex.Message} " +
                      "Press S in Classic mode, or check your app password in setup.");
            _foldersList?.Focus();
        }
    }

    private async System.Threading.Tasks.Task LoadMessagesAsync()
    {
        if (_service is null || _busy || _folders.Count == 0)
        {
            return;
        }

        var folder = _folders[Math.Max(0, _foldersList?.SelectedIndex ?? 0)];
        _busy = true;
        SetStatus($"Loading {folder.Name}...");
        try
        {
            _messages = await _service.GetMessagesAsync(folder.FullName, _getSettings?.Invoke().MailMessagesPerFolder ?? 50);
            if (_messagesList is not null)
            {
                _messagesList.ItemsSource = _messages
                    .Select(m => $"{(m.Seen ? "" : "Unread. ")}{m.From}. {m.Subject}. {m.Date}{(m.HasAttachments ? ". Has attachments" : "")}")
                    .ToList();
                _messagesList.SelectedIndex = _messages.Count > 0 ? 0 : -1;
                _messagesList.Focus();
            }

            var unread = _messages.Count(m => !m.Seen);
            var prompt = _menuMode()
                ? " C compose, R reply, A save attachments, F search, D delete, E refresh, Enter read, F6 folders and message text."
                : " Control N compose, Control R reply, Control A save attachments, Control F search, Delete deletes, F5 refresh, Enter read.";
            SetStatus($"{folder.Name}. {_messages.Count} messages, {unread} unread.");
            _announce($"{folder.Name}. {_messages.Count} messages, {unread} unread.{prompt}");
        }
        catch (Exception ex)
        {
            SetStatus($"Could not load messages. {ex.Message}");
            _announce($"Could not load messages. {ex.Message}");
        }
        finally
        {
            _busy = false;
        }
    }

    private async System.Threading.Tasks.Task ReadSelectedAsync()
    {
        if (_service is null || _busy)
        {
            return;
        }

        var index = _messagesList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _messages.Count)
        {
            return;
        }

        _busy = true;
        try
        {
            var (from, subject, body, attachments) = await _service.ReadMessageAsync(_messages[index].Id);
            _viewMode = true;
            if (_bodyBox is not null)
            {
                var attachmentLine = attachments.Count == 0
                    ? ""
                    : $"\r\nAttachments: {string.Join(", ", attachments.Select(a => a.FileName))}. Press Control A, or A in Classic mode, to save them.";
                _bodyBox.Text = $"From: {from}\r\nSubject: {subject}{attachmentLine}\r\n\r\n{body}";
                _bodyBox.Focus();
                _bodyBox.CaretIndex = 0;
                _bodyBox.ScrollToHome();
            }

            var attachmentNote = attachments.Count == 0
                ? ""
                : $" {attachments.Count} attachment{(attachments.Count == 1 ? "" : "s")}: {string.Join(", ", attachments.Select(a => a.FileName))}. Control A saves them.";
            _announce($"Message from {from}. Subject: {subject}.{attachmentNote} Message text focused. " +
                      "View mode: use the arrow keys to read it line by line, Control V for edit mode, F6 back to messages.");
        }
        catch (Exception ex)
        {
            _announce($"Could not read that message. {ex.Message}");
        }
        finally
        {
            _busy = false;
        }
    }

    private async System.Threading.Tasks.Task DeleteSelectedAsync()
    {
        if (_service is null || _busy)
        {
            return;
        }

        var index = _messagesList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _messages.Count)
        {
            return;
        }

        if ((_getSettings?.Invoke().MailConfirmDelete ?? true) && !_confirmingDelete)
        {
            _confirmingDelete = true;
            _announce($"Delete message from {_messages[index].From}, {_messages[index].Subject}? " +
                      "Press Delete again to confirm.");
            return;
        }

        _confirmingDelete = false;
        _busy = true;
        try
        {
            await _service.DeleteMessageAsync(_messages[index].Id);
            _announce("Message deleted.");
            _busy = false;
            await LoadMessagesAsync();
        }
        catch (Exception ex)
        {
            _busy = false;
            _announce($"Could not delete. {ex.Message}");
        }
    }

    private void Reply()
    {
        var index = _messagesList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _messages.Count)
        {
            _announce("Select a message first, then reply.");
            return;
        }

        var message = _messages[index];
        Compose(message.From, "Re: " + message.Subject, null);
    }

    private void Compose(string? to, string? subject, string? body)
    {
        var dialog = new MailComposeDialog(to ?? "", subject ?? "", body ?? "");
        if (dialog.ShowDialog() != true)
        {
            _announce("Compose cancelled.");
            _messagesList?.Focus();
            return;
        }

        _ = SendAsync(dialog.To, dialog.Subject, dialog.Body, dialog.AttachmentPaths);
    }

    private async System.Threading.Tasks.Task SendAsync(string to, string subject, string body,
        List<string>? attachmentPaths = null)
    {
        if (_service is null)
        {
            return;
        }

        SetStatus($"Sending to {to}...");
        try
        {
            await _service.SendAsync(to, subject, body, attachmentPaths);
            SetStatus($"Message sent to {to}.");
            _announce($"Message sent to {to}.");
        }
        catch (Exception ex)
        {
            SetStatus($"Could not send. {ex.Message}");
            _announce($"Could not send the message. {ex.Message}");
        }

        _messagesList?.Focus();
    }

    private async System.Threading.Tasks.Task SaveAttachmentsAsync()
    {
        if (_service is null || _busy)
        {
            return;
        }

        var index = _messagesList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _messages.Count)
        {
            _announce("Select a message first, then save its attachments.");
            return;
        }

        if (!_messages[index].HasAttachments)
        {
            _announce("That message has no attachments.");
            return;
        }

        _busy = true;
        try
        {
            var folder = System.IO.Path.Combine(
                LocalDocuments.Folder, "Mail Attachments");
            var saved = await _service.SaveAttachmentsAsync(_messages[index].Id, folder);
            _announce(saved.Count == 0
                ? "No attachments were saved."
                : $"Saved {saved.Count} attachment{(saved.Count == 1 ? "" : "s")} to Documents, BrailleMER files, Mail Attachments: {string.Join(", ", saved)}");
        }
        catch (Exception ex)
        {
            _announce($"Could not save attachments. {ex.Message}");
        }
        finally
        {
            _busy = false;
        }
    }

    private void SearchMail()
    {
        var dialog = new MailSearchDialog();
        if (dialog.ShowDialog() != true ||
            string.IsNullOrWhiteSpace(dialog.Query))
        {
            _announce("Search cancelled.");
            _messagesList?.Focus();
            return;
        }

        _ = SearchAsync(dialog.Query.Trim());
    }

    private async System.Threading.Tasks.Task SearchAsync(string query)
    {
        if (_service is null || _busy || _folders.Count == 0)
        {
            return;
        }

        var folder = _folders[Math.Max(0, _foldersList?.SelectedIndex ?? 0)];
        _busy = true;
        SetStatus($"Searching {folder.Name} for {query}...");
        _announce($"Searching {folder.Name} for {query}.");
        try
        {
            _messages = await _service.SearchMessagesAsync(folder.FullName, query, _getSettings?.Invoke().MailMessagesPerFolder ?? 50);
            if (_messagesList is not null)
            {
                _messagesList.ItemsSource = _messages
                    .Select(m => $"{(m.Seen ? "" : "Unread. ")}{m.From}. {m.Subject}. {m.Date}{(m.HasAttachments ? ". Has attachments" : "")}")
                    .ToList();
                _messagesList.SelectedIndex = _messages.Count > 0 ? 0 : -1;
                _messagesList.Focus();
            }

            SetStatus($"Search {folder.Name} for {query}: {_messages.Count} messages.");
            _announce(_messages.Count == 0
                ? $"No messages in {folder.Name} match {query}. F5 shows the folder again."
                : $"{_messages.Count} message{(_messages.Count == 1 ? "" : "s")} in {folder.Name} match {query}. Enter reads one, F5 shows the folder again.");
        }
        catch (Exception ex)
        {
            SetStatus($"Search failed. {ex.Message}");
            _announce($"Search failed. {ex.Message}");
        }
        finally
        {
            _busy = false;
        }
    }

    private void SetupAccount()
    {
        var dialog = new MailSetupDialog(_account?.Email ?? "");
        if (dialog.ShowDialog() != true)
        {
            _announce("Setup cancelled.");
            return;
        }

        var (imap, smtp) = MailAccount.PresetFor(dialog.Email);
        _account = new MailAccount
        {
            Email = dialog.Email.Trim(),
            ImapHost = string.IsNullOrWhiteSpace(dialog.ImapHost) ? imap : dialog.ImapHost.Trim(),
            SmtpHost = string.IsNullOrWhiteSpace(dialog.SmtpHost) ? smtp : dialog.SmtpHost.Trim(),
            Password = dialog.Password
        };
        _account.Save();
        _service = new MailService(_account);
        _announce("Mail account saved. Connecting.");
        _ = LoadFoldersAsync();
    }

    private void SetStatus(string text)
    {
        if (_statusText is not null)
        {
            _statusText.Text = text;
        }
    }

    private void ShowMailSettings()
    {
        if (_getSettings == null || _updateSettings == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "Mail Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Messages loaded per folder",
                    Choices = new[] { "25", "50", "100" },
                    GetValue = () => _getSettings().MailMessagesPerFolder.ToString(),
                    SetValue = value => _updateSettings(s => s.MailMessagesPerFolder = int.Parse(value))
                },
                new AppletSettingOption
                {
                    Label = "Confirm before deleting a message",
                    Choices = new[] { "On", "Off" },
                    GetValue = () => _getSettings().MailConfirmDelete ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.MailConfirmDelete = value == "On")
                }
            },
            _announce);
        _messagesList?.Focus();
    }
}
