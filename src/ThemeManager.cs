using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;

namespace ToolArmory
{
    public enum AppTheme
    {
        Light = 0,
        Dark = 1
    }

    /// <summary>
    /// Centralized WPF theme manager for ToolArmory (Light & Dark engineering themes).
    /// Swaps ResourceDictionaries live, sets Windows 10/11 native dark title bar via DWM,
    /// and remaps legacy inline light-mode hex colors across BOTH visual and logical trees
    /// while preserving original brushes losslessly when switching back to Light Mode.
    /// </summary>
    public static class ThemeManager
    {
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaUseImmersiveDarkModeLegacy = 19;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private static readonly Uri LightUri = new("Themes/LightTheme.xaml", UriKind.Relative);
        private static readonly Uri DarkUri = new("Themes/DarkTheme.xaml", UriKind.Relative);
        private static readonly Uri ControlsUri = new("Themes/Controls.xaml", UriKind.Relative);

        // Stores original inline brushes so toggling Dark -> Light restores everything cleanly
        private static readonly ConditionalWeakTable<DependencyObject, Dictionary<DependencyProperty, object>> _savedOriginals = new();

        public static AppTheme Current { get; private set; } = AppTheme.Light;
        public static bool IsDark => Current == AppTheme.Dark;

        public static SolidColorBrush AdaptiveBrush(string lightHex, string darkHex) =>
            new((Color)ColorConverter.ConvertFromString(IsDark ? darkHex : lightHex));

        public static event Action<AppTheme> ThemeChanged;

        // Exact mapping of legacy inline light-mode hexes -> dark-mode equivalents
        private static readonly Dictionary<uint, Color> DarkBgMap = new()
        {
            [0xFFF8FAFC] = Color.FromRgb(0x0F, 0x17, 0x2A), // Page bg -> Slate 900
            [0xFFF4F6F9] = Color.FromRgb(0x0F, 0x17, 0x2A),
            [0xFFFFFFFF] = Color.FromRgb(0x1E, 0x29, 0x3B), // White card -> Slate 800
            [0xFFF1F5F9] = Color.FromRgb(0x16, 0x20, 0x32), // Subtle bar -> Slate 850
            [0xFFE2E8F0] = Color.FromRgb(0x26, 0x33, 0x46),
            [0xFFEFF6FF] = Color.FromRgb(0x17, 0x25, 0x54), // Soft blue -> Deep cobalt
            [0xFFF0F9FF] = Color.FromRgb(0x0C, 0x2D, 0x48), // Soft sky
            [0xFFE0F2FE] = Color.FromRgb(0x0C, 0x4A, 0x6E),
            [0xFFDBEAFE] = Color.FromRgb(0x1E, 0x3A, 0x8A),
            [0xFFEEF2FF] = Color.FromRgb(0x1E, 0x1B, 0x4B), // Soft indigo
            [0xFFF0FDF4] = Color.FromRgb(0x05, 0x2E, 0x16), // Soft green -> Deep emerald
            [0xFFDCFCE7] = Color.FromRgb(0x14, 0x53, 0x2D),
            [0xFFECFDF5] = Color.FromRgb(0x05, 0x2E, 0x16),
            [0xFFCCFBF1] = Color.FromRgb(0x13, 0x4E, 0x4A), // Soft teal
            [0xFFFEF2F2] = Color.FromRgb(0x45, 0x0A, 0x0A), // Soft red
            [0xFFFEE2E2] = Color.FromRgb(0x7F, 0x1D, 0x1D),
            [0xFFFFFBEB] = Color.FromRgb(0x45, 0x1A, 0x03), // Soft amber
            [0xFFFEF9C3] = Color.FromRgb(0x42, 0x20, 0x06),
            [0xFFFEF3C7] = Color.FromRgb(0x78, 0x35, 0x0F),
            [0xFFFFF7ED] = Color.FromRgb(0x43, 0x14, 0x07), // Soft orange
            [0xFFFFEDD5] = Color.FromRgb(0x7C, 0x2D, 0x12),
            [0xFFFCE7F3] = Color.FromRgb(0x50, 0x07, 0x24), // Soft pink
            [0xFFF5F3FF] = Color.FromRgb(0x2E, 0x10, 0x65), // Soft violet
            [0xFFEDE9FE] = Color.FromRgb(0x4C, 0x1D, 0x95),
            [0xFFECFEFF] = Color.FromRgb(0x08, 0x33, 0x44), // Soft cyan
            [0xFFCFFAFE] = Color.FromRgb(0x16, 0x4E, 0x63),
        };

        private static readonly Dictionary<uint, Color> DarkFgMap = new()
        {
            [0xFF0F172A] = Color.FromRgb(0xF1, 0xF5, 0xF9), // Ink -> Slate 100
            [0xFF000000] = Color.FromRgb(0xF1, 0xF5, 0xF9),
            [0xFF1E293B] = Color.FromRgb(0xE2, 0xE8, 0xF0),
            [0xFF334155] = Color.FromRgb(0xCB, 0xD5, 0xE1),
            [0xFF475569] = Color.FromRgb(0x94, 0xA3, 0xB8),
            [0xFF64748B] = Color.FromRgb(0x94, 0xA3, 0xB8),
            [0xFF808080] = Color.FromRgb(0x94, 0xA3, 0xB8), // Gray
            [0xFF1E3A8A] = Color.FromRgb(0x93, 0xC5, 0xFD), // Dark blue text -> Sky 300
            [0xFF1E40AF] = Color.FromRgb(0x93, 0xC5, 0xFD),
            [0xFF1D4ED8] = Color.FromRgb(0x60, 0xA5, 0xFA),
            [0xFF0C4A6E] = Color.FromRgb(0x7D, 0xD3, 0xFC),
            [0xFF075985] = Color.FromRgb(0x7D, 0xD3, 0xFC),
            [0xFF3730A3] = Color.FromRgb(0xA5, 0xB4, 0xFC),
            [0xFF14532D] = Color.FromRgb(0x86, 0xEF, 0xAC), // Dark green text -> Emerald 300
            [0xFF166534] = Color.FromRgb(0x86, 0xEF, 0xAC),
            [0xFF15803D] = Color.FromRgb(0x4A, 0xDE, 0x80),
            [0xFF065F46] = Color.FromRgb(0x6E, 0xE7, 0xB7),
            [0xFF047857] = Color.FromRgb(0x34, 0xD3, 0x99),
            [0xFF115E59] = Color.FromRgb(0x5E, 0xEA, 0xD4),
            [0xFF991B1B] = Color.FromRgb(0xFC, 0xA5, 0xA5), // Dark red text -> Red 300
            [0xFFB91C1C] = Color.FromRgb(0xF8, 0x71, 0x71),
            [0xFF9D174D] = Color.FromRgb(0xF9, 0xA8, 0xD4),
            [0xFF9A3412] = Color.FromRgb(0xFD, 0xBA, 0x74), // Dark orange text -> Orange 300
            [0xFF92400E] = Color.FromRgb(0xFC, 0xD3, 0x4D),
            [0xFF854D0E] = Color.FromRgb(0xFD, 0xE0, 0x47),
            [0xFF78350F] = Color.FromRgb(0xFD, 0xE6, 0x8A),
            [0xFFB45309] = Color.FromRgb(0xFB, 0xBF, 0x24),
            [0xFF4C1D95] = Color.FromRgb(0xC4, 0xB5, 0xFD), // Dark purple text
            [0xFF5B21B6] = Color.FromRgb(0xC4, 0xB5, 0xFD),
            [0xFF6D28D9] = Color.FromRgb(0xC4, 0xB5, 0xFD),
            [0xFF0E7490] = Color.FromRgb(0x67, 0xE8, 0xF9),
        };

        private static readonly Dictionary<uint, Color> DarkBorderMap = new()
        {
            [0xFFCBD5E1] = Color.FromRgb(0x33, 0x41, 0x55),
            [0xFFE2E8F0] = Color.FromRgb(0x26, 0x33, 0x46),
            [0xFFBFDBFE] = Color.FromRgb(0x1E, 0x40, 0xAF),
            [0xFF93C5FD] = Color.FromRgb(0x25, 0x63, 0xEB),
            [0xFF7DD3FC] = Color.FromRgb(0x03, 0x69, 0xA1),
            [0xFFC7D2FE] = Color.FromRgb(0x43, 0x38, 0xCA),
            [0xFF86EFAC] = Color.FromRgb(0x16, 0x65, 0x34),
            [0xFFBBF7D0] = Color.FromRgb(0x14, 0x53, 0x2D),
            [0xFF5EEAD4] = Color.FromRgb(0x0F, 0x76, 0x6E),
            [0xFFFCA5A5] = Color.FromRgb(0x99, 0x1B, 0x1B),
            [0xFFFECACA] = Color.FromRgb(0x99, 0x1B, 0x1B),
            [0xFFF9A8D4] = Color.FromRgb(0x9D, 0x17, 0x4D),
            [0xFFFED7AA] = Color.FromRgb(0x9A, 0x34, 0x12),
            [0xFFFDBA74] = Color.FromRgb(0xC2, 0x41, 0x0C),
            [0xFFFDE68A] = Color.FromRgb(0x92, 0x40, 0x0E),
            [0xFFFCD34D] = Color.FromRgb(0xB4, 0x53, 0x09),
            [0xFFF59E0B] = Color.FromRgb(0xB4, 0x53, 0x09),
            [0xFFC4B5FD] = Color.FromRgb(0x5B, 0x21, 0xB6),
            [0xFFDDD6FE] = Color.FromRgb(0x5B, 0x21, 0xB6),
            [0xFFA5F3FC] = Color.FromRgb(0x0E, 0x74, 0x90),
        };

        public static void Apply(AppTheme theme)
        {
            Current = theme;
            var app = Application.Current;
            if (app == null) return;

            var merged = app.Resources.MergedDictionaries;
            for (int i = merged.Count - 1; i >= 0; i--)
            {
                string src = merged[i].Source?.OriginalString ?? "";
                if (src.Contains("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                    src.Contains("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase))
                {
                    merged.RemoveAt(i);
                }
            }

            merged.Insert(0, new ResourceDictionary { Source = theme == AppTheme.Dark ? DarkUri : LightUri });

            bool hasControls = merged.Any(d => (d.Source?.OriginalString ?? "").Contains("Controls.xaml", StringComparison.OrdinalIgnoreCase));
            if (!hasControls)
                merged.Add(new ResourceDictionary { Source = ControlsUri });

            foreach (Window win in app.Windows.OfType<Window>())
            {
                ApplyToWindow(win);
            }

            ThemeChanged?.Invoke(theme);
        }

        public static void ApplyToWindow(Window win)
        {
            if (win == null) return;
            ApplyTitleBarTheme(win, IsDark);
            var visited = new HashSet<DependencyObject>();
            ApplyTreeRemap(win, IsDark, visited);
        }

        public static void ApplyTitleBarTheme(Window win, bool dark)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(win).Handle;
                if (hwnd == IntPtr.Zero) return;
                int val = dark ? 1 : 0;
                if (DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref val, sizeof(int)) != 0)
                    DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeLegacy, ref val, sizeof(int));
            }
            catch { }
        }

        private static void ApplyTreeRemap(DependencyObject root, bool toDark, HashSet<DependencyObject> visited)
        {
            if (root == null || !visited.Add(root)) return;

            // Never tamper with dark CAD canvases or dark code boxes
            if (root is Grid g && g.Background is SolidColorBrush gb && ColorKey(gb.Color) == 0xFF0B1220)
                return;
            if (root is TextBox tb && tb.Background is SolidColorBrush tbb && ColorKey(tbb.Color) == 0xFF0F172A)
                return;

            if (root is Control ctrl)
            {
                RemapProperty(ctrl, Control.BackgroundProperty, DarkBgMap, toDark, isBackground: true);
                RemapProperty(ctrl, Control.ForegroundProperty, DarkFgMap, toDark, isBackground: false);
                RemapProperty(ctrl, Control.BorderBrushProperty, DarkBorderMap, toDark, isBackground: false);
            }
            else if (root is Panel panel)
            {
                RemapProperty(panel, Panel.BackgroundProperty, DarkBgMap, toDark, isBackground: true);
            }
            else if (root is Border border)
            {
                RemapProperty(border, Border.BackgroundProperty, DarkBgMap, toDark, isBackground: true);
                RemapProperty(border, Border.BorderBrushProperty, DarkBorderMap, toDark, isBackground: false);
            }
            else if (root is TextBlock textBlock)
            {
                RemapProperty(textBlock, TextBlock.ForegroundProperty, DarkFgMap, toDark, isBackground: false);
            }

            // 1. Traverse visual tree (rendered controls, template parts, DataGrid/ListBox containers)
            if (root is Visual)
            {
                int count = VisualTreeHelper.GetChildrenCount(root);
                for (int i = 0; i < count; i++)
                    ApplyTreeRemap(VisualTreeHelper.GetChild(root, i), toDark, visited);
            }

            // 2. Traverse logical tree (catches unrendered tabs, collapsed panels, newly re-parented Window.Content, ComboBoxItems, ContextMenus)
            try
            {
                foreach (object child in LogicalTreeHelper.GetChildren(root))
                {
                    if (child is DependencyObject dobj)
                        ApplyTreeRemap(dobj, toDark, visited);
                }
            }
            catch { }

            // 3. Also walk ContextMenu if attached
            if (root is FrameworkElement fe && fe.ContextMenu != null)
                ApplyTreeRemap(fe.ContextMenu, toDark, visited);
        }

        private static void RemapProperty(
            DependencyObject obj,
            DependencyProperty dp,
            Dictionary<uint, Color> map,
            bool toDark,
            bool isBackground)
        {
            if (toDark)
            {
                // Only remap explicit local SolidColorBrush values (not DynamicResource/Style/Binding values!)
                object local = obj.ReadLocalValue(dp);
                if (local == DependencyProperty.UnsetValue || local is not SolidColorBrush scb)
                    return;

                Color c = scb.Color;
                if (c.A == 0) return; // Transparent

                uint key = ColorKey(c);
                Color darkColor;
                if (!map.TryGetValue(key, out darkColor))
                {
                    // Smart fallback for unmapped pale backgrounds (excluding canvas shapes & saturated accent buttons)
                    if (isBackground && obj is not Canvas && RelativeLuminance(c) > 0.84)
                    {
                        darkColor = DarkenPaleTint(c);
                    }
                    else
                    {
                        return;
                    }
                }

                var dict = _savedOriginals.GetOrCreateValue(obj);
                if (!dict.ContainsKey(dp))
                    dict[dp] = local;

                obj.SetValue(dp, new SolidColorBrush(darkColor));
            }
            else
            {
                if (_savedOriginals.TryGetValue(obj, out var dict) && dict.TryGetValue(dp, out var orig))
                {
                    obj.SetValue(dp, orig);
                    dict.Remove(dp);
                }
            }
        }

        private static double RelativeLuminance(Color c) =>
            (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;

        private static Color DarkenPaleTint(Color c)
        {
            // Keep subtle hue tint while dropping brightness into dark slate range
            byte r = (byte)Math.Clamp((int)(0x16 + (c.R - 220) * 0.35), 0x12, 0x30);
            byte g = (byte)Math.Clamp((int)(0x20 + (c.G - 220) * 0.35), 0x18, 0x35);
            byte b = (byte)Math.Clamp((int)(0x32 + (c.B - 220) * 0.35), 0x22, 0x48);
            return Color.FromArgb(c.A, r, g, b);
        }

        private static uint ColorKey(Color c) =>
            ((uint)c.A << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;
    }
}
