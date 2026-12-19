using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ToolArmory
{
    /// <summary>
    /// Converts text typed in the wrong keyboard layout (EN QWERTY <-> UK Ukrainian)
    /// inside any editable TextBox on Pause/Break or Ctrl+Shift+L.
    /// Converts the selection if non-empty, or the entire line / word before caret otherwise.
    /// Manual trigger only so technical codes (SLDPRT, AISI, DXF, M16) are never mangled automatically.
    /// </summary>
    public static class KeyboardLayoutHelper
    {
        private const string EnChars = "`~qwertyuiop[]asdfghjkl;'zxcvbnm,./QWERTYUIOP{}ASDFGHJKL:\"ZXCVBNM<>?";
        private const string UkChars = "'₴йцукенгшщзхїфівапролджєячсмитьбю.ЙЦУКЕНГШЩЗХЇФІВАПРОЛДЖЄЯЧСМИТЬБЮ,";

        private static readonly Dictionary<char, char> EnToUk = new();
        private static readonly Dictionary<char, char> UkToEn = new();
        private static bool _registered;

        static KeyboardLayoutHelper()
        {
            int len = Math.Min(EnChars.Length, UkChars.Length);
            for (int i = 0; i < len; i++)
            {
                char en = EnChars[i];
                char uk = UkChars[i];
                if (!EnToUk.ContainsKey(en)) EnToUk[en] = uk;
                if (!UkToEn.ContainsKey(uk)) UkToEn[uk] = en;
            }
            // Also map Russian layout letters that users occasionally hit (ы/э/ъ/ё)
            UkToEn['ы'] = 's'; UkToEn['Ы'] = 'S';
            UkToEn['э'] = '\''; UkToEn['Э'] = '"';
            UkToEn['ъ'] = ']'; UkToEn['Ъ'] = '}';
            UkToEn['ё'] = '`'; UkToEn['Ё'] = '~';

            // Polish (Programmers) QWERTY diacritics -> corresponding Ukrainian QWERTY physical keys
            EnToUk['ą'] = 'ф'; EnToUk['Ą'] = 'Ф'; // AltGr+a
            EnToUk['ć'] = 'с'; EnToUk['Ć'] = 'С'; // AltGr+c
            EnToUk['ę'] = 'у'; EnToUk['Ę'] = 'У'; // AltGr+e
            EnToUk['ł'] = 'д'; EnToUk['Ł'] = 'Д'; // AltGr+l
            EnToUk['ń'] = 'т'; EnToUk['Ń'] = 'Т'; // AltGr+n
            EnToUk['ó'] = 'щ'; EnToUk['Ó'] = 'Щ'; // AltGr+o
            EnToUk['ś'] = 'і'; EnToUk['Ś'] = 'І'; // AltGr+s
            EnToUk['ź'] = 'ч'; EnToUk['Ź'] = 'Ч'; // AltGr+x
            EnToUk['ż'] = 'я'; EnToUk['Ż'] = 'Я'; // AltGr+z
        }

        public static void RegisterGlobalTextBoxHook()
        {
            if (_registered) return;
            _registered = true;

            EventManager.RegisterClassHandler(
                typeof(TextBox),
                UIElement.PreviewKeyDownEvent,
                new KeyEventHandler(OnTextBoxPreviewKeyDown),
                handledEventsToo: false);
        }

        private static void OnTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox tb || tb.IsReadOnly || !tb.IsEnabled)
                return;

            var mods = Keyboard.Modifiers;
            bool isTrigger = (e.Key == Key.Pause && mods == ModifierKeys.None)
                || (e.Key == Key.L && mods == (ModifierKeys.Control | ModifierKeys.Shift));

            if (!isTrigger) return;

            if (ConvertInTextBox(tb))
                e.Handled = true;
        }

        public static bool ConvertInTextBox(TextBox tb)
        {
            if (tb == null || string.IsNullOrEmpty(tb.Text)) return false;

            int start, length;
            if (tb.SelectionLength > 0)
            {
                start = tb.SelectionStart;
                length = tb.SelectionLength;
            }
            else if (!tb.AcceptsReturn && tb.Text.IndexOf('\n') < 0)
            {
                // Single-line box with no selection: convert the entire field
                start = 0;
                length = tb.Text.Length;
            }
            else
            {
                // Multiline box with no selection: convert the word immediately before the caret
                int caret = Math.Clamp(tb.CaretIndex, 0, tb.Text.Length);
                int wEnd = caret;
                while (wEnd < tb.Text.Length && !char.IsWhiteSpace(tb.Text[wEnd])) wEnd++;
                int wStart = caret;
                while (wStart > 0 && !char.IsWhiteSpace(tb.Text[wStart - 1])) wStart--;
                if (wEnd <= wStart) return false;
                start = wStart;
                length = wEnd - wStart;
            }

            string orig = tb.Text.Substring(start, length);
            string converted = ConvertLayout(orig);
            if (string.Equals(orig, converted, StringComparison.Ordinal))
                return false;

            // Replace via SelectedText so WPF TextBox Undo (Ctrl+Z) preserves the original text
            tb.Select(start, length);
            tb.SelectedText = converted;
            tb.Select(start, converted.Length);
            return true;
        }

        /// <summary>
        /// Auto-detects whether the text has more Latin or Cyrillic letters and maps to the opposite layout.
        /// </summary>
        public static string ConvertLayout(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            int latin = 0, cyrillic = 0;
            foreach (char ch in input)
            {
                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ".IndexOf(ch) >= 0) latin++;
                else if (ch >= '\u0400' && ch <= '\u04FF') cyrillic++;
            }

            var map = cyrillic > latin ? UkToEn : EnToUk;
            var sb = new StringBuilder(input.Length);
            foreach (char ch in input)
            {
                sb.Append(map.TryGetValue(ch, out char mapped) ? mapped : ch);
            }
            return sb.ToString();
        }
    }
}
