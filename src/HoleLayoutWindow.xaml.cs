using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ToolArmory
{
    public class HoleCoordRow
    {
        public int Index { get; set; }
        public double XFromLeft { get; set; }
        public double YMm { get; set; }
        public string YOrAngle { get; set; } = "—";
        public double XFromRight { get; set; }
        public string StepFromPrev { get; set; } = "—";
        public string ClearGap { get; set; } = "—";
    }

    public partial class HoleLayoutWindow : Window
    {
        private bool _initialized;
        private List<HoleCoordRow> _lastRows = new();
        private double _lastLength = 493.2;
        private double _lastPartH = 300;
        private int _lastBaseShape = 0; // 0: Bar, 1: Circle/Flange, 2: Plate grid
        private double _lastDiam = 8.5;
        private double _lastHoleH = 8.5;
        private int _lastShapeIdx = 0;
        private double _lastPcd = 150;
        private double _lastPitch = 0;

        public HoleLayoutWindow()
        {
            InitializeComponent();
            Title = Loc.T("win.hole.title");
            LoadSavedState();
            _initialized = true;
            UpdateFieldVisibility();
            Recalculate();

            Closing += (_, _) => SaveState();
        }

        private void LoadSavedState()
        {
            var s = SettingsStore.Load();
            ModeCombo.SelectedIndex = Math.Clamp(s.HoleModeIndex, 0, 5);
            LengthBox.Text = s.HoleLengthMm.ToString("0.##", CultureInfo.InvariantCulture);
            CountBox.Text = Math.Max(1, s.HoleCount).ToString(CultureInfo.InvariantCulture);
            LeftMarginBox.Text = s.HoleEdgeLeftMm.ToString("0.##", CultureInfo.InvariantCulture);
            RightMarginBox.Text = s.HoleEdgeRightMm.ToString("0.##", CultureInfo.InvariantCulture);
            PitchBox.Text = s.HolePitchMm.ToString("0.##", CultureInfo.InvariantCulture);
            DiamBox.Text = s.HoleDiameterMm.ToString("0.##", CultureInfo.InvariantCulture);
            HoleHeightBox.Text = s.HoleHeightMm.ToString("0.##", CultureInfo.InvariantCulture);
            ShapeCombo.SelectedIndex = Math.Clamp(s.HoleShapeIndex, 0, 4);
        }

        private void SaveState()
        {
            SettingsStore.Update(s =>
            {
                s.HoleModeIndex = Math.Max(0, ModeCombo.SelectedIndex);
                s.HoleLengthMm = ParseD(LengthBox.Text, 493.2);
                s.HoleCount = Math.Max(1, ParseI(CountBox.Text, 4));
                s.HoleEdgeLeftMm = ParseD(LeftMarginBox.Text, 25);
                s.HoleEdgeRightMm = ParseD(RightMarginBox.Text, 25);
                s.HolePitchMm = ParseD(PitchBox.Text, 150);
                s.HoleDiameterMm = ParseD(DiamBox.Text, 8.5);
                s.HoleHeightMm = ParseD(HoleHeightBox.Text, 8.5);
                s.HoleShapeIndex = Math.Max(0, ShapeCombo.SelectedIndex);
            });
        }

        private static double ParseD(string text, double def)
        {
            if (string.IsNullOrWhiteSpace(text)) return def;
            string s = text.Trim().Replace(',', '.');
            return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : def;
        }

        private static int ParseI(string text, int def)
        {
            return int.TryParse(text?.Trim(), out int v) ? v : def;
        }

        private void BaseShape_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            UpdateFieldVisibility();
            Recalculate();
        }

        private void Mode_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            UpdateFieldVisibility();
            Recalculate();
        }

        private void Shape_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized) return;
            UpdateFieldVisibility();
            Recalculate();
        }

        private void Param_Changed(object sender, TextChangedEventArgs e)
        {
            if (!_initialized) return;
            Recalculate();
        }

        private void DiagramCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_initialized) DrawDiagram();
        }

        private void UpdateFieldVisibility()
        {
            int baseShape = Math.Max(0, BaseShapeCombo.SelectedIndex);
            int mode = Math.Max(0, ModeCombo.SelectedIndex);

            LinearModePanel.Visibility = baseShape == 0 ? Visibility.Visible : Visibility.Collapsed;
            PartHeightRow.Visibility = baseShape == 2 ? Visibility.Visible : Visibility.Collapsed;
            CountYRow.Visibility = (baseShape == 1 || baseShape == 2) ? Visibility.Visible : Visibility.Collapsed;

            if (baseShape == 1) // Circle / Flange
            {
                LengthLabel.Text = Loc.T("cs.x0548");
                CountLabel.Text = Loc.T("cs.x0620");
                CountYLabel.Text = Loc.T("cs.x0842");
                CountRow.Visibility = Visibility.Visible;
                LeftMarginRow.Visibility = Visibility.Visible;
                LeftMarginLabel.Text = Loc.T("cs.x0427");
                RightMarginRow.Visibility = Visibility.Collapsed;
                PitchRow.Visibility = Visibility.Collapsed;
                if (CountYBox.Text == "2") CountYBox.Text = "0";
            }
            else if (baseShape == 2) // Plate grid
            {
                LengthLabel.Text = Loc.T("cs.x1120");
                PartHeightLabel.Text = Loc.T("hole.h");
                CountLabel.Text = Loc.T("cs.x0621");
                CountYLabel.Text = Loc.T("hole.cnt_y");
                CountRow.Visibility = Visibility.Visible;
                LeftMarginRow.Visibility = Visibility.Visible;
                LeftMarginLabel.Text = Loc.T("cs.x0429");
                RightMarginRow.Visibility = Visibility.Collapsed;
                PitchRow.Visibility = Visibility.Collapsed;
                if (CountYBox.Text == "0") CountYBox.Text = "2";
            }
            else // Linear Bar
            {
                LengthLabel.Text = Loc.T("hole.len");
                CountLabel.Text = Loc.T("hole.cnt");
                CountRow.Visibility = (mode == 4 || mode == 5) ? Visibility.Collapsed : Visibility.Visible;
                LeftMarginRow.Visibility = (mode == 0 || mode == 1 || mode == 4 || mode == 5) ? Visibility.Visible : Visibility.Collapsed;
                RightMarginRow.Visibility = mode == 0 ? Visibility.Visible : Visibility.Collapsed;
                PitchRow.Visibility = (mode == 3 || mode == 4 || mode == 5) ? Visibility.Visible : Visibility.Collapsed;
                LeftMarginLabel.Text = mode == 0 ? Loc.T("hole.a1") : Loc.T("cs.x0430");
                PitchLabel.Text = mode == 4 ? Loc.T("cs.x0662") : (mode == 5 ? Loc.T("cs.x0332") : Loc.T("hole.pitch"));
            }

            int shape = Math.Max(0, ShapeCombo.SelectedIndex);
            HeightRow.Visibility = (shape == 2 || shape == 3) ? Visibility.Visible : Visibility.Collapsed;
            DiamLabel.Text = shape switch
            {
                1 => Loc.T("cs.x0958"),
                2 => Loc.T("cs.x1121"),
                3 => Loc.T("cs.x0473"),
                4 => Loc.T("cs.x0884"),
                _ => Loc.T("hole.diam")
            };
        }

        private void Recalculate()
        {
            int baseShape = Math.Max(0, BaseShapeCombo.SelectedIndex);
            int mode = Math.Max(0, ModeCombo.SelectedIndex);
            double L = ParseD(LengthBox.Text, 493.2);
            double H = ParseD(PartHeightBox.Text, 300);
            int N = Math.Max(1, ParseI(CountBox.Text, 4));
            double a1 = ParseD(LeftMarginBox.Text, 25);
            double a2 = mode == 0 ? ParseD(RightMarginBox.Text, 25) : a1;
            double pInput = ParseD(PitchBox.Text, 150);

            int shape = Math.Max(0, ShapeCombo.SelectedIndex);
            double d = Math.Max(0.1, ParseD(DiamBox.Text, 8.5));
            double holeH = (shape == 2 || shape == 3) ? Math.Max(0.1, ParseD(HoleHeightBox.Text, 8.5)) : d;
            double effW = shape == 4 ? Math.Round(d / 0.8660254, 2) : d;

            string warning = "";
            var rows = new List<HoleCoordRow>();
            double pitch = 0;
            double pcd = 0;

            if (L <= 0)
            {
                warning = Loc.T("cs.x0914");
            }
            else if (baseShape == 1) // Circle / Flange (PCD)
            {
                pcd = Math.Max(1, L - 2.0 * a1);
                double radius = pcd / 2.0;
                double startDeg = ParseD(CountYBox.Text, 0);
                double chord = N > 1 ? pcd * Math.Sin(Math.PI / N) : 0;
                pitch = chord;

                if (a1 < effW / 2.0)
                    warning = Loc.T("cs.x1059");
                else if (N > 1 && chord <= effW)
                    warning = Loc.T("cs.x1058", $"{chord:0.##}", $"{effW:0.##}");

                for (int i = 0; i < N; i++)
                {
                    double deg = startDeg + i * (360.0 / N);
                    double rad = deg * Math.PI / 180.0;
                    double x = Math.Round(radius * Math.Cos(rad), 2);
                    double y = Math.Round(radius * Math.Sin(rad), 2);
                    rows.Add(new HoleCoordRow
                    {
                        Index = i + 1,
                        XFromLeft = x,
                        YMm = y,
                        YOrAngle = Loc.T("cs.x0252", $"{y:0.##}", $"{deg:0.#}"),
                        XFromRight = Math.Round(pcd, 2),
                        StepFromPrev = N > 1 ? Math.Round(chord, 2).ToString("0.##") : "—",
                        ClearGap = N > 1 ? Math.Round(chord - effW, 2).ToString("0.##") : "—"
                    });
                }

                KpiPitch.Text = Loc.T("cs.x0170", $"{pcd:0.##}", $"{chord:0.##}");
                KpiMargins.Text = Loc.T("cs.x0428", $"{a1:0.##}");
                KpiCount.Text = Loc.T("cs.x0759", N);
                KpiEdgeClearance.Text = Loc.T("cs.x0775", $"{(a1 - effW / 2.0):0.##}");
            }
            else if (baseShape == 2) // Plate Grid (L x H)
            {
                int ny = Math.Max(1, ParseI(CountYBox.Text, 2));
                double px = N > 1 ? (L - 2.0 * a1) / (N - 1) : 0;
                double py = ny > 1 ? (H - 2.0 * a1) / (ny - 1) : 0;
                pitch = px;

                if (a1 < effW / 2.0)
                    warning = Loc.T("cs.x1060");
                else if ((N > 1 && px <= effW) || (ny > 1 && py <= holeH))
                    warning = Loc.T("cs.x1064");

                int idx = 1;
                for (int r = 0; r < ny; r++)
                {
                    double y = ny == 1 ? H / 2.0 : a1 + r * py;
                    for (int c = 0; c < N; c++)
                    {
                        double x = N == 1 ? L / 2.0 : a1 + c * px;
                        rows.Add(new HoleCoordRow
                        {
                            Index = idx++,
                            XFromLeft = Math.Round(x, 2),
                            YMm = Math.Round(y, 2),
                            YOrAngle = Loc.T("cs.x0249", $"{y:0.##}"),
                            XFromRight = Math.Round(L - x, 2),
                            StepFromPrev = N > 1 ? Math.Round(px, 2).ToString("0.##") : "—",
                            ClearGap = N > 1 ? Math.Round(px - effW, 2).ToString("0.##") : "—"
                        });
                    }
                }

                KpiPitch.Text = Loc.T("cs.x0601", $"{px:0.##}", $"{py:0.##}");
                KpiMargins.Text = Loc.T("cs.x0431", $"{a1:0.##}");
                KpiCount.Text = Loc.T("cs.x0760", N * ny, N, ny);
                KpiEdgeClearance.Text = Loc.T("cs.x0776", $"{(a1 - effW / 2.0):0.##}");
            }
            else // Linear Bar
            {
                if (mode == 0 || mode == 1)
                {
                    if (N == 1)
                    {
                        pitch = 0;
                        a1 = mode == 1 ? L / 2.0 : a1;
                        a2 = L - a1;
                    }
                    else
                    {
                        pitch = (L - a1 - a2) / (N - 1);
                    }
                }
                else if (mode == 2)
                {
                    pitch = L / N;
                    a1 = pitch / 2.0;
                    a2 = pitch / 2.0;
                }
                else if (mode == 3)
                {
                    pitch = pInput;
                    double span = (N - 1) * pitch;
                    a1 = (L - span) / 2.0;
                    a2 = a1;
                }
                else if (mode == 4)
                {
                    double maxP = Math.Max(1.0, pInput);
                    double avail = L - 2.0 * a1;
                    if (avail <= 0)
                    {
                        N = 1;
                        pitch = 0;
                        a1 = L / 2.0;
                        a2 = L / 2.0;
                    }
                    else
                    {
                        int intervals = (int)Math.Ceiling(avail / maxP);
                        N = intervals + 1;
                        pitch = avail / intervals;
                        a2 = a1;
                    }
                }
                else if (mode == 5) // Desired exact pitch -> auto N and centered margins
                {
                    pitch = Math.Max(1.0, pInput);
                    double avail = L - 2.0 * a1;
                    if (avail <= 0)
                    {
                        N = 1;
                        pitch = 0;
                        a1 = L / 2.0;
                        a2 = L / 2.0;
                    }
                    else
                    {
                        int intervals = Math.Max(0, (int)Math.Floor(avail / pitch));
                        N = intervals + 1;
                        double span = (N - 1) * pitch;
                        a1 = (L - span) / 2.0;
                        a2 = a1;
                    }
                }

                if (a1 < 0 || a2 < 0)
                    warning = Loc.T("cs.x1061");
                else if (N > 1 && pitch <= effW)
                    warning = Loc.T("cs.x1062", $"{pitch:0.##}", $"{effW:0.##}");
                else if (a1 < effW / 2.0 || a2 < effW / 2.0)
                    warning = Loc.T("cs.x1065") + (effW / 2.0).ToString("0.##") + Loc.T("cs.x0041");

                for (int i = 0; i < N; i++)
                {
                    double x = (N == 1) ? a1 : a1 + i * pitch;
                    rows.Add(new HoleCoordRow
                    {
                        Index = i + 1,
                        XFromLeft = Math.Round(x, 2),
                        YMm = 0,
                        YOrAngle = Loc.T("cs.x1091"),
                        XFromRight = Math.Round(L - x, 2),
                        StepFromPrev = i == 0 ? "—" : Math.Round(pitch, 2).ToString("0.##"),
                        ClearGap = i == 0 ? "—" : Math.Round(pitch - effW, 2).ToString("0.##")
                    });
                }

                KpiPitch.Text = N > 1 ? Loc.T("cs.x0609", $"{pitch:0.##}") : Loc.T("cs.x0610");
                KpiMargins.Text = Loc.T("cs.x0432", $"{a1:0.##}", $"{a2:0.##}");
                KpiCount.Text = Loc.T("cs.x0759", N);
                double minEdgeBody = Math.Min(a1, a2) - effW / 2.0;
                KpiEdgeClearance.Text = Loc.T("cs.x0775", $"{minEdgeBody:0.##}");
            }

            WarningText.Text = warning;
            WarningBorder.Visibility = string.IsNullOrEmpty(warning) ? Visibility.Collapsed : Visibility.Visible;

            _lastRows = rows;
            _lastLength = L;
            _lastPartH = H;
            _lastBaseShape = baseShape;
            _lastDiam = d;
            _lastHoleH = holeH;
            _lastShapeIdx = shape;
            _lastPcd = pcd;
            _lastPitch = pitch;

            HolesGrid.ItemsSource = rows;
            DrawDiagram();
        }

        private void DrawDiagram()
        {
            DiagramCanvas.Children.Clear();
            double cw = DiagramCanvas.ActualWidth;
            double ch = DiagramCanvas.ActualHeight;
            if (cw < 80 || ch < 60 || _lastLength <= 0) return;

            var strokeBrush = new SolidColorBrush(Color.FromRgb(2, 132, 199));

            if (_lastBaseShape == 1) // Circle / Flange
            {
                double scale = Math.Min((cw - 60) / _lastLength, (ch - 30) / _lastLength);
                double cx = cw / 2.0;
                double cy = ch / 2.0;
                double outerD = _lastLength * scale;
                double pcdPx = _lastPcd * scale;

                var outer = new Ellipse { Width = outerD, Height = outerD, Fill = new SolidColorBrush(Color.FromRgb(226, 232, 240)), Stroke = new SolidColorBrush(Color.FromRgb(51, 65, 85)), StrokeThickness = 1.5 };
                Canvas.SetLeft(outer, cx - outerD / 2);
                Canvas.SetTop(outer, cy - outerD / 2);
                DiagramCanvas.Children.Add(outer);

                var pcdRing = new Ellipse { Width = pcdPx, Height = pcdPx, Stroke = new SolidColorBrush(Color.FromRgb(148, 163, 184)), StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 5, 3 } };
                Canvas.SetLeft(pcdRing, cx - pcdPx / 2);
                Canvas.SetTop(pcdRing, cy - pcdPx / 2);
                DiagramCanvas.Children.Add(pcdRing);

                double wPx = Math.Clamp(_lastDiam * scale, 6, outerD * 0.25);
                double hPx = Math.Clamp(_lastHoleH * scale, 6, outerD * 0.25);

                foreach (var r in _lastRows)
                    DrawSingleHoleShape(cx + r.XFromLeft * scale, cy - r.YMm * scale, wPx, hPx, strokeBrush);
            }
            else if (_lastBaseShape == 2) // Plate Grid
            {
                double scale = Math.Min((cw - 60) / _lastLength, (ch - 30) / Math.Max(1, _lastPartH));
                double pw = _lastLength * scale;
                double ph = _lastPartH * scale;
                double ox = (cw - pw) / 2.0;
                double oy = (ch - ph) / 2.0;

                var plate = new Rectangle { Width = pw, Height = ph, Fill = new SolidColorBrush(Color.FromRgb(226, 232, 240)), Stroke = new SolidColorBrush(Color.FromRgb(51, 65, 85)), StrokeThickness = 1.5 };
                Canvas.SetLeft(plate, ox);
                Canvas.SetTop(plate, oy);
                DiagramCanvas.Children.Add(plate);

                double wPx = Math.Clamp(_lastDiam * scale, 6, Math.Min(pw, ph) * 0.3);
                double hPx = Math.Clamp(_lastHoleH * scale, 6, Math.Min(pw, ph) * 0.3);
                foreach (var r in _lastRows)
                    DrawSingleHoleShape(ox + r.XFromLeft * scale, oy + ph - r.YMm * scale, wPx, hPx, strokeBrush);
            }
            else // Linear Bar
            {
                double padX = 36;
                double availW = cw - 2 * padX;
                double scale = availW / _lastLength;
                double barH = Math.Clamp(ch * 0.28, 28, 54);
                double barTop = (ch - barH) * 0.48;

                var bar = new Rectangle { Width = availW, Height = barH, Fill = new SolidColorBrush(Color.FromRgb(226, 232, 240)), Stroke = new SolidColorBrush(Color.FromRgb(51, 65, 85)), StrokeThickness = 1.5 };
                Canvas.SetLeft(bar, padX);
                Canvas.SetTop(bar, barTop);
                DiagramCanvas.Children.Add(bar);

                DiagramCanvas.Children.Add(new Line { X1 = padX - 8, X2 = padX + availW + 8, Y1 = barTop + barH / 2, Y2 = barTop + barH / 2, Stroke = new SolidColorBrush(Color.FromRgb(148, 163, 184)), StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 6, 3 } });
                DrawDimLine(padX, padX + availW, barTop - 22, Loc.T("cs.x0142", $"{_lastLength:0.##}"), Color.FromRgb(15, 23, 42));

                double wPx = Math.Clamp(_lastDiam * scale, 8, barH * 1.4);
                double hPx = Math.Clamp(_lastHoleH * scale, 8, barH * 0.84);
                double cy = barTop + barH / 2.0;

                foreach (var r in _lastRows)
                {
                    double hx = padX + r.XFromLeft * scale;
                    DrawSingleHoleShape(hx, cy, wPx, hPx, strokeBrush);

                    var lbl = new TextBlock { Text = $"{r.XFromLeft:0.#}", FontSize = 10, Foreground = new SolidColorBrush(Color.FromRgb(30, 64, 175)), FontWeight = FontWeights.SemiBold };
                    Canvas.SetLeft(lbl, hx - 14);
                    Canvas.SetTop(lbl, barTop + barH + 6);
                    DiagramCanvas.Children.Add(lbl);
                }

                if (_lastRows.Count >= 2)
                {
                    double x1 = padX + _lastRows[0].XFromLeft * scale;
                    double x2 = padX + _lastRows[1].XFromLeft * scale;
                    if (x2 - x1 > 28)
                        DrawDimLine(x1, x2, barTop + barH + 28, $"p = {_lastPitch:0.##}", Color.FromRgb(22, 101, 52));
                }
            }
        }

        private void DrawSingleHoleShape(double hx, double cy, double wPx, double hPx, Brush strokeBrush)
        {
            UIElement shapeEl;
            if (_lastShapeIdx == 1 || _lastShapeIdx == 2)
            {
                double hh = _lastShapeIdx == 1 ? wPx : hPx;
                var rect = new Rectangle { Width = wPx, Height = hh, Fill = Brushes.White, Stroke = strokeBrush, StrokeThickness = 2 };
                Canvas.SetLeft(rect, hx - wPx / 2.0);
                Canvas.SetTop(rect, cy - hh / 2.0);
                shapeEl = rect;
            }
            else if (_lastShapeIdx == 3)
            {
                var rect = new Rectangle { Width = Math.Max(wPx, hPx), Height = hPx, RadiusX = hPx / 2.0, RadiusY = hPx / 2.0, Fill = Brushes.White, Stroke = strokeBrush, StrokeThickness = 2 };
                Canvas.SetLeft(rect, hx - rect.Width / 2.0);
                Canvas.SetTop(rect, cy - hPx / 2.0);
                shapeEl = rect;
            }
            else if (_lastShapeIdx == 4)
            {
                double hr = wPx / 2.0;
                var pts = new PointCollection();
                for (int k = 0; k < 6; k++)
                {
                    double ang = k * Math.PI / 3.0;
                    pts.Add(new Point(hx + hr * Math.Cos(ang), cy + hr * Math.Sin(ang)));
                }
                shapeEl = new Polygon { Points = pts, Fill = Brushes.White, Stroke = strokeBrush, StrokeThickness = 2 };
            }
            else
            {
                double cr = wPx / 2.0;
                var ell = new Ellipse { Width = cr * 2, Height = cr * 2, Fill = Brushes.White, Stroke = strokeBrush, StrokeThickness = 2 };
                Canvas.SetLeft(ell, hx - cr);
                Canvas.SetTop(ell, cy - cr);
                shapeEl = ell;
            }
            DiagramCanvas.Children.Add(shapeEl);
        }

        private void DrawDimLine(double x1, double x2, double y, string text, Color color)
        {
            var brush = new SolidColorBrush(color);
            DiagramCanvas.Children.Add(new Line { X1 = x1, X2 = x2, Y1 = y, Y2 = y, Stroke = brush, StrokeThickness = 1.2 });
            DiagramCanvas.Children.Add(new Line { X1 = x1, X2 = x1, Y1 = y - 4, Y2 = y + 4, Stroke = brush, StrokeThickness = 1.2 });
            DiagramCanvas.Children.Add(new Line { X1 = x2, X2 = x2, Y1 = y - 4, Y2 = y + 4, Stroke = brush, StrokeThickness = 1.2 });

            var tb = new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = brush, Background = Brushes.White, Padding = new Thickness(3, 0, 3, 0) };
            Canvas.SetLeft(tb, (x1 + x2) / 2.0 - 28);
            Canvas.SetTop(tb, y - 9);
            DiagramCanvas.Children.Add(tb);
        }

        private void CopyCoords_Click(object sender, RoutedEventArgs e)
        {
            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x0462", $"{_lastLength:0.##}", _lastRows.Count, $"{_lastPitch:0.##}"));
            foreach (var r in _lastRows)
                sb.AppendLine(Loc.T("cs.x0259", r.Index, $"{r.XFromLeft:0.##}", r.YOrAngle));
            Clipboard.SetText(sb.ToString());
            MessageBox.Show(this, Loc.T("cs.x0591"), Loc.T("proj.parts.col.done"), MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CopySummary_Click(object sender, RoutedEventArgs e)
        {
            string summary = $"{KpiPitch.Text} | {KpiMargins.Text} | {KpiCount.Text} | {KpiEdgeClearance.Text}";
            Clipboard.SetText(summary);
        }
    }
}
