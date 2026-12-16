using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessNote;

// Access Chat v1: quick chat services plus a box for pasting a
// chat or invite link. Chats open in the default Windows web
// browser (Edge on Braillemer), where NVDA already reads them.
// No built-in chat client yet.
internal sealed class ChatModule
{
    private static readonly IReadOnlyList<QuickSite> QuickSites =
    [
        new("Discord", "https://discord.com/app"),
        new("WhatsApp Web", "https://web.whatsapp.com"),
        new("Messenger", "https://www.messenger.com"),
        new("GroupMe", "https://web.groupme.com"),
        new("Telegram Web", "https://web.telegram.org")
    ];

    private readonly ObservableCollection<string> _displayItems = new();

    private TextBox? _addressBox;
    private ListBox? _sitesList;
    private Action<string>? _announce;

    public void Enter(TextBox addressBox, ListBox sitesList, Action<string> announce)
    {
        _addressBox = addressBox;
        _sitesList = sitesList;
        _announce = announce;
        _sitesList.ItemsSource = _displayItems;

        _displayItems.Clear();
        foreach (var site in QuickSites)
        {
            _displayItems.Add(site.Name);
        }

        _sitesList.SelectedIndex = _displayItems.Count > 0 ? 0 : -1;
        _sitesList.Focus();
        _announce(ChatAnnouncementText.Opened(_displayItems.Count, _displayItems.FirstOrDefault()));
    }

    public void RestoreFocus()
    {
        _sitesList?.Focus();
    }

    public bool CanLeave()
    {
        return true;
    }

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if (key == Key.L && modifiers.HasFlag(ModifierKeys.Control))
        {
            FocusAddressBox();
            return true;
        }

        if (key == Key.F6)
        {
            if (_addressBox?.IsKeyboardFocused == true)
            {
                _sitesList?.Focus();
            }
            else
            {
                FocusAddressBox();
            }

            return true;
        }

        if (_addressBox?.IsKeyboardFocused == true)
        {
            if (key == Key.Enter)
            {
                OpenTypedAddress();
                return true;
            }

            if (key == Key.Escape)
            {
                _sitesList?.Focus();
                return true;
            }

            return false;
        }

        if (key == Key.Enter)
        {
            OpenSelectedSite();
            return true;
        }

        return false;
    }

    private void FocusAddressBox()
    {
        if (_addressBox == null)
        {
            return;
        }

        _addressBox.Focus();
        _addressBox.SelectAll();
        _announce?.Invoke(ChatAnnouncementText.AddressPrompt());
    }

    private void OpenSelectedSite()
    {
        var index = _sitesList?.SelectedIndex ?? -1;
        if (index < 0 || index >= QuickSites.Count)
        {
            return;
        }

        var site = QuickSites[index];
        OpenUrl(site.Url, ChatAnnouncementText.OpeningSite(site.Name), site.Name);
    }

    private void OpenTypedAddress()
    {
        var typed = _addressBox?.Text.Trim() ?? string.Empty;
        var url = ChatAddressResolver.Resolve(typed);
        if (url == null)
        {
            _announce?.Invoke(ChatAnnouncementText.AddressPrompt());
            return;
        }

        var announcement = ChatAddressResolver.IsSearch(typed)
            ? ChatAnnouncementText.Searching(typed)
            : ChatAnnouncementText.OpeningSite(typed);
        OpenUrl(url, announcement, typed);
    }

    private void OpenUrl(string url, string announcement, string displayName)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            _announce?.Invoke(announcement);
        }
        catch
        {
            _announce?.Invoke(ChatAnnouncementText.OpenFailed(displayName));
        }
    }

    private sealed record QuickSite(string Name, string Url);
}
