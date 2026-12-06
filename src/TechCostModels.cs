using System;

namespace ToolArmory
{
    public class BlankCostVariant
    {
        public int MethodIdx { get; set; }
        public int ComplexityGroup { get; set; } = 1; // 1..4
        public int AccuracyClass { get; set; } = 1;   // 1..3
        public bool NormalForgingAcc { get; set; } = true;
        public double BlankMassKg { get; set; } = 5.0;
        public double PartMassKg { get; set; } = 3.5;
        public double BasePricePerTon { get; set; } = 28000;
        public double ScrapPricePerTon { get; set; } = 6000;
        public int BatchSize { get; set; } = 1000;
    }

    public class OpCostVariant
    {
        public double PieceTimeMin { get; set; } = 6.5;
        public double HourlyWage { get; set; } = 120.0;
        public double MachineHourCost { get; set; } = 180.0;
        public double ToolingCost { get; set; } = 15000.0;
        public int BatchSize { get; set; } = 1000;
    }

    /// <summary>
    /// Розрахунок технологічної собівартості заготовки та операції механообробки (відповідно до програми "Vartist.exe").
    /// </summary>
    public static class TechCostCalculator
    {
        public static readonly string[] BlankMethods =
        {
            "Прокат",
            "Литво в землю і кокіль",
            "Литво по виплавлюваних моделях",
            "Литво по випалюваних моделях",
            "Литво по газифікованих моделях",
            "Литво під тиском",
            "Литво в оболонкові форми",
            "Штампування"
        };

        private static readonly double[] MethodCoeff = { 1.00, 1.15, 1.45, 1.40, 1.25, 1.35, 1.30, 1.20 };

        public static double CalcBlankCost(BlankCostVariant v)
        {
            double kMethod = MethodCoeff[Math.Clamp(v.MethodIdx, 0, MethodCoeff.Length - 1)];
            double kComp = 1.0 + (Math.Clamp(v.ComplexityGroup, 1, 5) - 1) * 0.06;
            double kAcc = 1.0 + (Math.Clamp(v.AccuracyClass, 1, 5) - 1) * 0.05;
            if (v.MethodIdx == 7 && !v.NormalForgingAcc) kAcc += 0.08;

            double grossCost = (v.BlankMassKg * v.BasePricePerTon / 1000.0) * kMethod * kComp * kAcc;
            double wasteMass = Math.Max(0, v.BlankMassKg - v.PartMassKg);
            double scrapReturn = wasteMass * v.ScrapPricePerTon / 1000.0;
            return Math.Round(Math.Max(0, grossCost - scrapReturn), 2);
        }

        public static double CalcOpCostPerPiece(OpCostVariant v)
        {
            double hours = v.PieceTimeMin / 60.0;
            double laborAndMach = hours * (v.HourlyWage + v.MachineHourCost);
            double toolingPerPiece = v.ToolingCost / Math.Max(1, v.BatchSize);
            return Math.Round(laborAndMach + toolingPerPiece, 2);
        }
    }
}
