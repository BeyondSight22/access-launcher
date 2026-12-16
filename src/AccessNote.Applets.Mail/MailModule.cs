using System;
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

namespace AccessNote;

// Access Mail: mail services load inside Access Launcher using
// the Windows WebView2 (Edge) engine, sharing the browser's
// sign-in data, so NVDA reads mail without opening a separate
// browser app.
internal sealed class MailModule
{
    private static readonly IReadOnlyList<QuickSite> QuickSites =
    [
        new("Compose new email", "https://mail.google.com/mail/?view=cm&fs=1"),
        new("Gmail", "https://mail.google.com"),
        new("Outlook", "https://outlook.live.com/mail"),
        new("Yahoo Mail", "https://mail.yahoo.com"),
        new("iCloud Mail", "https://www.icloud.com/mail"),
        new("Proton Mail", "https://mail.proton.me")
    ];

    private TextBox? _addressBox;
    private ListBox? _sitesList;
    private TextBlock? _statusText;
    private WebView2? _webView;
    private Action<string> _announce = _ => { };
    private bool _initialized;
    private string? _pendingUrl;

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
        _sitesList.ItemsSource = QuickSites.Select(site => site.Name).ToList();
        if (_sitesList.SelectedIndex < 0)
        {
            _sitesList.SelectedIndex = 0;
        }

        _ = EnsureInitializedAsync();
        if (_webView.CoreWebView2 is not null)
        {
            _webView.Focus();
            _announce($"Access Mail. {PageTitle()}");
        }
        else
        {
            _sitesList.Focus();
            SetStatus("Access Mail. Choose a mail service and press Enter, or press Control L and type an email address.");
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

        if (key == Key.Enter && _sitesList?.IsKeyboardFocused == true)
        {
            var index = _sitesList.SelectedIndex;
            if (index >= 0 && index < QuickSites.Count)
            {
                Navigate(QuickSites[index].Url, QuickSites[index].Name);
            }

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
            _sitesList?.Focus();
            SetStatus("Mail services.");
            return true;
        }

        if (key == Key.T && modifiers.HasFlag(ModifierKeys.Control))
        {
            SetStatus(PageTitle());
            return true;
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
                SetStatus($"Loading {args.Uri}");
            core.NavigationCompleted += (_, args) =>
            {
                SetStatus(args.IsSuccess
                    ? $"Loaded. {PageTitle()}"
                    : $"The page could not load. {args.WebErrorStatus}");
                _webView.Focus();
            };
            core.NewWindowRequested += (_, args) =>
            {
                // Keep links inside Access Browser instead of
                // opening a separate browser window.
                args.Handled = true;
                Navigate(args.Uri, null);
            };

            if (_pendingUrl is not null)
            {
                var url = _pendingUrl;
                _pendingUrl = null;
                core.Navigate(url);
            }
        }
        catch (Exception ex)
        {
            _initialized = false;
            SetStatus($"Access Mail could not start. The Microsoft Edge WebView2 runtime may be missing. {ex.Message}");
        }
    }

    private void NavigateToAddressBox()
    {
        var input = _addressBox?.Text;
        var url = MailAddressResolver.Resolve(input);
        if (url is null)
        {
            SetStatus("Type an email address, or words to search Gmail, first.");
            return;
        }

        var label = MailAddressResolver.IsEmailAddress(input)
            ? $"New email to {input?.Trim()}"
            : MailAddressResolver.IsSearch(input)
                ? $"Searching Gmail for {input?.Trim()}"
                : null;
        Navigate(url, label);
    }

    private void Navigate(string url, string? label)
    {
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
}

internal sealed record QuickSite(string Name, string Url);
