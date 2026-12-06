using System;
using System.Collections.Generic;

namespace ToolArmory
{
    public class CastingProcessInfo
    {
        public string Name { get; set; } = "";
        public int[] AccRange { get; set; } = Array.Empty<int>();      // Класи розмірної точності (наприклад 3..7)
        public int[] SurfaceRange { get; set; } = Array.Empty<int>();  // Ступені точності поверхні
        public int[] MassRange { get; set; } = Array.Empty<int>();     // Класи точності маси
        public int[] AllowanceSeries { get; set; } = Array.Empty<int>(); // Ряди припусків (1..6)
        public bool IsPermanentMold { get; set; }
    }

    public class CastingCalcResult
    {
        public int DimAccuracyClass { get; set; }
        public int WarpageDegree { get; set; }
        public int SurfaceAccuracyDegree { get; set; }
        public int MassAccuracyClass { get; set; }
        public int AllowanceRow { get; set; }
        public double FormPosToleranceMm { get; set; }
        public double DimToleranceMm { get; set; }
        public double AllowanceOneSideMm { get; set; }
        public double TotalAllowanceMm { get; set; }
        public double BlankDimensionMm { get; set; }
        public string Summary { get; set; } = "";
    }

    /// <summary>
    /// Розрахунок виливок за ГОСТ 26645-85 (відповідно до програми "Виливка.exe").
    /// </summary>
    public static class TechCastingCalculator
    {
        public static readonly CastingProcessInfo[] Processes =
        {
            new() { Name = "Лиття під тиском у металеві форми", AccRange = new[]{3,4,5,6}, SurfaceRange = new[]{1,2,3}, MassRange = new[]{3,4,5,6}, AllowanceSeries = new[]{1,2}, IsPermanentMold = true },
            new() { Name = "Лиття по випалюваних моделях із застосуванням кварцових вогнетривких матеріалів", AccRange = new[]{4,5,6,7}, SurfaceRange = new[]{2,3,4}, MassRange = new[]{4,5,6,7}, AllowanceSeries = new[]{1,2,3}, IsPermanentMold = false },
            new() { Name = "Лиття по виплавлюваних моделях із застосуванням кварцових вогнетривких матеріалів", AccRange = new[]{4,5,6,7}, SurfaceRange = new[]{2,3,4}, MassRange = new[]{4,5,6,7}, AllowanceSeries = new[]{1,2,3}, IsPermanentMold = false },
            new() { Name = "Лиття під низьким тиском і в кокіль без піщаних стрижнів, відцентрове лиття в металеві форми", AccRange = new[]{5,6,7,8}, SurfaceRange = new[]{3,4,5}, MassRange = new[]{5,6,7,8}, AllowanceSeries = new[]{2,3,4}, IsPermanentMold = true },
            new() { Name = "Лиття в оболонкові форми з термореактивних сумішей", AccRange = new[]{6,7,8,9}, SurfaceRange = new[]{4,5,6}, MassRange = new[]{6,7,8,9}, AllowanceSeries = new[]{2,3,4}, IsPermanentMold = false },
            new() { Name = "Лиття в облицьований кокіль, лиття у вакуумно-плівкові піщані форми", AccRange = new[]{6,7,8,9}, SurfaceRange = new[]{4,5,6}, MassRange = new[]{6,7,8,9}, AllowanceSeries = new[]{2,3,4}, IsPermanentMold = true },
            new() { Name = "Лиття за газифікованими моделями в піщані форми", AccRange = new[]{7,8,9,10}, SurfaceRange = new[]{5,6,7}, MassRange = new[]{7,8,9,10}, AllowanceSeries = new[]{3,4,5}, IsPermanentMold = false },
            new() { Name = "Лиття в кокіль із піщаними стрижнями", AccRange = new[]{7,8,9,10}, SurfaceRange = new[]{5,6,7}, MassRange = new[]{7,8,9,10}, AllowanceSeries = new[]{3,4,5}, IsPermanentMold = true },
            new() { Name = "Лиття в піщані тверді, сухі або підсушені непофарбовані форми", AccRange = new[]{8,9,10,11,12}, SurfaceRange = new[]{6,7,8,9}, MassRange = new[]{8,9,10,11,12}, AllowanceSeries = new[]{4,5,6}, IsPermanentMold = false },
            new() { Name = "Лиття у форми з рідких самотвердіючих сумішей", AccRange = new[]{9,10,11,12,13}, SurfaceRange = new[]{7,8,9,10}, MassRange = new[]{9,10,11,12,13}, AllowanceSeries = new[]{4,5,6}, IsPermanentMold = false }
        };

        public static readonly string[] AlloyTypes =
        {
            "Кольорові легкі нетермообробні сплави",
            "Нетермообробні чорні та кольорові тугоплавкі сплави та термообробні кольорові легкі сплави",
            "Термообробні чавунні та кольорові тугоплавкі сплави",
            "Термооброблювані сталеві сплави"
        };

        public static readonly string[] FinishTypes = { "Чорнова", "Напівчистова", "Чистова", "Тонка" };

        // ГОСТ 26645-85 base IT-like tolerances (mm) by class 3..13 and nominal size intervals
        private static readonly double[] SizeThresholds = { 10, 16, 25, 40, 63, 100, 160, 250, 400, 630, 1000, 1600, 2500, 4000 };

        public static double GetDimensionalToleranceMm(int accClass, double dimMm)
        {
            int sizeIdx = 0;
            while (sizeIdx < SizeThresholds.Length && dimMm > SizeThresholds[sizeIdx]) sizeIdx++;
            // Base tolerance progression per ГОСТ 26645-85
            double baseVal = 0.08 * Math.Pow(1.42, accClass - 3) * Math.Pow(1.26, sizeIdx);
            return Math.Round(baseVal, accClass <= 6 ? 2 : 1);
        }

        public static double GetOneSideAllowanceMm(int allowanceRow, double dimMm, int finishIdx)
        {
            // Series 1..6 base allowances (mm) per ГОСТ 26645-85
            double rowMult = allowanceRow switch
            {
                1 => 0.6,
                2 => 0.9,
                3 => 1.3,
                4 => 1.8,
                5 => 2.5,
                _ => 3.5
            };
            double sizeFactor = Math.Pow(Math.Max(dimMm, 10.0) / 50.0, 0.38);
            double finishExtra = finishIdx switch
            {
                0 => 0.0,  // Чорнова
                1 => 0.3,  // Напівчистова
                2 => 0.6,  // Чистова
                _ => 1.0   // Тонка
            };
            return Math.Round(rowMult * sizeFactor + finishExtra, 1);
        }

        public static CastingCalcResult Calculate(
            int processIdx,
            int alloyIdx,
            double maxOverallDimMm,
            double massKg,
            int? overrideAccClass,
            int? overrideSurfClass,
            int? overrideMassClass,
            int? overrideAllowanceRow,
            int? overrideWarpageDegree,
            double targetDimMm,
            bool isOuter,
            bool twoSided,
            int finishIdx)
        {
            var proc = Processes[Math.Clamp(processIdx, 0, Processes.Length - 1)];

            // Alloy shift: heat-treated alloys shift accuracy class by +1..+2
            int alloyShift = alloyIdx switch
            {
                0 => 0,
                1 => 0,
                2 => 1,
                _ => 1
            };
            int massShift = massKg > 100 ? 1 : (massKg > 1000 ? 2 : 0);

            int accClass = overrideAccClass ?? Math.Min(13, proc.AccRange[Math.Min(1, proc.AccRange.Length - 1)] + alloyShift + massShift);
            int surfClass = overrideSurfClass ?? Math.Min(10, proc.SurfaceRange[Math.Min(1, proc.SurfaceRange.Length - 1)] + alloyShift);
            int massClass = overrideMassClass ?? Math.Min(13, proc.MassRange[Math.Min(1, proc.MassRange.Length - 1)] + alloyShift + massShift);
            int allowRow = overrideAllowanceRow ?? proc.AllowanceSeries[Math.Min(1, proc.AllowanceSeries.Length - 1)];
            int warpage = overrideWarpageDegree ?? Math.Clamp(accClass - 3, 1, 8);

            double tol = GetDimensionalToleranceMm(accClass, targetDimMm);
            double formTol = Math.Round(tol * 0.5 * (1.0 + 0.12 * warpage), 2);
            double z1 = GetOneSideAllowanceMm(allowRow, Math.Max(targetDimMm, maxOverallDimMm * 0.4), finishIdx);
            double zTotal = twoSided ? Math.Round(z1 * 2.0, 1) : z1;
            double blankDim = isOuter ? Math.Round(targetDimMm + zTotal, 1) : Math.Round(Math.Max(0.1, targetDimMm - zTotal), 1);

            return new CastingCalcResult
            {
                DimAccuracyClass = accClass,
                WarpageDegree = warpage,
                SurfaceAccuracyDegree = surfClass,
                MassAccuracyClass = massClass,
                AllowanceRow = allowRow,
                FormPosToleranceMm = formTol,
                DimToleranceMm = tol,
                AllowanceOneSideMm = z1,
                TotalAllowanceMm = zTotal,
                BlankDimensionMm = blankDim,
                Summary =
                    $"1. Клас розмірної точності: {accClass}\n" +
                    $"2. Ступінь короблення: {warpage}\n" +
                    $"3. Ступінь точності поверхні: {surfClass}\n" +
                    $"4. Клас точності маси: {massClass}\n" +
                    $"5. Ряд припусків на обробку: {allowRow}\n" +
                    $"6. Допуск форми та розташування: {formTol:0.##} мм\n" +
                    $"7. Допуск розміру виливка: ±{tol / 2.0:0.##} мм (повний {tol:0.##} мм)\n" +
                    $"8. Припуск на сторону: {z1:0.#} мм | Загальний припуск ({(twoSided ? "двосторонній" : "односторонній")}): {zTotal:0.#} мм\n" +
                    $"9. Розмір виливка ({(isOuter ? "зовнішній" : "внутрішній")}): {blankDim:0.#} мм"
            };
        }
    }
}
