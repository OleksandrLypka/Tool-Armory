using System;
using System.Collections.Generic;
using System.Text;

namespace ToolArmory
{
    /// <summary>Sheet metal material type for bending.</summary>
    public enum SheetMaterialType
    {
        MildSteel,      // Cold-rolled steel 08kp / St3 / DC01 (sigma_u ~ 400 MPa)
        Galvanized,     // Galvanized steel DX51D (sigma_u ~ 350 MPa)
        StainlessSteel, // Stainless steel AISI 304 / 430 (sigma_u ~ 600 MPa)
        Aluminum,       // Aluminum AMg2 / AMg3 / D16 (sigma_u ~ 200 MPa)
        CopperBrass,    // Copper / Brass L63 (sigma_u ~ 300 MPa)
        Custom          // Custom material
    }

    /// <summary>CNC press brake die (editable, persisted in tooling.json).</summary>
    public class FactoryDieInfo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public double V { get; set; }
        public double Ri { get; set; }
        public double Bmin { get; set; }
        public string ModelName { get; set; } = "";
        public double DieAngleDeg { get; set; } = 85.0;
        public double DieHeightMm { get; set; } = 60.0;
        public double DieWidthMm { get; set; } = 60.0;
        public double MaxTonnagePerMeter { get; set; } = 100.0;
        public List<ToolPoint2D> CustomProfile { get; set; } = new();
        public Dictionary<double, double> TonnageByThickness { get; set; } = new();

        [System.Text.Json.Serialization.JsonIgnore]
        public string DisplayName => string.IsNullOrWhiteSpace(ModelName)
            ? Loc.T("cs.x0202", $"{V:0.#}", $"{Ri:0.#}", $"{Bmin:0.#}")
            : Loc.T("cs.x0203", $"{V:0.#}", $"{Ri:0.#}", $"{Bmin:0.#}", ModelName);
    }

    /// <summary>Input parameters and results for K-factor and bending calculations.</summary>
    public class KFactorCalculation
    {
        // 1. Sheet & Tooling parameters
        public SheetMaterialType Material { get; set; } = SheetMaterialType.MildSteel;
        public string CustomMaterialName { get; set; } = Loc.T("cs.x1086");
        public double TensileStrengthMpa { get; set; } = 400.0; // Ultimate tensile strength sigma_u (MPa)
        public double SheetThicknessT { get; set; } = 0.8;      // Sheet thickness T (mm)
        public double InsideRadiusR { get; set; } = 1.7;        // Inner bend radius R (mm) (for V=10: Ri=1.7)
        public double PunchRadiusRp { get; set; } = 0.8;        // Punch tip radius R0.8 (mm)
        public double BendAngleDeg { get; set; } = 90.0;        // Part bend angle alpha (deg)

        // 2. K-Factor
        public double KFactor { get; set; } = 0.38;             // K-factor (neutral axis ratio t / T)

        // 3. Die & Press tooling (factory die or custom)
        public double DieV { get; set; } = 10.0;                // Die V-opening width V (mm)
        public double MinFlangeBmin { get; set; } = 7.0;        // Minimum flange B_min (mm)
        public bool IsCustomTooling { get; set; } = false;      // Manual die parameter input

        // 4. Flange dimensions (for blank calculation)
        public double Flange1 { get; set; } = 50.0;             // Outer flange 1 (mm)
        public double Flange2 { get; set; } = 50.0;             // Outer flange 2 (mm)

        // 5. Test bend parameters (for reverse calculation)
        public double TestFlatLength { get; set; } = 100.0;     // Initial blank length of test strip (mm)
        public double MeasuredLeg1 { get; set; } = 50.0;        // Measured outer flange 1 (mm)
        public double MeasuredLeg2 { get; set; } = 51.6;        // Measured outer flange 2 (mm)

        // 6. Calculated Bending Mechanics
        public double NeutralAxisDistanceMm => Math.Round(KFactor * SheetThicknessT, 3); // Distance to neutral axis t = K * T
        public double RadiusToThicknessRatio => SheetThicknessT > 0 ? Math.Round(InsideRadiusR / SheetThicknessT, 2) : 0;

        // Bend angle in radians (deformation angle) theta = (180 - alpha) * pi / 180
        public double BendingAngleRad => (180.0 - BendAngleDeg) * (Math.PI / 180.0);

        /// <summary>Bend Allowance (BA) - neutral axis arc length in bend zone (mm).</summary>
        public double BendAllowanceMm
        {
            get
            {
                double theta = BendingAngleRad;
                return Math.Round(theta * (InsideRadiusR + KFactor * SheetThicknessT), 3);
            }
        }

        /// <summary>Outside Setback (OSSB) - distance from bend apex to tangent point (mm).</summary>
        public double OutsideSetbackMm
        {
            get
            {
                double theta = BendingAngleRad;
                if (Math.Abs(theta) < 1e-4) return 0;
                double halfAngle = theta / 2.0;
                return Math.Round(Math.Tan(halfAngle) * (InsideRadiusR + SheetThicknessT), 3);
            }
        }

        /// <summary>Bend Deduction (BD) - flat pattern deduction for the bend (mm).</summary>
        public double BendDeductionMm
        {
            get
            {
                return Math.Round(2.0 * OutsideSetbackMm - BendAllowanceMm, 3);
            }
        }

        /// <summary>Calculated flat blank length L_blank = Flange1 + Flange2 - BD.</summary>
        public double BlankLengthMm => Math.Round(Flange1 + Flange2 - BendDeductionMm, 2);

        // Tooling property aliases
        public double RecommendedDieV => DieV;
        public double NaturalInsideRadiusR => InsideRadiusR;
        public double MinimumFlangeMm => MinFlangeBmin;

        /// <summary>Estimated press brake bending force P (metric tons per meter of bend line).</summary>
        public double BendingTonnagePerMeter
        {
            get
            {
                // Check workshop factory tonnage table first:
                double factoryTonnage = GetFactoryTonnage(DieV, SheetThicknessT);
                if (factoryTonnage > 0) return factoryTonnage;

                // Otherwise calculate via formula: F = (1.42 * sigma_u * T^2) / V [kN/m] / 9.81
                if (DieV <= 0) return 0;
                double fKn = (1.42 * TensileStrengthMpa * SheetThicknessT * SheetThicknessT) / DieV;
                return Math.Round(fKn / 9.81, 1);
            }
        }

        #region Factory Tooling Database (Persistent editable die catalog in ToolingStore)

        /// <summary>Active user die library (%AppData%\ToolArmory\tooling.json).</summary>
        public static List<FactoryDieInfo> FactoryDies => ToolingStore.Load().Dies;

        /// <summary>Lookup exact bending tonnage from factory die table or extrapolate.</summary>
        public static double GetFactoryTonnage(double v, double s)
        {
            var dies = FactoryDies;
            var die = dies.Find(d => Math.Abs(d.V - v) < 0.5);
            if (die == null) return 0;

            // Exact match
            foreach (var kvp in die.TonnageByThickness)
            {
                if (Math.Abs(kvp.Key - s) < 0.05)
                    return kvp.Value;
            }

            // For 0.8 mm sheet on V=10 die (cabinet doors):
            if (Math.Abs(v - 10) < 0.5 && s < 1.0 && s >= 0.5)
            {
                return Math.Round(7.0 * (s * s) / 1.0, 1); // ~4.5 t/m for 0.8 mm sheet
            }

            return 0;
        }

        /// <summary>Select the most suitable die from the active library for sheet thickness S.</summary>
        public static FactoryDieInfo GetBestFactoryDie(double s)
        {
            var dies = FactoryDies;
            if (dies == null || dies.Count == 0)
            {
                double vRec = Math.Max(6, Math.Round(s * 8.0));
                return new FactoryDieInfo { V = vRec, Ri = Math.Round(vRec * 0.16, 1), Bmin = Math.Round(vRec * 0.7, 1) };
            }

            foreach (var die in dies)
            {
                if (die.TonnageByThickness != null && die.TonnageByThickness.ContainsKey(s))
                    return die;
            }

            double targetV = s * 8.0;
            FactoryDieInfo best = dies[0];
            double bestDiff = Math.Abs(best.V - targetV);
            foreach (var d in dies)
            {
                double diff = Math.Abs(d.V - targetV);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = d;
                }
            }
            return best;
        }

        #endregion

        /// <summary>Recommended DIN 6935 K-factor for the current material and R/T ratio.</summary>
        public static double GetRecommendedKFactor(SheetMaterialType mat, double t, double r)
        {
            if (t <= 0) return 0.38;
            double ratio = r / t;

            return mat switch
            {
                SheetMaterialType.MildSteel => ratio switch
                {
                    < 0.5 => 0.33,
                    < 1.0 => 0.38,
                    < 1.5 => 0.40,
                    < 2.5 => 0.42,
                    _ => 0.45
                },
                SheetMaterialType.Galvanized => ratio switch
                {
                    < 0.5 => 0.34,
                    < 1.0 => 0.38,
                    < 2.0 => 0.40,
                    _ => 0.43
                },
                SheetMaterialType.StainlessSteel => ratio switch
                {
                    < 0.5 => 0.36,
                    < 1.0 => 0.40,
                    < 2.0 => 0.43,
                    _ => 0.46
                },
                SheetMaterialType.Aluminum => ratio switch
                {
                    < 0.5 => 0.32,
                    < 1.0 => 0.36,
                    < 2.0 => 0.39,
                    _ => 0.42
                },
                SheetMaterialType.CopperBrass => 0.36,
                _ => 0.38
            };
        }

        /// <summary>Reverse K-factor calculation from a measured test bend strip.</summary>
        public static (double kFactor, double bd, double ba) ReverseCalculateFromTest(
            double flatLength, double leg1, double leg2, double t, double r, double angleDeg = 90.0)
        {
            double theta = (180.0 - angleDeg) * (Math.PI / 180.0);
            if (theta <= 0 || t <= 0) return (0.38, 0, 0);

            // BD_actual = Leg1 + Leg2 - FlatLength
            double bd = leg1 + leg2 - flatLength;

            // OSSB = tan(theta/2) * (R + T)
            double ossb = Math.Tan(theta / 2.0) * (r + t);

            // BA_actual = 2 * OSSB - BD
            double ba = 2.0 * ossb - bd;

            // BA = theta * (R + K * T) => K = (BA / theta - R) / T
            double k = ((ba / theta) - r) / t;

            // Clamp to physical bounds [0.10 ... 0.60]
            k = Math.Clamp(Math.Round(k, 4), 0.10, 0.60);

            return (k, Math.Round(bd, 3), Math.Round(ba, 3));
        }

        /// <summary>Formats the workshop factory die matrix table (V x S grid).</summary>
        public static string GenerateFactoryChartTableText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("══════════════════════════════════════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0031"));
            sb.AppendLine("══════════════════════════════════════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0014"));
            sb.AppendLine(Loc.T("cs.x0026"));
            sb.AppendLine("──────+──────+──────+─────+─────+─────+─────+─────+─────+─────+─────+─────+─────+─────+───────────");

            foreach (var d in FactoryDies)
            {
                string s10 = d.TonnageByThickness.TryGetValue(1.0, out var t10) ? $"{t10,3:0}" : " - ";
                string s12 = d.TonnageByThickness.TryGetValue(1.2, out var t12) ? $"{t12,3:0}" : " - ";
                string s15 = d.TonnageByThickness.TryGetValue(1.5, out var t15) ? $"{t15,3:0}" : " - ";
                string s18 = d.TonnageByThickness.TryGetValue(1.8, out var t18) ? $"{t18,3:0}" : " - ";
                string s20 = d.TonnageByThickness.TryGetValue(2.0, out var t20) ? $"{t20,3:0}" : " - ";
                string s25 = d.TonnageByThickness.TryGetValue(2.5, out var t25) ? $"{t25,3:0}" : " - ";
                string s30 = d.TonnageByThickness.TryGetValue(3.0, out var t30) ? $"{t30,3:0}" : " - ";
                string s35 = d.TonnageByThickness.TryGetValue(3.5, out var t35) ? $"{t35,3:0}" : " - ";
                string s40 = d.TonnageByThickness.TryGetValue(4.0, out var t40) ? $"{t40,3:0}" : " - ";
                string s50 = d.TonnageByThickness.TryGetValue(5.0, out var t50) ? $"{t50,3:0}" : " - ";
                string s60 = d.TonnageByThickness.TryGetValue(6.0, out var t60) ? $"{t60,3:0}" : " - ";
                string note = string.IsNullOrWhiteSpace(d.ModelName) ? "" : Loc.T("cs.x1168", d.ModelName);

                sb.AppendLine($" {d.V,4:0} | {d.Ri,4:0.#} | {d.Bmin,4:0} | {s10} | {s12} | {s15} | {s18} | {s20} | {s25} | {s30} | {s35} | {s40} | {s50} | {s60} | {note}");
            }
            sb.AppendLine("══════════════════════════════════════════════════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0795"));
            sb.AppendLine(Loc.T("cs.x1179"));
            sb.AppendLine(Loc.T("cs.x1178"));
            sb.AppendLine(Loc.T("cs.x1173"));
            sb.AppendLine(Loc.T("cs.x1177"));
            sb.AppendLine("══════════════════════════════════════════════════════════════════════════════════════════════════");
            return sb.ToString();
        }

        public static string GenerateBendingChartText(SheetMaterialType mat, double r, double angle)
        {
            return GenerateFactoryChartTableText();
        }

        public static string GetMaterialName(SheetMaterialType mat) => mat switch
        {
            SheetMaterialType.MildSteel => Loc.T("cs.x1087"),
            SheetMaterialType.Galvanized => Loc.T("cs.x0765"),
            SheetMaterialType.StainlessSteel => Loc.T("cs.x0721"),
            SheetMaterialType.Aluminum => Loc.T("cs.x0328"),
            SheetMaterialType.CopperBrass => Loc.T("cs.x0672"),
            _ => Loc.T("cs.x0406")
        };

        public static double GetTensileStrength(SheetMaterialType mat) => mat switch
        {
            SheetMaterialType.MildSteel => 400.0,
            SheetMaterialType.Galvanized => 350.0,
            SheetMaterialType.StainlessSteel => 600.0,
            SheetMaterialType.Aluminum => 220.0,
            SheetMaterialType.CopperBrass => 300.0,
            _ => 400.0
        };
    }
}
