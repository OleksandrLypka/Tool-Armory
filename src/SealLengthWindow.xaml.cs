using System;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ToolArmory
{
    public partial class SealLengthWindow : Window
    {
        private bool _loading;

        public SealLengthWindow()
        {
            InitializeComponent();
            LoadSavedState();
            Loaded += (_, _) => Recalculate();
            Closing += (_, _) => SaveState();
        }

        private void LoadSavedState()
        {
            _loading = true;
            try
            {
                var s = SettingsStore.Load();
                ModeCombo.SelectedIndex = Math.Clamp(s.SealModeIndex, 0, 2);
                WidthBox.Text = s.SealWidthMm.ToString("0.##", CultureInfo.InvariantCulture);
                HeightBox.Text = s.SealHeightMm.ToString("0.##", CultureInfo.InvariantCulture);
                StripWidthBox.Text = s.SealStripWidthMm.ToString("0.##", CultureInfo.InvariantCulture);
                R1Box.Text = s.SealR1Mm.ToString("0.##", CultureInfo.InvariantCulture);
                R2Box.Text = s.SealR2Mm.ToString("0.##", CultureInfo.InvariantCulture);
                R3Box.Text = s.SealR3Mm.ToString("0.##", CultureInfo.InvariantCulture);
                R4Box.Text = s.SealR4Mm.ToString("0.##", CultureInfo.InvariantCulture);
                ReservePctBox.Text = s.SealReservePct.ToString("0.##", CultureInfo.InvariantCulture);
                ExtraMmBox.Text = s.SealReserveMm.ToString("0.##", CultureInfo.InvariantCulture);

                bool useMm = s.SealReserveMode == 1;
                ReservePctRadio.IsChecked = !useMm;
                ReserveMmRadio.IsChecked = useMm;
                UpdateReserveModeUi();
            }
            finally
            {
                _loading = false;
            }
        }

        private void SaveState()
        {
            SettingsStore.Update(s =>
            {
                s.SealModeIndex = Math.Max(0, ModeCombo.SelectedIndex);
                s.SealWidthMm = ParseVal(WidthBox, 624);
                s.SealHeightMm = ParseVal(HeightBox, 1728);
                s.SealStripWidthMm = ParseVal(StripWidthBox, 15);
                s.SealR1Mm = ParseVal(R1Box, 5);
                s.SealR2Mm = ParseVal(R2Box, 5);
                s.SealR3Mm = ParseVal(R3Box, 10);
                s.SealR4Mm = ParseVal(R4Box, 10);
                s.SealReserveMode = ReserveMmRadio.IsChecked == true ? 1 : 0;
                s.SealReservePct = ParseVal(ReservePctBox, 2);
                s.SealReserveMm = ParseVal(ExtraMmBox, 50);
            });
        }

        private void UpdateReserveModeUi()
        {
            if (ReservePctPanel == null || ReserveMmPanel == null) return;
            bool usePct = ReservePctRadio.IsChecked == true;
            ReservePctPanel.IsEnabled = usePct;
            ReservePctPanel.Opacity = usePct ? 1.0 : 0.45;
            ReserveMmPanel.IsEnabled = !usePct;
            ReserveMmPanel.Opacity = !usePct ? 1.0 : 0.45;
        }

        private void ReserveMode_Changed(object sender, RoutedEventArgs e)
        {
            UpdateReserveModeUi();
            if (!_loading && IsLoaded) Recalculate();
        }

        private void InputChanged(object sender, EventArgs e)
        {
            if (!_loading && IsLoaded) Recalculate();
        }

        private void PreviewCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (IsLoaded) Recalculate();
        }

        private void SameRadii_Click(object sender, RoutedEventArgs e)
        {
            string r1 = R1Box.Text;
            R2Box.Text = r1;
            R3Box.Text = r1;
            R4Box.Text = r1;
        }

        private static double ParseVal(TextBox box, double fallback = 0)
        {
            return double.TryParse(box?.Text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v >= 0
                ? v
                : fallback;
        }

        private static double CalcContourPerimeter(double w, double h, double r1, double r2, double r3, double r4)
        {
            double maxR = Math.Min(w, h) / 2.0;
            r1 = Math.Clamp(r1, 0, maxR);
            r2 = Math.Clamp(r2, 0, maxR);
            r3 = Math.Clamp(r3, 0, maxR);
            r4 = Math.Clamp(r4, 0, maxR);

            // Each rounded corner replaces 2*R of straight lines with (pi/2)*R arc => delta = R*(pi/2 - 2)
            double k = 2.0 - Math.PI / 2.0; // ~0.42920367
            return 2.0 * (w + h) - k * (r1 + r2 + r3 + r4);
        }

        private void Recalculate()
        {
            double w = ParseVal(WidthBox, 624);
            double h = ParseVal(HeightBox, 1728);
            double b = ParseVal(StripWidthBox, 15);
            double r1 = ParseVal(R1Box, 0);
            double r2 = ParseVal(R2Box, 0);
            double r3 = ParseVal(R3Box, 0);
            double r4 = ParseVal(R4Box, 0);
            double resPct = ParseVal(ReservePctBox, 0);
            double extraMm = ParseVal(ExtraMmBox, 0);

            if (w <= 0 || h <= 0) return;

            int mode = ModeCombo.SelectedIndex; // 0 = outer, 1 = center, 2 = inner
            double offsetToOuter = mode switch
            {
                1 => b / 2.0,
                2 => b,
                _ => 0.0
            };

            double wOut = w + 2.0 * offsetToOuter;
            double hOut = h + 2.0 * offsetToOuter;
            double r1Out = r1 + offsetToOuter;
            double r2Out = r2 + offsetToOuter;
            double r3Out = r3 + offsetToOuter;
            double r4Out = r4 + offsetToOuter;

            double wMid = Math.Max(1, wOut - b);
            double hMid = Math.Max(1, hOut - b);
            double r1Mid = Math.Max(0, r1Out - b / 2.0);
            double r2Mid = Math.Max(0, r2Out - b / 2.0);
            double r3Mid = Math.Max(0, r3Out - b / 2.0);
            double r4Mid = Math.Max(0, r4Out - b / 2.0);

            double wIn = Math.Max(1, wOut - 2.0 * b);
            double hIn = Math.Max(1, hOut - 2.0 * b);
            double r1In = Math.Max(0, r1Out - b);
            double r2In = Math.Max(0, r2Out - b);
            double r3In = Math.Max(0, r3Out - b);
            double r4In = Math.Max(0, r4Out - b);

            double lOuter = CalcContourPerimeter(wOut, hOut, r1Out, r2Out, r3Out, r4Out);
            double lCenter = CalcContourPerimeter(wMid, hMid, r1Mid, r2Mid, r3Mid, r4Mid);
            double lInner = CalcContourPerimeter(wIn, hIn, r1In, r2In, r3In, r4In);

            bool usePct = ReservePctRadio?.IsChecked == true;
            double reserveAddMm = usePct ? lCenter * (resPct / 100.0) : extraMm;
            double lOrder = lCenter + reserveAddMm;
            string reserveDesc = usePct
                ? Loc.T("cs.x0045", $"{resPct:0.#}", $"{reserveAddMm:0.#}")
                : Loc.T("cs.x0044", $"{extraMm:0.#}");

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0140", $"{lOuter:0.#}", $"{lOuter / 1000.0:0.###}"));
            sb.AppendLine(Loc.T("cs.x0141", $"{lCenter:0.#}", $"{lCenter / 1000.0:0.###}"));
            sb.AppendLine(Loc.T("cs.x0139", $"{lInner:0.#}", $"{lInner / 1000.0:0.###}"));
            sb.AppendLine($"────────────────────────────────────────");
            sb.AppendLine(Loc.T("cs.x0143", reserveDesc));
            sb.AppendLine(Loc.T("cs.x0013", $"{Math.Ceiling(lOrder):0}", $"{lOrder / 1000.0:0.###}"));
            ResultBox.Text = sb.ToString();

            DrawSketch(wOut, hOut, b, r1Out, r2Out, r3Out, r4Out, lCenter);
        }

        private void DrawSketch(double w, double h, double b, double r1, double r2, double r3, double r4, double lCenter)
        {
            PreviewCanvas.Children.Clear();
            double cw = PreviewCanvas.ActualWidth;
            double ch = PreviewCanvas.ActualHeight;
            if (cw < 80 || ch < 80) return;

            double pad = 54;
            double scale = Math.Min((cw - 2 * pad) / w, (ch - 2 * pad) / h);
            if (scale <= 0) return;

            double rw = w * scale;
            double rh = h * scale;
            double x0 = (cw - rw) / 2.0;
            double y0 = (ch - rh) / 2.0;
            double strokePx = Math.Clamp(b * scale, 2, 26);

            // Outer contour (highlighted in SolidWorks-like sky blue)
            var outer = new Rectangle
            {
                Width = rw,
                Height = rh,
                RadiusX = Math.Min(rw / 2, ((r1 + r2 + r3 + r4) / 4.0) * scale),
                RadiusY = Math.Min(rh / 2, ((r1 + r2 + r3 + r4) / 4.0) * scale),
                Stroke = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                StrokeThickness = strokePx,
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(outer, x0);
            Canvas.SetTop(outer, y0);
            PreviewCanvas.Children.Add(outer);

            // Dashed centerline
            double inset = strokePx / 2.0;
            if (rw > strokePx && rh > strokePx)
            {
                var mid = new Rectangle
                {
                    Width = rw - strokePx,
                    Height = rh - strokePx,
                    Stroke = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                    StrokeThickness = 1.2,
                    StrokeDashArray = new DoubleCollection { 4, 3 },
                    Fill = Brushes.Transparent
                };
                Canvas.SetLeft(mid, x0 + inset);
                Canvas.SetTop(mid, y0 + inset);
                PreviewCanvas.Children.Add(mid);
            }

            // Dimension labels
            AddLabel($"{w:0.#}", x0 + rw / 2 - 18, y0 - 28, "#0F172A", bold: true);
            AddLabel($"{h:0.#}", x0 + rw + 12, y0 + rh / 2 - 10, "#0F172A", bold: true);
            AddLabel($"b = {b:0.#}", x0 + 10, y0 + strokePx + 6, "#0369A1", bold: false);
            AddLabel($"R₁={r1:0.#}  R₂={r2:0.#}", x0 + 8, y0 + rh - 42, "#475569", bold: false);
            AddLabel($"R₃={r3:0.#}  R₄={r4:0.#}", x0 + 8, y0 + rh - 24, "#475569", bold: false);
            AddLabel(Loc.T("cs.x0144", $"{lCenter:0.#}"), x0 + rw / 2 - 58, y0 + rh / 2 - 10, "#1E3A8A", bold: true);
        }

        private void AddLabel(string text, double x, double y, string hexColor, bool bold)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 12,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexColor))
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            PreviewCanvas.Children.Add(tb);
        }
    }
}
