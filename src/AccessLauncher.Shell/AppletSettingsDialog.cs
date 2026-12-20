using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// One option on an applet's own settings screen: a label and
// the choices Left and Right cycle through.
public sealed class AppletSettingOption
{
    public required string Label { get; init; }
    public required IReadOnlyList<string> Choices { get; init; }
    public required Func<string> GetValue { get; init; }
    public required Action<string> SetValue { get; init; }
}

// Every applet has its own settings screen, opened from inside
// the applet (Control comma in Modern mode, a letter in
// Classic). Up and Down move between options, Left and Right
// change the selected option, Control S saves, Escape cancels.
public static class AppletSettingsDialog
{
    public static void Show(
        string title,
        IReadOnlyList<AppletSettingOption> options,
        Action<string> announce)
    {
        var values = options.Select(option => option.GetValue()).ToArray();

        var window = new Window
        {
            Title = title,
            Width = 560,
            Height = 320,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current?.MainWindow
        };
        var list = new ListBox();
        AutomationProperties.SetName(list, title);

        void Refresh(int selected)
        {
            list.ItemsSource = options
                .Select((option, i) => $"{option.Label}: {values[i]}")
                .ToArray();
            list.SelectedIndex = selected;
        }

        Refresh(0);
        var panel = new StackPanel { Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock
        {
            Text = $"{title}. Up and Down move between options, Left and Right change an option, Control S saves, Escape cancels.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        });
        panel.Children.Add(list);
        window.Content = panel;

        window.PreviewKeyDown += (_, e) =>
        {
            var selected = Math.Max(0, list.SelectedIndex);
            if (e.Key == Key.Left || e.Key == Key.Right)
            {
                var choices = options[selected].Choices;
                var index = Math.Max(0, choices.ToList().IndexOf(values[selected]));
                index = (index + (e.Key == Key.Right ? 1 : choices.Count - 1)) % choices.Count;
                values[selected] = choices[index];
                Refresh(selected);
                announce($"{options[selected].Label}: {values[selected]}");
                e.Handled = true;
            }
            else if (e.Key == Key.S && e.KeyboardDevice.Modifiers.HasFlag(ModifierKeys.Control))
            {
                for (var i = 0; i < options.Count; i++)
                {
                    options[i].SetValue(values[i]);
                }

                window.Close();
                announce($"{title} saved.");
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                window.Close();
                announce($"{title} cancelled.");
                e.Handled = true;
            }
        };
        window.Loaded += (_, _) =>
        {
            list.Focus();
            announce($"{title}. {options[0].Label}: {values[0]}. Left and Right change, Control S saves, Escape cancels.");
        };
        window.ShowDialog();
    }
}
