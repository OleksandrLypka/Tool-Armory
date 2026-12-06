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
            new() { Name = "M4 (крок 0.7)", D = 4, Pitch = 0.7, StressAreaMm2 = 8.78, WrenchMm = 7 },
            new() { Name = "M5 (крок 0.8)", D = 5, Pitch = 0.8, StressAreaMm2 = 14.2, WrenchMm = 8 },
            new() { Name = "M6 (крок 1.0)", D = 6, Pitch = 1.0, StressAreaMm2 = 20.1, WrenchMm = 10 },
            new() { Name = "M8 (крок 1.25)", D = 8, Pitch = 1.25, StressAreaMm2 = 36.6, WrenchMm = 13 },
            new() { Name = "M10 (крок 1.5)", D = 10, Pitch = 1.5, StressAreaMm2 = 58.0, WrenchMm = 17 },
            new() { Name = "M12 (крок 1.75)", D = 12, Pitch = 1.75, StressAreaMm2 = 84.3, WrenchMm = 19 },
            new() { Name = "M14 (крок 2.0)", D = 14, Pitch = 2.0, StressAreaMm2 = 115.0, WrenchMm = 22 },
            new() { Name = "M16 (крок 2.0)", D = 16, Pitch = 2.0, StressAreaMm2 = 157.0, WrenchMm = 24 },
            new() { Name = "M18 (крок 2.5)", D = 18, Pitch = 2.5, StressAreaMm2 = 192.0, WrenchMm = 27 },
            new() { Name = "M20 (крок 2.5)", D = 20, Pitch = 2.5, StressAreaMm2 = 245.0, WrenchMm = 30 },
            new() { Name = "M24 (крок 3.0)", D = 24, Pitch = 3.0, StressAreaMm2 = 353.0, WrenchMm = 36 },
            new() { Name = "M27 (крок 3.0)", D = 27, Pitch = 3.0, StressAreaMm2 = 459.0, WrenchMm = 41 },
            new() { Name = "M30 (крок 3.5)", D = 30, Pitch = 3.5, StressAreaMm2 = 561.0, WrenchMm = 46 },
            new() { Name = "M36 (крок 4.0)", D = 36, Pitch = 4.0, StressAreaMm2 = 817.0, WrenchMm = 55 }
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

            foreach (var c in _classes) ClassCombo.Items.Add($"{c.Code}  (Rm={c.Rm}, Re={c.Re} МПа)");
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

            SummaryHeaderText.Text = $"{th.Name}  •  Клас {cl.Code}  (ключ S{th.WrenchMm}, As = {th.StressAreaMm2:0.##} мм²)";

            var sb = new StringBuilder();
            sb.AppendLine($"• Розривне зусилля (1 болт):        {fUltKn:0.2} кН  (≈ {fUltKn * 101.97:0} кгс)");
            sb.AppendLine($"• Межа текучості Fy (початок потягу): {fYieldKn:0.2} кН  (≈ {fYieldKn * 101.97:0} кгс)");
            sb.AppendLine($"• Допустиме на розтяг (запас {sf:0.##}): {fAllowTenKn * qty:0.2} кН  (≈ {fAllowTenKn * qty * 101.97:0} кгс)  [{qty} шт.]");
            sb.AppendLine($"• Допустиме на зріз (по різьбі):    {fAllowShearKn * qty:0.2} кН  (≈ {fAllowShearKn * qty * 101.97:0} кгс)  [{qty} шт.]");
            sb.AppendLine($"• Рекомендований момент затяжки:    {torqueLubNm:0.#} … {torqueDryNm:0.#} Н·м  (змащ. / сухий)");
            sb.AppendLine($"• Застосування: {cl.Note}");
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
                    YieldKn = $"{fy:0.1} кН",
                    AllowTensionKn = $"{fa:0.2} кН ({fa * 101.97:0} кг)",
                    AllowShearKn = $"{fs:0.2} кН",
                    TorqueNm = $"{tMin:0.#}–{tMax:0.#} Н·м",
                    Note = c.Note
                });
            }
            CompareGrid.ItemsSource = rows;
        }
    }
}
