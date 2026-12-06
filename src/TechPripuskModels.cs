using System;
using System.Collections.Generic;

namespace ToolArmory
{
    public enum BlankType
    {
        Rolled = 0,  // Прокат (Unit2)
        Forging = 1, // Поковка (Unit3)
        Casting = 2  // Виливка (Unit4)
    }

    public class PripuskStepRow
    {
        public string StepName { get; set; } = "";
        public double Rz { get; set; }
        public double H { get; set; }
        public double SpatialError { get; set; }
        public string CalcAllowance { get; set; } = "---"; // 2z(min) або z(min) мкм
        public double DMin { get; set; }
        public double Td { get; set; }
        public double DMax { get; set; }
        public double DMinRounded { get; set; }
        public string FinalAllowanceMax { get; set; } = "---"; // 2z(max) або z(max) мкм
        public string FinalAllowanceMin { get; set; } = "---"; // 2z(min) або z(min) мкм
    }

    public class PripuskResult
    {
        public List<PripuskStepRow> Rows { get; set; } = new();
        public double TotalMaxAllowanceUm { get; set; }
        public double TotalMinAllowanceUm { get; set; }
        public string Warning { get; set; } = "";
    }

    /// <summary>
    /// Exact port of Tkachuk's "Припуски на механическую обработку v1.0" (Unit2, Unit3, Unit4).
    /// </summary>
    public static class TechPripuskCalculator
    {
        // Standard IT tolerance table t23[itLevelIndex 0..12 (IT5..IT17), sizeIntervalIndex 0..12]
        private static readonly double[,] ITTable =
        {
            // <=3, <=6, <=10, <=18, <=30, <=50, <=80, <=120, <=180, <=250, <=315, <=400, >400
            { 4,    5,    6,    8,    9,    11,   13,   15,    18,    20,    23,    25,    27 },   // 0: IT5
            { 6,    8,    9,    11,   13,   16,   19,   22,    25,    29,    32,    36,    40 },   // 1: IT6
            { 10,   12,   15,   18,   21,   25,   30,   35,    40,    46,    52,    57,    63 },   // 2: IT7
            { 14,   18,   22,   27,   33,   39,   46,   54,    63,    72,    81,    89,    97 },   // 3: IT8
            { 25,   30,   36,   43,   52,   62,   74,   87,    100,   115,   130,   140,   155 },  // 4: IT9
            { 40,   48,   58,   70,   84,   100,  120,  140,   160,   185,   210,   230,   250 },  // 5: IT10
            { 60,   75,   90,   110,  130,  160,  190,  220,   250,   290,   320,   360,   400 },  // 6: IT11
            { 100,  120,  150,  180,  210,  250,  300,  350,   400,   460,   520,   570,   630 },  // 7: IT12
            { 140,  180,  220,  270,  330,  390,  460,  540,   630,   720,   810,   890,   970 },  // 8: IT13
            { 250,  300,  360,  430,  520,  620,  740,  870,   1000,  1150,  1300,  1400,  1550 }, // 9: IT14
            { 400,  480,  580,  700,  840,  1000, 1200, 1400,  1600,  1850,  2100,  2300,  2500 }, // 10: IT15
            { 600,  750,  900,  1100, 1300, 1600, 1900, 2200,  2500,  2900,  3200,  3600,  4000 }, // 11: IT16
            { 1000, 1200, 1500, 1800, 2100, 2500, 3000, 3500,  4000,  4600,  5200,  5700,  6300 }  // 12: IT17
        };

        public static int GetSizeIntervalIndex(double b)
        {
            if (b <= 3) return 0;
            if (b <= 6) return 1;
            if (b <= 10) return 2;
            if (b <= 18) return 3;
            if (b <= 30) return 4;
            if (b <= 50) return 5;
            if (b <= 80) return 6;
            if (b <= 120) return 7;
            if (b <= 180) return 8;
            if (b <= 250) return 9;
            if (b <= 315) return 10;
            if (b <= 400) return 11;
            return 12;
        }

        // --- ROLLED (Прокат - Unit2) ---
        public static readonly string[] RolledSubTypes = { "Сортовий", "Поперечно-гвинтовий" };
        public static readonly string[] RolledSortAcc = { "Нормальна", "Підвищена", "Висока" };
        public static readonly string[] RolledCrossAcc = { "Нормальна", "Підвищена" };
        public static readonly string[] RolledSortDiam = { "До 30 мм", "Понад 30 до 80 мм", "Понад 80 до 180 мм", "Понад 180 до 250 мм" };
        public static readonly string[] RolledCrossDiam = { "До 10 мм", "Понад 10 до 18 мм", "Понад 18 до 30 мм", "Понад 30 до 50 мм", "Понад 50 до 80 мм", "Понад 80 до 120 мм", "Понад 120 до 180 мм" };

        public static readonly string[] RolledOps =
        {
            "Обдирання IT 14",
            "Точіння чорнове IT 12",
            "Точіння напівчистове IT 11",
            "Точіння чистове IT 10",
            "Точіння тонке IT 9",
            "Точіння тонке IT 8",
            "Точіння тонке IT 7",
            "Шліфування чорнове IT 9",
            "Шліфування чорнове IT 8",
            "Шліфування чистове IT 8",
            "Шліфування чистове IT 7",
            "Шліфування тонке IT 6",
            "Шліфування тонке IT 5"
        };

        private static readonly double[,] RolledT1 =
        {
            { 63, 100, 125, 200 },
            { 50, 75,  100, 200 },
            { 80, 125, 160, 250 },
            { 100,150, 200, 300 },
            { 125,160, 200, 320 },
            { 150,250, 300, 400 }
        };
        private static readonly double[,] RolledT2 =
        {
            { 63, 100, 160, 320, 500, 800, 1250 },
            { 100,200, 320, 500, 800, 1250,1600 },
            { 100,180, 300, 500, 800, 1200,2000 }
        };
        private static readonly double[] RolledRz = { 125, 63, 32, 20, 6.3, 6.3, 3.2, 10, 10, 6.3, 6.3, 3.2, 0.8 };
        private static readonly double[] RolledH  = { 120, 60, 30, 30, 0,   0,   0,   20, 20, 12,  12,  6,   2 };
        private static readonly int[] RolledITIdx = { 9,   7,  6,  5,  4,   3,   2,   4,  3,  3,   2,   1,   0 };

        // --- FORGING (Поковка - Unit3) ---
        public static readonly string[] ForgingSubTypes = { "Штампування на КГШП / молотах", "Кування на підкладних штампах / ковальське" };
        public static readonly string[] ForgingPressTypes = { "На пресах", "На молотах", "На підкладних штампах" };
        public static readonly string[] ForgingMassRanges = { "До 180 г", "Понад 180 до 500 г", "Понад 500 до 1250 г", "Понад 1250 до 3150 г", "Понад 3150 до 6300 г", "Понад 6300 до 10000 г" };
        public static readonly string[] ForgingDimRanges = { "До 0,25 м", "Понад 0,25 до 4", "Понад 4 до 25", "Понад 25 до 40", "Понад 40 до 100", "Понад 100 до 200" };

        public static readonly string[] ForgingOps1 =
        {
            "Обдирання IT 17", "Точ./фрез. чорнове IT 15", "Точ./фрез. чорнове IT 16",
            "Точ./фрез. н/чист. IT 14", "Точ./фрез. н/чист. IT 13", "Точ./фрез. н/чист. IT 12",
            "Точ./фрез. чистове IT 11", "Точ./фрез. чистове IT 10", "Точ./фрез. тонке IT 7", "Точ./фрез. тонке IT 7 (2)",
            "Шліфування чорнове IT 10", "Шліфування чистове IT 7", "Шліфування чистове IT 6",
            "Шліфування тонке IT 6", "Шліфування тонке IT 5"
        };
        private static readonly double[] ForgingRz1 = { 1250, 250, 250, 125, 125, 125, 40, 40, 5, 5, 15, 5, 5, 2.5, 2.5 };
        private static readonly double[] ForgingH1  = { 350,  240, 240, 120, 120, 120, 40, 40, 5, 5, 15, 5, 5, 5,   5 };
        private static readonly int[] ForgingIT1    = { 12,   11,  10,  9,   8,   7,   6,  5,  2, 1, 5,  2, 1, 1,   0 };

        public static readonly string[] ForgingOps2 =
        {
            "Точ./фрез. чорнове IT 14", "Точ./фрез. н/чист. IT 12", "Точ./фрез. чистове IT 11",
            "Точ./фрез. чистове IT 10", "Шліфування чорнове IT 9", "Шліфування чорнове IT 8",
            "Шліфування чистове IT 7", "Шліфування чистове IT 6", "Шліфування тонке IT 6", "Шліфування тонке IT 5"
        };
        private static readonly double[] ForgingRz2 = { 100, 50, 25, 25, 10, 10, 5,  5,  2.5, 2.5 };
        private static readonly double[] ForgingH2  = { 100, 50, 25, 25, 20, 20, 15, 15, 5,   5 };
        private static readonly int[] ForgingIT2    = { 9,   7,  6,  5,  4,  3,  2,  1,  1,   0 };

        private static readonly double[,] ForgingT11 =
        {
            { 800, 1000, 1500, 2000, 2500, 3000 },
            { 1000,1500, 2000, 2500, 3000, 3500 },
            { 750, 1000, 1250, 1500, 1750, 2000 }
        };
        private static readonly double[,] ForgingT12 =
        {
            { 80,  160, 200, 250, 320, 400 },
            { 150, 200, 250, 300, 350, 400 }
        };
        private static readonly double[] ForgingT15 = { 3, 2, 1, 0.8, 0.6, 0.6 };
        private static readonly double[] ForgingT16 = { 4, 3, 2, 1.8, 1.6, 1.4, 1.2, 1, 1 };

        // --- CASTING (Виливка - Unit4) ---
        public static readonly string[] CastingFormTypes = { "В піщано-глинисті форми", "В кокіль", "Відцентрове", "В оболонкові форми" };
        public static readonly string[] CastingMaterials = { "Сірий чавун (СЧ)", "Ковкий/високоміцний чавун (КЧ, ВЧ)", "Сталь" };
        public static readonly string[] CastingAccClasses = { "I", "II", "III" };
        public static readonly string[] CastingSizeRanges = { "До 500 мм", "Понад 500 до 1250 мм", "Понад 1250 до 3150 мм", "Понад 3150 до 6300 мм", "Понад 6300 мм" };

        private static readonly double[,] CastT61 = { {400,500,600},{600,700,800},{800,900,1000},{0,0,1500},{0,0,2000} };
        private static readonly double[,] CastT62 = { {300,400,500},{500,600,700},{700,800,900},{0,0,1300},{0,0,1700} };
        private static readonly double[,] CastT63 = { {200,300,400},{400,500,600},{0,0,800},{0,0,1100},{0,0,0} };
        private static readonly double[,] CastT7  = { {200,200,40},{300,300,260},{200,200,160},{100,100,100} };

        public static string[] GetCastingOps(int formTypeIdx, int accClassIdx)
        {
            if (formTypeIdx == 0 && accClassIdx == 0)
                return new[] { "Точ./фрез. чорн. IT 12", "Точ./фрез. чист. IT 11", "Точ./фрез. чист. IT 10", "Точ./фрез. тонк. IT 9", "Точ./фрез. тонк. IT 8", "Точ./фрез. тонк. IT 7", "Шліф. чорн. IT 9", "Шліф. чорн. IT 8", "Шліф. чист. IT 8", "Шліф. чист. IT 7", "Шліф. чист. IT 6", "Шліф. тонк. IT 6", "Шліф. тонк. IT 5" };
            if (formTypeIdx == 0 && accClassIdx == 1)
                return new[] { "Точ./фрез. чорн. IT 14", "Точ./фрез. н/чис. IT 12", "Точ./фрез. чист. IT 11", "Точ./фрез. чист. IT 10", "Точ./фрез. тонк. IT 9", "Точ./фрез. тонк. IT 8", "Точ./фрез. тонк. IT 7", "Шліф. чорн. IT 9", "Шліф. чорн. IT 8", "Шліф. чист. IT 8", "Шліф. чист. IT 7", "Шліф. чист. IT 6", "Шліф. тонк. IT 6", "Шліф. тонк. IT 5" };
            if (formTypeIdx == 0 && accClassIdx == 2)
                return new[] { "Обдирання IT 16", "Точ./фрез. чорн. IT 15", "Точ./фрез. чорн. IT 14", "Точ./фрез. н/чис. IT 12", "Точ./фрез. н/чис. IT 11", "Точ./фрез. чист. IT 11", "Точ./фрез. чист. IT 10", "Точ./фрез. тонк. IT 9", "Точ./фрез. тонк. IT 8", "Точ./фрез. тонк. IT 7", "Шліф. чорн. IT 9", "Шліф. чорн. IT 8", "Шліф. чист. IT 8", "Шліф. чист. IT 7", "Шліф. чист. IT 6", "Шліф. тонк. IT 6", "Шліф. тонк. IT 5" };
            if (formTypeIdx == 1 || formTypeIdx == 2)
                return new[] { "Точ./фрез. чорн. IT 12", "Точ./фрез. чист. IT 10", "Точ./фрез. тонк. IT 9", "Точ./фрез. тонк. IT 8", "Точ./фрез. тонк. IT 7", "Шліф. чорн. IT 9", "Шліф. чорн. IT 8", "Шліф. чист. IT 8", "Шліф. чист. IT 7", "Шліф. чист. IT 6", "Шліф. тонк. IT 6", "Шліф. тонк. IT 5" };
            return new[] { "Точ./фрез. чорн. IT 12", "Точ./фрез. чист. IT 10", "Точ./фрез. тонк. IT 9", "Точ./фрез. тонк. IT 8", "Точ./фрез. тонк. IT 7", "Шліф. чорн. IT 9", "Шліф. чорн. IT 8", "Шліф. чист. IT 8", "Шліф. чист. IT 7", "Шліф. чист. IT 6", "Шліф. тонк. IT 6", "Шліф. тонк. IT 5" };
        }

        public static PripuskResult Calculate(
            BlankType blankType,
            int subTypeIdx,      // Rolled: 0=Sort, 1=Cross | Forging: 0=Press/Hammer, 1=Die | Casting: formType 0..3
            int accuracyIdx,     // Rolled: 0..2 | Forging: pressType 0..2 | Casting: accClass 0..2
            int materialIdx,     // Casting: 0..2 (СЧ, КЧ/ВЧ, Сталь)
            int sizeRangeIdx,    // ComboBox index
            bool twoSided,       // true = двосторонній (2z), false = односторонній (z)
            int clampingIdx,     // 0=В центрах, 1=Консольне, 2=Інше
            double partLengthMm, // Edit1
            double minDimMm,     // Edit2
            double finalTolUm,   // Edit3
            List<int> selectedOpIndices)
        {
            var res = new PripuskResult();
            int c = GetSizeIntervalIndex(minDimMm);

            var rows = new List<PripuskStepRow>();

            // Row 0: Blank (Прокат / Поковка / Виливка)
            var blankRow = new PripuskStepRow();
            double dk = 1.0;

            if (blankType == BlankType.Rolled)
            {
                blankRow.StepName = "Прокат";
                int i = 0, k = 1;
                if (subTypeIdx == 0)
                {
                    if (accuracyIdx == 0) { dk = 2.5; i = 4; k = 5; }
                    else if (accuracyIdx == 1) { dk = 1.0; i = 2; k = 3; }
                    else { dk = 0.5; i = 0; k = 1; }
                    int j = Math.Clamp(sizeRangeIdx, 0, 3);
                    blankRow.Rz = RolledT1[i, j];
                    blankRow.H = RolledT1[k, j];
                }
                else
                {
                    if (accuracyIdx == 0) { dk = 4.0; i = 1; k = 2; }
                    else { dk = 2.0; i = 0; k = 2; }
                    int j = Math.Clamp(sizeRangeIdx, 0, 6);
                    blankRow.Rz = RolledT2[i, j];
                    blankRow.H = RolledT2[k, j];
                }
                blankRow.Td = ITTable[11, c];
            }
            else if (blankType == BlankType.Forging)
            {
                blankRow.StepName = "Поковка";
                if (subTypeIdx == 0)
                {
                    int i = Math.Clamp(accuracyIdx, 0, 2);
                    int j = Math.Clamp(sizeRangeIdx, 0, 5);
                    blankRow.Rz = ForgingT11[i, j] / 2.0;
                    blankRow.H = ForgingT11[i, j] / 2.0;
                    blankRow.Td = ITTable[12, c];
                    int cAdj = Math.Max(c, 7);
                    dk = ForgingT15[Math.Min(cAdj - 7, ForgingT15.Length - 1)];
                }
                else
                {
                    int j = Math.Clamp(sizeRangeIdx, 0, 5);
                    blankRow.Rz = ForgingT12[0, j];
                    blankRow.H = ForgingT12[1, j];
                    blankRow.Td = ITTable[11, c];
                    int cAdj = Math.Max(c, 4);
                    dk = ForgingT16[Math.Min(cAdj - 4, ForgingT16.Length - 1)];
                }
            }
            else // Casting
            {
                blankRow.StepName = "Виливка";
                if (subTypeIdx == 0)
                {
                    int i = Math.Clamp(sizeRangeIdx, 0, 4);
                    int j = Math.Clamp(accuracyIdx, 0, 2);
                    double val = materialIdx == 0 ? CastT61[i, j] : materialIdx == 1 ? CastT62[i, j] : CastT63[i, j];
                    if (val == 0)
                        res.Warning = "Для обраного поєднання розміру виливки та класу точності в таблиці відсутні дані (0).";
                    blankRow.Rz = val / 2.0;
                    blankRow.H = val / 2.0;
                }
                else
                {
                    int j = Math.Clamp(subTypeIdx - 1, 0, 2);
                    int i = Math.Clamp(materialIdx + 1, 1, 3);
                    blankRow.Rz = CastT7[0, j];
                    blankRow.H = CastT7[i, j];
                }
                int blankIt = (subTypeIdx == 0 && accuracyIdx == 1) ? 11 : (subTypeIdx == 0 && accuracyIdx == 2) ? 12 : 9;
                blankRow.Td = ITTable[blankIt, c];
                dk = 1.5;
            }

            if (clampingIdx == 1) // Консольне закріплення
                blankRow.SpatialError = Math.Round(dk * partLengthMm / (dk * dk + 0.25), blankType == BlankType.Forging ? 2 : 1);
            else
                blankRow.SpatialError = dk * partLengthMm;

            rows.Add(blankRow);

            // Operation rows
            string[] opNames = GetOpNames(blankType, subTypeIdx, accuracyIdx);
            foreach (int opIdx in selectedOpIndices)
            {
                if (opIdx < 0 || opIdx >= opNames.Length) continue;
                var (rz, h, itIdx) = GetOpParams(blankType, subTypeIdx, accuracyIdx, opIdx);
                rows.Add(new PripuskStepRow
                {
                    StepName = opNames[opIdx],
                    Rz = rz,
                    H = h,
                    SpatialError = 0,
                    Td = ITTable[itIdx, c]
                });
            }

            if (rows.Count < 2)
            {
                res.Warning = "Оберіть хоча б одну операцію механічної обробки.";
                return res;
            }

            // Override final operation Td with user-specified tolerance
            rows[^1].Td = finalTolUm;
            rows[^1].DMin = minDimMm;
            rows[^1].DMinRounded = minDimMm;

            int roundDigits = blankType == BlankType.Forging ? 1 : 2;

            // Backward pass: calculate z and d(min)
            for (int m = rows.Count - 1; m >= 1; m--)
            {
                var prev = rows[m - 1];
                double z = twoSided
                    ? 2.0 * (prev.Rz + prev.H + Math.Abs(prev.SpatialError))
                    : (prev.Rz + prev.H + prev.SpatialError);
                rows[m].CalcAllowance = Math.Round(z, 2).ToString();
                prev.DMin = z * 0.001 + rows[m].DMin;
            }

            for (int m = rows.Count - 2; m >= 0; m--)
                rows[m].DMinRounded = Math.Round(rows[m].DMin, roundDigits);

            for (int m = rows.Count - 1; m >= 0; m--)
                rows[m].DMax = Math.Round(rows[m].DMinRounded + rows[m].Td * 0.001, 4);

            double totalMax = 0, totalMin = 0;
            for (int m = rows.Count - 1; m >= 1; m--)
            {
                double zMax = Math.Round(1000.0 * (rows[m - 1].DMax - rows[m].DMax), 2);
                double zMin = Math.Round(1000.0 * (rows[m - 1].DMinRounded - rows[m].DMinRounded), 2);
                rows[m].FinalAllowanceMax = zMax.ToString();
                rows[m].FinalAllowanceMin = zMin.ToString();
                totalMax += zMax;
                totalMin += zMin;
            }

            res.Rows = rows;
            res.TotalMaxAllowanceUm = Math.Round(totalMax, 2);
            res.TotalMinAllowanceUm = Math.Round(totalMin, 2);
            return res;
        }

        private static string[] GetOpNames(BlankType b, int subTypeIdx, int accIdx)
        {
            if (b == BlankType.Rolled) return RolledOps;
            if (b == BlankType.Forging) return subTypeIdx == 0 ? ForgingOps1 : ForgingOps2;
            return GetCastingOps(subTypeIdx, accIdx);
        }

        private static (double rz, double h, int itIdx) GetOpParams(BlankType b, int subTypeIdx, int accIdx, int opIdx)
        {
            if (b == BlankType.Rolled)
                return (RolledRz[opIdx], RolledH[opIdx], RolledITIdx[opIdx]);

            if (b == BlankType.Forging)
            {
                if (subTypeIdx == 0)
                    return (ForgingRz1[opIdx], ForgingH1[opIdx], ForgingIT1[opIdx]);
                return (ForgingRz2[opIdx], ForgingH2[opIdx], ForgingIT2[opIdx]);
            }

            // Casting (Unit4)
            if (subTypeIdx == 0 && accIdx == 0)
            {
                double[] rz = { 50,25,25,5,5,5,10,10,5,5,5,0.63,0.63 };
                double[] h  = { 50,25,25,5,5,5,20,20,15,15,15,0,0 };
                int[] it    = { 7, 6, 5, 4,3,2,4, 3, 3, 2, 1, 1,0 };
                return (rz[opIdx], h[opIdx], it[opIdx]);
            }
            if (subTypeIdx == 0 && accIdx == 1)
            {
                double[] rz = { 100,50,25,25,5,5,5,10,10,5,5,5,0.63,0.63 };
                double[] h  = { 100,50,25,25,5,5,5,20,20,15,15,15,0,0 };
                int[] it    = { 9,  7, 6, 5, 4,3,2,4, 3, 3, 2, 1, 1, 0 };
                return (rz[opIdx], h[opIdx], it[opIdx]);
            }
            if (subTypeIdx == 0 && accIdx == 2)
            {
                double[] rz = { 320,250,250,100,100,25,25,5,5,5,10,10,5,5,5,0.63,0.63 };
                double[] h  = { 320,240,240,100,100,25,25,5,5,5,20,20,15,15,15,0,0 };
                int[] it    = { 11, 10, 9,  7,  6,  6, 5, 4,3,2,4, 3, 3, 2, 1, 1, 0 };
                return (rz[opIdx], h[opIdx], it[opIdx]);
            }
            if (subTypeIdx == 1 || subTypeIdx == 2)
            {
                double[] rz = { 50,20,5,5,5,10,10,5,5,5,0.63,0.63 };
                double[] h  = { 50,20,5,5,5,20,20,15,15,15,0,0 };
                int[] it    = { 7, 5, 4,3,2,4, 3, 3, 2, 1, 1, 0 };
                return (rz[opIdx], h[opIdx], it[opIdx]);
            }
            {
                double[] rz = { 20,10,5,5,5,10,10,5,5,5,0.63,0.63 };
                double[] h  = { 20,10,5,5,5,20,20,15,15,15,0,0 };
                int[] it    = { 6, 5, 4,3,2,4, 3, 3, 2, 1, 1, 0 };
                return (rz[opIdx], h[opIdx], it[opIdx]);
            }
        }
    }
}
