using System;
using System.Collections.Generic;

namespace ToolArmory
{
    public class LaborOperationInfo
    {
        public string Name { get; set; } = "";
        public int DefaultMachineGroup { get; set; }
        public double BaseTimeMin { get; set; } // Standard time per typical pass/surface (min)
        public double AuxTimeMin { get; set; }  // Auxiliary handling time (min)
    }

    public class MachineInfo
    {
        public string Name { get; set; } = "";
        public double HourlyRate { get; set; } // Hourly machining rate, currency units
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
    /// Machining labor time and operation cost calculator.
    /// </summary>
    public static class TechLaborCalculator
    {
        public static string[] MachineGroups => new string[] {
            Loc.T("cs.x0364"),
            Loc.T("cs.x0362"),
            Loc.T("cs.x0366"),
            Loc.T("cs.x0361"),
            Loc.T("cs.x0360"),
            Loc.T("cs.x0365"),
            Loc.T("cs.x0363"),
            Loc.T("cs.x0358"),
            Loc.T("cs.x0359")
        };

        public static LaborOperationInfo[] Operations
        {
            get
            {
                var entries = EditableCatalogStore.GetItems(EditableCatalogStore.LaborOperations);
                if (entries.Count == 0) return GetBuiltInOperations();
                return entries.Select(e => new LaborOperationInfo
                {
                    Name = e.Name,
                    BaseTimeMin = Math.Max(0.1, e.Value1),
                    AuxTimeMin = Math.Max(0.0, e.Value2),
                    DefaultMachineGroup = Math.Clamp((int)Math.Round(e.Value3), 0, Math.Max(0, MachineGroups.Length - 1))
                }).ToArray();
            }
        }

        public static LaborOperationInfo[] GetBuiltInOperations() => new LaborOperationInfo[] {
            new() { Name = Loc.T("cs.x1104"), DefaultMachineGroup = 0, BaseTimeMin = 2.4, AuxTimeMin = 1.2 },
            new() { Name = Loc.T("cs.x1099"), DefaultMachineGroup = 0, BaseTimeMin = 3.1, AuxTimeMin = 1.4 },
            new() { Name = Loc.T("cs.x1100"), DefaultMachineGroup = 0, BaseTimeMin = 4.2, AuxTimeMin = 1.6 },
            new() { Name = Loc.T("cs.x1103"), DefaultMachineGroup = 0, BaseTimeMin = 1.5, AuxTimeMin = 0.8 },
            new() { Name = Loc.T("cs.x1101"), DefaultMachineGroup = 0, BaseTimeMin = 2.0, AuxTimeMin = 0.9 },
            new() { Name = Loc.T("cs.x0424"), DefaultMachineGroup = 7, BaseTimeMin = 1.2, AuxTimeMin = 0.6 },
            new() { Name = Loc.T("cs.x1107"), DefaultMachineGroup = 0, BaseTimeMin = 3.6, AuxTimeMin = 1.5 },
            new() { Name = Loc.T("cs.x1130"), DefaultMachineGroup = 2, BaseTimeMin = 3.8, AuxTimeMin = 1.5 },
            new() { Name = Loc.T("cs.x1138"), DefaultMachineGroup = 2, BaseTimeMin = 5.0, AuxTimeMin = 1.8 },
            new() { Name = Loc.T("cs.x1137"), DefaultMachineGroup = 2, BaseTimeMin = 7.2, AuxTimeMin = 2.2 },
            new() { Name = Loc.T("cs.x0918"), DefaultMachineGroup = 0, BaseTimeMin = 3.5, AuxTimeMin = 1.4 },
            new() { Name = Loc.T("cs.x0930"), DefaultMachineGroup = 1, BaseTimeMin = 1.6, AuxTimeMin = 0.8 },
            new() { Name = Loc.T("cs.x0917"), DefaultMachineGroup = 1, BaseTimeMin = 2.1, AuxTimeMin = 0.9 },
            new() { Name = Loc.T("cs.x0541"), DefaultMachineGroup = 1, BaseTimeMin = 1.8, AuxTimeMin = 0.8 },
            new() { Name = Loc.T("cs.x0908"), DefaultMachineGroup = 1, BaseTimeMin = 1.9, AuxTimeMin = 0.9 },
            new() { Name = Loc.T("cs.x0907"), DefaultMachineGroup = 1, BaseTimeMin = 2.4, AuxTimeMin = 1.0 },
            new() { Name = Loc.T("cs.x0410"), DefaultMachineGroup = 2, BaseTimeMin = 5.4, AuxTimeMin = 1.9 },
            new() { Name = Loc.T("cs.x0409"), DefaultMachineGroup = 2, BaseTimeMin = 7.8, AuxTimeMin = 2.4 },
            new() { Name = Loc.T("cs.x1105"), DefaultMachineGroup = 1, BaseTimeMin = 2.8, AuxTimeMin = 1.3 },
            new() { Name = Loc.T("cs.x1106"), DefaultMachineGroup = 1, BaseTimeMin = 3.2, AuxTimeMin = 1.3 },
            new() { Name = Loc.T("cs.x0910"), DefaultMachineGroup = 1, BaseTimeMin = 2.2, AuxTimeMin = 1.0 },
            new() { Name = Loc.T("cs.x0909"), DefaultMachineGroup = 1, BaseTimeMin = 2.8, AuxTimeMin = 1.1 },
            new() { Name = Loc.T("cs.x0869"), DefaultMachineGroup = 6, BaseTimeMin = 1.4, AuxTimeMin = 1.2 },
            new() { Name = Loc.T("cs.x0961"), DefaultMachineGroup = 6, BaseTimeMin = 4.5, AuxTimeMin = 2.0 },
            new() { Name = Loc.T("cs.x0960"), DefaultMachineGroup = 6, BaseTimeMin = 5.8, AuxTimeMin = 2.2 },
            new() { Name = Loc.T("cs.x1080"), DefaultMachineGroup = 5, BaseTimeMin = 3.0, AuxTimeMin = 1.4 },
            new() { Name = Loc.T("cs.x1079"), DefaultMachineGroup = 5, BaseTimeMin = 3.9, AuxTimeMin = 1.6 },
            new() { Name = Loc.T("cs.x1081"), DefaultMachineGroup = 5, BaseTimeMin = 3.4, AuxTimeMin = 1.5 },
            new() { Name = Loc.T("cs.x1131"), DefaultMachineGroup = 2, BaseTimeMin = 4.6, AuxTimeMin = 1.8 },
            new() { Name = Loc.T("cs.x1078"), DefaultMachineGroup = 4, BaseTimeMin = 12.0, AuxTimeMin = 3.0 },
            new() { Name = Loc.T("cs.x0744"), DefaultMachineGroup = 4, BaseTimeMin = 15.0, AuxTimeMin = 3.5 },
            new() { Name = Loc.T("cs.x1082"), DefaultMachineGroup = 4, BaseTimeMin = 9.5, AuxTimeMin = 2.5 },
            new() { Name = Loc.T("cs.x1142"), DefaultMachineGroup = 2, BaseTimeMin = 11.0, AuxTimeMin = 2.8 },
            new() { Name = Loc.T("cs.x0695"), DefaultMachineGroup = 0, BaseTimeMin = 3.2, AuxTimeMin = 1.2 },
            new() { Name = Loc.T("cs.x0694"), DefaultMachineGroup = 1, BaseTimeMin = 1.3, AuxTimeMin = 0.7 }
        };

        public static List<MachineInfo> GetMachinesByGroup(int groupIdx)
        {
            return groupIdx switch
            {
                0 => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0320"), HourlyRate = 12.5 },
                    new() { Name = Loc.T("cs.x0322"), HourlyRate = 13.0 },
                    new() { Name = Loc.T("cs.x0321"), HourlyRate = 18.0 },
                    new() { Name = Loc.T("cs.x0996"), HourlyRate = 16.5 },
                    new() { Name = Loc.T("cs.x0994"), HourlyRate = 10.0 },
                    new() { Name = Loc.T("cs.x0995"), HourlyRate = 11.5 },
                    new() { Name = Loc.T("cs.x0997"), HourlyRate = 14.5 },
                    new() { Name = Loc.T("cs.x0654"), HourlyRate = 17.0 }
                },
                1 => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0373"), HourlyRate = 8.5 },
                    new() { Name = Loc.T("cs.x0371"), HourlyRate = 11.0 },
                    new() { Name = Loc.T("cs.x0890"), HourlyRate = 10.5 },
                    new() { Name = Loc.T("cs.x0444"), HourlyRate = 16.0 },
                    new() { Name = Loc.T("cs.x0593"), HourlyRate = 19.5 }
                },
                2 => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0613"), HourlyRate = 14.0 },
                    new() { Name = Loc.T("cs.x0337"), HourlyRate = 15.5 },
                    new() { Name = Loc.T("cs.x0408"), HourlyRate = 14.5 },
                    new() { Name = Loc.T("cs.x0784"), HourlyRate = 13.5 },
                    new() { Name = Loc.T("cs.x0783"), HourlyRate = 14.0 },
                    new() { Name = Loc.T("cs.x0594"), HourlyRate = 21.0 }
                },
                3 => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0475"), HourlyRate = 12.0 },
                    new() { Name = Loc.T("cs.x0369"), HourlyRate = 14.5 },
                    new() { Name = Loc.T("cs.x1088"), HourlyRate = 15.0 },
                    new() { Name = Loc.T("cs.x0690"), HourlyRate = 13.5 },
                    new() { Name = Loc.T("cs.x0803"), HourlyRate = 11.5 }
                },
                4 => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0551"), HourlyRate = 16.0 },
                    new() { Name = Loc.T("cs.x0550"), HourlyRate = 15.0 },
                    new() { Name = Loc.T("cs.x0552"), HourlyRate = 17.5 },
                    new() { Name = Loc.T("cs.x0553"), HourlyRate = 20.0 },
                    new() { Name = Loc.T("cs.x0921"), HourlyRate = 18.5 }
                },
                5 => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0375"), HourlyRate = 11.0 },
                    new() { Name = Loc.T("cs.x1122"), HourlyRate = 12.5 },
                    new() { Name = Loc.T("cs.x0445"), HourlyRate = 11.5 },
                    new() { Name = Loc.T("cs.x0794"), HourlyRate = 16.5 },
                    new() { Name = Loc.T("cs.x1149"), HourlyRate = 12.0 }
                },
                6 => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0793"), HourlyRate = 13.0 },
                    new() { Name = Loc.T("cs.x0840"), HourlyRate = 10.0 },
                    new() { Name = Loc.T("cs.x0471"), HourlyRate = 10.5 },
                    new() { Name = Loc.T("cs.x0443"), HourlyRate = 14.0 },
                    new() { Name = Loc.T("cs.x0370"), HourlyRate = 14.5 }
                },
                7 => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0425"), HourlyRate = 7.5 },
                    new() { Name = Loc.T("cs.x0962"), HourlyRate = 8.5 },
                    new() { Name = Loc.T("cs.x0426"), HourlyRate = 8.0 },
                    new() { Name = Loc.T("cs.x1076"), HourlyRate = 9.5 }
                },
                _ => new List<MachineInfo>
                {
                    new() { Name = Loc.T("cs.x0993"), HourlyRate = 22.0 },
                    new() { Name = Loc.T("cs.x0691"), HourlyRate = 24.0 },
                    new() { Name = Loc.T("cs.x0372"), HourlyRate = 18.0 },
                    new() { Name = Loc.T("cs.x0374"), HourlyRate = 23.0 },
                    new() { Name = Loc.T("cs.x0927"), HourlyRate = 28.0 },
                    new() { Name = Loc.T("cs.x0498"), HourlyRate = 25.0 }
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
            // T_piece = (T_main + T_aux) * (1 + k_serv + k_rest), with ~12% service & rest allowance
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
                    Loc.T("cs.x1296", op.Name) +
                    Loc.T("cs.x1301", $"{tMain:0.##}", $"{tAux:0.##}") +
                    Loc.T("cs.x1383", $"{tPiece:0.##}") +
                    Loc.T("cs.x1372", batchSize, $"{totalHours:0.##}") +
                    Loc.T("cs.x1186", $"{costPiece:0.##}", $"{costBatch:0.##}") +
                    Loc.T("cs.x1260", $"{kzo:0.###}")
            };
        }
    }
}
