using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessNote;

// Access Browser v1: quick sites plus an address/search box.
// Pages open in the default Windows web browser (Edge on Braillemer),
// where NVDA already knows how to read them. No embedded browser yet.
internal sealed class BrowserModule
{
    private static readonly IReadOnlyList<QuickSite> QuickSites =
    [
        new("YouTube", "https://www.youtube.com"),
        new("Google", "https://www.google.com"),
        new("Wikipedia", "https://en.wikipedia.org"),
        new("BARD", "https://nlsbard.loc.gov"),
        new("Bookshare", "https://www.bookshare.org"),
        new("NFB Newsline", "https://nfb.org/programs-services/nfb-newsline")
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
        _announce(BrowserAnnouncementText.Opened(_displayItems.Count, _displayItems.FirstOrDefault()));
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
        _announce?.Invoke(BrowserAnnouncementText.AddressPrompt());
    }

    private void OpenSelectedSite()
    {
        var index = _sitesList?.SelectedIndex ?? -1;
        if (index < 0 || index >= QuickSites.Count)
        {
            return;
        }

        var site = QuickSites[index];
        OpenUrl(site.Url, BrowserAnnouncementText.OpeningSite(site.Name), site.Name);
    }

    private void OpenTypedAddress()
    {
        var typed = _addressBox?.Text.Trim() ?? string.Empty;
        var url = BrowserAddressResolver.Resolve(typed);
        if (url == null)
        {
            _announce?.Invoke(BrowserAnnouncementText.AddressPrompt());
            return;
        }

        var announcement = BrowserAddressResolver.IsSearch(typed)
            ? BrowserAnnouncementText.Searching(typed)
            : BrowserAnnouncementText.OpeningSite(typed);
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
            _announce?.Invoke(BrowserAnnouncementText.OpenFailed(displayName));
        }
    }

    private sealed record QuickSite(string Name, string Url);
}
