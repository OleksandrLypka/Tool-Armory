using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;

namespace ToolArmory
{
    public partial class BoltStrengthWindow : Window
    {
        private class ThreadSpec
        {
            public string Name { get; set; }
            public double D { get; set; }
            public double Pitch { get; set; }
            public double StressAreaMm2 { get; set; } // As
            public int WrenchMm { get; set; }
        }

        private class StrengthClassSpec
        {
            public string Code { get; set; }
            public double Rm { get; set; } // Tensile strength, MPa
            public double Re { get; set; } // Yield strength, MPa
            public string Note { get; set; }
        }

        public class CompareRow
        {
            public string ClassName { get; set; }
            public string Rm { get; set; }
            public string Re { get; set; }
            public string YieldKn { get; set; }
            public string AllowTensionKn { get; set; }
            public string AllowShearKn { get; set; }
            public string TorqueNm { get; set; }
            public string Note { get; set; }
        }

        private readonly List<ThreadSpec> _threads = new()
        {
            new() { Name = Loc.T("cs.x0163"), D = 4, Pitch = 0.7, StressAreaMm2 = 8.78, WrenchMm = 7 },
            new() { Name = Loc.T("cs.x0165"), D = 5, Pitch = 0.8, StressAreaMm2 = 14.2, WrenchMm = 8 },
            new() { Name = Loc.T("cs.x0167"), D = 6, Pitch = 1.0, StressAreaMm2 = 20.1, WrenchMm = 10 },
            new() { Name = Loc.T("cs.x0169"), D = 8, Pitch = 1.25, StressAreaMm2 = 36.6, WrenchMm = 13 },
            new() { Name = Loc.T("cs.x0146"), D = 10, Pitch = 1.5, StressAreaMm2 = 58.0, WrenchMm = 17 },
            new() { Name = Loc.T("cs.x0147"), D = 12, Pitch = 1.75, StressAreaMm2 = 84.3, WrenchMm = 19 },
            new() { Name = Loc.T("cs.x0149"), D = 14, Pitch = 2.0, StressAreaMm2 = 115.0, WrenchMm = 22 },
            new() { Name = Loc.T("cs.x0150"), D = 16, Pitch = 2.0, StressAreaMm2 = 157.0, WrenchMm = 24 },
            new() { Name = Loc.T("cs.x0152"), D = 18, Pitch = 2.5, StressAreaMm2 = 192.0, WrenchMm = 27 },
            new() { Name = Loc.T("cs.x0154"), D = 20, Pitch = 2.5, StressAreaMm2 = 245.0, WrenchMm = 30 },
            new() { Name = Loc.T("cs.x0156"), D = 24, Pitch = 3.0, StressAreaMm2 = 353.0, WrenchMm = 36 },
            new() { Name = Loc.T("cs.x0158"), D = 27, Pitch = 3.0, StressAreaMm2 = 459.0, WrenchMm = 41 },
            new() { Name = Loc.T("cs.x0160"), D = 30, Pitch = 3.5, StressAreaMm2 = 561.0, WrenchMm = 46 },
            new() { Name = Loc.T("cs.x0162"), D = 36, Pitch = 4.0, StressAreaMm2 = 817.0, WrenchMm = 55 }
        };

        private readonly List<StrengthClassSpec> _classes;

        public BoltStrengthWindow()
        {
            InitializeComponent();

            _classes = new List<StrengthClassSpec>
            {
                new() { Code = "4.6", Rm = 400, Re = 240, Note = Loc.T("bolt.note.46") },
                new() { Code = "4.8", Rm = 420, Re = 340, Note = Loc.T("bolt.note.48") },
                new() { Code = "5.8", Rm = 520, Re = 420, Note = Loc.T("bolt.note.58") },
                new() { Code = "8.8", Rm = 800, Re = 640, Note = Loc.T("bolt.note.88") },
                new() { Code = "10.9", Rm = 1040, Re = 940, Note = Loc.T("bolt.note.109") },
                new() { Code = "12.9", Rm = 1220, Re = 1100, Note = Loc.T("bolt.note.129") },
                new() { Code = "A2-70", Rm = 700, Re = 450, Note = Loc.T("bolt.note.a270") },
                new() { Code = "A4-80", Rm = 800, Re = 600, Note = Loc.T("bolt.note.a480") }
            };

            foreach (var t in _threads) ThreadCombo.Items.Add(t.Name);
            ThreadCombo.SelectedIndex = 5; // M12

            foreach (var c in _classes) ClassCombo.Items.Add(Loc.T("cs.x0226", c.Code, c.Rm, c.Re));
            ClassCombo.SelectedIndex = 3; // 8.8

            Recalculate();
        }

        private void InputChanged(object sender, EventArgs e)
        {
            if (IsLoaded) Recalculate();
        }

        private void Recalculate()
        {
            int tIdx = ThreadCombo.SelectedIndex;
            int cIdx = ClassCombo.SelectedIndex;
            if (tIdx < 0 || cIdx < 0) return;

            var th = _threads[tIdx];
            var cl = _classes[cIdx];

            if (!double.TryParse(SafetyBox.Text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double sf) || sf < 1.0)
                sf = 1.8;
            if (!int.TryParse(QtyBox.Text?.Trim(), out int qty) || qty < 1)
                qty = 1;

            double fUltKn = (cl.Rm * th.StressAreaMm2) / 1000.0;
            double fYieldKn = (cl.Re * th.StressAreaMm2) / 1000.0;
            double fAllowTenKn = fYieldKn / sf;
            double fAllowShearKn = (0.6 * fYieldKn) / sf;

            // Tightening torque (approx VDI 2230: 70% of yield, K=0.18 dry / 0.14 oiled)
            double fPreloadN = 0.70 * fYieldKn * 1000.0;
            double torqueDryNm = fPreloadN * (th.D / 1000.0) * 0.18;
            double torqueLubNm = fPreloadN * (th.D / 1000.0) * 0.14;

            SummaryHeaderText.Text = Loc.T("cs.x0227", th.Name, cl.Code, th.WrenchMm, $"{th.StressAreaMm2:0.##}");

            var sb = new StringBuilder();
            sb.AppendLine(Loc.T("cs.x1348", $"{fUltKn:0.2}", $"{fUltKn * 101.97:0}"));
            sb.AppendLine(Loc.T("cs.x1276", $"{fYieldKn:0.2}", $"{fYieldKn * 101.97:0}"));
            sb.AppendLine(Loc.T("cs.x1229", $"{sf:0.##}", $"{fAllowTenKn * qty:0.2}", $"{fAllowTenKn * qty * 101.97:0}", qty));
            sb.AppendLine(Loc.T("cs.x1228", $"{fAllowShearKn * qty:0.2}", $"{fAllowShearKn * qty * 101.97:0}", qty));
            sb.AppendLine(Loc.T("cs.x1336", $"{torqueLubNm:0.#}", $"{torqueDryNm:0.#}"));
            sb.AppendLine(Loc.T("cs.x1254", cl.Note));
            ResultBox.Text = sb.ToString();

            TableHeaderText.Text = string.Format(Loc.T("bolt.tbl.header"), th.Name, th.StressAreaMm2, sf);
            var rows = new List<CompareRow>();
            foreach (var c in _classes)
            {
                double fy = (c.Re * th.StressAreaMm2) / 1000.0;
                double fa = fy / sf;
                double fs = (0.6 * fy) / sf;
                double fpN = 0.70 * fy * 1000.0;
                double tMin = fpN * (th.D / 1000.0) * 0.14;
                double tMax = fpN * (th.D / 1000.0) * 0.18;

                rows.Add(new CompareRow
                {
                    ClassName = c.Code,
                    Rm = c.Rm.ToString("0"),
                    Re = c.Re.ToString("0"),
                    YieldKn = Loc.T("cs.x0244", $"{fy:0.1}"),
                    AllowTensionKn = Loc.T("cs.x0245", $"{fa:0.2}", $"{fa * 101.97:0}"),
                    AllowShearKn = Loc.T("cs.x0244", $"{fs:0.2}"),
                    TorqueNm = Loc.T("cs.x0266", $"{tMin:0.#}", $"{tMax:0.#}"),
                    Note = c.Note
                });
            }
            CompareGrid.ItemsSource = rows;
        }
    }
}
