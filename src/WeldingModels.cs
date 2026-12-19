using System;
using System.Text;

namespace ToolArmory
{
    public enum WeldJointType
    {
        TeeJoint,       // T-joint (T1/T3)
        CornerJoint,    // Corner joint (U4/U5)
        LapJoint,       // Lap joint (N1/N2)
        ButtJoint,      // Butt joint (C2/C8)
        CruciformJoint, // Double-sided T-joint / cruciform (T8)
        PlugJoint,      // Slot / plug weld (P)
        EdgeJoint       // Edge joint (C1)
    }

    public enum WeldingMethod
    {
        MigMag,       // Semi-automatic gas metal arc welding (MIG/MAG)
        Mma,          // Shielded metal arc welding (MMA)
        Tig           // Gas tungsten arc welding (TIG)
    }

    /// <summary>
    /// Shared fillet weld leg &amp; shear strength helper, reused across WeldingCalculator and GateHingeCalculator.
    /// </summary>
    public static class WeldFilletCalculator
    {
        public static (double Recommended, double Min, double Max) RecommendLeg(double minThicknessMm)
        {
            double minS = Math.Max(0.5, minThicknessMm);
            if (minS <= 1.5)
            {
                return (Math.Round(minS, 1), Math.Round(0.7 * minS, 1), Math.Round(1.0 * minS, 1));
            }
            if (minS <= 3.0)
            {
                return (Math.Round(minS, 1), Math.Round(0.7 * minS, 1), Math.Round(1.2 * minS, 1));
            }
            if (minS <= 6.0)
            {
                double minLeg = 3.0;
                double maxLeg = Math.Round(1.2 * minS, 1);
                return (Math.Round((minLeg + maxLeg) / 2.0), minLeg, maxLeg);
            }
            else
            {
                double minLeg = 4.0;
                double maxLeg = Math.Round(1.2 * minS, 1);
                return (Math.Round((minLeg + maxLeg) / 2.0), minLeg, maxLeg);
            }
        }

        public static double CalcShearStressMpa(double forceN, double legMm, double seamLengthMm)
        {
            double throatAreaMm2 = 0.7071 * Math.Max(0.5, legMm) * Math.Max(1.0, seamLengthMm);
            return forceN / throatAreaMm2;
        }

        public static double CalcSafetyFactor(double stressMpa, double allowableMpa = 180.0)
        {
            return stressMpa > 0.01 ? allowableMpa / stressMpa : 99.0;
        }
    }

    public class WeldingConfig
    {
        public WeldJointType JointType { get; set; } = WeldJointType.TeeJoint;
        public WeldingMethod Method { get; set; } = WeldingMethod.MigMag;

        public double Plate1Thickness { get; set; } = 3.0; // S1, mm
        public double Plate2Thickness { get; set; } = 3.0; // S2, mm

        public double WeldLegCustom { get; set; } = 3.0;   // k, mm (custom or auto-recommended)
        public bool UseCustomLeg { get; set; } = false;

        public double SeamLengthM { get; set; } = 1.0;     // L, meters
        public int SeamsCount { get; set; } = 1;           // Number of identical welds (or double-sided weld = 2)
        public bool UseStitchMode { get; set; } = false;
        public double StitchLMm { get; set; } = 20.0;      // Tack weld length l, mm
        public double StitchEMm { get; set; } = 50.0;      // Tack weld pitch e, mm
        public bool IsOutdoorEnvironment { get; set; } = false; // Outdoor / humid environment

        public double WireDiameter { get; set; } = 1.0;    // Wire diameter (0.8, 1.0, 1.2 mm)
        public double GasFlowRateLMin { get; set; } = 12.0;// Shielding gas flow rate, L/min

        public WeldingResult Calculate()
        {
            var r = new WeldingResult();

            double minS = Math.Min(Plate1Thickness, Plate2Thickness);
            double maxS = Math.Max(Plate1Thickness, Plate2Thickness);

            r.IsSheetMetal = minS <= 2.5;

            var (recLeg, minLeg, maxLeg) = WeldFilletCalculator.RecommendLeg(minS);
            r.RecommendedLeg = recLeg;
            r.MinLeg = minLeg;
            r.MaxLeg = maxLeg;

            // Active leg used for calculation
            r.ActiveLeg = UseCustomLeg && WeldLegCustom > 0 ? WeldLegCustom : r.RecommendedLeg;

            // Burn-through risk & situational evaluation
            bool dissimilar = maxS / Math.Max(0.2, minS) >= 3.0;
            if (r.ActiveLeg > minS && minS <= 2.5)
            {
                r.IsBurnThroughRisk = true;
                r.WarningMessage = Loc.T("cs.x1439", $"{r.ActiveLeg:0.#}", $"{minS:0.#}", $"{minS:0.#}", (minS <= 1.5 ? "10/50" : "20/50"));
            }
            else if (minS <= 1.5 && Method == WeldingMethod.Mma)
            {
                r.IsBurnThroughRisk = true;
                r.WarningMessage = Loc.T("cs.x1438", $"{minS:0.#}");
            }
            else if (dissimilar && minS <= 3.0)
            {
                r.IsBurnThroughRisk = true;
                r.WarningMessage = Loc.T("cs.x1436", $"{minS:0.#}", $"{maxS:0.#}");
            }
            else if (r.ActiveLeg > r.MaxLeg)
            {
                r.IsBurnThroughRisk = true;
                r.WarningMessage = Loc.T("cs.x1431", $"{r.ActiveLeg:0.#}", $"{r.MaxLeg:0.#}");
            }
            else if (r.ActiveLeg < r.MinLeg)
            {
                r.IsBurnThroughRisk = false;
                r.WarningMessage = Loc.T("cs.x1390", $"{r.ActiveLeg:0.#}", $"{r.MinLeg:0.#}");
            }
            else
            {
                r.IsBurnThroughRisk = false;
                r.WarningMessage = dissimilar
                    ? Loc.T("cs.x1449", $"{r.ActiveLeg:0.#}", $"{minS:0.#}", $"{maxS:0.#}")
                    : Loc.T("cs.x1450", $"{r.ActiveLeg:0.#}", $"{minS:0.#}");
            }

            // Dynamic stitch/tack weld step (e.g. 20/50 for thin metal)
            double recL = minS <= 1.5 ? 15 : (minS <= 4.0 ? 20 : 30);
            double recE = minS <= 4.0 ? 50 : 80;
            r.StitchLengthMm = UseStitchMode && StitchLMm > 0 ? StitchLMm : recL;
            r.StitchPitchMm = UseStitchMode && StitchEMm >= r.StitchLengthMm ? StitchEMm : recE;
            r.StitchGapMm = Math.Max(0, r.StitchPitchMm - r.StitchLengthMm);
            r.MaxAllowedGapMm = Math.Round(Math.Min(16.0 * minS, 200.0), 0);
            r.StitchNotation = $"{r.StitchLengthMm:0.#}/{r.StitchPitchMm:0.#}";
            r.HeatReductionPct = Math.Round((1.0 - r.StitchLengthMm / r.StitchPitchMm) * 100.0, 0);
            r.DrawingCalloutGost = Loc.T("cs.x0314", $"{r.ActiveLeg:0.#}", r.StitchNotation, $"{r.ActiveLeg:0.#}");
            r.DrawingCalloutIso = $"a{Math.Round(r.ActiveLeg * 0.7071, 1):0.#}  n×{r.StitchLengthMm:0.#}({r.StitchGapMm:0.#})";

            // Stitch / outdoor / EN 1993-1-8 situational tips
            if (UseStitchMode && IsOutdoorEnvironment)
            {
                r.StitchTip = Loc.T("cs.x1416");
                r.IsBurnThroughRisk = true;
            }
            else if (UseStitchMode && r.StitchGapMm > r.MaxAllowedGapMm)
            {
                r.StitchTip = Loc.T("cs.x1424", $"{r.StitchGapMm:0.#}", $"{r.MaxAllowedGapMm:0.#}");
            }
            else if (UseStitchMode && minS > 3.0 && r.StitchLengthMm < 4.0 * r.ActiveLeg)
            {
                r.StitchTip = Loc.T("cs.x1387", $"{4.0 * r.ActiveLeg:0.#}");
            }
            else
            {
                r.StitchTip = Loc.T("cs.x1443", r.StitchNotation, $"{r.StitchLengthMm:0.#}", $"{r.StitchPitchMm:0.#}", $"{r.StitchGapMm:0.#}", $"{r.MaxAllowedGapMm:0.#}");
            }

            // Effective throat thickness (a = k * sin(45 deg) = 0.707 * k)
            r.ThroatThickness = Math.Round(r.ActiveLeg * 0.7071, 2);

            // Cross-section area of weld depending on joint profile
            r.CrossSectionAreaMm2 = JointType switch
            {
                WeldJointType.ButtJoint => minS <= 4.0
                    ? Math.Round(1.2 * minS + 1.5, 2)
                    : Math.Round(minS * minS * 0.577 + 1.5 * minS, 2),
                WeldJointType.CruciformJoint => Math.Round(2.0 * 0.55 * r.ActiveLeg * r.ActiveLeg, 2),
                WeldJointType.EdgeJoint => Math.Round(0.75 * r.ActiveLeg * r.ActiveLeg, 2),
                _ => Math.Round(0.55 * r.ActiveLeg * r.ActiveLeg, 2)
            };

            // Dynamic tacks & total seam length
            double singleSeamMm = SeamLengthM * 1000.0;
            int tacksPerSeam = Math.Max(1, (int)Math.Floor(Math.Max(0, singleSeamMm - r.StitchLengthMm) / Math.Max(1.0, r.StitchPitchMm)) + 1);
            r.TacksCount = tacksPerSeam * SeamsCount;
            r.NominalLengthM = SeamLengthM * SeamsCount;
            r.TotalLengthM = UseStitchMode
                ? Math.Round((r.TacksCount * r.StitchLengthMm) / 1000.0, 3)
                : r.NominalLengthM;
            double totalLengthMm = r.TotalLengthM * 1000.0;

            // Mass of deposited metal: M_dep = F * L * density (density = 7.85e-6 kg/mm^3)
            r.DepositedMetalMassKg = Math.Round(r.CrossSectionAreaMm2 * totalLengthMm * 7.85e-6, 3);

            // Loss / spatter coefficient
            double lossFactor = Method switch
            {
                WeldingMethod.MigMag => 1.15, // 15% losses (spatter, slag)
                WeldingMethod.Mma => 1.45,    // 45% losses (stubs, slag, spatter)
                WeldingMethod.Tig => 1.05,    // 5% losses
                _ => 1.15
            };

            // Wire / electrode consumption
            r.ConsumableMassKg = Math.Round(r.DepositedMetalMassKg * lossFactor, 3);

            // Welding speed estimate (cm/min based on leg size)
            // Smaller leg = faster, larger leg = slower
            double speedCmMin = Math.Clamp(60.0 / (r.ActiveLeg * 0.4 + 0.6), 12.0, 45.0);
            double speedMM = speedCmMin * 10.0; // mm/min
            r.WeldingTimeMinutes = Math.Round(totalLengthMm / speedMM, 1);

            // Shielding gas consumption
            if (Method == WeldingMethod.MigMag || Method == WeldingMethod.Tig)
            {
                r.GasVolumeLiters = Math.Round(r.WeldingTimeMinutes * GasFlowRateLMin, 0);
                r.GasCylindersNeeded = Math.Round(r.GasVolumeLiters / 6000.0, 2); // 40L cylinder @ 150 bar ~ 6000 L
            }
            else
            {
                r.GasVolumeLiters = 0;
                r.GasCylindersNeeded = 0;
            }

            return r;
        }
    }

    public class WeldingResult
    {
        public bool IsSheetMetal { get; set; }
        public bool IsBurnThroughRisk { get; set; }
        public string WarningMessage { get; set; } = "";

        public double MinLeg { get; set; }
        public double MaxLeg { get; set; }
        public double RecommendedLeg { get; set; }
        public double ActiveLeg { get; set; }
        public double ThroatThickness { get; set; } // a, mm
        public double CrossSectionAreaMm2 { get; set; }
        public double TotalLengthM { get; set; }
        public double NominalLengthM { get; set; }
        public int TacksCount { get; set; }
        public double DepositedMetalMassKg { get; set; }
        public double ConsumableMassKg { get; set; }
        public double WeldingTimeMinutes { get; set; }
        public double GasVolumeLiters { get; set; }
        public double GasCylindersNeeded { get; set; }
        public double StitchLengthMm { get; set; }
        public double StitchPitchMm { get; set; }
        public double StitchGapMm { get; set; }
        public double MaxAllowedGapMm { get; set; }
        public string StitchTip { get; set; } = "";
        public string StitchNotation { get; set; } = "20/50";
        public double HeatReductionPct { get; set; }
        public string DrawingCalloutGost { get; set; } = "";
        public string DrawingCalloutIso { get; set; } = "";

        public string GenerateReportText(WeldingConfig cfg)
        {
            var sb = new StringBuilder();
            sb.AppendLine("══════════════════════════════════════════════════════");
            sb.AppendLine(Loc.T("cs.x0037"));
            sb.AppendLine("══════════════════════════════════════════════════════");
            string jointName = cfg.JointType switch
            {
                WeldJointType.TeeJoint => Loc.T("cs.x0984"),
                WeldJointType.CornerJoint => Loc.T("cs.x0619"),
                WeldJointType.LapJoint => Loc.T("cs.x0501"),
                WeldJointType.ButtJoint => Loc.T("cs.x0954"),
                WeldJointType.CruciformJoint => Loc.T("cs.x0452"),
                WeldJointType.PlugJoint => Loc.T("cs.x0867"),
                WeldJointType.EdgeJoint => Loc.T("cs.x1000"),
                _ => Loc.T("cs.x0983")
            };
            string methodName = cfg.Method switch
            {
                WeldingMethod.MigMag => Loc.T("cs.x0692"),
                WeldingMethod.Mma => Loc.T("ui.x605"),
                _ => Loc.T("cs.x0330")
            };

            sb.AppendLine(Loc.T("cs.x1366", jointName));
            sb.AppendLine(Loc.T("cs.x1357", methodName));
            sb.AppendLine(Loc.T("cs.n.weld_thick", $"{cfg.Plate1Thickness:0.#}", $"{cfg.Plate2Thickness:0.#}", IsSheetMetal ? Loc.T("cs.n.sheetmetal_p") : ""));
            if (!string.IsNullOrWhiteSpace(WarningMessage))
            {
                sb.AppendLine(Loc.T("cs.x1358", WarningMessage));
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1395"));
            sb.AppendLine(Loc.T("cs.x1230", $"{MinLeg:0.#}", $"{MaxLeg:0.#}"));
            sb.AppendLine(Loc.T("cs.x1335", $"{RecommendedLeg:0.#}"));
            sb.AppendLine(Loc.T("cs.x1347", $"{ActiveLeg:0.#}"));
            sb.AppendLine(Loc.T("cs.x1346", $"{ThroatThickness:0.##}"));
            sb.AppendLine(Loc.T("cs.x1311", $"{CrossSectionAreaMm2:0.##}"));
            sb.AppendLine(Loc.T("cs.x1239", $"{TotalLengthM:0.##}", cfg.SeamsCount, $"{cfg.SeamLengthM:0.##}"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1404"));
            sb.AppendLine(Loc.T("cs.x1318", DrawingCalloutGost));
            sb.AppendLine(Loc.T("cs.x1317", DrawingCalloutIso));
            sb.AppendLine(Loc.T("cs.n.weld_stitch", cfg.UseStitchMode ? Loc.T("cs.n.enabled") : Loc.T("cs.n.recommended"), StitchNotation, TacksCount, $"{(TacksCount * StitchLengthMm / 1000.0):0.###}", $"{NominalLengthM:0.##}", $"{HeatReductionPct:0}"));
            sb.AppendLine(Loc.T("cs.x1320", StitchTip));
            sb.AppendLine(Loc.T("cs.x1326"));
            sb.AppendLine();
            sb.AppendLine(Loc.T("cs.x1394"));
            sb.AppendLine(Loc.T("cs.x1272", $"{DepositedMetalMassKg:0.000}"));
            sb.AppendLine(Loc.T("cs.x1322", $"{ConsumableMassKg:0.000}"));
            sb.AppendLine(Loc.T("cs.x1299", $"{WeldingTimeMinutes:0.#}"));
            if (cfg.Method != WeldingMethod.Mma)
            {
                sb.AppendLine(Loc.T("cs.x1194", $"{cfg.GasFlowRateLMin:0}", $"{GasVolumeLiters:0}", $"{GasCylindersNeeded:0.00}"));
            }
            sb.AppendLine("══════════════════════════════════════════════════════");
            return sb.ToString();
        }
    }
}
