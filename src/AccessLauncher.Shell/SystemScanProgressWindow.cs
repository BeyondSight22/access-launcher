using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Dominic Wysokinski's follow-up (2026-12-29): after the
// Windows permission prompt is accepted, a separate window
// with a progress bar while SFC runs; when it finishes, a
// dialog with the final SFC output/report, and an error
// dialog if an error occurs.
//
// NVDA restraint: the bar and percent text update quietly.
// Nothing here announces every percent; the service speaks
// only a few milestones through the launcher announcer.
// Closing the progress window does not stop the scan, and
// the final dialog still appears.
internal sealed class SystemScanProgressWindow : Window
{
    private readonly TextBlock _status;
    private readonly ProgressBar _bar;
    private readonly TextBlock _percent;

    public SystemScanProgressWindow()
    {
        Title = "System scan";
        Width = 520;
        Height = 260;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.CanResize;

        _status = new TextBlock
        {
            Text = "System scan is running. Windows is checking " +
                   "its system files. This can take many minutes.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(16, 16, 16, 8)
        };
        AutomationProperties.SetName(_status, _status.Text);

        _bar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Height = 24,
            IsIndeterminate = true,
            Margin = new Thickness(16, 8, 16, 8)
        };
        AutomationProperties.SetName(_bar, "System scan progress");

        _percent = new TextBlock
        {
            Text = "Progress not reported yet.",
            Margin = new Thickness(16, 0, 16, 8)
        };
        AutomationProperties.SetName(_percent, _percent.Text);

        var note = new TextBlock
        {
            Text = "You can close this window and keep using the " +
                   "launcher. Closing it does not stop the scan. " +
                   "A dialog with the final report appears when " +
                   "the scan finishes.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(16, 0, 16, 8)
        };

        var close = new Button
        {
            Content = "Close window, scan keeps running",
            Margin = new Thickness(16, 8, 16, 16),
            Padding = new Thickness(12, 6, 12, 6),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        close.Click += (_, _) => Close();

        var panel = new StackPanel();
        panel.Children.Add(_status);
        panel.Children.Add(_bar);
        panel.Children.Add(_percent);
        panel.Children.Add(note);
        panel.Children.Add(close);
        Content = panel;

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
        };
        Loaded += (_, _) => close.Focus();
    }

    public void UpdateProgress(int? percent, TimeSpan elapsed)
    {
        var minutes = (int)elapsed.TotalMinutes;
        var elapsedText = minutes < 1
            ? "Less than a minute so far."
            : $"About {minutes} minute{(minutes == 1 ? "" : "s")} so far.";
        if (percent is { } value)
        {
            _bar.IsIndeterminate = false;
            _bar.Value = value;
            _percent.Text = $"{value} percent complete. {elapsedText}";
        }
        else
        {
            _bar.IsIndeterminate = true;
            _percent.Text = $"Progress not reported yet. {elapsedText}";
        }

        AutomationProperties.SetName(_percent, _percent.Text);
        AutomationProperties.SetName(
            _bar,
            percent is { } p
                ? $"System scan progress, {p} percent complete"
                : "System scan progress");
    }

    // The final dialog: plain-words summary first, then the
    // full SFC output in a read-only box the arrow keys can
    // read line by line. Errors get the error title.
    public static void ShowReportDialog(
        string summary, string fullOutput, bool isError)
    {
        var dialog = new Window
        {
            Title = isError ? "System scan error" : "System scan report",
            Width = 640,
            Height = 480,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ResizeMode = ResizeMode.CanResize
        };
        if (Application.Current?.MainWindow is { } owner &&
            owner != dialog)
        {
            dialog.Owner = owner;
        }

        var summaryBlock = new TextBlock
        {
            Text = summary,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(16, 16, 16, 8)
        };
        AutomationProperties.SetName(summaryBlock, summary);

        var report = new TextBox
        {
            Text = string.IsNullOrWhiteSpace(fullOutput)
                ? "Windows gave no further output."
                : fullOutput.Replace("\0", string.Empty).Trim(),
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Margin = new Thickness(16, 0, 16, 8),
            MinHeight = 220
        };
        AutomationProperties.SetName(
            report,
            "Full system scan report. Use the arrow keys to read it.");

        var close = new Button
        {
            Content = "Close",
            IsDefault = true,
            IsCancel = true,
            Margin = new Thickness(16, 8, 16, 16),
            Padding = new Thickness(16, 6, 16, 6),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        close.Click += (_, _) => dialog.Close();

        var panel = new DockPanel();
        DockPanel.SetDock(summaryBlock, Dock.Top);
        DockPanel.SetDock(close, Dock.Bottom);
        panel.Children.Add(summaryBlock);
        panel.Children.Add(close);
        panel.Children.Add(report);
        dialog.Content = panel;

        dialog.Loaded += (_, _) =>
        {
            // Land in the report so the arrow keys read it at
            // once; the summary was already announced.
            report.Focus();
            report.CaretIndex = 0;
        };
        dialog.ShowDialog();
    }
}
