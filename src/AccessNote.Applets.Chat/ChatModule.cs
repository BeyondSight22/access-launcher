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

// Chat: services load inside Access Launcher using the Windows
// WebView2 (Edge) engine, the same way Browser does, so NVDA
// reads the chat page without opening a separate browser app.
// Sign-ins persist in Chat's own profile folder.
internal sealed class ChatModule
{
    private readonly Func<bool> _menuMode;

    public ChatModule(Func<bool>? menuMode = null)
    {
        _menuMode = menuMode ?? (() => false);
    }

    private static readonly IReadOnlyList<ChatService> Services =
    [
        new("Discord", "https://discord.com/app"),
        new("WhatsApp Web", "https://web.whatsapp.com"),
        new("Messenger", "https://www.messenger.com"),
        new("GroupMe", "https://web.groupme.com"),
        new("Telegram Web", "https://web.telegram.org")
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
        _sitesList.ItemsSource = Services.Select(service => service.Name).ToList();
        if (_sitesList.SelectedIndex < 0)
        {
            _sitesList.SelectedIndex = 0;
        }

        _ = EnsureInitializedAsync();
        if (_webView.CoreWebView2 is not null)
        {
            _webView.Focus();
            _announce($"Chat. {PageTitle()}");
        }
        else
        {
            _sitesList.Focus();
            SetStatus(ChatAnnouncementText.Opened(Services.Count, Services[0].Name));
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

        if (key == Key.Enter && _sitesList?.IsKeyboardFocusWithin == true)
        {
            var index = _sitesList.SelectedIndex;
            if (index >= 0 && index < Services.Count)
            {
                Navigate(Services[index].Url, Services[index].Name);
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
            SetStatus("Chat services.");
            return true;
        }

        if (key == Key.T && modifiers.HasFlag(ModifierKeys.Control))
        {
            SetStatus(PageTitle());
            return true;
        }

        // Classic mode service letters: D Discord, W WhatsApp,
        // M Messenger, G GroupMe, T Telegram. Only from the
        // services list, so typing in a chat is never hijacked.
        if (_menuMode() && modifiers == ModifierKeys.None &&
            _sitesList?.IsKeyboardFocusWithin == true)
        {
            var index = key switch
            {
                Key.D => 0,
                Key.W => 1,
                Key.M => 2,
                Key.G => 3,
                Key.T => 4,
                _ => -1
            };
            if (index >= 0 && index < Services.Count)
            {
                _sitesList.SelectedIndex = index;
                Navigate(Services[index].Url, Services[index].Name);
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
                "AccessLauncher", "Chat");
            var environment = await CoreWebView2Environment.CreateAsync(
                userDataFolder: userDataFolder);
            await _webView.EnsureCoreWebView2Async(environment);
            var core = _webView.CoreWebView2;
            core.NavigationStarting += (_, args) =>
                SetStatus($"Loading {args.Uri}");
            core.NavigationCompleted += (_, args) =>
            {
                if (_addressBox is not null)
                {
                    _addressBox.Text = core.Source;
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
                // Keep links inside Chat instead of opening a
                // separate browser window.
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
            SetStatus($"Chat could not start. The Microsoft Edge WebView2 runtime may be missing. {ex.Message}");
        }
    }

    private void NavigateToAddressBox()
    {
        var input = _addressBox?.Text;
        var url = ChatAddressResolver.Resolve(input);
        if (url is null)
        {
            SetStatus(ChatAnnouncementText.AddressPrompt());
            return;
        }

        Navigate(url, ChatAddressResolver.IsSearch(input) ? $"Searching for {input?.Trim()}" : null);
    }

    private void Navigate(string url, string? label)
    {
        SetStatus(label is null ? $"Loading {url}" : ChatAnnouncementText.OpeningSite(label));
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
        return string.IsNullOrWhiteSpace(title) ? "No chat loaded yet." : title;
    }

    private void FocusAddressBox()
    {
        if (_addressBox is null)
        {
            return;
        }

        _addressBox.Focus();
        _addressBox.SelectAll();
        _announce(ChatAnnouncementText.AddressPrompt());
    }

    private void CycleFocus()
    {
        if (_addressBox?.IsKeyboardFocused == true)
        {
            _sitesList?.Focus();
        }
        else if (_sitesList?.IsKeyboardFocusWithin == true)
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

    private sealed record ChatService(string Name, string Url);
}
