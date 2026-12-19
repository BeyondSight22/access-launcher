using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

internal enum ExitOption
{
    ExitApplication,
    ShutDownComputer,
    LockComputer,
    Cancel
}

// Kenneth's Power and Exit menu: Shut Down, Lock, Exit to Windows,
// plus Cancel. Items are plain strings so NVDA reads the label
// itself, and keyboard focus follows the selection so the focused
// item is always the one being read out.
internal partial class ExitOptionsDialog : Window
{
    private static readonly IReadOnlyList<string> OptionLabels =
    [
        "Shut Down",
        "Lock",
        "Exit to Windows",
        "Cancel"
    ];

    public ExitOption SelectedOption { get; private set; } = ExitOption.Cancel;

    public ExitOptionsDialog()
    {
        InitializeComponent();
        OptionsList.ItemsSource = OptionLabels;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(
            () => SelectAndFocus(0),
            System.Windows.Threading.DispatcherPriority.Input);
    }

    private void SelectAndFocus(int index)
    {
        OptionsList.SelectedIndex = index;
        OptionsList.UpdateLayout();
        if (OptionsList.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem item)
        {
            item.Focus();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                e.Handled = true;
                SelectedOption = ExitOption.Cancel;
                DialogResult = true;
                Close();
                return;

            case Key.Enter:
                e.Handled = true;
                SelectCurrentItem();
                return;

            // Letter commands, Classic style: S Shut Down,
            // L Lock, E Exit to Windows, C Cancel.
            case Key.S:
                e.Handled = true;
                SelectAndFocus(0);
                SelectCurrentItem();
                return;

            case Key.L:
                e.Handled = true;
                SelectAndFocus(1);
                SelectCurrentItem();
                return;

            case Key.E:
                e.Handled = true;
                SelectAndFocus(2);
                SelectCurrentItem();
                return;

            case Key.C:
                e.Handled = true;
                SelectAndFocus(3);
                SelectCurrentItem();
                return;

            case Key.Up:
                e.Handled = true;
                if (OptionsList.SelectedIndex > 0)
                {
                    SelectAndFocus(OptionsList.SelectedIndex - 1);
                }
                return;

            case Key.Down:
                e.Handled = true;
                if (OptionsList.SelectedIndex < OptionsList.Items.Count - 1)
                {
                    SelectAndFocus(OptionsList.SelectedIndex + 1);
                }
                return;

            case Key.Home:
                e.Handled = true;
                SelectAndFocus(0);
                return;

            case Key.End:
                e.Handled = true;
                SelectAndFocus(OptionsList.Items.Count - 1);
                return;
        }
    }

    private void SelectCurrentItem()
    {
        SelectedOption = OptionsList.SelectedIndex switch
        {
            0 => ExitOption.ShutDownComputer,
            1 => ExitOption.LockComputer,
            2 => ExitOption.ExitApplication,
            _ => ExitOption.Cancel
        };

        if (SelectedOption == ExitOption.ShutDownComputer)
        {
            var result = MessageBox.Show(
                "This will shut down your computer. Are you sure?",
                "Confirm Shut Down",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                SelectedOption = ExitOption.Cancel;
            }
        }

        DialogResult = true;
        Close();
    }
}
