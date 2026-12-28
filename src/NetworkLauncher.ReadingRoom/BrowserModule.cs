using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace AccessLauncher;

// The Reading Room (Kenneth name, 2026-12-28): browser
// brought back as its own small app, recovered from the old
// Browser applet. Pages load using the Windows WebView2
// (Edge) engine, so NVDA reads the page line by line and
// links can be followed. Plain limit: basic pages and
// links, not a full browser replacement. Heavy video
// and social sites (YouTube etc.) open in the real
// browser instead; this room is for reading pages.
// Bookmarks and
// history stay in the old Browser folder so they restore.
internal sealed class BrowserModule
{
    private readonly Func<bool> _menuMode;
    private readonly Func<ReadingRoomSettings>? _getSettings;
    private readonly Action<Action<ReadingRoomSettings>>? _updateSettings;

    public BrowserModule(
        Func<bool>? menuMode = null,
        Func<ReadingRoomSettings>? getSettings = null,
        Action<Action<ReadingRoomSettings>>? updateSettings = null)
    {
        _menuMode = menuMode ?? (() => false);
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    private static readonly IReadOnlyList<QuickSite> QuickSites =
    [
        new("YouTube (opens in your real browser)", "https://www.youtube.com"),
        new("Google", "https://www.google.com"),
        new("Wikipedia", "https://en.wikipedia.org"),
        new("BARD", "https://nlsbard.loc.gov"),
        new("Bookshare", "https://www.bookshare.org"),
        new("NFB Newsline", "https://nfb.org/programs-services/nfb-newsline")
    ];

    private TextBox? _addressBox;
    private ListBox? _sitesList;
    private TextBlock? _statusText;
    private WebView2? _webView;
    private Action<string> _announce = _ => { };
    private bool _initialized;
    private bool _enteredOnce;
    private string? _pendingUrl;
    private string _listMode = "Quick sites";
    private List<(string Title, string Url)> _listEntries = new();

    private static string BrowserFolder =>
        Path.Combine(LocalDocuments.Folder, "Browser");
    private static string BookmarksPath => Path.Combine(BrowserFolder, "bookmarks.txt");
    private static string HistoryPath => Path.Combine(BrowserFolder, "history.txt");

    public void Enter(
        TextBox addressBox,
        ListBox sitesList,
        TextBlock statusText,
        WebView2 webView,
        Action<string> announce)
    {
        _addressBox = addressBox;
        _sitesList = sitesList;
        _statusText = statusText;
        _webView = webView;
        _announce = announce;
        ShowQuickSites();
        if (!_enteredOnce)
        {
            _enteredOnce = true;
            var startPage = _getSettings?.Invoke().StartPage;
            var startSite = QuickSites.FirstOrDefault(site =>
                site.Name == startPage &&
                !HeavySitePolicy.IsHeavySite(site.Url));
            if (startSite is not null && _webView?.CoreWebView2 is null)
            {
                // WebView2 is still starting; queue the start
                // page so it loads instead of about:blank.
                _pendingUrl = startSite.Url;
                SetStatus($"Loading {startSite.Name}.");
            }
            else if (startSite is not null)
            {
                Navigate(startSite.Url, startSite.Name);
            }
        }

        _ = EnsureInitializedAsync();
        if (_webView?.CoreWebView2 is not null)
        {
            _webView.Focus();
            _announce($"The Reading Room. {PageTitle()}");
        }
        else
        {
            _sitesList?.Focus();
            SetStatus("The Reading Room. Choose a quick site and press Enter, or press Control L and type an address.");
        }
    }

    public void RestoreFocus()
    {
        if (_webView?.CoreWebView2 is not null)
        {
            _webView.Focus();
        }
        else
        {
            _sitesList?.Focus();
        }
    }

    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if ((key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control)) ||
            (_menuMode() && key == Key.O && modifiers == ModifierKeys.None &&
             _addressBox?.IsKeyboardFocused != true))
        {
            ShowBrowserSettings();
            return true;
        }

        if (key == Key.L && modifiers.HasFlag(ModifierKeys.Control))
        {
            FocusAddressBox();
            return true;
        }

        if (key == Key.F6)
        {
            CycleFocus();
            return true;
        }

        if (key == Key.Enter && _addressBox?.IsKeyboardFocused == true)
        {
            NavigateToAddressBox();
            return true;
        }

        if (key == Key.Enter && _sitesList?.IsKeyboardFocusWithin == true)
        {
            var index = _sitesList.SelectedIndex;
            if (index >= 0 && index < _listEntries.Count)
            {
                Navigate(_listEntries[index].Url, _listEntries[index].Title);
            }

            return true;
        }

        if (key == Key.D && modifiers.HasFlag(ModifierKeys.Control))
        {
            AddBookmark();
            return true;
        }

        if (key == Key.B && modifiers.HasFlag(ModifierKeys.Control))
        {
            ShowBookmarks();
            return true;
        }

        if (key == Key.H && modifiers.HasFlag(ModifierKeys.Control))
        {
            ShowHistory();
            return true;
        }

        if (key == Key.Delete && _sitesList?.IsKeyboardFocusWithin == true &&
            _listMode != "Quick sites")
        {
            DeleteListEntry();
            return true;
        }

        if (key == Key.Left && modifiers.HasFlag(ModifierKeys.Alt))
        {
            if (_webView?.CoreWebView2?.CanGoBack == true)
            {
                _webView.GoBack();
                SetStatus("Going back.");
            }
            else
            {
                SetStatus("No previous page.");
            }

            return true;
        }

        if (key == Key.Right && modifiers.HasFlag(ModifierKeys.Alt))
        {
            if (_webView?.CoreWebView2?.CanGoForward == true)
            {
                _webView.GoForward();
                SetStatus("Going forward.");
            }
            else
            {
                SetStatus("No next page.");
            }

            return true;
        }

        if (key == Key.F5 || (key == Key.R && modifiers.HasFlag(ModifierKeys.Control)))
        {
            _webView?.Reload();
            SetStatus("Reloading page.");
            return true;
        }

        if (key == Key.Home && modifiers.HasFlag(ModifierKeys.Control))
        {
            ShowQuickSites();
            _sitesList?.Focus();
            SetStatus("Quick sites.");
            return true;
        }

        if (key == Key.T && modifiers.HasFlag(ModifierKeys.Control))
        {
            SetStatus(PageTitle());
            return true;
        }

        // Classic mode quick-site letters: Y YouTube, G Google,
        // W Wikipedia, A BARD, K Bookshare, N NFB Newsline.
        if (_menuMode() && modifiers == ModifierKeys.None &&
            _addressBox?.IsKeyboardFocused != true)
        {
            var index = key switch
            {
                Key.Y => 0,
                Key.G => 1,
                Key.W => 2,
                Key.A => 3,
                Key.K => 4,
                Key.N => 5,
                _ => -1
            };
            if (index >= 0 && index < QuickSites.Count)
            {
                ShowQuickSites();
                if (_sitesList is not null)
                {
                    _sitesList.SelectedIndex = index;
                }

                Navigate(QuickSites[index].Url, QuickSites[index].Name);
                return true;
            }
        }

        return false;
    }

    private async Task EnsureInitializedAsync()
    {
        if (_initialized || _webView is null)
        {
            return;
        }

        _initialized = true;
        try
        {
            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AccessLauncher", "Browser");
            var environment = await CoreWebView2Environment.CreateAsync(
                userDataFolder: userDataFolder);
            await _webView.EnsureCoreWebView2Async(environment);
            var core = _webView.CoreWebView2;
            core.NavigationStarting += (_, args) =>
            {
                if (HeavySitePolicy.IsHeavySite(args.Uri))
                {
                    // In-page link to a heavy site: hand it
                    // to the real browser, stay reading here.
                    args.Cancel = true;
                    OpenInRealBrowser(args.Uri, null);
                    return;
                }

                SetStatus($"Loading {args.Uri}");
            };
            core.NavigationCompleted += (_, args) =>
            {
                if (_addressBox is not null)
                {
                    _addressBox.Text = core.Source;
                }

                if (args.IsSuccess && (_getSettings?.Invoke().SaveHistory ?? true))
                {
                    RecordHistory(PageTitle(), core.Source);
                }

                SetStatus(args.IsSuccess
                    ? $"Loaded. {PageTitle()}"
                    : $"The page could not load. {args.WebErrorStatus}");
                _webView.Focus();
            };
            core.DocumentTitleChanged += (_, _) =>
            {
                if (_addressBox is not null)
                {
                    _addressBox.Text = core.Source;
                }
            };
            core.NewWindowRequested += (_, args) =>
            {
                // Keep links inside The Reading Room instead of
                // opening a separate browser window.
                args.Handled = true;
                Navigate(args.Uri, null);
            };

            if (_pendingUrl is not null)
            {
                var url = _pendingUrl;
                _pendingUrl = null;
                _webView.Source = new Uri(url);
                core.Navigate(url);
            }
        }
        catch (Exception ex)
        {
            _initialized = false;
            SetStatus($"The Reading Room could not start. The Microsoft Edge WebView2 runtime may be missing. {ex.Message}");
        }
    }

    private void ShowQuickSites()
    {
        _listMode = "Quick sites";
        _listEntries = QuickSites.Select(site => (site.Name, site.Url)).ToList();
        RefreshList();
    }

    private void ShowBookmarks()
    {
        _listMode = "Bookmarks";
        _listEntries = ReadEntries(BookmarksPath);
        RefreshList();
        _sitesList?.Focus();
        SetStatus(_listEntries.Count == 0
            ? "Bookmarks. None yet. Press Control D on a page to bookmark it."
            : $"Bookmarks. {_listEntries.Count} saved. Enter opens, Delete removes.");
    }

    private void ShowHistory()
    {
        _listMode = "History";
        _listEntries = ReadEntries(HistoryPath);
        RefreshList();
        _sitesList?.Focus();
        SetStatus(_listEntries.Count == 0
            ? "History. Nothing yet."
            : $"History. {_listEntries.Count} pages, newest first. Enter opens, Delete removes.");
    }

    private void RefreshList()
    {
        if (_sitesList is null)
        {
            return;
        }

        _sitesList.ItemsSource = _listEntries.Select(entry => entry.Title).ToList();
        _sitesList.SelectedIndex = _listEntries.Count > 0 ? 0 : -1;
    }

    private static List<(string Title, string Url)> ReadEntries(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return new List<(string, string)>();
            }

            return File.ReadAllLines(path)
                .Select(line => line.Split('|', 2))
                .Where(parts => parts.Length == 2 && parts[1].Trim().Length > 0)
                .Select(parts => (parts[0], parts[1]))
                .ToList();
        }
        catch
        {
            return new List<(string, string)>();
        }
    }

    private static void WriteEntries(string path, List<(string Title, string Url)> entries)
    {
        Directory.CreateDirectory(BrowserFolder);
        File.WriteAllLines(path, entries.Select(e => $"{e.Title.Replace("|", "/")}|{e.Url}"));
    }

    private void AddBookmark()
    {
        var url = _webView?.CoreWebView2?.Source;
        if (string.IsNullOrWhiteSpace(url) || url == "about:blank")
        {
            SetStatus("Open a page first, then press Control D to bookmark it.");
            return;
        }

        var title = PageTitle();
        var bookmarks = ReadEntries(BookmarksPath);
        if (bookmarks.Any(b => b.Url == url))
        {
            SetStatus($"Already bookmarked: {title}");
            return;
        }

        bookmarks.Insert(0, (title, url));
        WriteEntries(BookmarksPath, bookmarks);
        SetStatus($"Bookmarked: {title}. Control B opens your bookmarks.");
    }

    private void RecordHistory(string title, string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || url == "about:blank")
        {
            return;
        }

        var history = ReadEntries(HistoryPath);
        history.RemoveAll(entry => entry.Url == url);
        history.Insert(0, (title, url));
        WriteEntries(HistoryPath, history.Take(100).ToList());
    }

    private void DeleteListEntry()
    {
        var index = _sitesList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _listEntries.Count)
        {
            return;
        }

        var removed = _listEntries[index];
        _listEntries.RemoveAt(index);
        WriteEntries(_listMode == "Bookmarks" ? BookmarksPath : HistoryPath, _listEntries);
        RefreshList();
        if (_sitesList is not null && _listEntries.Count > 0)
        {
            _sitesList.SelectedIndex = Math.Min(index, _listEntries.Count - 1);
        }

        SetStatus($"Removed from {_listMode.ToLowerInvariant()}: {removed.Title}");
    }

    private void NavigateToAddressBox()
    {
        var input = _addressBox?.Text;
        var url = BrowserAddressResolver.Resolve(input);
        if (url is null)
        {
            SetStatus("Type an address or search words first.");
            return;
        }

        Navigate(url, BrowserAddressResolver.IsSearch(input) ? $"Searching for {input?.Trim()}" : null);
    }

    private void Navigate(string url, string? label)
    {
        if (HeavySitePolicy.IsHeavySite(url))
        {
            OpenInRealBrowser(url, label);
            return;
        }

        SetStatus(label is null ? $"Loading {url}" : $"Loading {label}.");
        if (_webView?.CoreWebView2 is { } core)
        {
            core.Navigate(url);
            _webView.Focus();
        }
        else
        {
            _pendingUrl = url;
            _ = EnsureInitializedAsync();
        }
    }

    // Kenneth, 2026-12-28: heavy video/social sites belong
    // in an actual browser. The Reading Room reads pages.
    private void OpenInRealBrowser(string url, string? label)
    {
        var name = HeavySitePolicy.FriendlyName(url) ?? label ?? "That site";
        try
        {
            Process.Start(new ProcessStartInfo(url)
            {
                UseShellExecute = true
            });
            SetStatus(
                $"{name} opens in your real browser. " +
                "The Reading Room is for reading pages.");
        }
        catch (Exception ex)
        {
            SetStatus(
                $"{name} could not open in your real browser. {ex.Message}");
        }
    }

    private string PageTitle()
    {
        var title = _webView?.CoreWebView2?.DocumentTitle;
        return string.IsNullOrWhiteSpace(title) ? "No page loaded yet." : title;
    }

    private void FocusAddressBox()
    {
        if (_addressBox is null)
        {
            return;
        }

        _addressBox.Focus();
        _addressBox.SelectAll();
    }

    private void CycleFocus()
    {
        if (_addressBox?.IsKeyboardFocused == true)
        {
            _sitesList?.Focus();
        }
        else if (_sitesList?.IsKeyboardFocused == true)
        {
            _webView?.Focus();
        }
        else
        {
            FocusAddressBox();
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
    private void ShowBrowserSettings()
    {
        if (_getSettings == null || _updateSettings == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "The Reading Room Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Open The Reading Room on",
                    Choices = new[] { "Quick sites", "Google", "Wikipedia", "BARD" },
                    GetValue = () => _getSettings().StartPage,
                    SetValue = value => _updateSettings(s => s.StartPage = value)
                },
                new AppletSettingOption
                {
                    Label = "Save history",
                    Choices = new[] { "On", "Off" },
                    GetValue = () => _getSettings().SaveHistory ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.SaveHistory = value == "On")
                }
            },
            _announce);
        RestoreFocus();
    }
}

internal sealed record QuickSite(string Name, string Url);
