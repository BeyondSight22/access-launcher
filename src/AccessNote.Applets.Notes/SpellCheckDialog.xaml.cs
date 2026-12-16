using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessNote;

// Spell checker suggestions for one misspelled word. Plain string
// items and focus follows selection, so NVDA reads each suggestion.
internal partial class SpellCheckDialog : Window
{
    public string? Replacement { get; private set; }

    public SpellCheckDialog(string misspelledWord, IReadOnlyList<string> suggestions)
    {
        InitializeComponent();
        HeaderText.Text = $"Misspelled: {misspelledWord}";
        System.Windows.Automation.AutomationProperties.SetName(
            HeaderText, $"Misspelled word {misspelledWord}. Choose a suggestion.");
        SuggestionsList.ItemsSource = suggestions;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(
            () => SelectAndFocus(0),
            System.Windows.Threading.DispatcherPriority.Input);
    }

    private void SelectAndFocus(int index)
    {
        if (SuggestionsList.Items.Count == 0)
        {
            return;
        }

        SuggestionsList.SelectedIndex = index;
        SuggestionsList.UpdateLayout();
        if (SuggestionsList.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem item)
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
                Replacement = null;
                DialogResult = true;
                Close();
                return;
            case Key.Enter:
                e.Handled = true;
                Replacement = SuggestionsList.SelectedItem as string;
                DialogResult = true;
                Close();
                return;
            case Key.Up:
                e.Handled = true;
                if (SuggestionsList.SelectedIndex > 0)
                {
                    SelectAndFocus(SuggestionsList.SelectedIndex - 1);
                }
                return;
            case Key.Down:
                e.Handled = true;
                if (SuggestionsList.SelectedIndex < SuggestionsList.Items.Count - 1)
                {
                    SelectAndFocus(SuggestionsList.SelectedIndex + 1);
                }
                return;
        }
    }
}
