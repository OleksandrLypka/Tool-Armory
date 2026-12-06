using System;
using System.Collections.Generic;

namespace ToolArmory
{
    public class LaborOperationInfo
    {
        public string Name { get; set; } = "";
        public int DefaultMachineGroup { get; set; }
        public double BaseTimeMin { get; set; } // Норма часу на типовий прохід/поверхню (хв)
        public double AuxTimeMin { get; set; }  // Допоміжний час (хв)
    }

    public class MachineInfo
    {
        public string Name { get; set; } = "";
        public double HourlyRate { get; set; } // Вартість 1 години обробки, у.о.
    }

    public class LaborCalcResult
    {
        public double BasicTimeMin { get; set; }
        public double AuxTimeMin { get; set; }
        public double PieceTimeMin { get; set; }
        public double TotalBatchHours { get; set; }
        public double CostPerPiece { get; set; }
        public double TotalBatchCost { get; set; }
        public double Kzo { get; set; }
        public string Summary { get; set; } = "";
    }

    /// <summary>
    /// Розрахунок трудомісткості та вартості механічної обробки (відповідно до програми "Трудомісткість.exe").
    /// </summary>
    public static class TechLaborCalculator
    {
        public static readonly string[] MachineGroups =
        {
            "Верстати токарні",
            "Верстати свердлильні та розточувальні",
            "Верстати шліфувальні та полірувальні",
            "Верстати оздоблювальні",
            "Верстати зубо- та різьбообробні",
            "Верстати фрезерні",
            "Верстати стругальні, довбальні і протяжні",
            "Верстати відрізні та ін.",
            "Верстати з ЧПК"
        };

        public static readonly LaborOperationInfo[] Operations =
        {
            new() { Name = "Чорнове обточування за один прохід", DefaultMachineGroup = 0, BaseTimeMin = 2.4, AuxTimeMin = 1.2 },
            new() { Name = "Чистове обточування за 11-м квалітетом", DefaultMachineGroup = 0, BaseTimeMin = 3.1, AuxTimeMin = 1.4 },
            new() { Name = "Чистове обточування за 9-м квалітетом", DefaultMachineGroup = 0, BaseTimeMin = 4.2, AuxTimeMin = 1.6 },
            new() { Name = "Чорнова підрізка торця Ra 6,3", DefaultMachineGroup = 0, BaseTimeMin = 1.5, AuxTimeMin = 0.8 },
            new() { Name = "Чистове підрізування торця Ra 1,6", DefaultMachineGroup = 0, BaseTimeMin = 2.0, AuxTimeMin = 0.9 },
            new() { Name = "Відрізання", DefaultMachineGroup = 7, BaseTimeMin = 1.2, AuxTimeMin = 0.6 },
            new() { Name = "Чорнове та чистове обточування фасонним різцем", DefaultMachineGroup = 0, BaseTimeMin = 3.6, AuxTimeMin = 1.5 },
            new() { Name = "Шліфування грубе за 11-м квалітетом", DefaultMachineGroup = 2, BaseTimeMin = 3.8, AuxTimeMin = 1.5 },
            new() { Name = "Шліфування чистове за 9-м квалітетом", DefaultMachineGroup = 2, BaseTimeMin = 5.0, AuxTimeMin = 1.8 },
            new() { Name = "Шліфування чистове за 6-м квалітетом", DefaultMachineGroup = 2, BaseTimeMin = 7.2, AuxTimeMin = 2.2 },
            new() { Name = "Розточування отворів на токарному верстаті", DefaultMachineGroup = 0, BaseTimeMin = 3.5, AuxTimeMin = 1.4 },
            new() { Name = "Свердління отворів", DefaultMachineGroup = 1, BaseTimeMin = 1.6, AuxTimeMin = 0.8 },
            new() { Name = "Розсвердлювання d=20...60", DefaultMachineGroup = 1, BaseTimeMin = 2.1, AuxTimeMin = 0.9 },
            new() { Name = "Зенкерування", DefaultMachineGroup = 1, BaseTimeMin = 1.8, AuxTimeMin = 0.8 },
            new() { Name = "Розвертка чорнова", DefaultMachineGroup = 1, BaseTimeMin = 1.9, AuxTimeMin = 0.9 },
            new() { Name = "Розвертка чистова", DefaultMachineGroup = 1, BaseTimeMin = 2.4, AuxTimeMin = 1.0 },
            new() { Name = "Внутрішнє шліфування отворів 9-го квалітету", DefaultMachineGroup = 2, BaseTimeMin = 5.4, AuxTimeMin = 1.9 },
            new() { Name = "Внутрішнє шліфування отворів 7-го квалітету", DefaultMachineGroup = 2, BaseTimeMin = 7.8, AuxTimeMin = 2.4 },
            new() { Name = "Чорнове розточування отворів за один прохід Ra=12,5", DefaultMachineGroup = 1, BaseTimeMin = 2.8, AuxTimeMin = 1.3 },
            new() { Name = "Чорнове розточування під розгортку", DefaultMachineGroup = 1, BaseTimeMin = 3.2, AuxTimeMin = 1.3 },
            new() { Name = "Розгортка плаваючою розгорткою за 9-м квалітетом", DefaultMachineGroup = 1, BaseTimeMin = 2.2, AuxTimeMin = 1.0 },
            new() { Name = "Розгортання плаваючою розгорткою за 7-м квалітетом", DefaultMachineGroup = 1, BaseTimeMin = 2.8, AuxTimeMin = 1.1 },
            new() { Name = "Протяжка отворів та шпонкових канавок", DefaultMachineGroup = 6, BaseTimeMin = 1.4, AuxTimeMin = 1.2 },
            new() { Name = "Стругання чорнове на поздовжньо-стругальних верстатах", DefaultMachineGroup = 6, BaseTimeMin = 4.5, AuxTimeMin = 2.0 },
            new() { Name = "Стругання чистове під шліфування або шабрування", DefaultMachineGroup = 6, BaseTimeMin = 5.8, AuxTimeMin = 2.2 },
            new() { Name = "Фрезерування чорнове торцевою фрезою за прохід", DefaultMachineGroup = 5, BaseTimeMin = 3.0, AuxTimeMin = 1.4 },
            new() { Name = "Фрезерування торцевою фрезою чистове", DefaultMachineGroup = 5, BaseTimeMin = 3.9, AuxTimeMin = 1.6 },
            new() { Name = "Фрезерування чорнове циліндричною фрезою", DefaultMachineGroup = 5, BaseTimeMin = 3.4, AuxTimeMin = 1.5 },
            new() { Name = "Шліфування площин торцем кола", DefaultMachineGroup = 2, BaseTimeMin = 4.6, AuxTimeMin = 1.8 },
            new() { Name = "Фрезерування зубців черв'ячною фрезою (D=80...300)", DefaultMachineGroup = 4, BaseTimeMin = 12.0, AuxTimeMin = 3.0 },
            new() { Name = "Обробка зубців черв'ячних коліс (D=100...400)", DefaultMachineGroup = 4, BaseTimeMin = 15.0, AuxTimeMin = 3.5 },
            new() { Name = "Фрезерування шліцьових валів методом обкатки", DefaultMachineGroup = 4, BaseTimeMin = 9.5, AuxTimeMin = 2.5 },
            new() { Name = "Шліцешліфування", DefaultMachineGroup = 2, BaseTimeMin = 11.0, AuxTimeMin = 2.8 },
            new() { Name = "Нарізання різьблення на валу (d=32...120)", DefaultMachineGroup = 0, BaseTimeMin = 3.2, AuxTimeMin = 1.2 },
            new() { Name = "Нарізання мітчиком різьби в отворах (d=10...24)", DefaultMachineGroup = 1, BaseTimeMin = 1.3, AuxTimeMin = 0.7 }
        };

        public static List<MachineInfo> GetMachinesByGroup(int groupIdx)
        {
            return groupIdx switch
            {
                0 => new List<MachineInfo>
                {
                    new() { Name = "Автомати та напівавтомати токарно-револьверні одношпиндельні (1Д118)", HourlyRate = 12.5 },
                    new() { Name = "Автомати фасонно-відрізні та токарні поздовжнього точення (1М10А)", HourlyRate = 13.0 },
                    new() { Name = "Автомати токарні багатошпиндельні горизонтальні пруткові (1Б265-8К)", HourlyRate = 18.0 },
                    new() { Name = "Токарно-карусельні одностойкові верстати (1510)", HourlyRate = 16.5 },
                    new() { Name = "Токарно-гвинторізні та токарні верстати нормальної точності (1К62)", HourlyRate = 10.0 },
                    new() { Name = "Токарно-гвинторізні та токарні верстати підвищеної точності (1К62Б)", HourlyRate = 11.5 },
                    new() { Name = "Токарні багаторізцеві напівавтомати (1А730)", HourlyRate = 14.5 },
                    new() { Name = "Лоботокарні верстати (1М692)", HourlyRate = 17.0 }
                },
                1 => new List<MachineInfo>
                {
                    new() { Name = "Вертикально-свердлильні одношпиндельні (2Н150)", HourlyRate = 8.5 },
                    new() { Name = "Вертикально-свердлильні багатошпиндельні (2М150)", HourlyRate = 11.0 },
                    new() { Name = "Радіально-свердлильні (2К52)", HourlyRate = 10.5 },
                    new() { Name = "Горизонтально-розточувальні з поворотним столом (2630)", HourlyRate = 16.0 },
                    new() { Name = "Координатно-розточувальні одностійкові особливо високої точності (2431)", HourlyRate = 19.5 }
                },
                2 => new List<MachineInfo>
                {
                    new() { Name = "Круглошліфувальні універсальні підвищеної точності (3А110В)", HourlyRate = 14.0 },
                    new() { Name = "Безцентрово-шліфувальний високої точності (3М184І)", HourlyRate = 15.5 },
                    new() { Name = "Внутрішньошліфувальні універсальні підвищеної точності (3К225А)", HourlyRate = 14.5 },
                    new() { Name = "Плоскошліфувальні з прямокутним столом (3Д722)", HourlyRate = 13.5 },
                    new() { Name = "Плоскошліфувальні з круглим столом (3Д741В)", HourlyRate = 14.0 },
                    new() { Name = "Координатно-шліфувальний особливо високої точності (3Б282)", HourlyRate = 21.0 }
                },
                3 => new List<MachineInfo>
                {
                    new() { Name = "Доводочні однодискові (3806П)", HourlyRate = 12.0 },
                    new() { Name = "Вертикально-доводочний дводисковий напівавтомат (3Д817)", HourlyRate = 14.5 },
                    new() { Name = "Хонінгувальні вертикальні (3Г833)", HourlyRate = 15.0 },
                    new() { Name = "Напівавтомати притирочні вертикальні (3Е820Д)", HourlyRate = 13.5 },
                    new() { Name = "Полірувальні двосторонні підвищеної точності (3Б854)", HourlyRate = 11.5 }
                },
                4 => new List<MachineInfo>
                {
                    new() { Name = "Зубофрезерні автомати для циліндричних коліс (5302)", HourlyRate = 16.0 },
                    new() { Name = "Зубодовбальні верстати (5111)", HourlyRate = 15.0 },
                    new() { Name = "Зубофрезерні верстати для конічних коліс (528)", HourlyRate = 17.5 },
                    new() { Name = "Зубошліфувальні для циліндричних коліс (5В833)", HourlyRate = 20.0 },
                    new() { Name = "Різьбошліфувальні універсальні високої точності (5К822Г)", HourlyRate = 18.5 }
                },
                5 => new List<MachineInfo>
                {
                    new() { Name = "Вертикально-фрезерні консольні (6Р11)", HourlyRate = 11.0 },
                    new() { Name = "Широкоуніверсальні з поворотною головкою (6Р82)", HourlyRate = 12.5 },
                    new() { Name = "Горизонтально-фрезерні консольні (6Р82Г)", HourlyRate = 11.5 },
                    new() { Name = "Поздовжньо-фрезерні двостоїчні (6Г610)", HourlyRate = 16.5 },
                    new() { Name = "Шпонково-фрезерні верстати (692Р)", HourlyRate = 12.0 }
                },
                6 => new List<MachineInfo>
                {
                    new() { Name = "Поздовжньо-стругальні двостойкові (7112)", HourlyRate = 13.0 },
                    new() { Name = "Поперечно-стругальні (7307)", HourlyRate = 10.0 },
                    new() { Name = "Довбальні (7430)", HourlyRate = 10.5 },
                    new() { Name = "Горизонтально-протяжні для внутрішнього протягування (7Б55)", HourlyRate = 14.0 },
                    new() { Name = "Вертикально-протяжні (7Б65)", HourlyRate = 14.5 }
                },
                7 => new List<MachineInfo>
                {
                    new() { Name = "Відрізні абразивні (8230)", HourlyRate = 7.5 },
                    new() { Name = "Стрічково-відрізні напівавтомати (8543)", HourlyRate = 8.5 },
                    new() { Name = "Відрізні дискові (8Г681)", HourlyRate = 8.0 },
                    new() { Name = "Фрезерно-відрізні автомати (8В66А)", HourlyRate = 9.5 }
                },
                _ => new List<MachineInfo>
                {
                    new() { Name = "Токарно-гвинторізні з ЧПК (16К20Ф3-С5)", HourlyRate = 22.0 },
                    new() { Name = "Напівавтомати токарні з ЧПК (1751Ф3)", HourlyRate = 24.0 },
                    new() { Name = "Вертикально-свердлильні з ЧПК (2Н118Ф2)", HourlyRate = 18.0 },
                    new() { Name = "Вертикально-фрезерні з ЧПК (6Р1Ф31)", HourlyRate = 23.0 },
                    new() { Name = "Свердлильно-фрезерно-розточувальні з ЧПК (6М140Ф3)", HourlyRate = 28.0 },
                    new() { Name = "Електроерозійний вирізний з ЧПК (4532Ф3)", HourlyRate = 25.0 }
                }
            };
        }

        public static LaborCalcResult Calculate(
            int operationIdx,
            double machineHourlyRate,
            double lengthOrDepthMm,
            double diameterMm,
            int passesCount,
            int batchSize,
            int machineCount,
            double annualFundHours)
        {
            var op = Operations[Math.Clamp(operationIdx, 0, Operations.Length - 1)];

            double geomFactor = Math.Max(0.4, (lengthOrDepthMm / 100.0) * (0.6 + diameterMm / 120.0));
            double tMain = Math.Round(op.BaseTimeMin * geomFactor * Math.Max(1, passesCount), 2);
            double tAux = Math.Round(op.AuxTimeMin * (0.85 + 0.15 * Math.Max(1, passesCount)), 2);
            // Тшт = (Тo + Тд) * (1 + k_обс + k_відп), де ~12% на обслуговування та відпочинок
            double tPiece = Math.Round((tMain + tAux) * 1.12, 2);

            double totalHours = Math.Round((tPiece * Math.Max(1, batchSize)) / 60.0, 2);
            double costPiece = Math.Round((tPiece / 60.0) * machineHourlyRate, 2);
            double costBatch = Math.Round(totalHours * machineHourlyRate, 2);

            double denom = Math.Max(1, machineCount) * Math.Max(1.0, annualFundHours);
            double kzo = Math.Round(totalHours / denom, 3);

            return new LaborCalcResult
            {
                BasicTimeMin = tMain,
                AuxTimeMin = tAux,
                PieceTimeMin = tPiece,
                TotalBatchHours = totalHours,
                CostPerPiece = costPiece,
                TotalBatchCost = costBatch,
                Kzo = kzo,
                Summary =
                    $"• Операція: {op.Name}\n" +
                    $"• Основний час (Tо): {tMain:0.##} хв | Допоміжний (Tд): {tAux:0.##} хв\n" +
                    $"• Штучний час (Tшт): {tPiece:0.##} хв/шт\n" +
                    $"• Трудомісткість партії ({batchSize} шт): {totalHours:0.##} нормо-год\n" +
                    $"• Вартість обробки: {costPiece:0.##} у.о./шт | Разом за партію: {costBatch:0.##} у.о.\n" +
                    $"• Коефіцієнт завантаження обладнання (Кзо): {kzo:0.###}"
            };
        }
    }
}
