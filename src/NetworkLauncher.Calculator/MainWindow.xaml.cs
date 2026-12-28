using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccessLauncher;

// Calculator as its own small Windows app, first of the small
// apps Network Launcher downloads and sets up. Same behavior
// Kenneth knows from the applet: type an expression, Enter
// evaluates and announces the answer, F6 history, Control L
// clears, Escape closes. No program sounds.
public partial class CalculatorMainWindow : Window
{
    private readonly List<string> _history = new();
    private double _lastAnswer;

    public CalculatorMainWindow()
    {
        InitializeComponent();
        HistoryList.ItemsSource = _history;
        Loaded += (_, _) =>
        {
            SetResult("Calculator. Type an expression, then press Enter. " +
                      "For example, 12 times 8, written 12*8.");
            FocusExpression();
        };
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void FocusExpression()
    {
        Dispatcher.BeginInvoke(
            () =>
            {
                ExpressionBox.Focus();
                ExpressionBox.SelectAll();
                Keyboard.Focus(ExpressionBox);
            },
            DispatcherPriority.Input);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && ExpressionBox.IsKeyboardFocusWithin)
        {
            Evaluate();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && HistoryList.IsKeyboardFocusWithin)
        {
            if (HistoryList.SelectedItem is string entry)
            {
                var equals = entry.LastIndexOf('=');
                if (equals > 0)
                {
                    ExpressionBox.Text = entry[..equals].Trim();
                    ExpressionBox.Focus();
                    ExpressionBox.CaretIndex = ExpressionBox.Text.Length;
                }
            }

            e.Handled = true;
        }
        else if (e.Key == Key.F6)
        {
            if (HistoryList.IsKeyboardFocusWithin)
            {
                ExpressionBox.Focus();
            }
            else
            {
                HistoryList.Focus();
                if (HistoryList.Items.Count > 0)
                {
                    HistoryList.SelectedIndex = 0;
                }
            }

            e.Handled = true;
        }
        else if (e.Key == Key.L &&
                 Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            ExpressionBox.Text = string.Empty;
            ExpressionBox.Focus();
            SetResult("Cleared.");
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private void Evaluate()
    {
        var expression = ExpressionBox.Text.Trim();
        if (expression.Length == 0)
        {
            SetResult("Type an expression first.");
            return;
        }

        if (ExpressionEvaluator.TryEvaluate(
                expression, _lastAnswer, out var value, out var error))
        {
            _lastAnswer = value;
            var formatted = ExpressionEvaluator.Format(value);
            _history.Insert(0, $"{expression} = {formatted}");
            HistoryList.Items.Refresh();
            SetResult($"{expression} equals {formatted}");
            ExpressionBox.Text = formatted;
            ExpressionBox.SelectAll();
        }
        else
        {
            SetResult(error);
        }
    }

    private void SetResult(string message)
    {
        ResultText.Text = message;
        try
        {
    AutomationProperties.SetName(ResultText, message);
            var peer = FrameworkElementAutomationPeer.FromElement(ResultText)
                       ?? FrameworkElementAutomationPeer.CreatePeerForElement(ResultText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch
        {
            // Announcement automation is best effort; never crash.
        }
    }
}
