using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// App installer (Kenneth, 2026-12-28): choose what small
// apps are on the list, install the ones you want, and
// remove the ones you do not. Up and Down move, Space or
// Enter installs or removes the selected app, A installs
// or updates all, Escape closes. Removing an app deletes
// its program folder and shortcuts; its data in
// Documents\BrailleMER files is kept.
// Categories and search (Kenneth, 2026-12-29): C cycles
// All, Games, Utilities, Entertainment; Control F (or /)
// opens search, type part of a name, Enter shows matches,
// Escape clears search and returns to the list.
internal sealed class AppInstallerDialog : Window
{
    private readonly ListBox _list;
    private readonly TextBox _search;
    private readonly TextBlock _announcement;
    private string _category = SmallAppCategories.All;
    private string _searchText = string.Empty;
    private IReadOnlyList<SmallAppDefinition> _visible =
        SmallAppCatalog.All;
    private readonly Action<string> _announceOutside;
    private IReadOnlyList<SmallAppDefinition> _apps =
        SmallAppCatalog.All;
    private bool _busy;

    public AppInstallerDialog(Action<string> announceOutside)
    {
        _announceOutside = announceOutside;
        Title = "App installer";
        Width = 900;
        Height = 650;
        AutomationProperties.SetName(this, "App installer");

        var panel = new DockPanel();
        var header = new TextBlock
        {
            Text = "App installer. Up and Down to move. " +
                "Space or Enter installs or removes the " +
                "selected app. A installs or updates all. " +
                "C changes category: All, Games, Utilities, " +
                "Entertainment. Control F searches by name. " +
                "Escape closes. Removing an app keeps its data. " +
                "App installer updates from the Network " +
                "Launcher Home screen.",
            FontSize = 20,
            Margin = new Thickness(12),
            TextWrapping = TextWrapping.Wrap
        };
        AutomationProperties.SetName(header, header.Text);
        DockPanel.SetDock(header, Dock.Top);
        panel.Children.Add(header);

        _announcement = new TextBlock
        {
            FontSize = 20,
            Margin = new Thickness(12, 6, 12, 12),
            TextWrapping = TextWrapping.Wrap
        };
        AutomationProperties.SetName(_announcement, "Announcement");
        AutomationProperties.SetLiveSetting(
            _announcement, AutomationLiveSetting.Assertive);
        DockPanel.SetDock(_announcement, Dock.Bottom);
        panel.Children.Add(_announcement);

        _search = new TextBox
        {
            FontSize = 24,
            Margin = new Thickness(12, 0, 12, 0),
            Visibility = Visibility.Collapsed
        };
        AutomationProperties.SetName(_search,
            "Search small apps by name. Type, then press Enter.");
        DockPanel.SetDock(_search, Dock.Top);
        panel.Children.Add(_search);

        _list = new ListBox { FontSize = 24, Margin = new Thickness(12) };
        AutomationProperties.SetName(_list, "Small apps");
        panel.Children.Add(_list);
        Content = panel;

        RefreshList(0);
        Loaded += async (_, _) =>
        {
            _list.Focus();
            Announce("App installer. Category All. " +
                ItemText(SelectedApp()));
            // Learn apps added since this App installer was
            // built: the manifest names them, the compiled-in
            // catalog cannot (My Shopping List, 2026-12-28).
            var selected = _visible.Count > 0
                ? SelectedApp().Name : string.Empty;
            var manifest = await SmallAppsDownloadService
                .FetchManifestAsync();
            var definitions = manifest.Definitions();
            if (definitions.Count == _apps.Count)
            {
                _apps = definitions;
                return;
            }

            _apps = definitions;
            RefreshList(0, selected);
            _list.Focus();
            Announce($"App list updated. {_apps.Count} small " +
                "apps. " + ItemText(SelectedApp()));
        };
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private static string LocalAppData() => Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData);

    private static string ItemText(SmallAppDefinition app)
    {
        var installed = app.InstalledVersion(LocalAppData());
        if (SmallAppCatalog.IsAppInstaller(app))
        {
            return installed is null
                ? "App installer, this app. It updates from " +
                  "the Network Launcher Home screen."
                : $"App installer, this app, installed, " +
                  $"version {installed}. It updates from the " +
                  "Network Launcher Home screen and cannot " +
                  "remove itself while open.";
        }
        var category = SmallAppCategories.Normalize(app.Category);
        return installed is null
            ? $"{app.Name}, {category}, not installed. Space installs it."
            : $"{app.Name}, {category}, installed, version {installed}. " +
              "Space removes it. Its data is kept.";
    }

    private void RefreshList(int selectIndex,
        string? selectName = null)
    {
        _visible = SmallAppFilter.Apply(
            _apps, _category, _searchText);
        _list.ItemsSource = _visible.Count == 0
            ? new[]
            {
                "No small apps match. Press C to change " +
                "category, or Control F to search again."
            }
            : _visible.Select(ItemText).ToArray();
        var index = selectIndex;
        if (selectName is not null)
        {
            for (var i = 0; i < _visible.Count; i++)
            {
                if (string.Equals(_visible[i].Name, selectName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }
        }
        _list.SelectedIndex = Math.Clamp(
            index, 0, Math.Max(0, _visible.Count - 1));
    }

    private SmallAppDefinition SelectedApp() =>
        _visible[Math.Clamp(_list.SelectedIndex, 0,
            _visible.Count - 1)];

    private string FilterAnnouncement() =>
        _visible.Count == 0
            ? $"Category {_category}. No small apps match" +
              (_searchText.Length > 0
                  ? $" search {_searchText}." : ".")
            : $"Category {_category}. {_visible.Count} " +
              (_visible.Count == 1 ? "app. " : "apps. ") +
              ItemText(SelectedApp());

    private async void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Search box keys first: Enter applies, Escape
        // clears and returns to the list.
        if (_search.IsKeyboardFocusWithin)
        {
            if (e.Key == Key.Enter)
            {
                _searchText = _search.Text.Trim();
                _search.Visibility = Visibility.Collapsed;
                RefreshList(0);
                _list.Focus();
                Announce(FilterAnnouncement());
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _search.Text = string.Empty;
                _searchText = string.Empty;
                _search.Visibility = Visibility.Collapsed;
                RefreshList(0);
                _list.Focus();
                Announce(FilterAnnouncement());
                e.Handled = true;
            }
            return;
        }
        if ((Keyboard.Modifiers == ModifierKeys.Control &&
             e.Key == Key.F) ||
            (Keyboard.Modifiers == ModifierKeys.None &&
             e.Key == Key.OemQuestion))
        {
            _search.Visibility = Visibility.Visible;
            _search.Text = _searchText;
            _search.Focus();
            _search.SelectAll();
            Announce("Search small apps by name. Type, " +
                "then press Enter. Escape cancels.");
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers != ModifierKeys.None) return;
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                e.Handled = true;
                return;
            case Key.C:
                _category = SmallAppFilter.NextCategory(_category);
                RefreshList(0);
                _list.Focus();
                Announce(FilterAnnouncement());
                e.Handled = true;
                return;
            case Key.A:
                if (_busy) return;
                _busy = true;
                e.Handled = true;
                await SmallAppsDownloadService
                    .DownloadAndSetUpAllAsync(Announce);
                _busy = false;
                RefreshList(_list.SelectedIndex);
                _list.Focus();
                return;
            case Key.Space:
            case Key.Enter:
                if (_busy || _visible.Count == 0) return;
                _busy = true;
                e.Handled = true;
                var app = SelectedApp();
                var index = _list.SelectedIndex;
                if (SmallAppCatalog.IsAppInstaller(app))
                {
                    _busy = false;
                    Announce(ItemText(app));
                    e.Handled = true;
                    return;
                }
                if (app.IsInstalled(LocalAppData()))
                {
                    SmallAppsDownloadService.Remove(app, Announce);
                }
                else
                {
                    await SmallAppsDownloadService
                        .InstallOneAsync(app, Announce);
                }
                _busy = false;
                RefreshList(index);
                _list.Focus();
                Announce(ItemText(app));
                return;
        }
    }

    private void Announce(string message)
    {
        _announcement.Text = message;
        try
        {
            AutomationProperties.SetName(_announcement, message);
            var peer = FrameworkElementAutomationPeer
                .FromElement(_announcement)
                ?? FrameworkElementAutomationPeer
                    .CreatePeerForElement(_announcement);
            peer?.RaiseAutomationEvent(
                AutomationEvents.LiveRegionChanged);
        }
        catch { }
        _announceOutside(message);
    }
}
