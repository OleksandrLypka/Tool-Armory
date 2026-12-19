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
                    RaRange = Loc.T("cs.x0184"),
                    Details = Loc.T("tol.sc.machining.desc"),
                    TtText = Loc.T("cs.x0054"),
                    IsoClass = 'm'
                },
                new()
                {
                    Title = Loc.T("tol.sc.precision"),
                    GeneralTol = "ISO 2768-fH",
                    RaRange = "Ra 1.6 – Ra 3.2",
                    Details = Loc.T("tol.sc.precision.desc"),
                    TtText = Loc.T("cs.x0056"),
                    IsoClass = 'f'
                },
                new()
                {
                    Title = Loc.T("tol.sc.sheet"),
                    GeneralTol = Loc.T("cs.x0138"),
                    RaRange = Loc.T("cs.x0189"),
                    Details = Loc.T("tol.sc.sheet.desc"),
                    TtText = Loc.T("cs.x0055"),
                    IsoClass = 'c'
                },
                new()
                {
                    Title = Loc.T("tol.sc.welded"),
                    GeneralTol = "ISO 13920-B / ISO 2768-c",
                    RaRange = Loc.T("cs.x0183"),
                    Details = Loc.T("tol.sc.welded.desc"),
                    TtText = Loc.T("cs.x0051"),
                    IsoClass = 'w'
                },
                new()
                {
                    Title = Loc.T("tol.sc.bearing"),
                    GeneralTol = Loc.T("cs.x0350"),
                    RaRange = "Ra 0.8 – Ra 1.6",
                    Details = Loc.T("tol.sc.bearing.desc"),
                    TtText = Loc.T("cs.x0058"),
                    IsoClass = 'f'
                },
                new()
                {
                    Title = Loc.T("tol.sc.sliding"),
                    GeneralTol = Loc.T("cs.x0137"),
                    RaRange = "Ra 0.8 – Ra 1.6",
                    Details = Loc.T("tol.sc.sliding.desc"),
                    TtText = Loc.T("cs.x0059"),
                    IsoClass = 'f'
                },
                new()
                {
                    Title = Loc.T("tol.sc.fastener"),
                    GeneralTol = Loc.T("cs.x0136"),
                    RaRange = "Ra 6.3 – Ra 12.5",
                    Details = Loc.T("tol.sc.fastener.desc"),
                    TtText = Loc.T("cs.x0053"),
                    IsoClass = 'm'
                }
            };

            foreach (var s in _scenarios)
                ScenarioCombo.Items.Add(s.Title);
            ScenarioCombo.SelectedIndex = 0;

            IsoGrid.ItemsSource = new List<IsoRow>
            {
                new() { Range = Loc.T("cs.x0046"), Fine = "±0.05", Medium = "±0.10", Coarse = "±0.20" },
                new() { Range = Loc.T("cs.x0120"), Fine = "±0.05", Medium = "±0.10", Coarse = "±0.30" },
                new() { Range = Loc.T("cs.x0123"), Fine = "±0.10", Medium = "±0.20", Coarse = "±0.50" },
                new() { Range = Loc.T("cs.x0121"), Fine = "±0.15", Medium = "±0.30", Coarse = "±0.80" },
                new() { Range = Loc.T("cs.x0118"), Fine = "±0.20", Medium = "±0.50", Coarse = "±1.20" },
                new() { Range = Loc.T("cs.x0122"), Fine = "±0.30", Medium = "±0.80", Coarse = "±2.00" },
                new() { Range = Loc.T("cs.x0117"), Fine = "±0.50", Medium = "±1.20", Coarse = "±3.00" },
                new() { Range = Loc.T("cs.x0119"), Fine = "—", Medium = "±2.00", Coarse = "±4.00" }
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
                if (mm <= 30) return Loc.T("cs.x0272");
                if (mm <= 120) return Loc.T("cs.x0274");
                if (mm <= 400) return Loc.T("cs.x0276");
                if (mm <= 1000) return Loc.T("cs.x0278");
                if (mm <= 2000) return Loc.T("cs.x0280");
                return Loc.T("cs.x0282");
            }

            (string f, string m, string c) = mm switch
            {
                <= 3 => (Loc.T("cs.x0267"), Loc.T("cs.x0268"), Loc.T("cs.x0270")),
                <= 6 => (Loc.T("cs.x0267"), Loc.T("cs.x0268"), Loc.T("cs.x0271")),
                <= 30 => (Loc.T("cs.x0268"), Loc.T("cs.x0270"), Loc.T("cs.x0273")),
                <= 120 => (Loc.T("cs.x0269"), Loc.T("cs.x0271"), Loc.T("cs.x0275")),
                <= 400 => (Loc.T("cs.x0270"), Loc.T("cs.x0273"), Loc.T("cs.x0277")),
                <= 1000 => (Loc.T("cs.x0271"), Loc.T("cs.x0275"), Loc.T("cs.x0279")),
                <= 2000 => (Loc.T("cs.x0273"), Loc.T("cs.x0277"), Loc.T("cs.x0281")),
                _ => ("—", Loc.T("cs.x0279"), Loc.T("cs.x0283"))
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
