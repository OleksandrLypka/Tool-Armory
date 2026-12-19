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
                    (ow, oh, od, Loc.T("cs.x0951")),
                    (oh, ow, od, Loc.T("cs.x0789")),
                    (ow, od, oh, Loc.T("cs.x0790")),
                    (od, oh, ow, Loc.T("cs.x0788")),
                    (oh, od, ow, Loc.T("cs.x0786")),
                    (od, ow, oh, Loc.T("cs.x0787"))
                }
                : new[] { (ow, oh, od, Loc.T("cs.x0334")) };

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
                VerdictTitle.Text = Loc.T("ui.x021");
                VerdictDetails.Text = Loc.T("cs.x0756", best.Item4, $"{clr:0.#}", $"{bestMinMargin:0.##}");
            }
            else
            {
                VerdictBorder.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                VerdictBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(252, 165, 165));
                VerdictTitle.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
                VerdictTitle.Text = Loc.T("cs.x1472");
                VerdictDetails.Text = Loc.T("cs.x0685", best.Item4, $"{Math.Abs(bestMinMargin):0.##}");
            }

            DetailsBox.Text =
                Loc.T("cs.x1290", best.Item4, $"{_ow:0.#}", $"{_oh:0.#}", $"{_od:0.#}") +
                Loc.T("cs.x1283", $"{_bw:0.#}", $"{_bh:0.#}", $"{_bd:0.#}", $"{clr:0.#}") +
                Loc.T("cs.x1252", $"{dw:0.##}", (dw >= clr ? "✔" : "✖")) +
                Loc.T("cs.x1250", $"{dh:0.##}", (dh >= clr ? "✔" : "✖")) +
                Loc.T("cs.x1251", $"{dd:0.##}", (dd >= clr ? "✔" : "✖"));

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
            DrawPair(ox, oy, _bw * scale, _bh * scale, _ow * scale, _oh * scale, Loc.T("cs.x0379"));
            // Side view (D x H)
            DrawPair(ox + maxW * scale + 40, oy, _bd * scale, _bh * scale, _od * scale, _oh * scale, Loc.T("cs.x0378"));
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
