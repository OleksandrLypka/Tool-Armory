using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ToolArmory
{
    /// <summary>
    /// Unified engineering material record shared across K-Factor, Rolled Metal Weight,
    /// and Cabinet Builder calculators (%AppData%\ToolArmory\materials.json).
    /// </summary>
    public sealed class MaterialSpec
    {
        public string Name { get; set; } = "";
        public double DensityKgM3 { get; set; } = 7850;
        public double KFactor { get; set; } = 0.38;
        public double RvCoeff { get; set; } = 0.16;
        public double DefaultThicknessMm { get; set; } = 1.0;
        public double FlangeAllowanceMm { get; set; } = 20;
        public bool IsMetal { get; set; } = true;

        public MaterialSpec Clone() => new()
        {
            Name = Name,
            DensityKgM3 = DensityKgM3,
            KFactor = KFactor,
            RvCoeff = RvCoeff,
            DefaultThicknessMm = DefaultThicknessMm,
            FlangeAllowanceMm = FlangeAllowanceMm,
            IsMetal = IsMetal
        };
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ProfileRole
    {
        Universal,
        GateFrame,
        GatePost,
        StairsStringer,
        StairsTread,
        RailHandrail,
        RailPost
    }

    /// <summary>
    /// Unified rolled profile / tube / tread record shared across Gates, Stairs, and Railings
    /// (%AppData%\ToolArmory\profiles.json).
    /// </summary>
    public sealed class ProfileSpec
    {
        public string Name { get; set; } = "";
        public ProfileRole Role { get; set; } = ProfileRole.Universal;
        public double WidthMm { get; set; } = 40;
        public double HeightMm { get; set; } = 40;
        public double ThicknessMm { get; set; } = 2.0;
        /// <summary>Linear mass in kg/m (or areal mass in kg/m² for StairsTread).</summary>
        public double MassPerUnit { get; set; } = 2.4;

        public ProfileSpec Clone() => new()
        {
            Name = Name,
            Role = Role,
            WidthMm = WidthMm,
            HeightMm = HeightMm,
            ThicknessMm = ThicknessMm,
            MassPerUnit = MassPerUnit
        };
    }

    /// <summary>
    /// Generic editable catalog entry for engineering dropdowns (materials, profiles, reference rows).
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
    /// Persistent JSON stores under %AppData%\ToolArmory\ for all user-editable engineering databases:
    /// - materials.json (unified Materials table feeding K-Factor, Rolled Weight, Wardrobe)
    /// - profiles.json (unified Rolled Profiles table feeding Gates, Stairs, Railings)
    /// - catalogs.json (specialized reference tables: Panel Cutouts, Bearings, Machining Operations)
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
        public const string PanelCutouts = "panel_cutouts";
        public const string Bearings = "bearings";
        public const string LaborOperations = "labor_operations";

        public static event Action<string> CatalogChanged;

        private static readonly string AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory");

        public static readonly string FilePath = Path.Combine(AppDataDir, "catalogs.json");
        public static readonly string MaterialsFilePath = Path.Combine(AppDataDir, "materials.json");
        public static readonly string ProfilesFilePath = Path.Combine(AppDataDir, "profiles.json");

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static Dictionary<string, List<CatalogEntry>> _cache;
        private static List<MaterialSpec> _materialsCache;
        private static List<ProfileSpec> _profilesCache;

        // ── UNIFIED MATERIALS STORE ──

        public static List<MaterialSpec> CreateDefaultMaterials() => new()
        {
            new() { Name = Loc.T("cs.x1087"), DensityKgM3 = 7850, KFactor = 0.38, RvCoeff = 0.16, DefaultThicknessMm = 0.8, FlangeAllowanceMm = 20, IsMetal = true },
            new() { Name = Loc.T("cs.x0765"), DensityKgM3 = 7850, KFactor = 0.38, RvCoeff = 0.16, DefaultThicknessMm = 1.0, FlangeAllowanceMm = 20, IsMetal = true },
            new() { Name = Loc.T("cs.x0721"), DensityKgM3 = 7900, KFactor = 0.42, RvCoeff = 0.18, DefaultThicknessMm = 1.0, FlangeAllowanceMm = 20, IsMetal = true },
            new() { Name = Loc.T("cs.x0328"), DensityKgM3 = 2700, KFactor = 0.35, RvCoeff = 0.14, DefaultThicknessMm = 1.5, FlangeAllowanceMm = 20, IsMetal = true },
            new() { Name = Loc.T("cs.x0674"), DensityKgM3 = 8960, KFactor = 0.40, RvCoeff = 0.15, DefaultThicknessMm = 1.5, FlangeAllowanceMm = 20, IsMetal = true },
            new() { Name = Loc.T("cs.x0625"), DensityKgM3 = 8500, KFactor = 0.40, RvCoeff = 0.15, DefaultThicknessMm = 1.5, FlangeAllowanceMm = 20, IsMetal = true },
            new() { Name = Loc.T("cs.x0623"), DensityKgM3 = 700,  KFactor = 0.00, RvCoeff = 0.00, DefaultThicknessMm = 18.0, FlangeAllowanceMm = 0, IsMetal = false }
        };

        public static List<MaterialSpec> GetMaterials()
        {
            if (_materialsCache != null)
                return _materialsCache.Select(m => m.Clone()).ToList();

            try
            {
                if (File.Exists(MaterialsFilePath))
                {
                    var list = JsonSerializer.Deserialize<List<MaterialSpec>>(File.ReadAllText(MaterialsFilePath, Encoding.UTF8));
                    if (list != null && list.Count > 0)
                    {
                        _materialsCache = list;
                        return _materialsCache.Select(m => m.Clone()).ToList();
                    }
                }
            }
            catch { }

            _materialsCache = CreateDefaultMaterials();
            return _materialsCache.Select(m => m.Clone()).ToList();
        }

        public static void SaveMaterials(IEnumerable<MaterialSpec> materials)
        {
            var clean = (materials ?? Enumerable.Empty<MaterialSpec>())
                .Where(m => m != null && !string.IsNullOrWhiteSpace(m.Name))
                .Select(m => m.Clone())
                .ToList();
            _materialsCache = clean;
            Directory.CreateDirectory(AppDataDir);
            File.WriteAllText(MaterialsFilePath, JsonSerializer.Serialize(clean, JsonOpts), Encoding.UTF8);
            CatalogChanged?.Invoke("materials");
        }

        public static List<MaterialSpec> ResetMaterialsToDefaults()
        {
            _materialsCache = CreateDefaultMaterials();
            if (File.Exists(MaterialsFilePath))
            {
                try { File.Delete(MaterialsFilePath); } catch { }
            }
            CatalogChanged?.Invoke("materials");
            return GetMaterials();
        }

        // ── UNIFIED PROFILES STORE ──

        public static List<ProfileSpec> CreateDefaultProfiles()
        {
            var list = new List<ProfileSpec>();
            // Gate frame tubes
            foreach (var p in GateCalculator.StandardProfiles)
            {
                double massKgM = Math.Round(((2 * (p.W + p.H) - 4 * p.T) * p.T) / 1_000_000.0 * 7850.0, 2);
                list.Add(new ProfileSpec { Name = p.Name, Role = ProfileRole.GateFrame, WidthMm = p.W, HeightMm = p.H, ThicknessMm = p.T, MassPerUnit = massKgM });
            }
            // Gate post tubes
            foreach (var p in GateCalculator.StandardPostProfiles)
            {
                double massKgM = Math.Round(((2 * (p.W + p.H) - 4 * p.T) * p.T) / 1_000_000.0 * 7850.0, 2);
                list.Add(new ProfileSpec { Name = p.Name, Role = ProfileRole.GatePost, WidthMm = p.W, HeightMm = p.H, ThicknessMm = p.T, MassPerUnit = massKgM });
            }
            // Stairs stringers
            list.Add(new() { Name = Loc.T("cs.x1031"), Role = ProfileRole.StairsStringer, WidthMm = 50, HeightMm = 100, ThicknessMm = 3, MassPerUnit = 6.8 });
            list.Add(new() { Name = Loc.T("cs.x1033"), Role = ProfileRole.StairsStringer, WidthMm = 60, HeightMm = 120, ThicknessMm = 4, MassPerUnit = 10.6 });
            list.Add(new() { Name = Loc.T("cs.x1034"), Role = ProfileRole.StairsStringer, WidthMm = 60, HeightMm = 140, ThicknessMm = 4, MassPerUnit = 11.8 });
            list.Add(new() { Name = Loc.T("cs.x1108"), Role = ProfileRole.StairsStringer, WidthMm = 52, HeightMm = 120, ThicknessMm = 4.8, MassPerUnit = 10.4 });
            list.Add(new() { Name = Loc.T("cs.x1109"), Role = ProfileRole.StairsStringer, WidthMm = 58, HeightMm = 140, ThicknessMm = 4.9, MassPerUnit = 12.3 });
            list.Add(new() { Name = Loc.T("cs.x1110"), Role = ProfileRole.StairsStringer, WidthMm = 64, HeightMm = 160, ThicknessMm = 5.0, MassPerUnit = 14.2 });
            list.Add(new() { Name = Loc.T("cs.x0630"), Role = ProfileRole.StairsStringer, WidthMm = 8,  HeightMm = 220, ThicknessMm = 8, MassPerUnit = 13.8 });
            // Stairs treads (kg/m²)
            list.Add(new() { Name = Loc.T("cs.x0634"), Role = ProfileRole.StairsTread, WidthMm = 1000, HeightMm = 300, ThicknessMm = 4, MassPerUnit = 33 });
            list.Add(new() { Name = Loc.T("cs.x0629"), Role = ProfileRole.StairsTread, WidthMm = 1000, HeightMm = 300, ThicknessMm = 3, MassPerUnit = 26 });
            list.Add(new() { Name = Loc.T("cs.x0902"), Role = ProfileRole.StairsTread, WidthMm = 1000, HeightMm = 300, ThicknessMm = 30, MassPerUnit = 29 });
            list.Add(new() { Name = Loc.T("cs.x0459"), Role = ProfileRole.StairsTread, WidthMm = 1000, HeightMm = 300, ThicknessMm = 40, MassPerUnit = 24 });
            // Railing handrails
            list.Add(new() { Name = Loc.T("cs.x1043"), Role = ProfileRole.RailHandrail, WidthMm = 42, HeightMm = 42, ThicknessMm = 2, MassPerUnit = 2.0 });
            list.Add(new() { Name = Loc.T("cs.x1036"), Role = ProfileRole.RailHandrail, WidthMm = 40, HeightMm = 40, ThicknessMm = 2, MassPerUnit = 2.4 });
            list.Add(new() { Name = Loc.T("cs.x1038"), Role = ProfileRole.RailHandrail, WidthMm = 48, HeightMm = 48, ThicknessMm = 2, MassPerUnit = 2.2 });
            list.Add(new() { Name = Loc.T("cs.x1040"), Role = ProfileRole.RailHandrail, WidthMm = 50, HeightMm = 25, ThicknessMm = 2.5, MassPerUnit = 2.7 });
            // Railing posts
            list.Add(new() { Name = Loc.T("cs.x1036"), Role = ProfileRole.RailPost, WidthMm = 40, HeightMm = 40, ThicknessMm = 2, MassPerUnit = 2.4 });
            list.Add(new() { Name = Loc.T("cs.x1042"), Role = ProfileRole.RailPost, WidthMm = 38, HeightMm = 38, ThicknessMm = 1.5, MassPerUnit = 1.35 });
            list.Add(new() { Name = Loc.T("cs.x1035"), Role = ProfileRole.RailPost, WidthMm = 30, HeightMm = 30, ThicknessMm = 2, MassPerUnit = 1.75 });
            list.Add(new() { Name = Loc.T("cs.x1039"), Role = ProfileRole.RailPost, WidthMm = 50, HeightMm = 50, ThicknessMm = 3, MassPerUnit = 4.35 });
            return list;
        }

        public static List<ProfileSpec> GetProfiles()
        {
            if (_profilesCache != null)
                return _profilesCache.Select(p => p.Clone()).ToList();

            try
            {
                if (File.Exists(ProfilesFilePath))
                {
                    var list = JsonSerializer.Deserialize<List<ProfileSpec>>(File.ReadAllText(ProfilesFilePath, Encoding.UTF8));
                    if (list != null && list.Count > 0)
                    {
                        _profilesCache = list;
                        return _profilesCache.Select(p => p.Clone()).ToList();
                    }
                }
            }
            catch { }

            _profilesCache = CreateDefaultProfiles();
            return _profilesCache.Select(p => p.Clone()).ToList();
        }

        public static void SaveProfiles(IEnumerable<ProfileSpec> profiles)
        {
            var clean = (profiles ?? Enumerable.Empty<ProfileSpec>())
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name))
                .Select(p => p.Clone())
                .ToList();
            _profilesCache = clean;
            Directory.CreateDirectory(AppDataDir);
            File.WriteAllText(ProfilesFilePath, JsonSerializer.Serialize(clean, JsonOpts), Encoding.UTF8);
            CatalogChanged?.Invoke("profiles");
        }

        public static List<ProfileSpec> ResetProfilesToDefaults()
        {
            _profilesCache = CreateDefaultProfiles();
            if (File.Exists(ProfilesFilePath))
            {
                try { File.Delete(ProfilesFilePath); } catch { }
            }
            CatalogChanged?.Invoke("profiles");
            return GetProfiles();
        }

        // ── SPECIALIZED CATALOG SCHEMAS + UNIFIED PROJECTIONS ──

        public static Dictionary<string, CatalogSchema> Schemas => new(StringComparer.OrdinalIgnoreCase)
        {
            [StairsStringers] = new CatalogSchema
            {
                Key = StairsStringers,
                TitleKey = "stairs.lbl.stringer",
                Value1Header = Loc.T("cs.x1166"),
                Value2Header = Loc.T("cs.x0402"),
                GetDefaults = () => ProjectProfiles(ProfileRole.StairsStringer)
            },
            [StairsTreads] = new CatalogSchema
            {
                Key = StairsTreads,
                TitleKey = "stairs.lbl.tread_mat",
                Value1Header = Loc.T("cs.x1167"),
                GetDefaults = () => ProjectProfiles(ProfileRole.StairsTread)
            },
            [RailHandrails] = new CatalogSchema
            {
                Key = RailHandrails,
                TitleKey = "rail.lbl.handrail",
                Value1Header = Loc.T("cs.x1166"),
                GetDefaults = () => ProjectProfiles(ProfileRole.RailHandrail)
            },
            [RailPosts] = new CatalogSchema
            {
                Key = RailPosts,
                TitleKey = "rail.lbl.post",
                Value1Header = Loc.T("cs.x1166"),
                Value2Header = Loc.T("cs.x1117"),
                GetDefaults = () => ProjectProfiles(ProfileRole.RailPost)
            },
            [WardrobeMaterials] = new CatalogSchema
            {
                Key = WardrobeMaterials,
                TitleKey = "ward.lbl.mat",
                Value1Header = Loc.T("cs.x1158"),
                Value2Header = Loc.T("cs.x0991"),
                Value3Header = Loc.T("cs.x0418"),
                GetDefaults = () => GetMaterials()
                    .Select(m => new CatalogEntry { Name = m.Name, Value1 = m.DensityKgM3, Value2 = m.DefaultThicknessMm, Value3 = m.FlangeAllowanceMm })
                    .ToList()
            },
            [KFactorMaterials] = new CatalogSchema
            {
                Key = KFactorMaterials,
                TitleKey = "cat.kfactor_mat",
                Value1Header = "K-Factor",
                Value2Header = "R/V (coeff)",
                GetDefaults = () => GetMaterials()
                    .Where(m => m.IsMetal && m.KFactor > 0)
                    .Select(m => new CatalogEntry { Name = m.Name, Value1 = m.KFactor, Value2 = m.RvCoeff })
                    .ToList()
            },
            [MetalMaterials] = new CatalogSchema
            {
                Key = MetalMaterials,
                TitleKey = "cat.metal_mat",
                Value1Header = Loc.T("cs.x1157"),
                GetDefaults = () => GetMaterials()
                    .Where(m => m.IsMetal)
                    .Select(m => new CatalogEntry { Name = m.Name, Value1 = Math.Round(m.DensityKgM3 / 1000.0, 3) })
                    .ToList()
            },
            [GateProfiles] = new CatalogSchema
            {
                Key = GateProfiles,
                TitleKey = "cat.gate_profiles",
                Value1Header = Loc.T("cs.x0207"),
                Value2Header = Loc.T("cs.x0133"),
                Value3Header = Loc.T("cs.x0223"),
                GetDefaults = () => ProjectProfiles(ProfileRole.GateFrame)
            },
            [GatePostProfiles] = new CatalogSchema
            {
                Key = GatePostProfiles,
                TitleKey = "cat.gate_posts",
                Value1Header = Loc.T("cs.x0207"),
                Value2Header = Loc.T("cs.x0133"),
                Value3Header = Loc.T("cs.x0223"),
                GetDefaults = () => ProjectProfiles(ProfileRole.GatePost)
            },
            [PanelCutouts] = new CatalogSchema
            {
                Key = PanelCutouts,
                TitleKey = "cat.panel_cutouts",
                TextHeader = Loc.T("db.col.cutout_spec"),
                GetDefaults = () => ThreadReferenceDatabase.GetBuiltInPanelCutouts()
                    .Select(c => new CatalogEntry
                    {
                        Name = c.Name,
                        TextValue = $"{c.Category} | {c.CutoutSize} | {c.ExtraInfo} | {c.MinPitchMm}"
                    })
                    .ToList()
            },
            [Bearings] = new CatalogSchema
            {
                Key = Bearings,
                TitleKey = "cat.bearings",
                Value1Header = "d (mm)",
                Value2Header = "D (mm)",
                Value3Header = "B (mm)",
                TextHeader = Loc.T("db.col.bearing_meta"),
                GetDefaults = () => BearingCatalog.GetBuiltInBearings()
                    .Select(b => new CatalogEntry
                    {
                        Name = $"{b.IsoCode} / {b.GostCode}",
                        Value1 = b.BoreD,
                        Value2 = b.OuterD,
                        Value3 = b.WidthB,
                        TextValue = $"{b.Series} | {b.DynamicLoadKn:0.##}"
                    })
                    .ToList()
            },
            [LaborOperations] = new CatalogSchema
            {
                Key = LaborOperations,
                TitleKey = "cat.labor_ops",
                Value1Header = Loc.T("db.col.base_min"),
                Value2Header = Loc.T("db.col.aux_min"),
                Value3Header = Loc.T("db.col.mach_grp"),
                GetDefaults = () => TechLaborCalculator.GetBuiltInOperations()
                    .Select(op => new CatalogEntry
                    {
                        Name = op.Name,
                        Value1 = op.BaseTimeMin,
                        Value2 = op.AuxTimeMin,
                        Value3 = op.DefaultMachineGroup
                    })
                    .ToList()
            }
        };

        private static List<CatalogEntry> ProjectProfiles(ProfileRole role)
        {
            var list = GetProfiles().Where(p => p.Role == role || (role != ProfileRole.StairsTread && p.Role == ProfileRole.Universal)).ToList();
            return role switch
            {
                ProfileRole.GateFrame or ProfileRole.GatePost => list
                    .Select(p => new CatalogEntry { Name = p.Name, Value1 = p.WidthMm, Value2 = p.HeightMm, Value3 = p.ThicknessMm })
                    .ToList(),
                ProfileRole.StairsStringer => list
                    .Select(p => new CatalogEntry { Name = p.Name, Value1 = p.MassPerUnit, Value2 = p.HeightMm })
                    .ToList(),
                ProfileRole.StairsTread or ProfileRole.RailHandrail => list
                    .Select(p => new CatalogEntry { Name = p.Name, Value1 = p.MassPerUnit })
                    .ToList(),
                ProfileRole.RailPost => list
                    .Select(p => new CatalogEntry { Name = p.Name, Value1 = p.MassPerUnit, Value2 = p.WidthMm })
                    .ToList(),
                _ => list.Select(p => new CatalogEntry { Name = p.Name, Value1 = p.WidthMm, Value2 = p.HeightMm, Value3 = p.ThicknessMm }).ToList()
            };
        }

        private static bool IsUnifiedMaterialKey(string key) =>
            key.Equals(WardrobeMaterials, StringComparison.OrdinalIgnoreCase) ||
            key.Equals(KFactorMaterials, StringComparison.OrdinalIgnoreCase) ||
            key.Equals(MetalMaterials, StringComparison.OrdinalIgnoreCase);

        private static bool IsUnifiedProfileKey(string key) =>
            key.Equals(GateProfiles, StringComparison.OrdinalIgnoreCase) ||
            key.Equals(GatePostProfiles, StringComparison.OrdinalIgnoreCase) ||
            key.Equals(StairsStringers, StringComparison.OrdinalIgnoreCase) ||
            key.Equals(StairsTreads, StringComparison.OrdinalIgnoreCase) ||
            key.Equals(RailHandrails, StringComparison.OrdinalIgnoreCase) ||
            key.Equals(RailPosts, StringComparison.OrdinalIgnoreCase);

        public static void ReloadCache()
        {
            _cache = null;
            _materialsCache = null;
            _profilesCache = null;
            CatalogChanged?.Invoke("");
        }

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
            Directory.CreateDirectory(AppDataDir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(_cache, JsonOpts), Encoding.UTF8);
        }

        public static List<CatalogEntry> GetItems(string catalogKey)
        {
            // Unified Materials & Profiles always serve directly from materials.json / profiles.json
            // so adding or editing a material/profile once updates every calculator automatically.
            if (IsUnifiedMaterialKey(catalogKey) || IsUnifiedProfileKey(catalogKey))
            {
                if (Schemas.TryGetValue(catalogKey, out var unifiedSchema) && unifiedSchema.GetDefaults != null)
                    return unifiedSchema.GetDefaults();
            }

            var all = LoadAll();
            if (all.TryGetValue(catalogKey, out var list) && list != null)
                return list.Select(x => x.Clone()).ToList();

            if (Schemas.TryGetValue(catalogKey, out var schema) && schema.GetDefaults != null)
                return schema.GetDefaults();

            return new List<CatalogEntry>();
        }

        public static void SaveItems(string catalogKey, IEnumerable<CatalogEntry> items)
        {
            var clean = (items ?? Enumerable.Empty<CatalogEntry>())
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name))
                .Select(x => x.Clone())
                .ToList();

            // Keep inline CatalogEditorDialog edits synced back to unified Materials / Profiles stores
            if (IsUnifiedMaterialKey(catalogKey))
            {
                var existing = GetMaterials();
                var updated = new List<MaterialSpec>();
                foreach (var c in clean)
                {
                    var prev = existing.FirstOrDefault(m => m.Name.Equals(c.Name, StringComparison.OrdinalIgnoreCase)) ?? new MaterialSpec { Name = c.Name };
                    var clone = prev.Clone();
                    clone.Name = c.Name;
                    if (catalogKey.Equals(WardrobeMaterials, StringComparison.OrdinalIgnoreCase))
                    {
                        clone.DensityKgM3 = c.Value1;
                        clone.DefaultThicknessMm = c.Value2;
                        clone.FlangeAllowanceMm = c.Value3;
                        clone.IsMetal = c.Value1 >= 2000;
                    }
                    else if (catalogKey.Equals(KFactorMaterials, StringComparison.OrdinalIgnoreCase))
                    {
                        clone.KFactor = c.Value1;
                        clone.RvCoeff = c.Value2;
                        clone.IsMetal = true;
                    }
                    else if (catalogKey.Equals(MetalMaterials, StringComparison.OrdinalIgnoreCase))
                    {
                        clone.DensityKgM3 = Math.Round(c.Value1 * 1000.0, 1);
                        clone.IsMetal = true;
                    }
                    updated.Add(clone);
                }
                // Preserve non-metal entries when editing metal-only views
                if (!catalogKey.Equals(WardrobeMaterials, StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var nm in existing.Where(m => !m.IsMetal))
                        if (!updated.Any(u => u.Name.Equals(nm.Name, StringComparison.OrdinalIgnoreCase)))
                            updated.Add(nm);
                }
                SaveMaterials(updated);
                return;
            }

            if (IsUnifiedProfileKey(catalogKey))
            {
                ProfileRole targetRole = catalogKey switch
                {
                    GateProfiles => ProfileRole.GateFrame,
                    GatePostProfiles => ProfileRole.GatePost,
                    StairsStringers => ProfileRole.StairsStringer,
                    StairsTreads => ProfileRole.StairsTread,
                    RailHandrails => ProfileRole.RailHandrail,
                    RailPosts => ProfileRole.RailPost,
                    _ => ProfileRole.Universal
                };
                var allProfiles = GetProfiles().Where(p => p.Role != targetRole).ToList();
                foreach (var c in clean)
                {
                    var ps = new ProfileSpec { Name = c.Name, Role = targetRole };
                    if (targetRole == ProfileRole.GateFrame || targetRole == ProfileRole.GatePost)
                    {
                        ps.WidthMm = c.Value1; ps.HeightMm = c.Value2; ps.ThicknessMm = c.Value3;
                        ps.MassPerUnit = Math.Round(((2 * (ps.WidthMm + ps.HeightMm) - 4 * ps.ThicknessMm) * ps.ThicknessMm) / 1_000_000.0 * 7850.0, 2);
                    }
                    else if (targetRole == ProfileRole.StairsStringer)
                    {
                        ps.MassPerUnit = c.Value1; ps.HeightMm = c.Value2;
                    }
                    else if (targetRole == ProfileRole.RailPost)
                    {
                        ps.MassPerUnit = c.Value1; ps.WidthMm = c.Value2; ps.HeightMm = c.Value2;
                    }
                    else
                    {
                        ps.MassPerUnit = c.Value1;
                    }
                    allProfiles.Add(ps);
                }
                SaveProfiles(allProfiles);
                return;
            }

            var all = LoadAll();
            all[catalogKey] = clean;
            SaveAll();
            CatalogChanged?.Invoke(catalogKey);
        }

        public static List<CatalogEntry> ResetToDefaults(string catalogKey)
        {
            if (IsUnifiedMaterialKey(catalogKey))
            {
                ResetMaterialsToDefaults();
                return GetItems(catalogKey);
            }
            if (IsUnifiedProfileKey(catalogKey))
            {
                ResetProfilesToDefaults();
                return GetItems(catalogKey);
            }
            var all = LoadAll();
            all.Remove(catalogKey);
            SaveAll();
            CatalogChanged?.Invoke(catalogKey);
            return GetItems(catalogKey);
        }
    }
}
