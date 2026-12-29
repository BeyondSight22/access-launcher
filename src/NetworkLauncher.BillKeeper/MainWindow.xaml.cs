using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// The Bill Keeper (Kenneth, 2026-12-28): keep track of
// bills, amounts, and due words, mark them paid, and carry
// the list to the phone as plain text. Offline; it does
// not pay anything or talk to a bank. Data lives in
// Documents\BrailleMER files\Bill Keeper.
public partial class BillKeeperMainWindow : Window
{
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "BrailleMER files", "Bill Keeper");
    private List<BillEntry> _bills = new();
    private bool _loading;

    public BillKeeperMainWindow()
    {
        InitializeComponent();
        Load();
        Loaded += (_, _) =>
        {
            BillList.Focus();
            Announce(_bills.Count == 0
                ? "The Bill Keeper. No bills yet. Control N to add a bill."
                : $"The Bill Keeper. {BillKeeperText.Summary(_bills)} Up and Down to choose, Space to mark paid, Control N to add.");
        };
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private string DataPath => Path.Combine(_folder, "bills.json");
    private BillEntry? Selected => BillList.SelectedItem as BillEntry;

    private void Load()
    {
        try
        {
            if (File.Exists(DataPath))
                _bills = JsonSerializer.Deserialize<List<BillEntry>>(File.ReadAllText(DataPath)) ?? new();
        }
        catch { _bills = new(); }
        RefreshList(0);
    }

    private void RefreshList(int select)
    {
        _loading = true;
        BillList.ItemsSource = null;
        BillList.ItemsSource = _bills;
        if (_bills.Count > 0)
            BillList.SelectedIndex = Math.Clamp(select, 0, _bills.Count - 1);
        _loading = false;
        ShowSelected();
    }

    private void ShowSelected()
    {
        var bill = Selected;
        NameBox.Text = bill?.Name ?? "";
        AmountBox.Text = bill?.Amount ?? "";
        DueBox.Text = bill?.Due ?? "";
        HowOftenBox.Text = bill?.HowOften ?? "";
        NoteBox.Text = bill?.Note ?? "";
        PaidBox.IsChecked = bill?.Paid ?? false;
    }

    private bool ApplyFields()
    {
        var bill = Selected;
        if (bill is null) { Announce("No bill selected. Control N to add a bill."); return false; }
        bill.Name = NameBox.Text.Trim();
        bill.Amount = AmountBox.Text.Trim();
        bill.Due = DueBox.Text.Trim();
        bill.HowOften = HowOftenBox.Text.Trim();
        bill.Note = NoteBox.Text.Trim();
        bill.Paid = PaidBox.IsChecked == true;
        return true;
    }

    private void Persist()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(DataPath, JsonSerializer.Serialize(_bills,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    { if (!_loading) ShowSelected(); }

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        var bill = new BillEntry { Name = "New bill", HowOften = "every month" };
        _bills.Add(bill); Persist(); RefreshList(_bills.Count - 1);
        NameBox.Focus(); NameBox.SelectAll();
        Announce("New bill. Type its name, Tab for amount, due, how often, and note, Control S to save.");
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (!ApplyFields()) return;
        var index = BillList.SelectedIndex; Persist(); RefreshList(index);
        Announce($"Saved {Selected}. {BillKeeperText.Summary(_bills)}");
    }

    private void OnTogglePaid(object sender, RoutedEventArgs e)
    {
        var bill = Selected;
        if (bill is null) { Announce("No bill selected."); return; }
        if (!ApplyFields()) return;
        bill.Paid = !bill.Paid;
        var index = BillList.SelectedIndex; Persist(); RefreshList(index);
        BillList.Focus();
        Announce(bill.Paid
            ? $"Marked {bill.DisplayName} paid. {BillKeeperText.Summary(_bills)}"
            : $"Marked {bill.DisplayName} not paid yet. {BillKeeperText.Summary(_bills)}");
    }

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        var bill = Selected;
        if (bill is null) { Announce("No bill selected."); return; }
        if (MessageBox.Show($"Remove {bill.DisplayName} from The Bill Keeper?", "The Bill Keeper",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var index = BillList.SelectedIndex; _bills.Remove(bill); Persist(); RefreshList(index);
        BillList.Focus(); Announce($"Removed {bill.DisplayName}. {BillKeeperText.Summary(_bills)}");
    }

    private void OnNewRound(object sender, RoutedEventArgs e)
    {
        if (_bills.Count == 0) { Announce("No bills yet."); return; }
        if (MessageBox.Show("Start a new round? Every bill goes back to not paid yet.",
                "The Bill Keeper", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        foreach (var bill in _bills) bill.Paid = false;
        Persist(); RefreshList(BillList.SelectedIndex);
        BillList.Focus();
        Announce($"New round started. {BillKeeperText.Summary(_bills)}");
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        if (_bills.Count > 0 && !ApplyFields()) return;
        Persist();
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "Bills.txt");
        File.WriteAllText(path, BillKeeperText.ToTextFile(_bills));
        Announce("Exported Bills.txt to Documents, BrailleMER files, Bill Keeper. Send that text file to your phone.");
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        if (_bills.Count > 0 && !ApplyFields()) return;
        Clipboard.SetText(BillKeeperText.ToTextFile(_bills));
        Announce("Bills text copied. Paste it anywhere, including a message to your phone.");
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    private void OnHelp(object sender, RoutedEventArgs e) => MessageBox.Show(
        "The Bill Keeper keeps track of your bills: name, amount, due words like the 1st of the month, how often, and a note. Mark each one paid as you pay it. It does not pay anything or talk to a bank.\n\n" +
        "Up and Down choose a bill. Space or Enter on the list marks it paid or not paid. Tab moves through the fields. Control N add a bill. Control S save. Delete key on the list removes, with a question first. Control E export a text file for your phone. Control Shift C copy bills text. F1 help. Escape closes.\n\n" +
        "When a new month starts, Bills menu, Start a New Round puts every bill back to not paid yet.\n\n" +
        "Bills and the exported text file live in Documents, BrailleMER files, Bill Keeper.",
        "The Bill Keeper help", MessageBoxButton.OK, MessageBoxImage.Information);

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (control && e.Key == Key.N) { OnAdd(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.S) { OnSave(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.E) { OnExport(sender, e); e.Handled = true; }
        else if (control && shift && e.Key == Key.C) { OnCopy(sender, e); e.Handled = true; }
        else if (e.Key == Key.F1) { OnHelp(sender, e); e.Handled = true; }
        else if ((e.Key == Key.Space || e.Key == Key.Enter) && BillList.IsKeyboardFocusWithin)
        { OnTogglePaid(sender, e); e.Handled = true; }
        else if (e.Key == Key.Delete && BillList.IsKeyboardFocusWithin) { OnRemove(sender, e); e.Handled = true; }
        else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        var peer = FrameworkElementAutomationPeer.FromElement(AnnouncementText)
                   ?? FrameworkElementAutomationPeer.CreatePeerForElement(AnnouncementText);
        peer?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted,
            AutomationNotificationProcessing.ImportantMostRecent, message, "BillKeeperAnnouncement");
    }
}
