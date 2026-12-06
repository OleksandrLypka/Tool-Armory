using System;
using System.Collections.Generic;

namespace ToolArmory
{
    public enum CountersinkType
    {
        Countersink = 0,          // Конічна зенковка (потай, 90°/82°/100°/120°/60°)
        Counterbore = 1,          // Циліндрична цековка (під гвинт DIN 912)
        CountersinkWithDepth = 2  // Зенковка + додаткове циліндричне заглиблення
    }

    public class ScrewFastenerPreset
    {
        public string Name { get; set; } = "";
        public double ThroughHoleMm { get; set; }     // DIN EN 20273 (середній ряд)
        public double CountersinkDiaMm { get; set; }  // DIN 74 Af (потайний гвинт 90°)
        public double CounterboreDiaMm { get; set; }  // DIN 74 Km (циліндрична головка DIN 912)
        public double CounterboreDepthMm { get; set; }
        public override string ToString() => Name;
    }

    public class CountersinkResult
    {
        public CountersinkType Type { get; set; }
        public double PlateThicknessMm { get; set; }
        public double ThroughHoleMm { get; set; }
        public double OuterDiameterMm { get; set; }
        public double AngleDeg { get; set; }
        public double ExtraDepthMm { get; set; }

        public double ConeDepthMm { get; set; }
        public double TotalCutDepthMm { get; set; }
        public double RemainingBodyMm { get; set; }
        public double ExitHoleDiameterMm { get; set; }
        public double RemainingPercent { get; set; }

        public bool BreaksThrough => RemainingBodyMm <= 0.0001;
        public bool IsThinWarning => !BreaksThrough && RemainingBodyMm < 0.8;
        public string StatusText { get; set; } = "";
    }

    public static class TechCountersinkCalculator
    {
        public static readonly List<ScrewFastenerPreset> Presets = new()
        {
            new() { Name = "Власний розмір", ThroughHoleMm = 4.5, CountersinkDiaMm = 9.0, CounterboreDiaMm = 8.0, CounterboreDepthMm = 4.4 },
            new() { Name = "M2",   ThroughHoleMm = 2.4,  CountersinkDiaMm = 4.4,  CounterboreDiaMm = 4.3,  CounterboreDepthMm = 2.3 },
            new() { Name = "M2.5", ThroughHoleMm = 2.9,  CountersinkDiaMm = 5.5,  CounterboreDiaMm = 5.0,  CounterboreDepthMm = 2.8 },
            new() { Name = "M3",   ThroughHoleMm = 3.4,  CountersinkDiaMm = 6.3,  CounterboreDiaMm = 6.0,  CounterboreDepthMm = 3.4 },
            new() { Name = "M4",   ThroughHoleMm = 4.5,  CountersinkDiaMm = 9.0,  CounterboreDiaMm = 8.0,  CounterboreDepthMm = 4.4 },
            new() { Name = "M5",   ThroughHoleMm = 5.5,  CountersinkDiaMm = 10.5, CounterboreDiaMm = 10.0, CounterboreDepthMm = 5.4 },
            new() { Name = "M6",   ThroughHoleMm = 6.6,  CountersinkDiaMm = 12.6, CounterboreDiaMm = 11.0, CounterboreDepthMm = 6.4 },
            new() { Name = "M8",   ThroughHoleMm = 9.0,  CountersinkDiaMm = 17.3, CounterboreDiaMm = 15.0, CounterboreDepthMm = 8.6 },
            new() { Name = "M10",  ThroughHoleMm = 11.0, CountersinkDiaMm = 21.0, CounterboreDiaMm = 18.0, CounterboreDepthMm = 10.6 },
            new() { Name = "M12",  ThroughHoleMm = 13.5, CountersinkDiaMm = 25.0, CounterboreDiaMm = 20.0, CounterboreDepthMm = 12.6 },
            new() { Name = "M16",  ThroughHoleMm = 17.5, CountersinkDiaMm = 31.5, CounterboreDiaMm = 26.0, CounterboreDepthMm = 16.6 }
        };

        public static CountersinkResult Calculate(
            CountersinkType type,
            double plateThicknessMm,
            double throughHoleMm,
            double outerDiameterMm,
            double angleDeg,
            double extraDepthMm)
        {
            double t = Math.Max(0.05, plateThicknessMm);
            double d = Math.Max(0.1, throughHoleMm);
            double D = Math.Max(d, outerDiameterMm);
            double alpha = Math.Clamp(angleDeg, 10.0, 175.0);
            double h0 = Math.Max(0.0, extraDepthMm);

            double tanHalf = Math.Tan((alpha * 0.5) * Math.PI / 180.0);
            double coneDepth = 0.0;
            double totalDepth = 0.0;

            if (type == CountersinkType.Countersink)
            {
                coneDepth = (D - d) / (2.0 * tanHalf);
                totalDepth = coneDepth;
            }
            else if (type == CountersinkType.Counterbore)
            {
                coneDepth = 0.0;
                totalDepth = h0;
            }
            else
            {
                coneDepth = (D - d) / (2.0 * tanHalf);
                totalDepth = coneDepth + h0;
            }

            double rem = t - totalDepth;
            double exitDia = d;
            if (rem < 0 && type != CountersinkType.Counterbore)
            {
                // How wide the cone is at the bottom face of the plate
                double depthPastCyl = Math.Max(0.0, t - h0);
                exitDia = Math.Max(d, D - 2.0 * depthPastCyl * tanHalf);
            }

            double remPct = t > 0 ? Math.Max(0.0, rem / t * 100.0) : 0.0;

            string status;
            if (rem <= 0.0001)
            {
                status = type == CountersinkType.Counterbore
                    ? $"✖ Пробиває наскрізь! Не вистачає {Math.Abs(rem):0.##} мм товщини (отвір розшириться до Ø{D:0.##} мм)."
                    : $"✖ Пробиває наскрізь! Не вистачає {Math.Abs(rem):0.##} мм (на виході отвір Ø{exitDia:0.##} мм замість Ø{d:0.##} мм).";
            }
            else if (rem < 0.8)
            {
                status = $"⚠ Залишається дуже мало тіла: {rem:0.##} мм ({remPct:0.#}%) — ризик деформації / прориву.";
            }
            else
            {
                status = $"✔ Залишається тіла: {rem:0.##} мм ({remPct:0.#}% від товщини {t:0.##} мм).";
            }

            return new CountersinkResult
            {
                Type = type,
                PlateThicknessMm = t,
                ThroughHoleMm = d,
                OuterDiameterMm = D,
                AngleDeg = alpha,
                ExtraDepthMm = h0,
                ConeDepthMm = Math.Round(coneDepth, 3),
                TotalCutDepthMm = Math.Round(totalDepth, 3),
                RemainingBodyMm = Math.Round(rem, 3),
                ExitHoleDiameterMm = Math.Round(exitDia, 3),
                RemainingPercent = Math.Round(remPct, 1),
                StatusText = status
            };
        }
    }
}
