using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

// My Passwords Notebook (Kenneth, 2026-12-28): passwords
// kept in one notebook, encrypted on this computer with
// the person's own master password. Local only, no
// account, no server. Plain limit, stated before the
// first master password is set: if the master password
// is forgotten, the notebook cannot be opened by anyone,
// and there is no recovery road. The encrypted file lives
// in Documents\BrailleMER files\Passwords Notebook;
// removing the app keeps it, like every small app's data.
public partial class PasswordsNotebookMainWindow : Window
{
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "BrailleMER files", "Passwords Notebook");
    private List<PasswordEntry> _entries = new();
    private string? _masterPassword;
    private bool _loading;
    private readonly DispatcherTimer _idleTimer = new()
    {
        Interval = TimeSpan.FromMinutes(5)
    };

    public PasswordsNotebookMainWindow()
    {
        InitializeComponent();
        _idleTimer.Tick += (_, _) =>
        {
            if (_masterPassword is not null)
            {
                Lock();
                Announce("My Passwords Notebook locked itself after 5 quiet minutes. Type your master password to unlock.");
            }
        };
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewMouseDown += (_, _) => RestartIdleTimer();
        Loaded += (_, _) => ShowLock();
    }

    private string VaultPath => Path.Combine(_folder, "notebook.vault.json");
    private bool VaultExists => File.Exists(VaultPath);
    private PasswordEntry? Selected => EntryList.SelectedItem as PasswordEntry;

    private void RestartIdleTimer()
    {
        if (_masterPassword is null) return;
        _idleTimer.Stop();
        _idleTimer.Start();
    }

    private void ShowLock()
    {
        _masterPassword = null;
        _entries = new();
        _idleTimer.Stop();
        EntriesPanel.Visibility = Visibility.Collapsed;
        LockPanel.Visibility = Visibility.Visible;
        MasterBox.Password = "";
        ConfirmBox.Password = "";
        if (VaultExists)
        {
            LockHeading.Text = "My Passwords Notebook is locked.";
            LockNote.Text = "Type your master password, then press Enter.";
            ConfirmPanel.Visibility = Visibility.Collapsed;
            UnlockButton.Content = "Unlock";
            AutomationProperties.SetName(UnlockButton, "Unlock");
            Announce("My Passwords Notebook is locked. Type your master password, then press Enter.");
        }
        else
        {
            LockHeading.Text = "Set up My Passwords Notebook.";
            LockNote.Text =
                "Choose a master password and type it twice. It locks this notebook on this computer. " +
                "Plain limit: if you forget the master password, the notebook cannot be opened by anyone, " +
                "and there is no recovery road. There is no account and nothing leaves this computer.";
            ConfirmPanel.Visibility = Visibility.Visible;
            UnlockButton.Content = "Create Notebook";
            AutomationProperties.SetName(UnlockButton, "Create Notebook");
            Announce("Set up My Passwords Notebook. Choose a master password and type it twice. If you forget it, the notebook cannot be opened by anyone. There is no recovery road.");
        }
        MasterBox.Focus();
    }

    private void OnUnlock(object sender, RoutedEventArgs e)
    {
        var master = MasterBox.Password;
        if (string.IsNullOrEmpty(master))
        {
            Announce("Type your master password first.");
            MasterBox.Focus();
            return;
        }
        if (!VaultExists)
        {
            if (master.Length < 8)
            {
                Announce("That master password is too short. Use at least 8 characters.");
                MasterBox.Focus();
                return;
            }
            if (master != ConfirmBox.Password)
            {
                Announce("The two master passwords do not match. Type them again.");
                ConfirmBox.Password = "";
                MasterBox.Focus();
                return;
            }
            _masterPassword = master;
            _entries = new();
            Persist();
            ShowEntries("Notebook created and unlocked. No entries yet. Control N to add one.");
            return;
        }
        var plain = PasswordVaultCrypto.TryDecrypt(
            File.ReadAllText(VaultPath), master);
        if (plain is null)
        {
            MasterBox.Password = "";
            Announce("That master password did not open the notebook. Try again.");
            MasterBox.Focus();
            return;
        }
        _masterPassword = master;
        try
        {
            _entries = JsonSerializer.Deserialize<List<PasswordEntry>>(plain) ?? new();
        }
        catch { _entries = new(); }
        ShowEntries(_entries.Count == 0
            ? "Unlocked. No entries yet. Control N to add one."
            : $"Unlocked. {_entries.Count} entr{(_entries.Count == 1 ? "y" : "ies")}. Up and Down to choose, Control Shift C copies the password, Control N to add.");
    }

    private void ShowEntries(string announcement)
    {
        LockPanel.Visibility = Visibility.Collapsed;
        EntriesPanel.Visibility = Visibility.Visible;
        MasterBox.Password = "";
        ConfirmBox.Password = "";
        RefreshList(0);
        EntryList.Focus();
        RestartIdleTimer();
        Announce(announcement);
    }

    private void Lock()
    {
        // Clear anything readable before the lock screen.
        NameBox.Text = ""; UsernameBox.Text = "";
        PasswordBox.Password = ""; PasswordTextBox.Text = "";
        WebsiteBox.Text = ""; NoteBox.Text = "";
        RevealBox.IsChecked = false;
        ShowLock();
    }

    private void OnLock(object sender, RoutedEventArgs e)
    {
        if (_masterPassword is null)
        {
            Announce("The notebook is already locked.");
            return;
        }
        Lock();
    }

    private void RefreshList(int select)
    {
        _loading = true;
        EntryList.ItemsSource = null;
        EntryList.ItemsSource = _entries;
        if (_entries.Count > 0)
            EntryList.SelectedIndex = Math.Clamp(select, 0, _entries.Count - 1);
        _loading = false;
        ShowSelected();
    }

    private string CurrentPassword =>
        RevealBox.IsChecked == true ? PasswordTextBox.Text : PasswordBox.Password;

    private void ShowSelected()
    {
        var entry = Selected;
        NameBox.Text = entry?.Name ?? "";
        UsernameBox.Text = entry?.Username ?? "";
        PasswordBox.Password = entry?.Password ?? "";
        PasswordTextBox.Text = entry?.Password ?? "";
        WebsiteBox.Text = entry?.Website ?? "";
        NoteBox.Text = entry?.Note ?? "";
    }

    private bool ApplyFields()
    {
        var entry = Selected;
        if (entry is null) { Announce("No entry selected. Control N to add one."); return false; }
        entry.Name = NameBox.Text.Trim();
        entry.Username = UsernameBox.Text.Trim();
        entry.Password = CurrentPassword;
        entry.Website = WebsiteBox.Text.Trim();
        entry.Note = NoteBox.Text.Trim();
        return true;
    }

    private void Persist()
    {
        if (_masterPassword is null) return;
        Directory.CreateDirectory(_folder);
        var plain = JsonSerializer.Serialize(_entries);
        File.WriteAllText(VaultPath,
            PasswordVaultCrypto.Encrypt(plain, _masterPassword));
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    { if (!_loading) ShowSelected(); }

    private void OnRevealChanged(object sender, RoutedEventArgs e)
    {
        if (RevealBox.IsChecked == true)
        {
            PasswordTextBox.Text = PasswordBox.Password;
            PasswordBox.Visibility = Visibility.Collapsed;
            PasswordTextBox.Visibility = Visibility.Visible;
        }
        else
        {
            PasswordBox.Password = PasswordTextBox.Text;
            PasswordTextBox.Text = "";
            PasswordTextBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Visible;
        }
    }

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        if (_masterPassword is null) { Announce("Unlock the notebook first."); return; }
        var entry = new PasswordEntry { Name = "New entry" };
        _entries.Add(entry); Persist(); RefreshList(_entries.Count - 1);
        NameBox.Focus(); NameBox.SelectAll();
        Announce("New entry. Type its name, Tab for user name, password, website, and note, Control S to save.");
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (_masterPassword is null) { Announce("Unlock the notebook first."); return; }
        if (!ApplyFields()) return;
        var index = EntryList.SelectedIndex; Persist(); RefreshList(index);
        Announce($"Saved {Selected?.DisplayName}. The notebook file stays encrypted.");
    }

    private void OnCopyPassword(object sender, RoutedEventArgs e)
    {
        var entry = Selected;
        if (_masterPassword is null || entry is null)
        { Announce("No entry selected."); return; }
        if (!ApplyFields()) return;
        Persist();
        Clipboard.SetText(entry.Password);
        Announce($"Password for {entry.DisplayName} copied. Paste it where you need it, then copy something else to clear it from the clipboard.");
    }

    private void OnCopyUsername(object sender, RoutedEventArgs e)
    {
        var entry = Selected;
        if (_masterPassword is null || entry is null)
        { Announce("No entry selected."); return; }
        if (!ApplyFields()) return;
        Persist();
        Clipboard.SetText(entry.Username);
        Announce($"User name for {entry.DisplayName} copied.");
    }

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        var entry = Selected;
        if (_masterPassword is null || entry is null)
        { Announce("No entry selected."); return; }
        if (MessageBox.Show($"Remove {entry.DisplayName} from the notebook?", "My Passwords Notebook",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var index = EntryList.SelectedIndex; _entries.Remove(entry); Persist(); RefreshList(index);
        EntryList.Focus(); Announce($"Removed {entry.DisplayName}.");
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    private void OnHelp(object sender, RoutedEventArgs e) => MessageBox.Show(
        "My Passwords Notebook keeps passwords in one notebook, encrypted on this computer with your master password. Local only: no account, no server, nothing leaves this computer.\n\n" +
        "Plain limit: if you forget the master password, the notebook cannot be opened by anyone, and there is no recovery road.\n\n" +
        "Unlock with your master password and Enter. Up and Down choose an entry; the list never speaks the password. Tab moves through name, user name, password, website, and note. Show password reveals it in the field. Control N add an entry. Control S save. Control Shift C copy the password. Control Shift U copy the user name. Delete key on the list removes, with a question first. Control L locks the notebook now; it also locks itself after 5 quiet minutes. F1 help. Escape closes.\n\n" +
        "The encrypted notebook file lives in Documents, BrailleMER files, Passwords Notebook. Removing the app keeps that file.",
        "My Passwords Notebook help", MessageBoxButton.OK, MessageBoxImage.Information);

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        RestartIdleTimer();
        var control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (_masterPassword is null)
        {
            if (e.Key == Key.Enter) { OnUnlock(sender, e); e.Handled = true; }
            else if (e.Key == Key.F1) { OnHelp(sender, e); e.Handled = true; }
            else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            return;
        }
        if (control && e.Key == Key.N) { OnAdd(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.S) { OnSave(sender, e); e.Handled = true; }
        else if (control && shift && e.Key == Key.C) { OnCopyPassword(sender, e); e.Handled = true; }
        else if (control && shift && e.Key == Key.U) { OnCopyUsername(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.L) { OnLock(sender, e); e.Handled = true; }
        else if (e.Key == Key.F1) { OnHelp(sender, e); e.Handled = true; }
        else if (e.Key == Key.Delete && EntryList.IsKeyboardFocusWithin) { OnRemove(sender, e); e.Handled = true; }
        else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        var peer = FrameworkElementAutomationPeer.FromElement(AnnouncementText)
                   ?? FrameworkElementAutomationPeer.CreatePeerForElement(AnnouncementText);
        peer?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted,
            AutomationNotificationProcessing.ImportantMostRecent, message, "PasswordsNotebookAnnouncement");
    }
}
