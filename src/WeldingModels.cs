using System;
using System.Text;

namespace ToolArmory
{
    public enum WeldJointType
    {
        TeeJoint,       // Таврове (Т1/Т3)
        CornerJoint,    // Кутове (У4/У5)
        LapJoint,       // Внапуск (Н1/Н2)
        ButtJoint,      // Стикове (С2/С8)
        CruciformJoint, // Двостороннє таврове / хрестове (Т8)
        PlugJoint,      // Прорізне / електрозаклепка (П)
        EdgeJoint       // Торцеве (С1)
    }

    public enum WeldingMethod
    {
        MigMag,       // Напівавтомат у захисному газі (MIG/MAG)
        Mma,          // Ручне дугове штучним електродом (MMA)
        Tig           // Аргонодугове неплавким електродом (TIG)
    }

    /// <summary>
    /// Shared fillet weld leg (катет шва) &amp; shear strength helper, reused across WeldingCalculator and GateHingeCalculator.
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
        public int SeamsCount { get; set; } = 1;           // Кількість однакових швів (або двосторонній шов = 2)
        public bool UseStitchMode { get; set; } = false;
        public double StitchLMm { get; set; } = 20.0;      // Довжина прихватки l, мм
        public double StitchEMm { get; set; } = 50.0;      // Крок прихваток e, мм
        public bool IsOutdoorEnvironment { get; set; } = false; // Вулиця / вологе середовище

        public double WireDiameter { get; set; } = 1.0;    // Діаметр дроту (0.8, 1.0, 1.2 мм)
        public double GasFlowRateLMin { get; set; } = 12.0;// Витрата газу, л/хв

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
                r.WarningMessage = $"⚠️ УВАГА: Катет k = {r.ActiveLeg:0.#} мм перевищує товщину деталі S = {minS:0.#} мм! Високий ризик пропалу. Зменшіть k ≤ {minS:0.#} мм або варіть переривчасто/прихватками ({(minS <= 1.5 ? "10/50" : "20/50")}) в імпульсному MIG/TIG.";
            }
            else if (minS <= 1.5 && Method == WeldingMethod.Mma)
            {
                r.IsBurnThroughRisk = true;
                r.WarningMessage = $"⚠️ Тонкий лист S = {minS:0.#} мм + електрод (MMA): високий ризик пропалу! Перейдіть на MIG/MAG (дріт 0.8 мм) або TIG, або варіть прихватками 10/50.";
            }
            else if (dissimilar && minS <= 3.0)
            {
                r.IsBurnThroughRisk = true;
                r.WarningMessage = $"⚠️ Різнотовщинне з'єднання ({minS:0.#} мм до {maxS:0.#} мм): ризик пропалу тонкої стінки! Направляйте дугу переважно на товсту деталь та робіть прихватки 20/50.";
            }
            else if (r.ActiveLeg > r.MaxLeg)
            {
                r.IsBurnThroughRisk = true;
                r.WarningMessage = $"⚠️ Катет k = {r.ActiveLeg:0.#} мм більший за норму k_max = {r.MaxLeg:0.#} мм — зайве тепловкладення, короблення або підріз.";
            }
            else if (r.ActiveLeg < r.MinLeg)
            {
                r.IsBurnThroughRisk = false;
                r.WarningMessage = $"ℹ️ Катет k = {r.ActiveLeg:0.#} мм менший за нормативний мінімум k_min = {r.MinLeg:0.#} мм.";
            }
            else
            {
                r.IsBurnThroughRisk = false;
                r.WarningMessage = dissimilar
                    ? $"✅ Катет k = {r.ActiveLeg:0.#} мм допустимий. Через різницю товщин ({minS:0.#} / {maxS:0.#} мм) зміщуйте дугу на товстішу деталь."
                    : $"✅ Катет k = {r.ActiveLeg:0.#} мм оптимальний для товщини деталей {minS:0.#} мм (без ризику пропалу).";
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
            r.DrawingCalloutGost = $"Δ{r.ActiveLeg:0.#}  {r.StitchNotation}  (суцільний: Δ{r.ActiveLeg:0.#})";
            r.DrawingCalloutIso = $"a{Math.Round(r.ActiveLeg * 0.7071, 1):0.#}  n×{r.StitchLengthMm:0.#}({r.StitchGapMm:0.#})";

            // Stitch / outdoor / EN 1993-1-8 situational tips
            if (UseStitchMode && IsOutdoorEnvironment)
            {
                r.StitchTip = "⚠ ВУЛИЦЯ / ВОЛОГА: переривчастий шов не рекомендується — у щілинах між прихватками накопичується волога та піде корозія. Робіть суцільний шов або обов'язкову герметизацію!";
                r.IsBurnThroughRisk = true;
            }
            else if (UseStitchMode && r.StitchGapMm > r.MaxAllowedGapMm)
            {
                r.StitchTip = $"⚠ Проміжок між прихватками {r.StitchGapMm:0.#} мм > норми {r.MaxAllowedGapMm:0.#} мм (16×S за EN 1993-1-8) — тонкий метал може жолобити/випинати між швами.";
            }
            else if (UseStitchMode && minS > 3.0 && r.StitchLengthMm < 4.0 * r.ActiveLeg)
            {
                r.StitchTip = $"ℹ Для несучих швів (S > 3 мм) за EN 1993-1-8 бажана довжина однієї ділянки l ≥ 4×k ({4.0 * r.ActiveLeg:0.#} мм).";
            }
            else
            {
                r.StitchTip = $"✅ ГОСТ {r.StitchNotation} = провар {r.StitchLengthMm:0.#} мм, крок {r.StitchPitchMm:0.#} мм (проміжок {r.StitchGapMm:0.#} мм, макс. за нормою {r.MaxAllowedGapMm:0.#} мм).";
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
            sb.AppendLine(" РОЗРАХУНОК ЗВАРНИХ КАТЕТІВ ТА МАТЕРІАЛІВ");
            sb.AppendLine("══════════════════════════════════════════════════════");
            string jointName = cfg.JointType switch
            {
                WeldJointType.TeeJoint => "Таврове з'єднання (Т1/Т3)",
                WeldJointType.CornerJoint => "Кутове з'єднання (У4/У5)",
                WeldJointType.LapJoint => "З'єднання внапуск (Н1/Н2)",
                WeldJointType.ButtJoint => "Стикове з'єднання (С2/С8)",
                WeldJointType.CruciformJoint => "Двостороннє таврове / хрестове (Т8)",
                WeldJointType.PlugJoint => "Прорізне / електрозаклепка (П)",
                WeldJointType.EdgeJoint => "Торцеве з'єднання (С1)",
                _ => "Таврове з'єднання (Т)"
            };
            string methodName = cfg.Method switch
            {
                WeldingMethod.MigMag => "Напівавтоматичне MIG/MAG (дріт у захисному газі)",
                WeldingMethod.Mma => "Ручне дугове MMA (покритий електрод)",
                _ => "Аргонодугове TIG"
            };

            sb.AppendLine($"• Тип з'єднання: {jointName}");
            sb.AppendLine($"• Спосіб зварювання: {methodName}");
            sb.AppendLine($"• Товщини деталей: S1 = {cfg.Plate1Thickness:0.#} мм, S2 = {cfg.Plate2Thickness:0.#} мм {(IsSheetMetal ? "(листовий метал)" : "")}");
            if (!string.IsNullOrWhiteSpace(WarningMessage))
            {
                sb.AppendLine($"• Статус безпеки: {WarningMessage}");
            }
            sb.AppendLine();
            sb.AppendLine("── ГЕОМЕТРІЯ ШВА ──────────────────────────────────────");
            sb.AppendLine($"• Допустимий діапазон катету: k_min = {MinLeg:0.#} мм ... k_max = {MaxLeg:0.#} мм");
            sb.AppendLine($"• Рекомендований катет шва (k): {RecommendedLeg:0.#} мм");
            sb.AppendLine($"• Розрахунковий катет (прийнятий): k = {ActiveLeg:0.#} мм");
            sb.AppendLine($"• Розрахункова висота (товщина a): a = {ThroatThickness:0.##} мм");
            sb.AppendLine($"• Площа перерізу шва (F): {CrossSectionAreaMm2:0.##} мм²");
            sb.AppendLine($"• Загальна довжина швів: {TotalLengthM:0.##} м ({cfg.SeamsCount} шт по {cfg.SeamLengthM:0.##} м)");
            sb.AppendLine();
            sb.AppendLine("── ПОЗНАЧЕННЯ НА КРЕСЛЕННІ ТА ПРИХВАТКИ ───────────────");
            sb.AppendLine($"• Позначення ГОСТ 2.312 (Δk l/e): {DrawingCalloutGost}");
            sb.AppendLine($"• Позначення ISO 2553 (a n×l(e)): {DrawingCalloutIso}");
            sb.AppendLine($"• Крок прихваток ({(cfg.UseStitchMode ? "УВІМКНЕНО" : "рекомендовано")}): {StitchNotation} мм → {TacksCount} прихваток (провар {(TacksCount * StitchLengthMm / 1000.0):0.###} м з {NominalLengthM:0.##} м, тепло -{HeatReductionPct:0}%)");
            sb.AppendLine($"• Порада (EN 1993-1-8 / середовище): {StitchTip}");
            sb.AppendLine($"• Примітка: ГОСТ 20/50 = провар 20, крок 50 (проміжок 30); ISO 20(30) = провар 20, проміжок 30. Шаховий: 20 Z 50; ○ — замкнутий; ⚑ — монтажний.");
            sb.AppendLine();
            sb.AppendLine("── ВИТРАТИ МАТЕРІАЛІВ ТА ЧАСУ ─────────────────────────");
            sb.AppendLine($"• Маса наплавленого металу: {DepositedMetalMassKg:0.000} кг");
            sb.AppendLine($"• Потрібно зварювального матеріалу (дріт/електроди): {ConsumableMassKg:0.000} кг");
            sb.AppendLine($"• Орієнтовний час горіння дуги: {WeldingTimeMinutes:0.#} хв");
            if (cfg.Method != WeldingMethod.Mma)
            {
                sb.AppendLine($"• Витрата захисного газу ({cfg.GasFlowRateLMin:0} л/хв): {GasVolumeLiters:0} л ({GasCylindersNeeded:0.00} балона)");
            }
            sb.AppendLine("══════════════════════════════════════════════════════");
            return sb.ToString();
        }
    }
}
