using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;

namespace AccessLauncher;

internal partial class ContextMenuDialog : Window
{
    private readonly string _appletName;
    private readonly Action<string> _onCommand;
    private readonly int _initialIndex;

    public string SelectedCommand { get; private set; } = string.Empty;

    public ContextMenuDialog(
        string appletName,
        IEnumerable<string> menuItems,
        Action<string> onCommand,
        string? title = null,
        string? headerText = null,
        string? instructions = null,
        string? listName = null,
        int initialIndex = 0)
    {
        _appletName = appletName ?? throw new ArgumentNullException(nameof(appletName));
        _onCommand = onCommand ?? throw new ArgumentNullException(nameof(onCommand));
        _initialIndex = initialIndex;

        InitializeComponent();

        var items = new List<string>(menuItems);
        MenuItemsList.ItemsSource = items;

        Title = title ?? "Context Menu";
        AppletHeaderText.Text = headerText ?? $"{_appletName} Options";
        AutomationProperties.SetName(
            AppletHeaderText,
            headerText ?? $"Context menu for {_appletName}");
        if (instructions is not null)
        {
            InstructionsText.Text = instructions;
            AutomationProperties.SetName(InstructionsText, instructions);
        }

        if (listName is not null)
        {
            AutomationProperties.SetName(MenuItemsList, listName);
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (MenuItemsList.Items.Count > 0)
            {
                var index = Math.Clamp(
                    _initialIndex, 0, MenuItemsList.Items.Count - 1);
                MenuItemsList.SelectedIndex = index;
                if (MenuItemsList.ItemContainerGenerator.ContainerFromIndex(index) is System.Windows.Controls.ListBoxItem item)
                {
                    item.Focus();
                }
            }
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    // Focus must follow selection, or NVDA keeps reading the
    // first item while arrows move the selection underneath.
    private void FocusSelectedItem()
    {
        var index = MenuItemsList.SelectedIndex;
        if (index < 0)
        {
            return;
        }

        MenuItemsList.ScrollIntoView(MenuItemsList.Items[index]);
        MenuItemsList.UpdateLayout();
        if (MenuItemsList.ItemContainerGenerator.ContainerFromIndex(index)
            is System.Windows.Controls.ListBoxItem item)
        {
            item.Focus();
        }
        else
        {
            MenuItemsList.Focus();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                e.Handled = true;
                Close();
                return;

            case Key.Enter:
                e.Handled = true;
                SelectCurrentItem();
                return;

            case Key.Up:
                if (MenuItemsList.SelectedIndex > 0)
                {
                    MenuItemsList.SelectedIndex--;
                    FocusSelectedItem();
                    e.Handled = true;
                }
                return;

            case Key.Down:
                if (MenuItemsList.SelectedIndex < MenuItemsList.Items.Count - 1)
                {
                    MenuItemsList.SelectedIndex++;
                    FocusSelectedItem();
                    e.Handled = true;
                }
                return;

            case Key.Home:
                MenuItemsList.SelectedIndex = 0;
                FocusSelectedItem();
                e.Handled = true;
                return;

            case Key.End:
                MenuItemsList.SelectedIndex = MenuItemsList.Items.Count - 1;
                FocusSelectedItem();
                e.Handled = true;
                return;
        }
    }

    private void OnMenuItemDoubleClick(object sender, MouseButtonEventArgs e)
    {
        SelectCurrentItem();
    }

    private void SelectCurrentItem()
    {
        if (MenuItemsList.SelectedItem is string command)
        {
            SelectedCommand = command;
            _onCommand(command);
            Close();
        }
    }
}
