using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ToolArmory
{
    /// <summary>
    /// SolidWorks-style inline arithmetic evaluator for numeric TextBoxes across the entire application.
    /// Evaluates expressions like "2200 - 100 - 750", "450*3", "(2150-1000)/2", "1,5*2", or "=1800/4"
    /// on Enter or LostKeyboardFocus, while safely ignoring plain numbers, dates, codes, and multiline inputs.
    /// </summary>
    public static class MathExpressionHelper
    {
        private static readonly Regex AllowedCharsRegex = new(@"^=?[\d\.,\s\+\-\*/\^\(\)×÷−]+$", RegexOptions.Compiled);
        private static readonly Regex IsoDateRegex = new(@"^\d{4}-\d{1,2}-\d{1,2}$", RegexOptions.Compiled);
        private static readonly Regex PlainNumberRegex = new(@"^[\+\-−]?\d+(?:[\.,]\d+)?$", RegexOptions.Compiled);

        private static bool _registered;

        public static readonly DependencyProperty IsDisabledProperty =
            DependencyProperty.RegisterAttached(
                "IsDisabled",
                typeof(bool),
                typeof(MathExpressionHelper),
                new PropertyMetadata(false));

        public static bool GetIsDisabled(DependencyObject obj) => (bool)obj.GetValue(IsDisabledProperty);

        public static void SetIsDisabled(DependencyObject obj, bool value) => obj.SetValue(IsDisabledProperty, value);

        public static void RegisterGlobalTextBoxHook()
        {
            if (_registered) return;
            _registered = true;

            EventManager.RegisterClassHandler(
                typeof(TextBox),
                UIElement.PreviewKeyDownEvent,
                new KeyEventHandler(OnTextBoxPreviewKeyDown),
                handledEventsToo: false);

            EventManager.RegisterClassHandler(
                typeof(TextBox),
                UIElement.LostKeyboardFocusEvent,
                new KeyboardFocusChangedEventHandler(OnTextBoxLostFocus),
                handledEventsToo: false);
        }

        private static void OnTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            if (sender is not TextBox tb) return;
            if (TryApplyToTextBox(tb))
            {
                // Keep caret at end so user sees the evaluated result immediately
                tb.CaretIndex = tb.Text.Length;
            }
        }

        private static void OnTextBoxLostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is TextBox tb)
                TryApplyToTextBox(tb);
        }

        public static bool TryApplyToTextBox(TextBox tb)
        {
            if (tb == null || tb.IsReadOnly || !tb.IsEnabled || tb.AcceptsReturn || GetIsDisabled(tb))
                return false;

            string raw = tb.Text;
            if (string.IsNullOrWhiteSpace(raw) || raw.IndexOf('\n') >= 0 || raw.IndexOf('\r') >= 0)
                return false;

            if (!TryEvaluateExpression(raw, out double value))
                return false;

            // Round to 4 decimals to eliminate floating-point noise (e.g. 0.1 + 0.2 = 0.3)
            double clean = Math.Round(value, 4);
            if (Math.Abs(clean) < 1e-9) clean = 0;

            string formatted = clean.ToString("0.####", CultureInfo.InvariantCulture);
            if (string.Equals(raw.Trim(), formatted, StringComparison.Ordinal))
                return false;

            tb.Text = formatted;
            return true;
        }

        /// <summary>
        /// Evaluates a pure arithmetic expression containing at least one binary operation (or leading '=').
        /// Returns false for plain numbers, ISO dates (YYYY-MM-DD), text/codes, or invalid syntax.
        /// </summary>
        public static bool TryEvaluateExpression(string input, out double result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(input)) return false;

            string s = input.Trim();
            if (s.Length < 2 || s.Length > 120) return false;
            if (!AllowedCharsRegex.IsMatch(s)) return false;

            bool explicitEq = s.StartsWith("=");
            if (explicitEq) s = s.Substring(1).Trim();
            if (string.IsNullOrEmpty(s)) return false;

            // Skip ISO dates like 2026-12-13
            if (!explicitEq && IsoDateRegex.IsMatch(s)) return false;

            // Normalize Unicode operators and decimal commas
            s = s.Replace('×', '*').Replace('÷', '/').Replace('−', '-').Replace(',', '.');
            string compact = Regex.Replace(s, @"\s+", "");

            // Do not touch plain single numbers (e.g. "450", "-90", "1.5")
            if (!explicitEq && PlainNumberRegex.IsMatch(compact)) return false;

            // Must contain at least one operator (not just parentheses around a number unless leading '=')
            if (!explicitEq && compact.IndexOfAny(new[] { '+', '-', '*', '/', '^' }) < 0)
                return false;

            var parser = new ExprParser(compact);
            if (!parser.TryParse(out double val)) return false;
            if (double.IsNaN(val) || double.IsInfinity(val)) return false;

            result = val;
            return true;
        }

        private ref struct ExprParser
        {
            private readonly string _s;
            private int _pos;

            public ExprParser(string s)
            {
                _s = s;
                _pos = 0;
            }

            public bool TryParse(out double val)
            {
                val = 0;
                if (!ParseAddSub(out val)) return false;
                return _pos == _s.Length;
            }

            private bool ParseAddSub(out double val)
            {
                if (!ParseMulDiv(out val)) return false;
                while (_pos < _s.Length && (_s[_pos] == '+' || _s[_pos] == '-'))
                {
                    char op = _s[_pos++];
                    if (!ParseMulDiv(out double rhs)) return false;
                    val = op == '+' ? val + rhs : val - rhs;
                }
                return true;
            }

            private bool ParseMulDiv(out double val)
            {
                if (!ParsePower(out val)) return false;
                while (_pos < _s.Length && (_s[_pos] == '*' || _s[_pos] == '/'))
                {
                    char op = _s[_pos++];
                    if (!ParsePower(out double rhs)) return false;
                    if (op == '/')
                    {
                        if (Math.Abs(rhs) < 1e-12) return false;
                        val /= rhs;
                    }
                    else
                    {
                        val *= rhs;
                    }
                }
                return true;
            }

            private bool ParsePower(out double val)
            {
                if (!ParseUnary(out val)) return false;
                if (_pos < _s.Length && _s[_pos] == '^')
                {
                    _pos++;
                    if (!ParsePower(out double exp)) return false;
                    val = Math.Pow(val, exp);
                }
                return true;
            }

            private bool ParseUnary(out double val)
            {
                if (_pos < _s.Length && _s[_pos] == '+')
                {
                    _pos++;
                    return ParseUnary(out val);
                }
                if (_pos < _s.Length && _s[_pos] == '-')
                {
                    _pos++;
                    if (!ParseUnary(out val)) return false;
                    val = -val;
                    return true;
                }
                return ParsePrimary(out val);
            }

            private bool ParsePrimary(out double val)
            {
                val = 0;
                if (_pos >= _s.Length) return false;

                if (_s[_pos] == '(')
                {
                    _pos++;
                    if (!ParseAddSub(out val)) return false;
                    if (_pos >= _s.Length || _s[_pos] != ')') return false;
                    _pos++;
                    return true;
                }

                int start = _pos;
                bool hasDot = false;
                while (_pos < _s.Length)
                {
                    char c = _s[_pos];
                    if (char.IsDigit(c)) { _pos++; continue; }
                    if (c == '.' && !hasDot) { hasDot = true; _pos++; continue; }
                    break;
                }

                if (_pos == start) return false;
                return double.TryParse(_s.AsSpan(start, _pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out val);
            }
        }
    }
}
