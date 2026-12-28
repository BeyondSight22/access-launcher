using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// The Travel Desk (Kenneth, 2026-12-28): plan a trip
// offline, an Uber across town or a vacation across the
// country. The desk does not book; booking stays in the
// app the person books with. Export writes the exact
// words to a text file in Documents\\BrailleMER files to
// carry to the phone. No online connection needed.
public partial class TravelDeskMainWindow : Window
{
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "BrailleMER files", "Travel Desk");
    private List<TripPlan> _trips = new();
    private bool _loading;

    public TravelDeskMainWindow()
    {
        InitializeComponent();
        Load();
        Loaded += (_, _) =>
        {
            TripList.Focus();
            Announce(_trips.Count == 0
                ? "The Travel Desk. No trips yet. Control N for a new trip."
                : $"The Travel Desk. {_trips.Count} trip{(_trips.Count == 1 ? "" : "s")}. Up and Down to choose, Tab to edit, Control S to save.");
        };
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private string DataPath => Path.Combine(_folder, "trips.json");
    private TripPlan? Selected => TripList.SelectedItem as TripPlan;

    private void Load()
    {
        try
        {
            if (File.Exists(DataPath))
                _trips = JsonSerializer.Deserialize<List<TripPlan>>(File.ReadAllText(DataPath)) ?? new();
        }
        catch { _trips = new(); }
        RefreshList(0);
    }

    private void RefreshList(int select)
    {
        _loading = true;
        TripList.ItemsSource = null;
        TripList.ItemsSource = _trips;
        if (_trips.Count > 0)
            TripList.SelectedIndex = Math.Clamp(select, 0, _trips.Count - 1);
        _loading = false;
        ShowSelected();
    }

    private void ShowSelected()
    {
        var t = Selected;
        TitleBox.Text = t?.Title ?? ""; DestinationBox.Text = t?.Destination ?? "";
        DateBox.Text = t?.Date ?? ""; TimeBox.Text = t?.Time ?? "";
        TransportBox.Text = t?.Transport ?? ""; HotelBox.Text = t?.Hotel ?? "";
        NotesBox.Text = t?.Notes ?? ""; ExactWordsBox.Text = t?.ExactWords ?? "";
    }

    private bool ApplyFields()
    {
        var t = Selected;
        if (t is null) { Announce("No trip selected. Control N for a new trip."); return false; }
        t.Title = TitleBox.Text.Trim(); t.Destination = DestinationBox.Text.Trim();
        t.Date = DateBox.Text.Trim(); t.Time = TimeBox.Text.Trim();
        t.Transport = TransportBox.Text.Trim(); t.Hotel = HotelBox.Text.Trim();
        t.Notes = NotesBox.Text.Trim(); t.ExactWords = ExactWordsBox.Text.Trim();
        return true;
    }

    private void Persist()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(DataPath, JsonSerializer.Serialize(_trips,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    { if (!_loading) ShowSelected(); }

    private void OnNew(object sender, RoutedEventArgs e)
    {
        var trip = new TripPlan { Title = "New trip" };
        _trips.Add(trip); Persist(); RefreshList(_trips.Count - 1);
        TitleBox.Focus(); TitleBox.SelectAll();
        Announce("New trip. Type a title, Tab through the fields, Control S to save.");
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (!ApplyFields()) return;
        var index = TripList.SelectedIndex; Persist(); RefreshList(index);
        Announce($"Saved {Selected?.DisplayName}.");
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        var t = Selected;
        if (t is null) { Announce("No trip selected."); return; }
        if (MessageBox.Show($"Delete {t.DisplayName}?", "The Travel Desk",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var index = TripList.SelectedIndex; _trips.Remove(t); Persist(); RefreshList(index);
        TripList.Focus(); Announce($"Deleted {t.DisplayName}.");
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        if (!ApplyFields()) return;
        Persist();
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, TripPlan.SafeFileName(Selected!.DisplayName) + ".txt");
        File.WriteAllText(path, Selected.ToTextFile());
        Announce($"Exported {Path.GetFileName(path)} to Documents, BrailleMER files, Travel Desk. Send that text file to your phone.");
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        if (!ApplyFields()) return;
        Clipboard.SetText(Selected!.ToTextFile());
        Announce("Trip text copied. Paste it anywhere, including a message to your phone.");
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    private void OnHelp(object sender, RoutedEventArgs e) => MessageBox.Show(
        "The Travel Desk plans trips offline. Booking is done in the app you book with, like Uber or an airline; the exact words you need go in the Exact words field.\n\n" +
        "Up and Down choose a trip. Tab moves through fields. Control N new trip. Control S save. Delete key on the list deletes, with a question first. Control E export a text file for your phone. Control Shift C copy trip text. F1 help. Escape closes.\n\n" +
        "Trips and exported text files live in Documents, BrailleMER files, Travel Desk.",
        "The Travel Desk help", MessageBoxButton.OK, MessageBoxImage.Information);

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (control && e.Key == Key.N) { OnNew(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.S) { OnSave(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.E) { OnExport(sender, e); e.Handled = true; }
        else if (control && shift && e.Key == Key.C) { OnCopy(sender, e); e.Handled = true; }
        else if (e.Key == Key.F1) { OnHelp(sender, e); e.Handled = true; }
        else if (e.Key == Key.Delete && TripList.IsKeyboardFocusWithin) { OnDelete(sender, e); e.Handled = true; }
        else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        var peer = FrameworkElementAutomationPeer.FromElement(AnnouncementText)
                   ?? FrameworkElementAutomationPeer.CreatePeerForElement(AnnouncementText);
        peer?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted,
            AutomationNotificationProcessing.ImportantMostRecent, message, "TravelDeskAnnouncement");
    }
}
