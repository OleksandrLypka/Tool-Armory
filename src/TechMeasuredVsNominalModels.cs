using System;
using System.Collections.Generic;
using System.Linq;

namespace ToolArmory
{
    public enum MeasuredCategory
    {
        Hole = 0,
        Thread = 1,
        SheetMetal = 2
    }

    public class MeasuredMatchRow
    {
        public string StandardName { get; set; } = "";
        public string ShouldBeText { get; set; } = "";
        public double NominalMm { get; set; }
        public double DeltaMm { get; set; }
        public string DeltaText { get; set; } = "";
        public string Verdict { get; set; } = "";
        public string Note { get; set; } = "";
    }

    public static class TechMeasuredVsNominal
    {
        private record ThreadSpec(string Name, double NominalD, double Pitch, double TapDrill, double PitchDia, string Note);

        private static List<ThreadSpec> Threads => new()
        {
            new("M1.6 × 0.35", 1.6, 0.35, 1.25, 1.373, Loc.T("cs.x0758")),
            new("M2 × 0.4",    2.0, 0.40, 1.60, 1.740, Loc.T("cs.x0758")),
            new("M2.5 × 0.45", 2.5, 0.45, 2.05, 2.208, Loc.T("cs.x0758")),
            new("M3 × 0.5",    3.0, 0.50, 2.50, 2.675, Loc.T("cs.x0758")),
            new("M4 × 0.7",    4.0, 0.70, 3.30, 3.545, Loc.T("cs.x0758")),
            new("M5 × 0.8",    5.0, 0.80, 4.20, 4.480, Loc.T("cs.x0758")),
            new("M6 × 1.0",    6.0, 1.00, 5.00, 5.350, Loc.T("cs.x0758")),
            new("M6 × 0.75",   6.0, 0.75, 5.25, 5.513, Loc.T("cs.x0488")),
            new("M8 × 1.25",   8.0, 1.25, 6.80, 7.188, Loc.T("cs.x0758")),
            new("M8 × 1.0",    8.0, 1.00, 7.00, 7.350, Loc.T("cs.x0488")),
            new("M10 × 1.5",  10.0, 1.50, 8.50, 9.026, Loc.T("cs.x0758")),
            new("M10 × 1.25", 10.0, 1.25, 8.80, 9.188, Loc.T("cs.x0488")),
            new("M10 × 1.0",  10.0, 1.00, 9.00, 9.350, Loc.T("cs.x0488")),
            new("M12 × 1.75", 12.0, 1.75, 10.2, 10.863, Loc.T("cs.x0758")),
            new("M12 × 1.5",  12.0, 1.50, 10.5, 11.026, Loc.T("cs.x0488")),
            new("M12 × 1.25", 12.0, 1.25, 10.8, 11.188, Loc.T("cs.x0488")),
            new("M14 × 2.0",  14.0, 2.00, 12.0, 12.701, Loc.T("cs.x0758")),
            new("M14 × 1.5",  14.0, 1.50, 12.5, 13.026, Loc.T("cs.x0488")),
            new("M16 × 2.0",  16.0, 2.00, 14.0, 14.701, Loc.T("cs.x0758")),
            new("M16 × 1.5",  16.0, 1.50, 14.5, 15.026, Loc.T("cs.x0488")),
            new("M18 × 2.5",  18.0, 2.50, 15.5, 16.376, Loc.T("cs.x0758")),
            new("M18 × 1.5",  18.0, 1.50, 16.5, 17.026, Loc.T("cs.x0488")),
            new("M20 × 2.5",  20.0, 2.50, 17.5, 18.376, Loc.T("cs.x0758")),
            new("M20 × 1.5",  20.0, 1.50, 18.5, 19.026, Loc.T("cs.x0488")),
            new("M22 × 2.5",  22.0, 2.50, 19.5, 20.376, Loc.T("cs.x0758")),
            new("M24 × 3.0",  24.0, 3.00, 21.0, 22.051, Loc.T("cs.x0758")),
            new("M24 × 2.0",  24.0, 2.00, 22.0, 22.701, Loc.T("cs.x0488")),
            new("M27 × 3.0",  27.0, 3.00, 24.0, 25.051, Loc.T("cs.x0758")),
            new("M30 × 3.5",  30.0, 3.50, 26.5, 27.727, Loc.T("cs.x0758")),
            new("M36 × 4.0",  36.0, 4.00, 32.0, 33.402, Loc.T("cs.x0758")),
            new("G 1/8\" (BSPP)", 9.728,  0.907, 8.8,  9.147, Loc.T("cs.x1050")),
            new("G 1/4\" (BSPP)", 13.157, 1.337, 11.8, 12.301, Loc.T("cs.x1049")),
            new("G 3/8\" (BSPP)", 16.662, 1.337, 15.3, 15.806, Loc.T("cs.x1049")),
            new("G 1/2\" (BSPP)", 20.955, 1.814, 19.0, 19.793, Loc.T("cs.x1048")),
            new("G 3/4\" (BSPP)", 26.441, 1.814, 24.5, 25.279, Loc.T("cs.x1048")),
            new("G 1\" (BSPP)",   33.249, 2.309, 30.8, 31.770, Loc.T("cs.x1047"))
        };

        private static readonly (string Bolt, double Close, double Medium, double Loose)[] ClearanceHoles =
        {
            ("M2",   2.2,  2.4,  2.6),
            ("M2.5", 2.7,  2.9,  3.1),
            ("M3",   3.2,  3.4,  3.6),
            ("M4",   4.3,  4.5,  4.8),
            ("M5",   5.3,  5.5,  5.8),
            ("M6",   6.4,  6.6,  7.0),
            ("M8",   8.4,  9.0,  10.0),
            ("M10",  10.5, 11.0, 12.0),
            ("M12",  13.0, 13.5, 14.5),
            ("M14",  15.0, 15.5, 16.5),
            ("M16",  17.0, 17.5, 18.5),
            ("M20",  21.0, 22.0, 24.0),
            ("M24",  25.0, 26.0, 28.0)
        };

        private static readonly double[] SheetThicknesses =
        {
            0.4, 0.5, 0.55, 0.6, 0.7, 0.8, 0.9, 1.0, 1.2, 1.4, 1.5, 1.8, 2.0,
            2.5, 3.0, 3.5, 4.0, 5.0, 6.0, 8.0, 10.0, 12.0, 14.0, 16.0, 20.0
        };

        public static List<MeasuredMatchRow> AnalyzeHole(double measuredMm, int subMode)
        {
            // subMode: 0=All (thread + fastener + drill), 1=Tapped hole, 2=Clearance hole (DIN EN 20273)
            var candidates = new List<MeasuredMatchRow>();

            if (subMode == 0 || subMode == 1)
            {
                foreach (var t in Threads)
                {
                    double delta = measuredMm - t.TapDrill;
                    string verdict = Math.Abs(delta) <= 0.12
                        ? Loc.T("cs.x1462")
                        : delta < 0 ? Loc.T("cs.x1420") : Loc.T("cs.x1417");
                    candidates.Add(new MeasuredMatchRow
                    {
                        StandardName = Loc.T("cs.x0885", t.Name),
                        ShouldBeText = Loc.T("cs.x0313", $"{t.TapDrill:0.##}"),
                        NominalMm = t.TapDrill,
                        DeltaMm = delta,
                        DeltaText = FormatDelta(delta),
                        Verdict = verdict,
                        Note = t.Note
                    });
                }
            }

            if (subMode == 0 || subMode == 2)
            {
                foreach (var c in ClearanceHoles)
                {
                    AddClearance(candidates, measuredMm, c.Bolt, Loc.T("cs.x1171"), c.Close);
                    AddClearance(candidates, measuredMm, c.Bolt, Loc.T("cs.x1170"), c.Medium);
                    AddClearance(candidates, measuredMm, c.Bolt, Loc.T("cs.x1164"), c.Loose);
                }
            }

            if (subMode == 0)
            {
                double nearestDrill = Math.Round(measuredMm * 2.0, MidpointRounding.AwayFromZero) / 2.0;
                if (nearestDrill >= 0.5)
                {
                    double delta = measuredMm - nearestDrill;
                    candidates.Add(new MeasuredMatchRow
                    {
                        StandardName = Loc.T("cs.x0928", $"{nearestDrill:0.#}"),
                        ShouldBeText = Loc.T("cs.x0313", $"{nearestDrill:0.#}"),
                        NominalMm = nearestDrill,
                        DeltaMm = delta,
                        DeltaText = FormatDelta(delta),
                        Verdict = Math.Abs(delta) <= 0.08 ? Loc.T("cs.x1470") : Loc.T("cs.x1389"),
                        Note = Loc.T("cs.x0952")
                    });
                }
            }

            return candidates
                .OrderBy(c => Math.Abs(c.DeltaMm))
                .Take(8)
                .ToList();
        }

        private static void AddClearance(List<MeasuredMatchRow> list, double measured, string bolt, string series, double nom)
        {
            double delta = measured - nom;
            string verdict = Math.Abs(delta) <= 0.15
                ? Loc.T("cs.x1463")
                : delta < 0 ? Loc.T("cs.x1427") : Loc.T("cs.x1386");
            list.Add(new MeasuredMatchRow
            {
                StandardName = Loc.T("cs.x0762", bolt, series),
                ShouldBeText = Loc.T("cs.x0313", $"{nom:0.##}"),
                NominalMm = nom,
                DeltaMm = delta,
                DeltaText = FormatDelta(delta),
                Verdict = verdict,
                Note = Loc.T("cs.x0129", series)
            });
        }

        public static List<MeasuredMatchRow> AnalyzeThread(double measuredMm, bool isInternalHole)
        {
            var list = new List<MeasuredMatchRow>();
            foreach (var t in Threads)
            {
                double target = isInternalHole ? t.TapDrill : t.NominalD;
                double delta = measuredMm - target;

                string verdict;
                if (!isInternalHole)
                {
                    // External bolt outer diameter is typically slightly under nominal (-0.03 to -0.25 mm)
                    if (delta <= 0.02 && delta >= -0.25)
                        verdict = Loc.T("cs.x1468");
                    else if (delta > 0.02)
                        verdict = Loc.T("cs.x1415");
                    else
                        verdict = Loc.T("cs.x1425");
                }
                else
                {
                    verdict = Math.Abs(delta) <= 0.12
                        ? Loc.T("cs.x1469")
                        : delta < 0 ? Loc.T("cs.x1421") : Loc.T("cs.x1418");
                }

                list.Add(new MeasuredMatchRow
                {
                    StandardName = t.Name,
                    ShouldBeText = isInternalHole ? Loc.T("cs.x0761", $"{t.TapDrill:0.##}") : Loc.T("cs.x0313", $"{t.NominalD:0.###}"),
                    NominalMm = target,
                    DeltaMm = delta,
                    DeltaText = FormatDelta(delta),
                    Verdict = verdict,
                    Note = Loc.T("cs.x0606", $"{t.Pitch:0.###}", $"{t.PitchDia:0.###}", $"{t.TapDrill:0.##}")
                });
            }

            return list
                .OrderBy(x => Math.Abs(x.DeltaMm))
                .Take(8)
                .ToList();
        }

        public static List<MeasuredMatchRow> AnalyzeSheetMetal(double measuredMm, int materialMode)
        {
            // materialMode: 0=Cold-rolled (EN 10131), 1=Hot-rolled (EN 10051), 2=Stainless, 3=Aluminum, 4=Galvanized (+0.03mm)
            double zincOffset = materialMode == 4 ? 0.03 : 0.0;
            var list = new List<MeasuredMatchRow>();

            foreach (double nom in SheetThicknesses)
            {
                double expected = nom + zincOffset;
                double delta = measuredMm - expected;
                double tol = GetSheetToleranceMm(nom, materialMode);
                double pct = expected > 0 ? delta / expected * 100.0 : 0.0;

                string verdict;
                if (Math.Abs(delta) <= tol)
                    verdict = Loc.T("cs.x1461", $"{tol:0.##}");
                else if (delta < -tol)
                    verdict = Loc.T("cs.x1423");
                else
                    verdict = Loc.T("cs.x1426");

                list.Add(new MeasuredMatchRow
                {
                    StandardName = Loc.T("cs.x0632", $"{nom:0.##}"),
                    ShouldBeText = materialMode == 4 ? Loc.T("cs.x0250", $"{nom:0.##}", $"{expected:0.##}") : Loc.T("cs.x0249", $"{nom:0.##}"),
                    NominalMm = expected,
                    DeltaMm = delta,
                    DeltaText = $"{FormatDelta(delta)} ({pct:+0.#;-0.#;0}%)",
                    Verdict = verdict,
                    Note = Loc.T("cs.x0484", $"{tol:0.##}")
                });
            }

            return list
                .OrderBy(x => Math.Abs(x.DeltaMm))
                .Take(6)
                .ToList();
        }

        private static double GetSheetToleranceMm(double nom, int materialMode)
        {
            // Approximate EN 10131 / EN 10051 / EN 10088-2 normal tolerances
            double baseTol = nom switch
            {
                <= 0.6 => 0.05,
                <= 1.0 => 0.07,
                <= 1.6 => 0.10,
                <= 2.5 => 0.13,
                <= 4.0 => 0.18,
                <= 6.0 => 0.24,
                <= 10.0 => 0.35,
                _ => 0.45
            };
            if (materialMode == 1) baseTol *= 1.35; // Hot rolled wider tolerance
            return Math.Round(baseTol, 2);
        }

        private static string FormatDelta(double delta)
        {
            double um = delta * 1000.0;
            return Loc.T("cs.x0251", $"{delta:+0.###;-0.###;0}", $"{um:+0;-0;0}");
        }
    }
}
