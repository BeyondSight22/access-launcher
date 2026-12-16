using System;
using System.Globalization;

namespace AccessNote;

// Access Calculator expression parser, rewritten for Kenneth.
// Supports + - * / % ^ parentheses, sqrt(), pi, and ans (the last
// answer). Percent means "percent of": 200+10% is not special, but
// 50% alone is 0.5 and 200*10% is 20.
internal static class ExpressionEvaluator
{
    public static bool TryEvaluate(string expression, double lastAnswer, out double result, out string error)
    {
        result = 0;
        error = string.Empty;
        try
        {
            var parser = new Parser(expression, lastAnswer);
            result = parser.ParseExpression();
            parser.SkipSpaces();
            if (!parser.AtEnd)
            {
                error = $"I could not understand the part starting at position {parser.Position + 1}.";
                return false;
            }

            if (double.IsNaN(result) || double.IsInfinity(result))
            {
                error = "That calculation does not have a real answer.";
                return false;
            }

            return true;
        }
        catch (FormatException ex)
        {
            error = ex.Message;
            return false;
        }
        catch (DivideByZeroException)
        {
            error = "You cannot divide by zero.";
            return false;
        }
    }

    public static string Format(double value)
    {
        if (value == Math.Truncate(value) && Math.Abs(value) < 1e15)
        {
            return ((long)value).ToString(CultureInfo.CurrentCulture);
        }

        return value.ToString("0.##########", CultureInfo.CurrentCulture);
    }

    private sealed class Parser
    {
        private readonly string _text;
        private readonly double _lastAnswer;
        private int _pos;

        public Parser(string text, double lastAnswer)
        {
            _text = text ?? string.Empty;
            _lastAnswer = lastAnswer;
        }

        public int Position => _pos;
        public bool AtEnd => _pos >= _text.Length;

        public void SkipSpaces()
        {
            while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos]))
            {
                _pos++;
            }
        }

        public double ParseExpression()
        {
            var value = ParseTerm();
            while (true)
            {
                SkipSpaces();
                if (Consume('+'))
                {
                    value += ParseTerm();
                }
                else if (Consume('-'))
                {
                    value -= ParseTerm();
                }
                else
                {
                    return value;
                }
            }
        }

        private double ParseTerm()
        {
            var value = ParseFactor();
            while (true)
            {
                SkipSpaces();
                if (Consume('*') || Consume('x') || Consume('X'))
                {
                    value *= ParseFactor();
                }
                else if (Consume('/'))
                {
                    var divisor = ParseFactor();
                    if (divisor == 0)
                    {
                        throw new DivideByZeroException();
                    }

                    value /= divisor;
                }
                else
                {
                    return value;
                }
            }
        }

        private double ParseFactor()
        {
            var value = ParseUnary();
            SkipSpaces();
            if (Consume('^'))
            {
                value = Math.Pow(value, ParseFactor());
            }

            return value;
        }

        private double ParseUnary()
        {
            SkipSpaces();
            if (Consume('-'))
            {
                return -ParseUnary();
            }

            if (Consume('+'))
            {
                return ParseUnary();
            }

            var value = ParsePrimary();
            SkipSpaces();
            if (Consume('%'))
            {
                value /= 100.0;
            }

            return value;
        }

        private double ParsePrimary()
        {
            SkipSpaces();
            if (AtEnd)
            {
                throw new FormatException("The expression ends too soon.");
            }

            if (Consume('('))
            {
                var value = ParseExpression();
                SkipSpaces();
                if (!Consume(')'))
                {
                    throw new FormatException("A closing parenthesis is missing.");
                }

                return value;
            }

            if (char.IsDigit(_text[_pos]) || _text[_pos] == '.')
            {
                var start = _pos;
                while (_pos < _text.Length && (char.IsDigit(_text[_pos]) || _text[_pos] == '.'))
                {
                    _pos++;
                }

                if (!double.TryParse(_text[start.._pos], NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                {
                    throw new FormatException("That number is not written correctly.");
                }

                return number;
            }

            if (char.IsLetter(_text[_pos]))
            {
                var start = _pos;
                while (_pos < _text.Length && char.IsLetter(_text[_pos]))
                {
                    _pos++;
                }

                var name = _text[start.._pos].ToLowerInvariant();
                switch (name)
                {
                    case "pi":
                        return Math.PI;
                    case "ans":
                        return _lastAnswer;
                    case "sqrt":
                        SkipSpaces();
                        if (!Consume('('))
                        {
                            throw new FormatException("Square root needs parentheses, like sqrt(9).");
                        }

                        var inner = ParseExpression();
                        SkipSpaces();
                        if (!Consume(')'))
                        {
                            throw new FormatException("A closing parenthesis is missing.");
                        }

                        if (inner < 0)
                        {
                            throw new FormatException("You cannot take the square root of a negative number.");
                        }

                        return Math.Sqrt(inner);
                    default:
                        throw new FormatException($"I do not know '{name}'. Try pi, ans, or sqrt.");
                }
            }

            throw new FormatException($"I could not understand '{_text[_pos]}'.");
        }

        private bool Consume(char c)
        {
            if (_pos < _text.Length && _text[_pos] == c)
            {
                _pos++;
                return true;
            }

            return false;
        }
    }
}
