using System;
using System.Collections.Generic;

namespace ToolArmory
{
    public class ThreadSpecRow
    {
        public string Group { get; set; } = "";
        public string Designation { get; set; } = "";
        public double MajorDiaMm { get; set; }
        public string PitchText { get; set; } = "";
        public string TapDrillMm { get; set; } = "";
        public string ClearanceMm { get; set; } = "";    // fine / medium / coarse (DIN EN 20273)
        public string RivetNutHoleMm { get; set; } = ""; // Mounting hole for threaded rivet nut (rivnut)
        public string PemHoleMm { get; set; } = "";      // Mounting hole for PEM self-clinching nut (S / CLS)
        public string WrenchS { get; set; } = "";
        public string Standard { get; set; } = "";
    }

    public class PanelCutoutRow
    {
        public string Category { get; set; } = "";
        public string Name { get; set; } = "";
        public string CutoutSize { get; set; } = "";
        public string ExtraInfo { get; set; } = "";
        public string MinPitchMm { get; set; } = "";
    }

    public class QuickFitRow
    {
        public string Fit { get; set; } = "";
        public string Type { get; set; } = "";
        public string HoleDevUm { get; set; } = "";
        public string ShaftDevUm { get; set; } = "";
        public string ClearanceUm { get; set; } = "";
        public string Usage { get; set; } = "";
    }

    public static class ThreadReferenceDatabase
    {
        public static List<ThreadSpecRow> GetAllThreads() => new()
        {
            // Metric Coarse (ISO 261 / GOST 24705)
            new() { Group="Метрична (основний крок)", Designation="M2", MajorDiaMm=2.0, PitchText="0.4", TapDrillMm="1.6", ClearanceMm="2.2 / 2.4 / 2.6", RivetNutHoleMm="—", PemHoleMm="4.22", WrenchS="4", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M2.5", MajorDiaMm=2.5, PitchText="0.45", TapDrillMm="2.05", ClearanceMm="2.7 / 2.9 / 3.1", RivetNutHoleMm="—", PemHoleMm="4.22", WrenchS="5", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M3", MajorDiaMm=3.0, PitchText="0.5", TapDrillMm="2.5", ClearanceMm="3.2 / 3.4 / 3.6", RivetNutHoleMm="5.0", PemHoleMm="4.22 (S-M3)", WrenchS="5.5", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M4", MajorDiaMm=4.0, PitchText="0.7", TapDrillMm="3.3", ClearanceMm="4.3 / 4.5 / 4.8", RivetNutHoleMm="6.0", PemHoleMm="5.41 (S-M4)", WrenchS="7", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M5", MajorDiaMm=5.0, PitchText="0.8", TapDrillMm="4.2", ClearanceMm="5.3 / 5.5 / 5.8", RivetNutHoleMm="7.0", PemHoleMm="6.35 (S-M5)", WrenchS="8", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M6", MajorDiaMm=6.0, PitchText="1.0", TapDrillMm="5.0", ClearanceMm="6.4 / 6.6 / 7.0", RivetNutHoleMm="9.0", PemHoleMm="8.75 (S-M6)", WrenchS="10", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M8", MajorDiaMm=8.0, PitchText="1.25", TapDrillMm="6.8", ClearanceMm="8.4 / 9.0 / 10.0", RivetNutHoleMm="11.0", PemHoleMm="10.5 (S-M8)", WrenchS="13", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M10", MajorDiaMm=10.0, PitchText="1.5", TapDrillMm="8.5", ClearanceMm="10.5 / 11.0 / 12.0", RivetNutHoleMm="13.0", PemHoleMm="14.0 (S-M10)", WrenchS="16 / 17", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M12", MajorDiaMm=12.0, PitchText="1.75", TapDrillMm="10.2", ClearanceMm="13.0 / 13.5 / 14.5", RivetNutHoleMm="16.0", PemHoleMm="17.0 (S-M12)", WrenchS="18 / 19", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M14", MajorDiaMm=14.0, PitchText="2.0", TapDrillMm="12.0", ClearanceMm="15.0 / 15.5 / 16.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="21 / 22", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M16", MajorDiaMm=16.0, PitchText="2.0", TapDrillMm="14.0", ClearanceMm="17.0 / 17.5 / 18.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="24", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M20", MajorDiaMm=20.0, PitchText="2.5", TapDrillMm="17.5", ClearanceMm="21.0 / 22.0 / 24.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="30", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M24", MajorDiaMm=24.0, PitchText="3.0", TapDrillMm="21.0", ClearanceMm="25.0 / 26.0 / 28.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="36", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M30", MajorDiaMm=30.0, PitchText="3.5", TapDrillMm="26.5", ClearanceMm="31.0 / 33.0 / 35.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="46", Standard="ISO 261" },
            new() { Group="Метрична (основний крок)", Designation="M36", MajorDiaMm=36.0, PitchText="4.0", TapDrillMm="32.0", ClearanceMm="37.0 / 39.0 / 42.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="55", Standard="ISO 261" },

            // Metric Fine
            new() { Group="Метрична (дрібний крок)", Designation="M6×0.75", MajorDiaMm=6.0, PitchText="0.75", TapDrillMm="5.25", ClearanceMm="6.4 / 6.6", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="10", Standard="ISO 261" },
            new() { Group="Метрична (дрібний крок)", Designation="M8×1.0", MajorDiaMm=8.0, PitchText="1.0", TapDrillMm="7.0", ClearanceMm="8.4 / 9.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="13", Standard="ISO 261" },
            new() { Group="Метрична (дрібний крок)", Designation="M10×1.0", MajorDiaMm=10.0, PitchText="1.0", TapDrillMm="9.0", ClearanceMm="10.5 / 11.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="16 / 17", Standard="ISO 261" },
            new() { Group="Метрична (дрібний крок)", Designation="M10×1.25", MajorDiaMm=10.0, PitchText="1.25", TapDrillMm="8.8", ClearanceMm="10.5 / 11.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="16 / 17", Standard="ISO 261" },
            new() { Group="Метрична (дрібний крок)", Designation="M12×1.25", MajorDiaMm=12.0, PitchText="1.25", TapDrillMm="10.8", ClearanceMm="13.0 / 13.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="18 / 19", Standard="ISO 261" },
            new() { Group="Метрична (дрібний крок)", Designation="M12×1.5", MajorDiaMm=12.0, PitchText="1.5", TapDrillMm="10.5", ClearanceMm=Loc.T("cs.x0066"), RivetNutHoleMm="—", PemHoleMm="—", WrenchS="18 / 19", Standard="ISO 261" },
            new() { Group="Метрична (дрібний крок)", Designation="M16×1.5", MajorDiaMm=16.0, PitchText="1.5", TapDrillMm="14.5", ClearanceMm=Loc.T("cs.x0072"), RivetNutHoleMm="—", PemHoleMm="—", WrenchS="24", Standard="ISO 261" },
            new() { Group="Метрична (дрібний крок)", Designation="M20×1.5", MajorDiaMm=20.0, PitchText="1.5", TapDrillMm="18.5", ClearanceMm=Loc.T("cs.x0079"), RivetNutHoleMm="—", PemHoleMm="—", WrenchS="30", Standard="ISO 261" },
            new() { Group="Метрична (дрібний крок)", Designation="M25×1.5", MajorDiaMm=25.0, PitchText="1.5", TapDrillMm="23.5", ClearanceMm=Loc.T("cs.x0085"), RivetNutHoleMm="—", PemHoleMm="—", WrenchS="32", Standard="EN 60423" },

            // Pipe BSP / G (ISO 228)
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 1/8\"", MajorDiaMm=9.728, PitchText=Loc.T("cs.x0087"), TapDrillMm="8.8", ClearanceMm="10.2", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="14", Standard="ISO 228-1" },
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 1/4\"", MajorDiaMm=13.157, PitchText=Loc.T("cs.x0074"), TapDrillMm="11.8", ClearanceMm="13.7", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="17", Standard="ISO 228-1" },
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 3/8\"", MajorDiaMm=16.662, PitchText=Loc.T("cs.x0074"), TapDrillMm="15.25", ClearanceMm="17.2", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="22", Standard="ISO 228-1" },
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 1/2\"", MajorDiaMm=20.955, PitchText=Loc.T("cs.x0070"), TapDrillMm="19.0", ClearanceMm="21.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="27", Standard="ISO 228-1" },
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 3/4\"", MajorDiaMm=26.441, PitchText=Loc.T("cs.x0070"), TapDrillMm="24.5", ClearanceMm="27.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="32", Standard="ISO 228-1" },
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 1\"", MajorDiaMm=33.249, PitchText=Loc.T("cs.x0064"), TapDrillMm="30.75", ClearanceMm="34.0", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="41", Standard="ISO 228-1" },
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 1 1/4\"", MajorDiaMm=41.910, PitchText=Loc.T("cs.x0064"), TapDrillMm="39.5", ClearanceMm="42.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="50", Standard="ISO 228-1" },
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 1 1/2\"", MajorDiaMm=47.803, PitchText=Loc.T("cs.x0064"), TapDrillMm="45.25", ClearanceMm="48.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="55", Standard="ISO 228-1" },
            new() { Group="Трубна циліндрична G (BSP)", Designation="G 2\"", MajorDiaMm=59.614, PitchText=Loc.T("cs.x0064"), TapDrillMm="57.0", ClearanceMm="60.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="70", Standard="ISO 228-1" },

            // Cable PG (DIN 40430)
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 7", MajorDiaMm=12.5, PitchText=Loc.T("cs.x0060"), TapDrillMm="11.4", ClearanceMm="12.7", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="15", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 9", MajorDiaMm=15.2, PitchText=Loc.T("cs.x0061"), TapDrillMm="14.0", ClearanceMm="15.4", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="19", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 11", MajorDiaMm=18.6, PitchText=Loc.T("cs.x0061"), TapDrillMm="17.4", ClearanceMm="18.8", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="22", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 13.5", MajorDiaMm=20.4, PitchText=Loc.T("cs.x0061"), TapDrillMm="19.2", ClearanceMm="20.7", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="24", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 16", MajorDiaMm=22.5, PitchText=Loc.T("cs.x0061"), TapDrillMm="21.3", ClearanceMm="22.8", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="27", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 21", MajorDiaMm=28.3, PitchText=Loc.T("cs.x0062"), TapDrillMm="27.0", ClearanceMm="28.6", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="33", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 29", MajorDiaMm=37.0, PitchText=Loc.T("cs.x0062"), TapDrillMm="35.7", ClearanceMm="37.4", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="42", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 36", MajorDiaMm=47.0, PitchText=Loc.T("cs.x0062"), TapDrillMm="45.7", ClearanceMm="47.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="53", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 42", MajorDiaMm=54.0, PitchText=Loc.T("cs.x0062"), TapDrillMm="52.7", ClearanceMm="54.5", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="60", Standard="DIN 40430" },
            new() { Group="Кабельна PG (DIN 40430)", Designation="PG 48", MajorDiaMm=59.3, PitchText=Loc.T("cs.x0062"), TapDrillMm="58.0", ClearanceMm="59.8", RivetNutHoleMm="—", PemHoleMm="—", WrenchS="65", Standard="DIN 40430" },
        };

        public static List<PanelCutoutRow> GetPanelCutouts()
        {
            var entries = EditableCatalogStore.GetItems(EditableCatalogStore.PanelCutouts);
            if (entries.Count == 0) return GetBuiltInPanelCutouts();
            var list = new List<PanelCutoutRow>(entries.Count);
            foreach (var e in entries)
            {
                var parts = (e.TextValue ?? "").Split('|').Select(p => p.Trim()).ToArray();
                list.Add(new PanelCutoutRow
                {
                    Category = parts.Length > 0 && !string.IsNullOrEmpty(parts[0]) ? parts[0] : Loc.T("cs.x0856"),
                    Name = e.Name,
                    CutoutSize = parts.Length > 1 ? parts[1] : "",
                    ExtraInfo = parts.Length > 2 ? parts[2] : "",
                    MinPitchMm = parts.Length > 3 ? parts[3] : ""
                });
            }
            return list;
        }

        public static List<PanelCutoutRow> GetBuiltInPanelCutouts() => new()
        {
            // Cable Glands PG
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0181"), CutoutSize=Loc.T("cs.x0286"), ExtraInfo=Loc.T("cs.x0565"), MinPitchMm=Loc.T("cs.x0082") },
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0182"), CutoutSize=Loc.T("cs.x0287"), ExtraInfo=Loc.T("cs.x0567"), MinPitchMm=Loc.T("cs.x0086") },
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0174"), CutoutSize=Loc.T("cs.x0289"), ExtraInfo=Loc.T("cs.x0568"), MinPitchMm=Loc.T("cs.x0088") },
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0175"), CutoutSize=Loc.T("cs.x0292"), ExtraInfo=Loc.T("cs.x0570"), MinPitchMm=Loc.T("cs.x0093") },
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0176"), CutoutSize=Loc.T("cs.x0296"), ExtraInfo=Loc.T("cs.x0571"), MinPitchMm=Loc.T("cs.x0094") },
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0177"), CutoutSize=Loc.T("cs.x0299"), ExtraInfo=Loc.T("cs.x0573"), MinPitchMm=Loc.T("cs.x0100") },
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0178"), CutoutSize=Loc.T("cs.x0303"), ExtraInfo=Loc.T("cs.x0575"), MinPitchMm=Loc.T("cs.x0105") },
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0179"), CutoutSize=Loc.T("cs.x0306"), ExtraInfo=Loc.T("cs.x0577"), MinPitchMm=Loc.T("cs.x0108") },
            new() { Category=Loc.T("cs.x0561"), Name=Loc.T("cs.x0180"), CutoutSize=Loc.T("cs.x0308"), ExtraInfo=Loc.T("cs.x0579"), MinPitchMm=Loc.T("cs.x0112") },

            // Metric Cable Glands (EN 60423)
            new() { Category=Loc.T("cs.x0560"), Name=Loc.T("cs.x0148"), CutoutSize=Loc.T("cs.x0285"), ExtraInfo=Loc.T("cs.x0564"), MinPitchMm=Loc.T("cs.x0081") },
            new() { Category=Loc.T("cs.x0560"), Name=Loc.T("cs.x0151"), CutoutSize=Loc.T("cs.x0288"), ExtraInfo=Loc.T("cs.x0566"), MinPitchMm=Loc.T("cs.x0084") },
            new() { Category=Loc.T("cs.x0560"), Name=Loc.T("cs.x0155"), CutoutSize=Loc.T("cs.x0291"), ExtraInfo=Loc.T("cs.x0569"), MinPitchMm=Loc.T("cs.x0092") },
            new() { Category=Loc.T("cs.x0560"), Name=Loc.T("cs.x0157"), CutoutSize=Loc.T("cs.x0297"), ExtraInfo=Loc.T("cs.x0572"), MinPitchMm=Loc.T("cs.x0095") },
            new() { Category=Loc.T("cs.x0560"), Name=Loc.T("cs.x0161"), CutoutSize=Loc.T("cs.x0301"), ExtraInfo=Loc.T("cs.x0574"), MinPitchMm=Loc.T("cs.x0101") },
            new() { Category=Loc.T("cs.x0560"), Name=Loc.T("cs.x0164"), CutoutSize=Loc.T("cs.x0304"), ExtraInfo=Loc.T("cs.x0576"), MinPitchMm=Loc.T("cs.x0106") },
            new() { Category=Loc.T("cs.x0560"), Name=Loc.T("cs.x0166"), CutoutSize=Loc.T("cs.x0307"), ExtraInfo=Loc.T("cs.x0578"), MinPitchMm=Loc.T("cs.x0108") },
            new() { Category=Loc.T("cs.x0560"), Name=Loc.T("cs.x0168"), CutoutSize=Loc.T("cs.x0309"), ExtraInfo=Loc.T("cs.x0580"), MinPitchMm=Loc.T("cs.x0112") },

            // Standard Cabinet Cutouts
            new() { Category=Loc.T("cs.x0583"), Name=Loc.T("cs.x0582"), CutoutSize=Loc.T("cs.x0294"), ExtraInfo=Loc.T("cs.x0676"), MinPitchMm=Loc.T("cs.x0099") },
            new() { Category=Loc.T("cs.x0583"), Name=Loc.T("cs.x0516"), CutoutSize=Loc.T("cs.x0295"), ExtraInfo=Loc.T("cs.x0792"), MinPitchMm=Loc.T("cs.x0094") },
            new() { Category=Loc.T("cs.x0583"), Name=Loc.T("cs.x0517"), CutoutSize=Loc.T("cs.x0290"), ExtraInfo=Loc.T("cs.x0463"), MinPitchMm=Loc.T("cs.x0092") },
            new() { Category=Loc.T("cs.x0856"), Name=Loc.T("cs.x1092"), CutoutSize=Loc.T("cs.x0115"), ExtraInfo=Loc.T("cs.x0097"), MinPitchMm=Loc.T("cs.x0067") },
            new() { Category=Loc.T("cs.x0856"), Name=Loc.T("cs.x1155"), CutoutSize=Loc.T("cs.x0110"), ExtraInfo=Loc.T("cs.x0901"), MinPitchMm=Loc.T("cs.x0113") },
            new() { Category=Loc.T("cs.x0856"), Name=Loc.T("cs.x1154"), CutoutSize=Loc.T("cs.x0102"), ExtraInfo=Loc.T("cs.x0900"), MinPitchMm=Loc.T("cs.x0109") },
            new() { Category=Loc.T("cs.x0856"), Name=Loc.T("cs.x0356"), CutoutSize=Loc.T("cs.x0310"), ExtraInfo=Loc.T("cs.x0905"), MinPitchMm=Loc.T("cs.x0116") },
            new() { Category=Loc.T("cs.x0856"), Name=Loc.T("cs.x0357"), CutoutSize=Loc.T("cs.x0311"), ExtraInfo=Loc.T("cs.x0903"), MinPitchMm=Loc.T("cs.x0065") },
            new() { Category=Loc.T("cs.x0856"), Name=Loc.T("cs.x0355"), CutoutSize=Loc.T("cs.x0284"), ExtraInfo=Loc.T("cs.x0904"), MinPitchMm=Loc.T("cs.x0071") },
            new() { Category=Loc.T("cs.x0131"), Name=Loc.T("cs.x0130"), CutoutSize=Loc.T("cs.x1118"), ExtraInfo=Loc.T("cs.x0614"), MinPitchMm=Loc.T("cs.x0068") },
        };

        /// <summary>Computes approximate ISO 286 fundamental deviations (µm) for common mechanical fits at nominal diameter D.</summary>
        public static List<QuickFitRow> GetQuickFits(double d)
        {
            // ISO 286 standard tolerance unit i (microns) for D <= 500 mm
            double dClamp = Math.Clamp(d, 3.0, 500.0);
            double iUm = 0.45 * Math.Pow(dClamp, 1.0 / 3.0) + 0.001 * dClamp;
            int it6 = (int)Math.Round(10 * iUm);
            int it7 = (int)Math.Round(16 * iUm);
            int it8 = (int)Math.Round(25 * iUm);
            int it9 = (int)Math.Round(40 * iUm);
            int it11 = (int)Math.Round(100 * iUm);

            int esG = -(int)Math.Round(2.5 * Math.Pow(dClamp, 0.34));
            int esF = -(int)Math.Round(5.5 * Math.Pow(dClamp, 0.41));
            int esD = -(int)Math.Round(16.0 * Math.Pow(dClamp, 0.44));
            int eiK = Math.Max(1, (int)Math.Round(0.6 * Math.Pow(dClamp, 1.0 / 3.0)));
            int eiM = (int)Math.Round(2.8 * Math.Pow(dClamp, 0.41));
            int eiN = (int)Math.Round(5.0 * Math.Pow(dClamp, 0.34));
            int eiP = (int)Math.Round(9.0 * Math.Pow(dClamp, 0.41));

            QuickFitRow Make(string fit, string type, int hMin, int hMax, int sMin, int sMax, string usage)
            {
                int minCl = hMin - sMax;
                int maxCl = hMax - sMin;
                string clText = minCl >= 0
                    ? Loc.T("cs.x0510", minCl, maxCl)
                    : (maxCl <= 0 ? Loc.T("cs.x0696", -maxCl, -minCl) : Loc.T("cs.x0697", -minCl, maxCl));
                return new QuickFitRow
                {
                    Fit = fit,
                    Type = type,
                    HoleDevUm = $"+{hMax} / {(hMin >= 0 ? "+" : "")}{hMin}",
                    ShaftDevUm = $"{(sMax >= 0 ? "+" : "")}{sMax} / {(sMin >= 0 ? "+" : "")}{sMin}",
                    ClearanceUm = clText,
                    Usage = usage
                };
            }

            return new List<QuickFitRow>
            {
                Make("H11/d11", Loc.T("cs.x0435"), 0, it11, esD - it11, esD, Loc.T("cs.x0538")),
                Make("H9/d9", Loc.T("cs.x0500"), 0, it9, esD - it9, esD, Loc.T("cs.x0351")),
                Make("H8/f7", Loc.T("cs.x1084"), 0, it8, esF - it7, esF, Loc.T("cs.x0889")),
                Make("H7/g6", Loc.T("cs.x1022"), 0, it7, esG - it6, esG, Loc.T("cs.x0854")),
                Make("H7/h6", Loc.T("cs.x0584"), 0, it7, -it6, 0, Loc.T("cs.x0542")),
                Make("H7/js6", Loc.T("cs.x0782"), 0, it7, -it6 / 2, it6 / 2, Loc.T("cs.x0596")),
                Make("H7/k6", Loc.T("cs.x0780"), 0, it7, eiK, eiK + it6, Loc.T("cs.x0411")),
                Make("H7/m6", Loc.T("cs.x0781"), 0, it7, eiM, eiM + it6, Loc.T("cs.x0347")),
                Make("H7/n6", Loc.T("cs.x0627"), 0, it7, eiN, eiN + it6, Loc.T("cs.x1152")),
                Make("H7/p6", Loc.T("cs.x0853"), 0, it7, eiP, eiP + it6, Loc.T("cs.x0523"))
            };
        }
    }
}
