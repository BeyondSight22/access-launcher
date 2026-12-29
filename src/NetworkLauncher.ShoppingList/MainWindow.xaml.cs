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

// My Shopping List (Kenneth, 2026-12-28): add items with
// quantities, check them off as you get them, remove them,
// and export one plain text file to carry to the phone.
// Offline; the list lives in Documents\BrailleMER files.
public partial class ShoppingListMainWindow : Window
{
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "BrailleMER files", "Shopping List");
    private List<ShoppingItem> _items = new();
    private bool _loading;

    public ShoppingListMainWindow()
    {
        InitializeComponent();
        Load();
        Loaded += (_, _) =>
        {
            ItemList.Focus();
            Announce(_items.Count == 0
                ? "My Shopping List. No items yet. Control N to add an item."
                : $"My Shopping List. {_items.Count} item{(_items.Count == 1 ? "" : "s")}, {_items.Count(i => !i.Checked)} still to get. Up and Down to choose, Space to check off, Control N to add.");
        };
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private string DataPath => Path.Combine(_folder, "shopping-list.json");
    private ShoppingItem? Selected => ItemList.SelectedItem as ShoppingItem;

    private void Load()
    {
        try
        {
            if (File.Exists(DataPath))
                _items = JsonSerializer.Deserialize<List<ShoppingItem>>(File.ReadAllText(DataPath)) ?? new();
        }
        catch { _items = new(); }
        RefreshList(0);
    }

    private void RefreshList(int select)
    {
        _loading = true;
        ItemList.ItemsSource = null;
        ItemList.ItemsSource = _items;
        if (_items.Count > 0)
            ItemList.SelectedIndex = Math.Clamp(select, 0, _items.Count - 1);
        _loading = false;
        ShowSelected();
    }

    private void ShowSelected()
    {
        var item = Selected;
        NameBox.Text = item?.Name ?? "";
        QuantityBox.Text = item?.Quantity ?? "";
        NoteBox.Text = item?.Note ?? "";
        CheckedBox.IsChecked = item?.Checked ?? false;
    }

    private bool ApplyFields()
    {
        var item = Selected;
        if (item is null) { Announce("No item selected. Control N to add an item."); return false; }
        item.Name = NameBox.Text.Trim();
        item.Quantity = QuantityBox.Text.Trim();
        item.Note = NoteBox.Text.Trim();
        item.Checked = CheckedBox.IsChecked == true;
        return true;
    }

    private void Persist()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(DataPath, JsonSerializer.Serialize(_items,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    { if (!_loading) ShowSelected(); }

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        var item = new ShoppingItem { Name = "New item", Quantity = "1" };
        _items.Add(item); Persist(); RefreshList(_items.Count - 1);
        NameBox.Focus(); NameBox.SelectAll();
        Announce("New item. Type what you need, Tab for quantity and note, Control S to save.");
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (!ApplyFields()) return;
        var index = ItemList.SelectedIndex; Persist(); RefreshList(index);
        Announce($"Saved {Selected}.");
    }

    private void OnToggleChecked(object sender, RoutedEventArgs e)
    {
        var item = Selected;
        if (item is null) { Announce("No item selected."); return; }
        if (!ApplyFields()) return;
        item.Checked = !item.Checked;
        var index = ItemList.SelectedIndex; Persist(); RefreshList(index);
        ItemList.Focus();
        Announce(item.Checked
            ? $"Checked {item.DisplayName}. Already got it."
            : $"Unchecked {item.DisplayName}. Still to get.");
    }

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        var item = Selected;
        if (item is null) { Announce("No item selected."); return; }
        if (MessageBox.Show($"Remove {item.DisplayName} from the list?", "My Shopping List",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var index = ItemList.SelectedIndex; _items.Remove(item); Persist(); RefreshList(index);
        ItemList.Focus(); Announce($"Removed {item.DisplayName}.");
    }

    private void OnRemoveChecked(object sender, RoutedEventArgs e)
    {
        var checkedCount = _items.Count(i => i.Checked);
        if (checkedCount == 0) { Announce("No checked items to remove."); return; }
        if (MessageBox.Show($"Remove {checkedCount} checked item{(checkedCount == 1 ? "" : "s")}?",
                "My Shopping List", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _items.RemoveAll(i => i.Checked); Persist(); RefreshList(0);
        ItemList.Focus();
        Announce($"Removed {checkedCount} checked item{(checkedCount == 1 ? "" : "s")}. {_items.Count} left on the list.");
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        if (_items.Count > 0 && !ApplyFields()) return;
        Persist();
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "Shopping List.txt");
        File.WriteAllText(path, ShoppingListText.ToTextFile(_items));
        Announce("Exported Shopping List.txt to Documents, BrailleMER files, Shopping List. Send that text file to your phone.");
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        if (_items.Count > 0 && !ApplyFields()) return;
        Clipboard.SetText(ShoppingListText.ToTextFile(_items));
        Announce("List text copied. Paste it anywhere, including a message to your phone.");
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    private void OnHelp(object sender, RoutedEventArgs e) => MessageBox.Show(
        "My Shopping List keeps what you need to buy. Add items with quantities, check them off as you get them, and carry the list to your phone as a plain text file.\n\n" +
        "Up and Down choose an item. Space or Enter on the list checks it off or unchecks it. Tab moves through item, quantity, and note. Control N add an item. Control S save. Delete key on the list removes, with a question first. Control E export a text file for your phone. Control Shift C copy list text. F1 help. Escape closes.\n\n" +
        "The list and the exported text file live in Documents, BrailleMER files, Shopping List.",
        "My Shopping List help", MessageBoxButton.OK, MessageBoxImage.Information);

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (control && e.Key == Key.N) { OnAdd(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.S) { OnSave(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.E) { OnExport(sender, e); e.Handled = true; }
        else if (control && shift && e.Key == Key.C) { OnCopy(sender, e); e.Handled = true; }
        else if (e.Key == Key.F1) { OnHelp(sender, e); e.Handled = true; }
        else if ((e.Key == Key.Space || e.Key == Key.Enter) && ItemList.IsKeyboardFocusWithin)
        { OnToggleChecked(sender, e); e.Handled = true; }
        else if (e.Key == Key.Delete && ItemList.IsKeyboardFocusWithin) { OnRemove(sender, e); e.Handled = true; }
        else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        var peer = FrameworkElementAutomationPeer.FromElement(AnnouncementText)
                   ?? FrameworkElementAutomationPeer.CreatePeerForElement(AnnouncementText);
        peer?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted,
            AutomationNotificationProcessing.ImportantMostRecent, message, "ShoppingListAnnouncement");
    }
}
