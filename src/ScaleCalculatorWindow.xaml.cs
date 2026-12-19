using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ToolArmory
{
    public class ScaleMeasureRow
    {
        public int Index { get; set; }
        public double MeasuredMm { get; set; }
        public double RealMm { get; set; }
        public double RealCm { get; set; }
        public string ScaleLabel { get; set; } = "";
        public string Note { get; set; } = "";
    }

    public partial class ScaleCalculatorWindow : Window
    {
        private static readonly double[] StandardDenominators =
        {
            0.1, 0.2, 0.25, 0.4, 0.5, 1, 2, 2.5, 4, 5, 10, 15, 20, 25, 40, 50, 75, 100, 200, 250, 500, 1000
        };

        private readonly ObservableCollection<ScaleMeasureRow> _rows = new();
        private bool _initialized;
        private double _factor = 20.0;
        private double _nearestStdDenom = 20.0;
        private double _writtenMm = 1000.0;

        public ScaleCalculatorWindow()
        {
            InitializeComponent();
            Title = Loc.T("win.scale.title");
            LogGrid.ItemsSource = _rows;

            var s = SettingsStore.Load();
            WrittenBox.Text = s.ScaleWrittenMm.ToString("0.##", CultureInfo.InvariantCulture);
            MeasuredCalibBox.Text = s.ScaleMeasuredMm.ToString("0.##", CultureInfo.InvariantCulture);

            _initialized = true;
            RecalcCalibration();
            RecalcMeasurement();

            Closing += (_, _) =>
            {
                double w = ParseD(WrittenBox.Text, 1000);
                double m = ParseD(MeasuredCalibBox.Text, 50);
                SettingsStore.Update(st =>
                {
                    st.ScaleWrittenMm = w;
                    st.ScaleMeasuredMm = m;
                });
            };
        }

        private static double ParseD(string text, double def)
        {
            if (string.IsNullOrWhiteSpace(text)) return def;
            string s = text.Trim().Replace(',', '.');
            return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : def;
        }

        private void Calib_Changed(object sender, TextChangedEventArgs e)
        {
            if (!_initialized) return;
            RecalcCalibration();
            RecalcMeasurement();
        }

        private void InputRuler_Changed(object sender, TextChangedEventArgs e)
        {
            if (_initialized) RecalcMeasurement();
        }

        private void InputRuler_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                AddRow_Click(sender, e);
        }

        private void RecalcCalibration()
        {
            double written = Math.Max(0.001, ParseD(WrittenBox.Text, 1000));
            double measured = Math.Max(0.001, ParseD(MeasuredCalibBox.Text, 50));
            _writtenMm = written;
            _factor = written / measured;

            ScaleRatioText.Text = _factor >= 1.0
                ? Loc.T("cs.x0665", $"{_factor:0.##}")
                : Loc.T("cs.x0666", $"{(1.0 / _factor):0.##}");

            FactorText.Text = Loc.T("cs.x0671", $"{_factor:0.####}");

            // Find nearest standard scale
            double bestD = StandardDenominators[0];
            double bestErr = double.MaxValue;
            foreach (double d in StandardDenominators)
            {
                double err = Math.Abs(d - _factor) / _factor;
                if (err < bestErr)
                {
                    bestErr = err;
                    bestD = d;
                }
            }
            _nearestStdDenom = bestD;
            string stdLabel = bestD >= 1.0 ? $"1:{bestD:0.##}" : $"{(1.0 / bestD):0.##}:1";
            StdScaleText.Text = Loc.T("cs.x0684", stdLabel, $"{bestErr * 100:0.#}");
            SnapStdBtn.Content = Loc.T("cs.x1440", stdLabel);
        }

        private void SnapStd_Click(object sender, RoutedEventArgs e)
        {
            double targetMeas = Math.Round(_writtenMm / _nearestStdDenom, 3);
            MeasuredCalibBox.Text = targetMeas.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private void RecalcMeasurement()
        {
            double meas = Math.Max(0, ParseD(InputRulerBox.Text, 0));
            double realMm = Math.Round(meas * _factor, 2);
            double realCm = Math.Round(realMm / 10.0, 2);
            double realM = Math.Round(realMm / 1000.0, 3);

            RealResultText.Text = Loc.T("cs.x0249", $"{realMm:0.##}");
            RealAltText.Text = Loc.T("cs.x0042", $"{realCm:0.##}", $"{realM:0.###}");
        }

        private void AddRow_Click(object sender, RoutedEventArgs e)
        {
            double meas = Math.Max(0, ParseD(InputRulerBox.Text, 0));
            if (meas <= 0) return;

            double realMm = Math.Round(meas * _factor, 2);
            _rows.Add(new ScaleMeasureRow
            {
                Index = _rows.Count + 1,
                MeasuredMm = meas,
                RealMm = realMm,
                RealCm = Math.Round(realMm / 10.0, 2),
                ScaleLabel = _factor >= 1.0 ? $"1:{_factor:0.##}" : $"{(1.0 / _factor):0.##}:1",
                Note = NoteBox.Text?.Trim() ?? ""
            });
            NoteBox.Text = "";
            InputRulerBox.SelectAll();
            InputRulerBox.Focus();
        }

        private void CopyAll_Click(object sender, RoutedEventArgs e)
        {
            if (_rows.Count == 0)
            {
                Clipboard.SetText(RealResultText.Text);
                return;
            }
            var sb = new StringBuilder();
            foreach (var r in _rows)
                sb.AppendLine(Loc.T("cs.x0260", r.Index, $"{r.MeasuredMm:0.##}", $"{r.RealMm:0.##}", $"{r.RealCm:0.##}", r.ScaleLabel, r.Note));
            Clipboard.SetText(sb.ToString());
            MessageBox.Show(this, Loc.T("cs.x0521"), Loc.T("proj.parts.col.done"), MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ClearAll_Click(object sender, RoutedEventArgs e)
        {
            _rows.Clear();
        }
    }
}
