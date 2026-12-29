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
internal sealed class AppInstallerDialog : Window
{
    private readonly ListBox _list;
    private readonly TextBlock _announcement;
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

        _list = new ListBox { FontSize = 24, Margin = new Thickness(12) };
        AutomationProperties.SetName(_list, "Small apps");
        panel.Children.Add(_list);
        Content = panel;

        RefreshList(0);
        Loaded += async (_, _) =>
        {
            _list.Focus();
            Announce("App installer. " + ItemText(SelectedApp()));
            // Learn apps added since this App installer was
            // built: the manifest names them, the compiled-in
            // catalog cannot (My Shopping List, 2026-12-28).
            var selected = SelectedApp().Name;
            var manifest = await SmallAppsDownloadService
                .FetchManifestAsync();
            var definitions = manifest.Definitions();
            if (definitions.Count == _apps.Count)
            {
                _apps = definitions;
                return;
            }

            _apps = definitions;
            var index = 0;
            for (var i = 0; i < _apps.Count; i++)
            {
                if (string.Equals(_apps[i].Name, selected,
                        StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }

            RefreshList(index);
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
        return installed is null
            ? $"{app.Name}, not installed. Space installs it."
            : $"{app.Name}, installed, version {installed}. " +
              "Space removes it. Its data is kept.";
    }

    private void RefreshList(int selectIndex)
    {
        _list.ItemsSource = _apps
            .Select(ItemText).ToArray();
        _list.SelectedIndex = Math.Clamp(
            selectIndex, 0, _apps.Count - 1);
    }

    private SmallAppDefinition SelectedApp() =>
        _apps[Math.Max(0, _list.SelectedIndex)];

    private async void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.None) return;
        switch (e.Key)
        {
            case Key.Escape:
                Close();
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
                if (_busy) return;
                _busy = true;
                e.Handled = true;
                var app = SelectedApp();
                var index = _list.SelectedIndex;
                if (SmallAppCatalog.IsAppInstaller(app))
                {
                    Announce(ItemText(app));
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
