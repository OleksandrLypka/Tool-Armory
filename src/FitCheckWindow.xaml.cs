using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ToolArmory
{
    public partial class FitCheckWindow : Window
    {
        private bool _initialized;
        private double _ow, _oh, _od, _bw, _bh, _bd, _clr;
        private bool _fits;

        public FitCheckWindow()
        {
            InitializeComponent();
            _initialized = true;
            Recalculate();
        }

        private static double ParseD(string text, double def)
        {
            if (string.IsNullOrWhiteSpace(text)) return def;
            string s = text.Trim().Replace(',', '.');
            return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : def;
        }

        private void Param_Changed(object sender, EventArgs e)
        {
            if (_initialized) Recalculate();
        }

        private void FitCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_initialized) DrawDiagram();
        }

        private void Recalculate()
        {
            double ow = Math.Max(0.1, ParseD(ObjWBox.Text, 450));
            double oh = Math.Max(0.1, ParseD(ObjHBox.Text, 620));
            double od = Math.Max(0.1, ParseD(ObjDBox.Text, 110));

            double bw = Math.Max(0.1, ParseD(BoxWBox.Text, 500));
            double bh = Math.Max(0.1, ParseD(BoxHBox.Text, 700));
            double bd = Math.Max(0.1, ParseD(BoxDBox.Text, 120));
            double clr = Math.Max(0, ParseD(ClearanceBox.Text, 5));

            bool allowRotate = AllowRotateCheck.IsChecked == true;

            var candidates = allowRotate
                ? new[]
                {
                    (ow, oh, od, "Стандартна (Ш×В×Г)"),
                    (oh, ow, od, "Поворот 90° у площині (В×Ш×Г)"),
                    (ow, od, oh, "Поворот на бік (Ш×Г×В)"),
                    (od, oh, ow, "Поворот 90° по глибині (Г×В×Ш)"),
                    (oh, od, ow, "Поворот (В×Г×Ш)"),
                    (od, ow, oh, "Поворот (Г×Ш×В)")
                }
                : new[] { (ow, oh, od, "Без повороту (Ш×В×Г)") };

            var best = candidates[0];
            double bestMinMargin = double.NegativeInfinity;
            bool anyFits = false;

            foreach (var c in candidates)
            {
                double mw = bw - c.Item1 - clr;
                double mh = bh - c.Item2 - clr;
                double md = bd - c.Item3 - clr;
                double minM = Math.Min(mw, Math.Min(mh, md));
                bool ok = mw >= 0 && mh >= 0 && md >= 0;

                if (ok && (!anyFits || minM > bestMinMargin))
                {
                    anyFits = true;
                    best = c;
                    bestMinMargin = minM;
                }
                else if (!anyFits && minM > bestMinMargin)
                {
                    best = c;
                    bestMinMargin = minM;
                }
            }

            _ow = best.Item1;
            _oh = best.Item2;
            _od = best.Item3;
            _bw = bw;
            _bh = bh;
            _bd = bd;
            _clr = clr;
            _fits = anyFits;

            double dw = Math.Round(bw - _ow, 2);
            double dh = Math.Round(bh - _oh, 2);
            double dd = Math.Round(bd - _od, 2);

            if (anyFits)
            {
                VerdictBorder.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                VerdictBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(134, 239, 172));
                VerdictTitle.Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
                VerdictTitle.Text = "✔ ВПИСУЄТЬСЯ";
                VerdictDetails.Text = $"Орієнтація: {best.Item4} | Запас (з урахуванням зазору {clr:0.#} мм): мін. {bestMinMargin:0.##} мм";
            }
            else
            {
                VerdictBorder.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                VerdictBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(252, 165, 165));
                VerdictTitle.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
                VerdictTitle.Text = "✖ НЕ ВПИСУЄТЬСЯ";
                VerdictDetails.Text = $"Найкраща спроба ({best.Item4}): дефіцит {Math.Abs(bestMinMargin):0.##} мм";
            }

            DetailsBox.Text =
                $"• Об'єкт ({best.Item4}): {_ow:0.#} × {_oh:0.#} × {_od:0.#} мм\n" +
                $"• Місце (контейнер): {_bw:0.#} × {_bh:0.#} × {_bd:0.#} мм (необхідний зазор: {clr:0.#} мм)\n" +
                $"• Запас по ширині (ΔW): {dw:0.##} мм {(dw >= clr ? "✔" : "✖")}\n" +
                $"• Запас по висоті (ΔH): {dh:0.##} мм {(dh >= clr ? "✔" : "✖")}\n" +
                $"• Запас по глибині (ΔD): {dd:0.##} мм {(dd >= clr ? "✔" : "✖")}";

            DrawDiagram();
        }

        private void DrawDiagram()
        {
            FitCanvas.Children.Clear();
            double cw = FitCanvas.ActualWidth;
            double ch = FitCanvas.ActualHeight;
            if (cw < 100 || ch < 80) return;

            double maxW = Math.Max(_bw, _ow);
            double maxH = Math.Max(_bh, _oh);
            double maxD = Math.Max(_bd, _od);

            double totalW = maxW + maxD + 120;
            double scale = Math.Min((cw - 60) / totalW, (ch - 50) / maxH);
            if (scale <= 0) return;

            double ox = (cw - (maxW + maxD) * scale - 40) / 2.0;
            double oy = (ch - maxH * scale) / 2.0;

            // Front view (W x H)
            DrawPair(ox, oy, _bw * scale, _bh * scale, _ow * scale, _oh * scale, "Вид спереду (W × H)");
            // Side view (D x H)
            DrawPair(ox + maxW * scale + 40, oy, _bd * scale, _bh * scale, _od * scale, _oh * scale, "Вид збоку (D × H)");
        }

        private void DrawPair(double x, double y, double bw, double bh, double ow, double oh, string title)
        {
            var tb = new TextBlock { Text = title, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Brushes.DarkSlateGray };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y - 18);
            FitCanvas.Children.Add(tb);

            var box = new Rectangle
            {
                Width = bw,
                Height = bh,
                Stroke = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromRgb(241, 245, 249))
            };
            Canvas.SetLeft(box, x);
            Canvas.SetTop(box, y);
            FitCanvas.Children.Add(box);

            var obj = new Rectangle
            {
                Width = ow,
                Height = oh,
                Stroke = _fits ? new SolidColorBrush(Color.FromRgb(22, 163, 74)) : new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                StrokeThickness = 2,
                Fill = _fits ? new SolidColorBrush(Color.FromArgb(110, 34, 197, 94)) : new SolidColorBrush(Color.FromArgb(110, 239, 68, 68))
            };
            Canvas.SetLeft(obj, x + (bw - ow) / 2.0);
            Canvas.SetTop(obj, y + (bh - oh) / 2.0);
            FitCanvas.Children.Add(obj);
        }
    }
}
