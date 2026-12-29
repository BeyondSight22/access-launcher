using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Weather by Ear (Kenneth, 2026-12-28): plain-words
// weather from Open-Meteo, no account or key. Online
// only: with no connection it says so plainly instead of
// guessing. The place and units are remembered in
// Documents\BrailleMER files\Weather by Ear, and the
// weather is fetched again when the app opens.
public partial class WeatherByEarMainWindow : Window
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "BrailleMER files", "Weather by Ear");
    private bool _celsius;
    private bool _fetching;

    public WeatherByEarMainWindow()
    {
        InitializeComponent();
        LoadSettings();
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(PlaceBox.Text))
            {
                PlaceBox.Focus();
                Announce("Weather by Ear. Type a city or town, then press Enter.");
            }
            else
            {
                ReportBox.Focus();
                await FetchAsync();
            }
        };
    }

    private string SettingsPath => Path.Combine(_folder, "weather.txt");

    private void LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            var lines = File.ReadAllLines(SettingsPath);
            if (lines.Length > 0) PlaceBox.Text = lines[0].Trim();
            _celsius = lines.Length > 1 &&
                       lines[1].Trim().Equals("celsius",
                           StringComparison.OrdinalIgnoreCase);
        }
        catch { /* A bad settings file just means start fresh. */ }
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(SettingsPath,
                PlaceBox.Text.Trim() + "\r\n" +
                (_celsius ? "celsius" : "fahrenheit") + "\r\n");
        }
        catch { /* Remembering is a kindness, not a requirement. */ }
    }

    private async void OnGetWeather(object sender, RoutedEventArgs e) =>
        await FetchAsync();

    private async Task FetchAsync()
    {
        var place = PlaceBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(place))
        {
            Announce("Type a city or town first, then press Enter.");
            PlaceBox.Focus();
            return;
        }
        if (_fetching) return;
        _fetching = true;
        Announce($"Getting weather for {place}.");
        try
        {
            var geoUrl =
                "https://geocoding-api.open-meteo.com/v1/search?name=" +
                Uri.EscapeDataString(place) +
                "&count=1&language=en&format=json";
            var geoJson = await Http.GetStringAsync(geoUrl);
            var found = WeatherByEarText.ParsePlace(geoJson);
            if (found is null)
            {
                Announce($"No place found for {place}. Check the spelling, or add the state, like Austin, Texas.");
                PlaceBox.Focus();
                return;
            }
            var forecastUrl =
                "https://api.open-meteo.com/v1/forecast?latitude=" +
                found.Latitude.ToString(CultureInfo.InvariantCulture) +
                "&longitude=" +
                found.Longitude.ToString(CultureInfo.InvariantCulture) +
                "&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m,wind_direction_10m" +
                "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,sunrise,sunset" +
                "&temperature_unit=" + (_celsius ? "celsius" : "fahrenheit") +
                "&wind_speed_unit=" + (_celsius ? "kmh" : "mph") +
                "&timezone=auto&forecast_days=7";
            var forecastJson = await Http.GetStringAsync(forecastUrl);
            var report = WeatherByEarText.ParseForecast(
                forecastJson, found, _celsius);
            if (report is null)
            {
                Announce("The weather service answered, but the answer could not be read. Try again in a bit.");
                return;
            }
            ReportBox.Text = report;
            SaveSettings();
            ReportBox.Focus();
            ReportBox.CaretIndex = 0;
            var firstLines = report.Split('\n');
            Announce(firstLines.Length > 1
                ? firstLines[0].Trim() + " " + firstLines[1].Trim() +
                  " Arrow down in the report for the week."
                : "Weather ready. Arrow down in the report.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Announce("Weather by Ear needs an online connection, and it could not reach the weather service. Check the connection, then press F5 to try again.");
        }
        catch
        {
            Announce("Something went wrong getting the weather. Press F5 to try again.");
        }
        finally
        {
            _fetching = false;
        }
    }

    private async void OnSwitchUnits(object sender, RoutedEventArgs e)
    {
        _celsius = !_celsius;
        SaveSettings();
        Announce(_celsius
            ? "Units switched to Celsius."
            : "Units switched to Fahrenheit.");
        if (!string.IsNullOrWhiteSpace(PlaceBox.Text))
            await FetchAsync();
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ReportBox.Text))
        {
            Announce("No weather report yet. Get the weather first.");
            return;
        }
        Clipboard.SetText(ReportBox.Text);
        Announce("Weather text copied.");
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    private void OnHelp(object sender, RoutedEventArgs e) => MessageBox.Show(
        "Weather by Ear reads the weather in plain words: right now, today, and the week ahead, from Open-Meteo. No account or key.\n\n" +
        "Plain limit: it needs an online connection. With no connection it says so instead of guessing.\n\n" +
        "Type a city or town and press Enter, or Control G, to get the weather. The report is a text box: arrow down to read it line by line. F5 refreshes. Control U switches Fahrenheit and Celsius. Control Shift C copies the weather text. F1 help. Escape closes.\n\n" +
        "Your place and units are remembered in Documents, BrailleMER files, Weather by Ear, and the weather is fetched again when the app opens.",
        "Weather by Ear help", MessageBoxButton.OK, MessageBoxImage.Information);

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (e.Key == Key.Enter && PlaceBox.IsKeyboardFocusWithin)
        { OnGetWeather(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.G) { OnGetWeather(sender, e); e.Handled = true; }
        else if (e.Key == Key.F5) { OnGetWeather(sender, e); e.Handled = true; }
        else if (control && e.Key == Key.U) { OnSwitchUnits(sender, e); e.Handled = true; }
        else if (control && shift && e.Key == Key.C) { OnCopy(sender, e); e.Handled = true; }
        else if (e.Key == Key.F1) { OnHelp(sender, e); e.Handled = true; }
        else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
    }

    private void Announce(string message)
    {
        AnnouncementText.Text = message;
        var peer = FrameworkElementAutomationPeer.FromElement(AnnouncementText)
                   ?? FrameworkElementAutomationPeer.CreatePeerForElement(AnnouncementText);
        peer?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted,
            AutomationNotificationProcessing.ImportantMostRecent, message, "WeatherByEarAnnouncement");
    }
}
