using System;
using System.Collections.Generic;
using System.Linq;

namespace ToolArmory
{
    #region 1. Part Code / Designation Builder

    public enum PartCodeStandard
    {
        Eskd = 0,        // ABVG.721411.015 (ESKD classifier code)
        FactoryTech = 1, // PRJ-FR-015 (shop process designation code)
        MaterialTag = 2  // PRJ-LT-3mm-015-St3 (manufacturing code with thickness/material)
    }

    public class PartProcessPreset
    {
        public string Name { get; set; } = "";
        public string EskdClassCode { get; set; } = "721411";
        public string TechCode { get; set; } = "FR";
        public string DefaultTitle { get; set; } = Loc.T("ward.col.part");
        public override string ToString() => Name;
    }

    public static class PartCodeBuilder
    {
        public static List<PartProcessPreset> Presets => new()
        {
            new() { Name = Loc.T("cs.x1077"), EskdClassCode = "721411", TechCode = "FR", DefaultTitle = Loc.T("cs.x0595") },
            new() { Name = Loc.T("cs.x0992"), EskdClassCode = "711111", TechCode = "TK", DefaultTitle = Loc.T("cs.x0415") },
            new() { Name = Loc.T("cs.x0636"), EskdClassCode = "741121", TechCode = "LT", DefaultTitle = Loc.T("cs.x0611") },
            new() { Name = Loc.T("cs.x0537"), EskdClassCode = "301111", TechCode = "ZV", DefaultTitle = Loc.T("cs.x0894") },
            new() { Name = Loc.T("cs.x0936"), EskdClassCode = "300000", TechCode = "SB", DefaultTitle = Loc.T("cs.x0416") },
            new() { Name = Loc.T("cs.x0554"), EskdClassCode = "731111", TechCode = "ZB", DefaultTitle = Loc.T("cs.x1116") },
            new() { Name = Loc.T("cs.x0643"), EskdClassCode = "715111", TechCode = "PL", DefaultTitle = Loc.T("cs.x0509") },
            new() { Name = Loc.T("cs.x0873"), EskdClassCode = "753511", TechCode = "SP", DefaultTitle = Loc.T("cs.x0872") }
        };

        public static string BuildCode(
            PartCodeStandard std,
            string orgOrProject,
            string eskdClass6,
            string techCode,
            int seqNumber,
            string variantSuffix,
            string materialOrThickness,
            string partName)
        {
            string org = string.IsNullOrWhiteSpace(orgOrProject) ? "КБМЗ" : orgOrProject.Trim().ToUpperInvariant();
            string cls = new string((eskdClass6 ?? "721411").Where(char.IsDigit).ToArray()).PadRight(6, '0');
            if (cls.Length > 6) cls = cls[..6];
            string tc = string.IsNullOrWhiteSpace(techCode) ? "FR" : techCode.Trim().ToUpperInvariant();
            string num = Math.Clamp(seqNumber, 1, 9999).ToString("D3");
            string varPart = string.IsNullOrWhiteSpace(variantSuffix) ? "" : (variantSuffix.StartsWith("-") ? variantSuffix.Trim() : "-" + variantSuffix.Trim());
            string mat = string.IsNullOrWhiteSpace(materialOrThickness) ? "" : "-" + materialOrThickness.Trim();
            string title = string.IsNullOrWhiteSpace(partName) ? "" : "  " + partName.Trim();

            return std switch
            {
                PartCodeStandard.Eskd => $"{org}.{cls}.{num}{varPart}{title}",
                PartCodeStandard.FactoryTech => $"{org}-{tc}-{num}{varPart}{title}",
                _ => $"{org}-{tc}-{num}{mat}{varPart}{title}"
            };
        }
    }

    #endregion

    #region 2. Bearing Lookup (Loc.T("cs.x1162"))

    public class BearingSpec
    {
        public string IsoCode { get; set; } = "";
        public string GostCode { get; set; } = "";
        public string Series { get; set; } = "";
        public double BoreD { get; set; }
        public double OuterD { get; set; }
        public double WidthB { get; set; }
        public double DynamicLoadKn { get; set; }
        public string FitNote { get; set; } = Loc.T("cs.x0350");
    }

    public static class BearingCatalog
    {
        public static List<BearingSpec> Bearings
        {
            get
            {
                var entries = EditableCatalogStore.GetItems(EditableCatalogStore.Bearings);
                if (entries.Count == 0) return GetBuiltInBearings();
                var list = new List<BearingSpec>(entries.Count);
                foreach (var e in entries)
                {
                    var codeParts = (e.Name ?? "").Split('/').Select(p => p.Trim()).ToArray();
                    var metaParts = (e.TextValue ?? "").Split('|').Select(p => p.Trim()).ToArray();
                    double dynLoad = 0;
                    if (metaParts.Length > 1)
                        double.TryParse(metaParts[1].Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dynLoad);
                    list.Add(new BearingSpec
                    {
                        IsoCode = codeParts.Length > 0 ? codeParts[0] : e.Name,
                        GostCode = codeParts.Length > 1 ? codeParts[1] : "",
                        Series = metaParts.Length > 0 && !string.IsNullOrEmpty(metaParts[0]) ? metaParts[0] : Loc.T("cs.x0626"),
                        BoreD = e.Value1,
                        OuterD = e.Value2,
                        WidthB = e.Value3,
                        DynamicLoadKn = dynLoad
                    });
                }
                return list;
            }
        }

        public static List<BearingSpec> GetBuiltInBearings() => new()
        {
            new() { IsoCode = "608",  GostCode = "18",   Series = Loc.T("cs.x0677"), BoreD = 8,  OuterD = 22,  WidthB = 7,  DynamicLoadKn = 3.45 },
            new() { IsoCode = "6000", GostCode = "100",  Series = Loc.T("cs.x0683"),  BoreD = 10, OuterD = 26,  WidthB = 8,  DynamicLoadKn = 4.75 },
            new() { IsoCode = "6200", GostCode = "200",  Series = Loc.T("cs.x0626"),     BoreD = 10, OuterD = 30,  WidthB = 9,  DynamicLoadKn = 5.40 },
            new() { IsoCode = "6001", GostCode = "101",  Series = Loc.T("cs.x0683"),  BoreD = 12, OuterD = 28,  WidthB = 8,  DynamicLoadKn = 5.40 },
            new() { IsoCode = "6201", GostCode = "201",  Series = Loc.T("cs.x0626"),     BoreD = 12, OuterD = 32,  WidthB = 10, DynamicLoadKn = 7.28 },
            new() { IsoCode = "6002", GostCode = "102",  Series = Loc.T("cs.x0683"),  BoreD = 15, OuterD = 32,  WidthB = 9,  DynamicLoadKn = 5.85 },
            new() { IsoCode = "6202", GostCode = "202",  Series = Loc.T("cs.x0626"),     BoreD = 15, OuterD = 35,  WidthB = 11, DynamicLoadKn = 8.06 },
            new() { IsoCode = "6003", GostCode = "103",  Series = Loc.T("cs.x0683"),  BoreD = 17, OuterD = 35,  WidthB = 10, DynamicLoadKn = 6.37 },
            new() { IsoCode = "6203", GostCode = "203",  Series = Loc.T("cs.x0626"),     BoreD = 17, OuterD = 40,  WidthB = 12, DynamicLoadKn = 9.95 },
            new() { IsoCode = "6303", GostCode = "303",  Series = Loc.T("cs.x0933"),   BoreD = 17, OuterD = 47,  WidthB = 14, DynamicLoadKn = 14.3 },
            new() { IsoCode = "6004", GostCode = "104",  Series = Loc.T("cs.x0683"),  BoreD = 20, OuterD = 42,  WidthB = 12, DynamicLoadKn = 9.95 },
            new() { IsoCode = "6204", GostCode = "204",  Series = Loc.T("cs.x0626"),     BoreD = 20, OuterD = 47,  WidthB = 14, DynamicLoadKn = 13.5 },
            new() { IsoCode = "6304", GostCode = "304",  Series = Loc.T("cs.x0933"),   BoreD = 20, OuterD = 52,  WidthB = 15, DynamicLoadKn = 16.8 },
            new() { IsoCode = "6005", GostCode = "105",  Series = Loc.T("cs.x0683"),  BoreD = 25, OuterD = 47,  WidthB = 12, DynamicLoadKn = 11.9 },
            new() { IsoCode = "6205", GostCode = "205",  Series = Loc.T("cs.x0626"),     BoreD = 25, OuterD = 52,  WidthB = 15, DynamicLoadKn = 14.8 },
            new() { IsoCode = "6305", GostCode = "305",  Series = Loc.T("cs.x0933"),   BoreD = 25, OuterD = 62,  WidthB = 17, DynamicLoadKn = 23.4 },
            new() { IsoCode = "6006", GostCode = "106",  Series = Loc.T("cs.x0683"),  BoreD = 30, OuterD = 55,  WidthB = 13, DynamicLoadKn = 13.8 },
            new() { IsoCode = "6206", GostCode = "206",  Series = Loc.T("cs.x0626"),     BoreD = 30, OuterD = 62,  WidthB = 16, DynamicLoadKn = 20.3 },
            new() { IsoCode = "6306", GostCode = "306",  Series = Loc.T("cs.x0933"),   BoreD = 30, OuterD = 72,  WidthB = 19, DynamicLoadKn = 29.6 },
            new() { IsoCode = "6007", GostCode = "107",  Series = Loc.T("cs.x0683"),  BoreD = 35, OuterD = 62,  WidthB = 14, DynamicLoadKn = 16.8 },
            new() { IsoCode = "6207", GostCode = "207",  Series = Loc.T("cs.x0626"),     BoreD = 35, OuterD = 72,  WidthB = 17, DynamicLoadKn = 27.0 },
            new() { IsoCode = "6307", GostCode = "307",  Series = Loc.T("cs.x0933"),   BoreD = 35, OuterD = 80,  WidthB = 21, DynamicLoadKn = 35.1 },
            new() { IsoCode = "6008", GostCode = "108",  Series = Loc.T("cs.x0683"),  BoreD = 40, OuterD = 68,  WidthB = 15, DynamicLoadKn = 17.8 },
            new() { IsoCode = "6208", GostCode = "208",  Series = Loc.T("cs.x0626"),     BoreD = 40, OuterD = 80,  WidthB = 18, DynamicLoadKn = 32.5 },
            new() { IsoCode = "6308", GostCode = "308",  Series = Loc.T("cs.x0933"),   BoreD = 40, OuterD = 90,  WidthB = 23, DynamicLoadKn = 42.3 },
            new() { IsoCode = "6209", GostCode = "209",  Series = Loc.T("cs.x0626"),     BoreD = 45, OuterD = 85,  WidthB = 19, DynamicLoadKn = 35.1 },
            new() { IsoCode = "6210", GostCode = "210",  Series = Loc.T("cs.x0626"),     BoreD = 50, OuterD = 90,  WidthB = 20, DynamicLoadKn = 37.1 },
            new() { IsoCode = "6310", GostCode = "310",  Series = Loc.T("cs.x0933"),   BoreD = 50, OuterD = 110, WidthB = 27, DynamicLoadKn = 65.0 },
            new() { IsoCode = "6212", GostCode = "212",  Series = Loc.T("cs.x0626"),     BoreD = 60, OuterD = 110, WidthB = 22, DynamicLoadKn = 55.3 }
        };

        public static List<BearingSpec> Search(string queryOrCode, double? targetBoreD, double? targetOuterD)
        {
            IEnumerable<BearingSpec> q = Bearings;

            if (!string.IsNullOrWhiteSpace(queryOrCode))
            {
                string s = queryOrCode.Trim();
                q = q.Where(b => b.IsoCode.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                                 b.GostCode.Contains(s, StringComparison.OrdinalIgnoreCase));
            }
            if (targetBoreD.HasValue && targetBoreD.Value > 0)
                q = q.Where(b => Math.Abs(b.BoreD - targetBoreD.Value) <= 1.0);
            if (targetOuterD.HasValue && targetOuterD.Value > 0)
                q = q.Where(b => Math.Abs(b.OuterD - targetOuterD.Value) <= 2.0);

            return q.OrderBy(b => b.BoreD).ThenBy(b => b.OuterD).ToList();
        }
    }

    #endregion

    #region 3. Anchor & Hole Calculator (Loc.T("cs.x1161"))

    public enum AnchorType
    {
        WedgeConcrete = 0, // Wedge anchor (M6..M20)
        SleeveBolt = 1,    // Sleeve anchor bolt (M6..M16)
        DropIn = 2,        // Drop-in anchor (M6..M16)
        FrameDowel = 3,    // Frame / facade plug anchor (dia 8..14 mm)
        ChemicalStud = 4   // Chemical anchor stud (M8..M24)
    }

    public class AnchorSpecRow
    {
        public string SizeName { get; set; } = "";
        public double ConcreteDrillMm { get; set; }
        public double MinHoleDepthMm { get; set; }
        public double EmbedDepthMm { get; set; }
        public double PlateHoleMm { get; set; }
        public double RecommendedLengthMm { get; set; }
        public double TorqueNm { get; set; }
        public double PulloutKnB25 { get; set; }
        public string Note { get; set; } = "";
    }

    public static class AnchorCalculator
    {
        public static List<AnchorSpecRow> Calculate(AnchorType type, double plateThicknessMm)
        {
            double t = Math.Max(0, plateThicknessMm);
            var list = new List<AnchorSpecRow>();

            if (type == AnchorType.WedgeConcrete)
            {
                Add(6, 6, 55, 40, 7, 10, 8, 3.0, Loc.T("cs.x0628"));
                Add(8, 8, 65, 50, 9, 12, 20, 5.5, Loc.T("cs.x0967"));
                Add(10, 10, 75, 60, 12, 15, 40, 8.5, Loc.T("cs.x0413"));
                Add(12, 12, 95, 75, 14, 18, 60, 12.5, Loc.T("cs.x0348"));
                Add(16, 16, 115, 90, 18, 22, 120, 18.0, Loc.T("cs.x0723"));
                Add(20, 20, 140, 110, 22, 26, 220, 26.0, Loc.T("cs.x0859"));
            }
            else if (type == AnchorType.SleeveBolt)
            {
                Add(6, 8, 50, 40, 9, 10, 8, 2.5, Loc.T("cs.x1090"));
                Add(8, 10, 60, 45, 11, 12, 18, 4.5, Loc.T("cs.x1089"));
                Add(10, 12, 70, 55, 13, 14, 35, 7.0, Loc.T("cs.x0932"));
                Add(12, 16, 85, 70, 17, 18, 55, 10.5, Loc.T("cs.x0349"));
                Add(16, 20, 105, 85, 22, 22, 100, 15.0, Loc.T("cs.x0450"));
            }
            else if (type == AnchorType.DropIn)
            {
                Add(6, 8, 30, 25, 7, 0, 6, 2.2, Loc.T("cs.x0882"));
                Add(8, 10, 35, 30, 9, 0, 12, 3.8, Loc.T("cs.x0883"));
                Add(10, 12, 45, 40, 12, 0, 22, 5.8, Loc.T("cs.x0879"));
                Add(12, 15, 55, 50, 14, 0, 40, 8.5, Loc.T("cs.x0880"));
                Add(16, 20, 70, 65, 18, 0, 80, 13.0, Loc.T("cs.x0881"));
            }
            else if (type == AnchorType.FrameDowel)
            {
                Add(8, 8, 70, 60, 9, 6, 10, 2.0, Loc.T("cs.x0492"));
                Add(10, 10, 80, 70, 11, 8, 15, 3.2, Loc.T("cs.x0489"));
                Add(12, 12, 95, 80, 13, 8, 25, 4.5, Loc.T("cs.x0490"));
                Add(14, 14, 110, 90, 15, 10, 35, 6.0, Loc.T("cs.x0491"));
            }
            else // ChemicalStud
            {
                Add(8, 10, 85, 80, 9, 12, 10, 9.0, Loc.T("cs.x1148"));
                Add(10, 12, 95, 90, 12, 14, 20, 14.0, Loc.T("cs.x1143"));
                Add(12, 14, 115, 110, 14, 16, 40, 20.0, Loc.T("cs.x1144"));
                Add(16, 18, 130, 125, 18, 20, 80, 31.0, Loc.T("cs.x1145"));
                Add(20, 24, 175, 170, 22, 25, 150, 48.0, Loc.T("cs.x1146"));
                Add(24, 28, 215, 210, 26, 30, 220, 65.0, Loc.T("cs.x1147"));
            }

            return list;

            void Add(double m, double drill, double hDrill, double hEmbed, double plateHole, double nutExtra, double torque, double kn, string note)
            {
                double minLen = type == AnchorType.DropIn ? Math.Ceiling(m * 1.5 + t) : Math.Ceiling(hEmbed + t + nutExtra);
                double stdLen = RoundToStdAnchorLength(minLen);
                list.Add(new AnchorSpecRow
                {
                    SizeName = type == AnchorType.FrameDowel ? $"Ø{m:0}" : $"M{m:0}",
                    ConcreteDrillMm = drill,
                    MinHoleDepthMm = hDrill,
                    EmbedDepthMm = hEmbed,
                    PlateHoleMm = plateHole,
                    RecommendedLengthMm = type == AnchorType.DropIn ? minLen : stdLen,
                    TorqueNm = torque,
                    PulloutKnB25 = kn,
                    Note = note
                });
            }
        }

        private static double RoundToStdAnchorLength(double len)
        {
            double[] std = { 45, 50, 60, 70, 75, 80, 90, 100, 110, 120, 130, 140, 150, 160, 180, 200, 220, 250, 300 };
            foreach (double s in std)
            {
                if (s >= len) return s;
            }
            return Math.Ceiling(len / 10.0) * 10.0;
        }
    }

    #endregion
}
