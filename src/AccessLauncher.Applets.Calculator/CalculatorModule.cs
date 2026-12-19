using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Calculator, rewritten for Kenneth: type an expression,
// Enter evaluates and announces the answer, history below.
internal sealed class CalculatorModule
{
    private TextBlock? _modeText;
    private TextBox? _expressionBox;
    private TextBlock? _resultText;
    private ListBox? _historyList;
    private readonly List<string> _history = new();
    private Action<string> _announce = _ => { };
    private double _lastAnswer;

    public void Enter(TextBlock modeText, TextBox expressionBox, TextBlock resultText, ListBox historyList,
        Action<string>? announce = null)
    {
        _modeText = modeText;
        _expressionBox = expressionBox;
        _resultText = resultText;
        _historyList = historyList;
        _announce = announce ?? (_ => { });
        _modeText.Text = "Calculator";
        AutomationProperties.SetName(_modeText, "Calculator");
        _historyList.ItemsSource = _history;
        SetResult("Calculator. Type an expression, then press Enter. For example, 12 times 8, written 12*8.");
        FocusExpression();
    }

    public void RestoreFocus() => FocusExpression();

    // Focus after the screen is shown; focusing during Enter,
    // before the screen is visible, left NVDA focus elsewhere
    // and typing went nowhere.
    private void FocusExpression()
    {
        if (_expressionBox is null)
        {
            return;
        }

        _expressionBox.Dispatcher.BeginInvoke(
            () =>
            {
                _expressionBox.Focus();
                _expressionBox.SelectAll();
                System.Windows.Input.Keyboard.Focus(_expressionBox);
            },
            System.Windows.Threading.DispatcherPriority.Input);
    }

    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if (key == Key.Enter && _expressionBox?.IsKeyboardFocusWithin == true)
        {
            Evaluate();
            return true;
        }

        if (key == Key.Enter && _historyList?.IsKeyboardFocusWithin == true)
        {
            // Reuse the selected history expression.
            if (_historyList.SelectedItem is string entry)
            {
                var equals = entry.LastIndexOf('=');
                if (_expressionBox is not null && equals > 0)
                {
                    _expressionBox.Text = entry[..equals].Trim();
                    _expressionBox.Focus();
                    _expressionBox.CaretIndex = _expressionBox.Text.Length;
                }
            }

            return true;
        }

        if (key == Key.F6)
        {
            if (_historyList?.IsKeyboardFocusWithin == true)
            {
                _expressionBox?.Focus();
            }
            else
            {
                _historyList?.Focus();
                if (_historyList is not null && _historyList.Items.Count > 0)
                {
                    _historyList.SelectedIndex = 0;
                }
            }

            return true;
        }

        if (modifiers.HasFlag(ModifierKeys.Control) && key == Key.L)
        {
            if (_expressionBox is not null)
            {
                _expressionBox.Text = string.Empty;
                _expressionBox.Focus();
            }

            SetResult("Cleared.");
            return true;
        }

        return false;
    }

    private void Evaluate()
    {
        var expression = _expressionBox?.Text.Trim() ?? string.Empty;
        if (expression.Length == 0)
        {
            SetResult("Type an expression first.");
            return;
        }

        if (ExpressionEvaluator.TryEvaluate(expression, _lastAnswer, out var value, out var error))
        {
            _lastAnswer = value;
            var formatted = ExpressionEvaluator.Format(value);
            _history.Insert(0, $"{expression} = {formatted}");
            _historyList?.Items.Refresh();
            SetResult($"{expression} equals {formatted}");
            if (_expressionBox is not null)
            {
                _expressionBox.Text = formatted;
                _expressionBox.SelectAll();
            }
        }
        else
        {
            SetResult(error);
        }
    }

    private void SetResult(string message)
    {
        if (_resultText is null)
        {
            return;
        }

        _resultText.Text = message;
        AutomationProperties.SetName(_resultText, message);
        var peer = FrameworkElementAutomationPeer.FromElement(_resultText)
                   ?? FrameworkElementAutomationPeer.CreatePeerForElement(_resultText);
        peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        // NVDA did not speak the result live region, so also
        // announce through the app announcer, like other applets.
        _announce(message);
    }
}
