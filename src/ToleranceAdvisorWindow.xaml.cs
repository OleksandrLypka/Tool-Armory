using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ToolArmory
{
    public partial class ToleranceAdvisorWindow : Window
    {
        private class ScenarioItem
        {
            public string Title { get; set; }
            public string GeneralTol { get; set; }
            public string RaRange { get; set; }
            public string Details { get; set; }
            public string TtText { get; set; }
            public char IsoClass { get; set; } // 'f', 'm', 'c', 'w' (welded)
        }

        private class IsoRow
        {
            public string Range { get; set; }
            public string Fine { get; set; }
            public string Medium { get; set; }
            public string Coarse { get; set; }
        }

        private class RaRow
        {
            public string Ra { get; set; }
            public string Usage { get; set; }
        }

        private readonly List<ScenarioItem> _scenarios;

        public ToleranceAdvisorWindow()
        {
            InitializeComponent();

            _scenarios = new List<ScenarioItem>
            {
                new()
                {
                    Title = Loc.T("tol.sc.machining"),
                    GeneralTol = "ISO 2768-mK (H14, h14, ±IT14/2)",
                    RaRange = "Ra 6.3 (або Ra 3.2)",
                    Details = Loc.T("tol.sc.machining.desc"),
                    TtText = "1. Неуказані граничні відхилення розмірів: H14, h14, ±IT14/2 (ISO 2768-mK).\n2. Неуказана шорсткість поверхонь: Ra 6.3.",
                    IsoClass = 'm'
                },
                new()
                {
                    Title = Loc.T("tol.sc.precision"),
                    GeneralTol = "ISO 2768-fH",
                    RaRange = "Ra 1.6 – Ra 3.2",
                    Details = Loc.T("tol.sc.precision.desc"),
                    TtText = "1. Неуказані граничні відхилення розмірів: ISO 2768-fH.\n2. Неуказана шорсткість поверхонь: Ra 3.2 (для посадок Ra 0.8–1.6).",
                    IsoClass = 'f'
                },
                new()
                {
                    Title = Loc.T("tol.sc.sheet"),
                    GeneralTol = "ISO 2768-cL (лазер ±0.2, згин ±0.5)",
                    RaRange = "Rz 40 / без обробки",
                    Details = Loc.T("tol.sc.sheet.desc"),
                    TtText = "1. Неуказані граничні відхилення розмірів: ISO 2768-c (гнуття ±0.5 мм, лазер ±0.2 мм).\n2. Торці різу та поверхні — без додаткової мехобробки.",
                    IsoClass = 'c'
                },
                new()
                {
                    Title = Loc.T("tol.sc.welded"),
                    GeneralTol = "ISO 13920-B / ISO 2768-c",
                    RaRange = "Ra 12.5 (шви під фарбування Ra 6.3)",
                    Details = Loc.T("tol.sc.welded.desc"),
                    TtText = "1. Граничні відхилення зварної конструкції згідно з ISO 13920-B.\n2. Зварні шви зачистити врівень з основним металом (Ra 6.3).",
                    IsoClass = 'w'
                },
                new()
                {
                    Title = Loc.T("tol.sc.bearing"),
                    GeneralTol = "Вал k6 / Корпус H7",
                    RaRange = "Ra 0.8 – Ra 1.6",
                    Details = Loc.T("tol.sc.bearing.desc"),
                    TtText = "1. Посадкові шийки під підшипники: вал k6 (Ra 0.8), корпус H7 (Ra 1.6).\n2. Торці упорних буртиків: Ra 1.6, биття ≤ 0.02 мм.",
                    IsoClass = 'f'
                },
                new()
                {
                    Title = Loc.T("tol.sc.sliding"),
                    GeneralTol = "H7/g6 або H8/f7",
                    RaRange = "Ra 0.8 – Ra 1.6",
                    Details = Loc.T("tol.sc.sliding.desc"),
                    TtText = "1. Рухоме з'єднання (вісь/втулка): отвір H7 (Ra 1.6), вал g6 (Ra 0.8).",
                    IsoClass = 'f'
                },
                new()
                {
                    Title = Loc.T("tol.sc.fastener"),
                    GeneralTol = "H12 / H13 (вільний отвір)",
                    RaRange = "Ra 6.3 – Ra 12.5",
                    Details = Loc.T("tol.sc.fastener.desc"),
                    TtText = "1. Кріпильні отвори під болти — по 12–13 квалітету (H12/H13), притупити кромки 0.5×45°.",
                    IsoClass = 'm'
                }
            };

            foreach (var s in _scenarios)
                ScenarioCombo.Items.Add(s.Title);
            ScenarioCombo.SelectedIndex = 0;

            IsoGrid.ItemsSource = new List<IsoRow>
            {
                new() { Range = "0.5 – 3 мм", Fine = "±0.05", Medium = "±0.10", Coarse = "±0.20" },
                new() { Range = "> 3 – 6 мм", Fine = "±0.05", Medium = "±0.10", Coarse = "±0.30" },
                new() { Range = "> 6 – 30 мм", Fine = "±0.10", Medium = "±0.20", Coarse = "±0.50" },
                new() { Range = "> 30 – 120 мм", Fine = "±0.15", Medium = "±0.30", Coarse = "±0.80" },
                new() { Range = "> 120 – 400 мм", Fine = "±0.20", Medium = "±0.50", Coarse = "±1.20" },
                new() { Range = "> 400 – 1000 мм", Fine = "±0.30", Medium = "±0.80", Coarse = "±2.00" },
                new() { Range = "> 1000 – 2000 мм", Fine = "±0.50", Medium = "±1.20", Coarse = "±3.00" },
                new() { Range = "> 2000 – 4000 мм", Fine = "—", Medium = "±2.00", Coarse = "±4.00" }
            };

            RaGrid.ItemsSource = new List<RaRow>
            {
                new() { Ra = "Ra 0.4", Usage = Loc.T("tol.ra.04") },
                new() { Ra = "Ra 0.8", Usage = Loc.T("tol.ra.08") },
                new() { Ra = "Ra 1.6", Usage = Loc.T("tol.ra.16") },
                new() { Ra = "Ra 3.2", Usage = Loc.T("tol.ra.32") },
                new() { Ra = "Ra 6.3", Usage = Loc.T("tol.ra.63") },
                new() { Ra = "Ra 12.5", Usage = Loc.T("tol.ra.125") }
            };

            UpdateRecommendation();
        }

        private void InputChanged(object sender, EventArgs e)
        {
            if (IsLoaded) UpdateRecommendation();
        }

        private void UpdateRecommendation()
        {
            int idx = ScenarioCombo.SelectedIndex;
            if (idx < 0 || idx >= _scenarios.Count) return;

            var sc = _scenarios[idx];
            RecTitleText.Text = sc.Title;
            RecGeneralText.Text = sc.GeneralTol;
            RecRaText.Text = sc.RaRange;
            RecDetailsText.Text = sc.Details;
            TtPreviewBox.Text = sc.TtText;

            if (double.TryParse(NominalBox.Text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double nom) && nom > 0)
            {
                RecNominalTolText.Text = GetIso2768ToleranceForSize(nom, sc.IsoClass);
            }
            else
            {
                RecNominalTolText.Text = "—";
            }
        }

        private static string GetIso2768ToleranceForSize(double mm, char cls)
        {
            if (cls == 'w')
            {
                if (mm <= 30) return "±0.5 мм (ISO 13920-B)";
                if (mm <= 120) return "±0.8 мм (ISO 13920-B)";
                if (mm <= 400) return "±1.2 мм (ISO 13920-B)";
                if (mm <= 1000) return "±2.0 мм (ISO 13920-B)";
                if (mm <= 2000) return "±3.0 мм (ISO 13920-B)";
                return "±4.0 мм (ISO 13920-B)";
            }

            (string f, string m, string c) = mm switch
            {
                <= 3 => ("±0.05 мм", "±0.10 мм", "±0.20 мм"),
                <= 6 => ("±0.05 мм", "±0.10 мм", "±0.30 мм"),
                <= 30 => ("±0.10 мм", "±0.20 мм", "±0.50 мм"),
                <= 120 => ("±0.15 мм", "±0.30 мм", "±0.80 мм"),
                <= 400 => ("±0.20 мм", "±0.50 мм", "±1.20 мм"),
                <= 1000 => ("±0.30 мм", "±0.80 мм", "±2.00 мм"),
                <= 2000 => ("±0.50 мм", "±1.20 мм", "±3.00 мм"),
                _ => ("—", "±2.00 мм", "±4.00 мм")
            };

            return cls switch
            {
                'f' => f,
                'c' => c,
                _ => m
            };
        }

        private void CopyTt_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(TtPreviewBox.Text))
                Clipboard.SetText(TtPreviewBox.Text);
        }
    }
}
