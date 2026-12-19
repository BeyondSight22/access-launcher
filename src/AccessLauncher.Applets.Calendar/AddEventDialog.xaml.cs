using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;

namespace AccessLauncher;

internal partial class AddEventDialog : Window
{
    public string EventTitle => TitleBox.Text.Trim();
    public TimeSpan? EventTime { get; private set; }

    public AddEventDialog(DateTime date)
    {
        InitializeComponent();
        HeaderText.Text = $"Add event on {date:dddd, MMMM d, yyyy}";
        System.Windows.Automation.AutomationProperties.SetName(
            HeaderText, HeaderText.Text);
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => TitleBox.Focus();

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            DialogResult = false;
            Close();
        }
        else if (e.Key == Key.Enter && TitleBox.IsKeyboardFocused)
        {
            e.Handled = true;
            TimeBox.Focus();
        }
        else if (e.Key == Key.Enter && TimeBox.IsKeyboardFocused)
        {
            e.Handled = true;
            Save();
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e) => Save();

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Save()
    {
        if (EventTitle.Length == 0)
        {
            TitleBox.Focus();
            return;
        }

        var timeText = TimeBox.Text.Trim();
        if (timeText.Length > 0)
        {
            if (!DateTime.TryParse(timeText, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed))
            {
                TimeBox.Focus();
                TimeBox.SelectAll();
                return;
            }

            EventTime = parsed.TimeOfDay;
        }

        DialogResult = true;
        Close();
    }
}
