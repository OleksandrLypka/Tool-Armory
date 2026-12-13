using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ToolArmory
{
    /// <summary>
    /// Generic editable catalog entry for engineering dropdowns (materials, profiles, samples).
    /// </summary>
    public sealed class CatalogEntry
    {
        public string Name { get; set; } = "";
        public double Value1 { get; set; }
        public double Value2 { get; set; }
        public double Value3 { get; set; }
        public string TextValue { get; set; } = "";

        public CatalogEntry Clone() => new()
        {
            Name = Name,
            Value1 = Value1,
            Value2 = Value2,
            Value3 = Value3,
            TextValue = TextValue
        };

        public override string ToString() => Name;
    }

    public sealed class CatalogSchema
    {
        public string Key { get; init; } = "";
        public string TitleKey { get; init; } = "";
        public string Value1Header { get; init; } = "";
        public string Value2Header { get; init; } = "";
        public string Value3Header { get; init; } = "";
        public string TextHeader { get; init; } = "";
        public Func<List<CatalogEntry>> GetDefaults { get; init; }
    }

    /// <summary>
    /// Persistent JSON store (%AppData%\ToolArmory\catalogs.json) for all user-editable
    /// engineering dropdown lists across ToolArmory. Users can freely add, edit, reorder,
    /// delete ANY item (including defaults), and reset any catalog back to factory defaults.
    /// Automatically captured by SettingsBundleStore global backup/restore.
    /// </summary>
    public static class EditableCatalogStore
    {
        public const string StairsStringers = "stairs_stringers";
        public const string StairsTreads = "stairs_treads";
        public const string RailHandrails = "rail_handrails";
        public const string RailPosts = "rail_posts";
        public const string WardrobeMaterials = "wardrobe_materials";
        public const string KFactorMaterials = "kfactor_materials";
        public const string MetalMaterials = "metal_materials";
        public const string GateProfiles = "gate_profiles";
        public const string GatePostProfiles = "gate_post_profiles";

        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory", "catalogs.json");

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static Dictionary<string, List<CatalogEntry>> _cache;

        public static Dictionary<string, CatalogSchema> Schemas => new(StringComparer.OrdinalIgnoreCase)
        {
            [StairsStringers] = new CatalogSchema
            {
                Key = StairsStringers,
                TitleKey = "stairs.lbl.stringer",
                Value1Header = Loc.T("cs.x1166"),
                Value2Header = Loc.T("cs.x0402"),
                GetDefaults = () => new()
                {
                    new() { Name = Loc.T("cs.x1031"), Value1 = 6.8, Value2 = 100 },
                    new() { Name = Loc.T("cs.x1033"), Value1 = 10.6, Value2 = 120 },
                    new() { Name = Loc.T("cs.x1034"), Value1 = 11.8, Value2 = 140 },
                    new() { Name = Loc.T("cs.x1108"), Value1 = 10.4, Value2 = 120 },
                    new() { Name = Loc.T("cs.x1109"), Value1 = 12.3, Value2 = 140 },
                    new() { Name = Loc.T("cs.x1110"), Value1 = 14.2, Value2 = 160 },
                    new() { Name = Loc.T("cs.x0630"), Value1 = 13.8, Value2 = 220 }
                }
            },
            [StairsTreads] = new CatalogSchema
            {
                Key = StairsTreads,
                TitleKey = "stairs.lbl.tread_mat",
                Value1Header = Loc.T("cs.x1167"),
                GetDefaults = () => new()
                {
                    new() { Name = Loc.T("cs.x0634"), Value1 = 33 },
                    new() { Name = Loc.T("cs.x0629"), Value1 = 26 },
                    new() { Name = Loc.T("cs.x0902"), Value1 = 29 },
                    new() { Name = Loc.T("cs.x0459"), Value1 = 24 }
                }
            },
            [RailHandrails] = new CatalogSchema
            {
                Key = RailHandrails,
                TitleKey = "rail.lbl.handrail",
                Value1Header = Loc.T("cs.x1166"),
                GetDefaults = () => new()
                {
                    new() { Name = Loc.T("cs.x1043"), Value1 = 2.0 },
                    new() { Name = Loc.T("cs.x1036"), Value1 = 2.4 },
                    new() { Name = Loc.T("cs.x1038"), Value1 = 2.2 },
                    new() { Name = Loc.T("cs.x1040"), Value1 = 2.7 }
                }
            },
            [RailPosts] = new CatalogSchema
            {
                Key = RailPosts,
                TitleKey = "rail.lbl.post",
                Value1Header = Loc.T("cs.x1166"),
                Value2Header = Loc.T("cs.x1117"),
                GetDefaults = () => new()
                {
                    new() { Name = Loc.T("cs.x1036"), Value1 = 2.4, Value2 = 40 },
                    new() { Name = Loc.T("cs.x1042"), Value1 = 1.35, Value2 = 38 },
                    new() { Name = Loc.T("cs.x1035"), Value1 = 1.75, Value2 = 30 },
                    new() { Name = Loc.T("cs.x1039"), Value1 = 4.35, Value2 = 50 }
                }
            },
            [WardrobeMaterials] = new CatalogSchema
            {
                Key = WardrobeMaterials,
                TitleKey = "ward.lbl.mat",
                Value1Header = Loc.T("cs.x1158"),
                Value2Header = Loc.T("cs.x0991"),
                Value3Header = Loc.T("cs.x0418"),
                GetDefaults = () => new()
                {
                    new() { Name = Loc.T("cs.x0949"), Value1 = 7850, Value2 = 0.8, Value3 = 20 },
                    new() { Name = Loc.T("cs.x0720"), Value1 = 7900, Value2 = 1.0, Value3 = 20 },
                    new() { Name = Loc.T("cs.x0327"), Value1 = 2700, Value2 = 1.5, Value3 = 20 },
                    new() { Name = Loc.T("cs.x0623"), Value1 = 700, Value2 = 18.0, Value3 = 0 }
                }
            },
            [KFactorMaterials] = new CatalogSchema
            {
                Key = KFactorMaterials,
                TitleKey = "cat.kfactor_mat",
                Value1Header = "K-Factor",
                Value2Header = "R/V (coeff)",
                GetDefaults = () => new()
                {
                    new() { Name = Loc.T("cs.x1087"), Value1 = 0.38, Value2 = 0.16 },
                    new() { Name = Loc.T("cs.x0765"), Value1 = 0.38, Value2 = 0.16 },
                    new() { Name = Loc.T("cs.x0721"), Value1 = 0.42, Value2 = 0.18 },
                    new() { Name = Loc.T("cs.x0328"), Value1 = 0.35, Value2 = 0.14 },
                    new() { Name = Loc.T("cs.x0673"), Value1 = 0.40, Value2 = 0.15 }
                }
            },
            [MetalMaterials] = new CatalogSchema
            {
                Key = MetalMaterials,
                TitleKey = "cat.metal_mat",
                Value1Header = Loc.T("cs.x1157"),
                GetDefaults = () => new()
                {
                    new() { Name = Loc.T("cs.x0950"), Value1 = 7.85 },
                    new() { Name = Loc.T("cs.x0722"), Value1 = 7.90 },
                    new() { Name = Loc.T("cs.x0329"), Value1 = 2.70 },
                    new() { Name = Loc.T("cs.x0674"), Value1 = 8.96 },
                    new() { Name = Loc.T("cs.x0625"), Value1 = 8.50 }
                }
            },
            [GateProfiles] = new CatalogSchema
            {
                Key = GateProfiles,
                TitleKey = "cat.gate_profiles",
                Value1Header = Loc.T("cs.x0207"),
                Value2Header = Loc.T("cs.x0133"),
                Value3Header = Loc.T("cs.x0223"),
                GetDefaults = () => GateCalculator.StandardProfiles
                    .Select(p => new CatalogEntry { Name = p.Name, Value1 = p.W, Value2 = p.H, Value3 = p.T })
                    .ToList()
            },
            [GatePostProfiles] = new CatalogSchema
            {
                Key = GatePostProfiles,
                TitleKey = "cat.gate_posts",
                Value1Header = Loc.T("cs.x0207"),
                Value2Header = Loc.T("cs.x0133"),
                Value3Header = Loc.T("cs.x0223"),
                GetDefaults = () => GateCalculator.StandardPostProfiles
                    .Select(p => new CatalogEntry { Name = p.Name, Value1 = p.W, Value2 = p.H, Value3 = p.T })
                    .ToList()
            }
        };

        public static void ReloadCache() => _cache = null;

        private static Dictionary<string, List<CatalogEntry>> LoadAll()
        {
            if (_cache != null) return _cache;
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath, Encoding.UTF8);
                    var dict = JsonSerializer.Deserialize<Dictionary<string, List<CatalogEntry>>>(json);
                    if (dict != null)
                    {
                        _cache = new Dictionary<string, List<CatalogEntry>>(dict, StringComparer.OrdinalIgnoreCase);
                        return _cache;
                    }
                }
            }
            catch { }
            _cache = new Dictionary<string, List<CatalogEntry>>(StringComparer.OrdinalIgnoreCase);
            return _cache;
        }

        private static void SaveAll()
        {
            if (_cache == null) return;
            string dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(_cache, JsonOpts), Encoding.UTF8);
        }

        public static List<CatalogEntry> GetItems(string catalogKey)
        {
            var all = LoadAll();
            if (all.TryGetValue(catalogKey, out var list) && list != null)
                return list.Select(x => x.Clone()).ToList();

            if (Schemas.TryGetValue(catalogKey, out var schema) && schema.GetDefaults != null)
                return schema.GetDefaults();

            return new List<CatalogEntry>();
        }

        public static void SaveItems(string catalogKey, IEnumerable<CatalogEntry> items)
        {
            var all = LoadAll();
            var clean = (items ?? Enumerable.Empty<CatalogEntry>())
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name))
                .Select(x => x.Clone())
                .ToList();
            all[catalogKey] = clean;
            SaveAll();
        }

        public static List<CatalogEntry> ResetToDefaults(string catalogKey)
        {
            var all = LoadAll();
            all.Remove(catalogKey);
            SaveAll();
            return GetItems(catalogKey);
        }
    }
}
