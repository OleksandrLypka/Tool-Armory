using System;

namespace ToolArmory
{
    public class ForgingCalcResult
    {
        public int InitialIndex { get; set; }
        public double OuterDraftDeg { get; set; }
        public double InnerDraftDeg { get; set; }
        public double BaseAllowanceOneSideMm { get; set; }
        public double ExtraAllowanceRaMm { get; set; }
        public double TotalAllowanceMm { get; set; }
        public double PlusToleranceMm { get; set; }
        public double MinusToleranceMm { get; set; }
        public double ForgingDimMm { get; set; }
        public string Summary { get; set; } = "";
    }

    /// <summary>
    /// Drop-forged steel tolerances and allowances per GOST 7505-89.
    /// </summary>
    public static class TechForgingCalculator
    {
        public static string[] SteelGroups => new string[] {
            Loc.T("cs.x0145"),
            Loc.T("cs.x0153"),
            Loc.T("cs.x0159")
        };

        public static string[] AccuracyClasses => new string[] {
            Loc.T("cs.x0977"),
            Loc.T("cs.x0978"),
            Loc.T("cs.x0979"),
            Loc.T("cs.x0980"),
            Loc.T("cs.x0981")
        };

        public static string[] ComplexityDegrees => new string[] {
            Loc.T("cs.x0922"),
            Loc.T("cs.x0923"),
            Loc.T("cs.x0924"),
            Loc.T("cs.x0925")
        };

        public static string[] RoughnessRaOptions => new string[] {
            Loc.T("cs.x0187"),
            Loc.T("cs.x0185"),
            Loc.T("cs.x0186")
        };

        // GOST 7505-89 mass intervals (kg)
        private static readonly double[] MassThresholds = { 0.1, 0.25, 0.4, 0.63, 1.0, 1.6, 2.5, 4.0, 6.3, 10, 16, 25, 40, 63, 100, 160, 250 };

        public static int CalculateInitialIndex(double massKg, int steelGroupIdx, int accClassIdx, int complexityIdx)
        {
            int massIdx = 0;
            while (massIdx < MassThresholds.Length && massKg > MassThresholds[massIdx]) massIdx++;

            // GOST 7505-89 Table 1: Initial index from mass, steel group (M1..M3), accuracy (T1..T5), complexity (C1..C4)
            int idx = 1 + (massIdx / 2) + steelGroupIdx + accClassIdx + complexityIdx;
            return Math.Clamp(idx, 1, 20);
        }

        public static (double outerDeg, double innerDeg) GetDraftAngles(int accClassIdx)
        {
            return accClassIdx switch
            {
                0 => (3.0, 5.0),  // T1
                1 => (5.0, 7.0),  // T2
                2 => (5.0, 7.0),  // T3
                3 => (7.0, 10.0), // T4
                _ => (7.0, 12.0)  // T5
            };
        }

        public static ForgingCalcResult Calculate(
            double massKg,
            int steelGroupIdx,
            int accClassIdx,
            int complexityIdx,
            double dimMm,
            bool isOuter,
            bool isLengthOrDiam,
            int raIdx,
            bool twoSided)
        {
            int initialIndex = CalculateInitialIndex(massKg, steelGroupIdx, accClassIdx, complexityIdx);
            var (outerDeg, innerDeg) = GetDraftAngles(accClassIdx);

            // Base allowance per GOST 7505-89 (mm on one side)
            double sizeScale = Math.Pow(Math.Max(dimMm, 15.0) / 50.0, 0.35);
            double idxScale = 0.6 + initialIndex * 0.14;
            double charMult = isLengthOrDiam ? 1.15 : 1.0;
            double baseAllow = Math.Round(idxScale * sizeScale * charMult, 1);

            // Extra allowance for surface roughness Ra
            double extraRa = raIdx switch
            {
                0 => 0.4, // Ra <= 1.25
                1 => 0.2, // Ra 1.6..10
                _ => 0.0  // Ra 10..12.5
            };

            double oneSideTotal = Math.Round(baseAllow + extraRa, 1);
            double totalAllow = twoSided ? Math.Round(oneSideTotal * 2.0, 1) : oneSideTotal;

            // Asymmetric tolerances per GOST 7505-89 (+2/3, -1/3 of full tolerance)
            double fullTol = Math.Round((0.4 + initialIndex * 0.16) * sizeScale, 1);
            double plusTol = Math.Round(fullTol * 0.67, 1);
            double minusTol = Math.Round(fullTol * 0.33, 1);

            double forgingDim = isOuter
                ? Math.Round(dimMm + totalAllow, 1)
                : Math.Round(Math.Max(0.1, dimMm - totalAllow), 1);

            return new ForgingCalcResult
            {
                InitialIndex = initialIndex,
                OuterDraftDeg = outerDeg,
                InnerDraftDeg = innerDeg,
                BaseAllowanceOneSideMm = baseAllow,
                ExtraAllowanceRaMm = extraRa,
                TotalAllowanceMm = totalAllow,
                PlusToleranceMm = plusTol,
                MinusToleranceMm = minusTol,
                ForgingDimMm = forgingDim,
                Summary =
                    Loc.T("cs.x1197", initialIndex) +
                    Loc.T("cs.x1382", $"{outerDeg:0.#}", $"{innerDeg:0.#}") +
                    Loc.T("cs.x1300", $"{baseAllow:0.#}", $"{extraRa:0.#}") +
                    Loc.T("cs.n.forg_allow", twoSided ? Loc.T("cs.n.bothsides") : Loc.T("cs.n.oneside"), $"{totalAllow:0.#}") +
                    Loc.T("cs.n.forg_dim", isOuter ? Loc.T("cs.n.outer") : Loc.T("cs.n.inner"), $"{forgingDim:0.#}", $"{plusTol:0.#}", $"{minusTol:0.#}")
            };
        }
    }
}
