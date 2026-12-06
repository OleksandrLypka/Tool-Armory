using System;
using System.Collections.Generic;
using System.Text;

namespace ToolArmory
{
    /// <summary>Тип матеріалу листового прокату для згинання.</summary>
    public enum SheetMaterialType
    {
        MildSteel,      // Холоднокатана сталь 08кп / Ст3 / DC01 (σ_в ~ 400 МПа)
        Galvanized,     // Оцинкована сталь DX51D (σ_в ~ 350 МПа)
        StainlessSteel, // Нержавіюча сталь AISI 304 / 430 (σ_в ~ 600 МПа)
        Aluminum,       // Алюміній АМг2 / АМг3 / Д16 (σ_в ~ 200 МПа)
        CopperBrass,    // Мідь / Латунь Л63 (σ_в ~ 300 МПа)
        Custom          // Власний матеріал
    }

    /// <summary>Заводська матриця ЧПУ листогиба (М.686.85, М.690.85, М.598.80).</summary>
    public class FactoryDieInfo
    {
        public double V { get; set; }
        public double Ri { get; set; }
        public double Bmin { get; set; }
        public string ModelName { get; set; } = "";
        public Dictionary<double, double> TonnageByThickness { get; set; } = new();

        public string DisplayName => string.IsNullOrWhiteSpace(ModelName)
            ? $"V = {V:0} мм (Rі = {Ri:0.#} мм, B_min = {Bmin:0} мм)"
            : $"V = {V:0} мм (Rі = {Ri:0.#} мм, B_min = {Bmin:0} мм) — {ModelName}";
    }

    /// <summary>Вхідні параметри та результати розрахунку K-фактора та згинання.</summary>
    public class KFactorCalculation
    {
        // 1. Sheet & Tooling parameters
        public SheetMaterialType Material { get; set; } = SheetMaterialType.MildSteel;
        public string CustomMaterialName { get; set; } = "Холоднокатана сталь 08кп";
        public double TensileStrengthMpa { get; set; } = 400.0; // Границя міцності σ_в (МПа)
        public double SheetThicknessT { get; set; } = 0.8;      // Товщина листа T (мм)
        public double InsideRadiusR { get; set; } = 1.7;        // Внутрішній радіус згину R (мм) (для V=10: Ri=1.7)
        public double PunchRadiusRp { get; set; } = 0.8;        // Радіус пуансона R0.8 (мм)
        public double BendAngleDeg { get; set; } = 90.0;        // Кут згину деталі α (град)

        // 2. K-Factor
        public double KFactor { get; set; } = 0.38;             // K-фактор (нейтральна лінія t / T)

        // 3. Matrix & Press tooling (заводська матриця або кастом)
        public double DieV { get; set; } = 10.0;                // Ширина струмка матриці V (мм)
        public double MinFlangeBmin { get; set; } = 7.0;        // Мінімальна полиця B_min (мм)
        public bool IsCustomTooling { get; set; } = false;      // Ручний ввід параметрів матриці

        // 4. Flange dimensions (for blank calculation)
        public double Flange1 { get; set; } = 50.0;             // Зовнішня полиця 1 (мм)
        public double Flange2 { get; set; } = 50.0;             // Зовнішня полиця 2 (мм)

        // 5. Test bend parameters (for reverse calculation)
        public double TestFlatLength { get; set; } = 100.0;     // Початкова довжина розгортки зразка (мм)
        public double MeasuredLeg1 { get; set; } = 50.0;        // Виміряна зовнішня полка 1 (мм)
        public double MeasuredLeg2 { get; set; } = 51.6;        // Виміряна зовнішня полка 2 (мм)

        // 6. Calculated Bending Mechanics
        public double NeutralAxisDistanceMm => Math.Round(KFactor * SheetThicknessT, 3); // Відстань до нейтрального шару t = K * T
        public double RadiusToThicknessRatio => SheetThicknessT > 0 ? Math.Round(InsideRadiusR / SheetThicknessT, 2) : 0;

        // Кут згину в радіанах (кут деформації) θ = (180 - α) * π / 180
        public double BendingAngleRad => (180.0 - BendAngleDeg) * (Math.PI / 180.0);

        /// <summary>Bend Allowance (BA) — довжина нейтральної лінії в зоні згину (мм).</summary>
        public double BendAllowanceMm
        {
            get
            {
                double theta = BendingAngleRad;
                return Math.Round(theta * (InsideRadiusR + KFactor * SheetThicknessT), 3);
            }
        }

        /// <summary>Outside Setback (OSSB) — відступ вершини згину (мм).</summary>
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

        /// <summary>Bend Deduction (BD) — величина зменшення розгортки при згинанні (мм).</summary>
        public double BendDeductionMm
        {
            get
            {
                return Math.Round(2.0 * OutsideSetbackMm - BendAllowanceMm, 3);
            }
        }

        /// <summary>Розрахункова довжина розгортки L_blank = Flange1 + Flange2 - BD.</summary>
        public double BlankLengthMm => Math.Round(Flange1 + Flange2 - BendDeductionMm, 2);

        // Tooling property aliases
        public double RecommendedDieV => DieV;
        public double NaturalInsideRadiusR => InsideRadiusR;
        public double MinimumFlangeMm => MinFlangeBmin;

        /// <summary>Орієнтовне зусилля згинання листогиба P (тонн на 1 погонний метр лінії згину).</summary>
        public double BendingTonnagePerMeter
        {
            get
            {
                // Спершу перевіряємо точну заводську таблицю замовника:
                double factoryTonnage = GetFactoryTonnage(DieV, SheetThicknessT);
                if (factoryTonnage > 0) return factoryTonnage;

                // Інакше розраховуємо за формулою: F = (1.42 * σ_в * T^2) / V [кН/м] / 9.81
                if (DieV <= 0) return 0;
                double fKn = (1.42 * TensileStrengthMpa * SheetThicknessT * SheetThicknessT) / DieV;
                return Math.Round(fKn / 9.81, 1);
            }
        }

        #region Factory Tooling Database (Заводські матриці замовника)

        /// <summary>Офіційна заводська таблиця матриць замовника (М.686.85, М.690.85, М.598.80, пуансон R0.8).</summary>
        public static readonly List<FactoryDieInfo> FactoryDies = new()
        {
            new FactoryDieInfo
            {
                V = 10, Ri = 1.7, Bmin = 7, ModelName = "М.686.85",
                TonnageByThickness = new() { [1.0] = 7, [1.2] = 9, [1.5] = 14, [1.8] = 20 }
            },
            new FactoryDieInfo
            {
                V = 16, Ri = 2.7, Bmin = 11, ModelName = "",
                TonnageByThickness = new() { [1.2] = 6, [1.5] = 9, [1.8] = 13, [2.0] = 16, [2.5] = 25 }
            },
            new FactoryDieInfo
            {
                V = 22, Ri = 3.3, Bmin = 14, ModelName = "",
                TonnageByThickness = new() { [1.5] = 7, [1.8] = 10, [2.0] = 13, [2.5] = 20, [3.0] = 29, [3.5] = 39 }
            },
            new FactoryDieInfo
            {
                V = 25, Ri = 4.2, Bmin = 18, ModelName = "М.690.85",
                TonnageByThickness = new() { [1.8] = 8, [2.0] = 10, [2.5] = 16, [3.0] = 23, [3.5] = 31 }
            },
            new FactoryDieInfo
            {
                V = 35, Ri = 5.7, Bmin = 25, ModelName = "",
                TonnageByThickness = new() { [2.5] = 11, [3.0] = 16, [3.5] = 22, [4.0] = 29, [4.5] = 37, [5.0] = 45, [6.0] = 65 }
            },
            new FactoryDieInfo
            {
                V = 50, Ri = 8.4, Bmin = 36, ModelName = "",
                TonnageByThickness = new() { [4.0] = 20, [4.5] = 26, [5.0] = 32, [6.0] = 46, [7.0] = 62, [8.0] = 81 }
            },
            new FactoryDieInfo
            {
                V = 80, Ri = 13.0, Bmin = 57, ModelName = "М.598.80",
                TonnageByThickness = new() { [6.0] = 29, [7.0] = 39, [8.0] = 50, [9.0] = 64, [10.0] = 79, [12.0] = 113 }
            }
        };

        /// <summary>Пошук точного зусилля за заводською таблицею або екстраполяція.</summary>
        public static double GetFactoryTonnage(double v, double s)
        {
            var die = FactoryDies.Find(d => Math.Abs(d.V - v) < 0.5);
            if (die == null) return 0;

            // Точне попадання
            foreach (var kvp in die.TonnageByThickness)
            {
                if (Math.Abs(kvp.Key - s) < 0.05)
                    return kvp.Value;
            }

            // Для листа 0.8 мм на матриці V=10 (двері шаф):
            if (Math.Abs(v - 10) < 0.5 && s < 1.0 && s >= 0.5)
            {
                return Math.Round(7.0 * (s * s) / 1.0, 1); // ~4.5 т/м для 0.8 мм
            }

            return 0;
        }

        /// <summary>Підбір найбільш підходящої заводської матриці для товщини листа S.</summary>
        public static FactoryDieInfo GetBestFactoryDie(double s)
        {
            // Шукаємо першу матрицю, де є товщина s, або де V в межах 6-10×s
            foreach (var die in FactoryDies)
            {
                if (die.TonnageByThickness.ContainsKey(s)) return die;
            }
            if (s <= 1.2) return FactoryDies[0]; // V=10
            if (s <= 1.8) return FactoryDies[1]; // V=16
            if (s <= 2.2) return FactoryDies[2]; // V=22
            if (s <= 2.8) return FactoryDies[3]; // V=25
            if (s <= 4.0) return FactoryDies[4]; // V=35
            if (s <= 6.0) return FactoryDies[5]; // V=50
            return FactoryDies[6]; // V=80
        }

        #endregion

        /// <summary>Рекомендований K-фактор за стандартом DIN 6935 для поточного матеріалу та R/T.</summary>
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

        /// <summary>Зворотний розрахунок K-фактора за виміряним зразком після тестового згину.</summary>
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

            // Затискаємо в фізичні межі [0.10 ... 0.60]
            k = Math.Clamp(Math.Round(k, 4), 0.10, 0.60);

            return (k, Math.Round(bd, 3), Math.Round(ba, 3));
        }

        /// <summary>Формує точний вигляд заводської таблиці матриць замовника з перетином V × S.</summary>
        public static string GenerateFactoryChartTableText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("══════════════════════════════════════════════════════════════════════════════════════════════════");
            sb.AppendLine(" ЗАВОДСЬКА ТАБЛИЦЯ ЗГИНАННЯ (МАТРИЦІ М.686.85, М.690.85, М.598.80 | ПУАНСОН R0.8)");
            sb.AppendLine("══════════════════════════════════════════════════════════════════════════════════════════════════");
            sb.AppendLine("  V   |  Ri  | B_min|  Зусилля згинання P (т/м) залежно від товщини листа S (мм)         | Примітка  ");
            sb.AppendLine(" (мм) | (мм) | (мм) | 1.0 | 1.2 | 1.5 | 1.8 | 2.0 | 2.5 | 3.0 | 3.5 | 4.0 | 5.0 | 6.0 |           ");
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
                string note = string.IsNullOrWhiteSpace(d.ModelName) ? "" : $"матриця {d.ModelName}";

                sb.AppendLine($" {d.V,4:0} | {d.Ri,4:0.#} | {d.Bmin,4:0} | {s10} | {s12} | {s15} | {s18} | {s20} | {s25} | {s30} | {s35} | {s40} | {s50} | {s60} | {note}");
            }
            sb.AppendLine("══════════════════════════════════════════════════════════════════════════════════════════════════");
            sb.AppendLine("Позначення на кресленні:");
            sb.AppendLine("• V — розкриття ручая матриці (мм)");
            sb.AppendLine("• Ri — внутрішній радіус деталі після згинання (мм)");
            sb.AppendLine("• B_min — мінімальна ширина полиці, що не падає в матрицю (мм)");
            sb.AppendLine("• R0.8 — робочий радіус верхнього пуансона (мм)");
            sb.AppendLine("══════════════════════════════════════════════════════════════════════════════════════════════════");
            return sb.ToString();
        }

        public static string GenerateBendingChartText(SheetMaterialType mat, double r, double angle)
        {
            return GenerateFactoryChartTableText();
        }

        public static string GetMaterialName(SheetMaterialType mat) => mat switch
        {
            SheetMaterialType.MildSteel => "Холоднокатана сталь 08кп / Ст3 (DC01)",
            SheetMaterialType.Galvanized => "Оцинкована листова сталь (DX51D)",
            SheetMaterialType.StainlessSteel => "Нержавіюча сталь (AISI 304 / 430)",
            SheetMaterialType.Aluminum => "Алюміній (АМг2 / АМг3 / Д16)",
            SheetMaterialType.CopperBrass => "Мідь / Латунь (Л63 / М1)",
            _ => "Власний матеріал"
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
