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
    public class ToolPoint2D
    {
        public double X { get; set; }
        public double Y { get; set; }

        public ToolPoint2D() { }
        public ToolPoint2D(double x, double y) { X = x; Y = y; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PunchShapeKind
    {
        Straight,   // Standard straight punch
        Gooseneck,  // Gooseneck punch (for U-channels and return flanges)
        Acute,      // Acute punch (28-30 deg)
        CustomDxf   // Imported 2D profile from DXF
    }

    /// <summary>Press brake punch profile (parametric or DXF). Origin (0, 0) is punch tip, Y up.</summary>
    public class PunchToolInfo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = Loc.T("cs.x0876");
        public PunchShapeKind Kind { get; set; } = PunchShapeKind.Straight;
        public double TipRadiusMm { get; set; } = 0.8;
        public double TipAngleDeg { get; set; } = 85.0;
        public double HeightMm { get; set; } = 105.0;
        public double BodyWidthMm { get; set; } = 26.0;
        public double NeckDepthMm { get; set; } = 0.0;      // Gooseneck recess depth (left of bend axis)
        public double NeckHeightMm { get; set; } = 0.0;     // Gooseneck window height
        public double TipOffsetXMm { get; set; } = 0.0;     // Tip offset relative to body
        public double MaxTonnagePerMeter { get; set; } = 100.0;
        public List<ToolPoint2D> CustomProfile { get; set; } = new();

        [JsonIgnore]
        public string DisplayName => Loc.T("cs.x0228", Name, $"{TipRadiusMm:0.#}", $"{TipAngleDeg:0}", $"{HeightMm:0}");
    }

    /// <summary>Press brake machine parameters (default: UPTEC B-BEND 31220).</summary>
    public class PressBrakeInfo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "UPTEC B-BEND 31220";
        public string ControllerName { get; set; } = "Cybelec CybTouch 12 PS";
        public double MaxForceTons { get; set; } = 220.0;
        public double MaxBendLengthMm { get; set; } = 3100.0;
        public double DaylightMm { get; set; } = 450.0;
        public double UpperBeamHeightMm { get; set; } = 160.0;
        public double UpperBeamDepthMm { get; set; } = 110.0;

        [JsonIgnore]
        public string DisplayName => Loc.T("cs.x0229", Name, $"{MaxForceTons:0}", $"{MaxBendLengthMm:0}");
    }

    public class ToolingLibraryData
    {
        public List<FactoryDieInfo> Dies { get; set; } = new();
        public List<PunchToolInfo> Punches { get; set; } = new();
        public List<PressBrakeInfo> Presses { get; set; } = new();
    }

    /// <summary>
    /// Persistent, user-editable tooling library (%AppData%\ToolArmory\tooling.json)
    /// shared across K-Factor Calculator and 2D Bending Simulator.
    /// Users can permanently add, edit, and delete ANY die, punch, or press, or reset to factory defaults.
    /// </summary>
    public static class ToolingStore
    {
        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory", "tooling.json");

        private static ToolingLibraryData _cache;

        public static event Action LibraryChanged;

        public static void EnsureInitialized()
        {
            var data = Load();
            if (!File.Exists(FilePath))
                Save(data);
        }

        public static void ReloadCache()
        {
            _cache = null;
            LibraryChanged?.Invoke();
        }

        public static ToolingLibraryData CreateFactoryDefaults()
        {
            return new ToolingLibraryData
            {
                Dies = new List<FactoryDieInfo>
                {
                    new()
                    {
                        Id = "die-v10", V = 10, Ri = 1.7, Bmin = 7, ModelName = Loc.T("cs.x0658"),
                        DieAngleDeg = 85, DieHeightMm = 55, DieWidthMm = 55, MaxTonnagePerMeter = 80,
                        TonnageByThickness = new() { [1.0] = 7, [1.2] = 9, [1.5] = 14, [1.8] = 20 }
                    },
                    new()
                    {
                        Id = "die-v16", V = 16, Ri = 2.7, Bmin = 11, ModelName = Loc.T("cs.x0658"),
                        DieAngleDeg = 85, DieHeightMm = 55, DieWidthMm = 55, MaxTonnagePerMeter = 100,
                        TonnageByThickness = new() { [1.2] = 6, [1.5] = 9, [1.8] = 13, [2.0] = 16, [2.5] = 25 }
                    },
                    new()
                    {
                        Id = "die-v22", V = 22, Ri = 3.3, Bmin = 14, ModelName = Loc.T("cs.x0658"),
                        DieAngleDeg = 85, DieHeightMm = 55, DieWidthMm = 55, MaxTonnagePerMeter = 100,
                        TonnageByThickness = new() { [1.5] = 7, [1.8] = 10, [2.0] = 13, [2.5] = 20, [3.0] = 29, [3.5] = 39 }
                    },
                    new()
                    {
                        Id = "die-v25", V = 25, Ri = 4.2, Bmin = 18, ModelName = Loc.T("cs.x0659"),
                        DieAngleDeg = 85, DieHeightMm = 60, DieWidthMm = 60, MaxTonnagePerMeter = 110,
                        TonnageByThickness = new() { [1.8] = 8, [2.0] = 10, [2.5] = 16, [3.0] = 23, [3.5] = 31 }
                    },
                    new()
                    {
                        Id = "die-v35", V = 35, Ri = 5.7, Bmin = 25, ModelName = Loc.T("cs.x0659"),
                        DieAngleDeg = 85, DieHeightMm = 65, DieWidthMm = 65, MaxTonnagePerMeter = 120,
                        TonnageByThickness = new() { [2.5] = 11, [3.0] = 16, [3.5] = 22, [4.0] = 29, [4.5] = 37, [5.0] = 45, [6.0] = 65 }
                    },
                    new()
                    {
                        Id = "die-v50", V = 50, Ri = 8.4, Bmin = 36, ModelName = Loc.T("cs.x0659"),
                        DieAngleDeg = 85, DieHeightMm = 75, DieWidthMm = 80, MaxTonnagePerMeter = 140,
                        TonnageByThickness = new() { [4.0] = 20, [4.5] = 26, [5.0] = 32, [6.0] = 46, [7.0] = 62, [8.0] = 81 }
                    },
                    new()
                    {
                        Id = "die-v80", V = 80, Ri = 13.0, Bmin = 57, ModelName = Loc.T("cs.x0657"),
                        DieAngleDeg = 80, DieHeightMm = 95, DieWidthMm = 110, MaxTonnagePerMeter = 160,
                        TonnageByThickness = new() { [6.0] = 29, [7.0] = 39, [8.0] = 50, [9.0] = 64, [10.0] = 79, [12.0] = 113 }
                    }
                },
                Punches = new List<PunchToolInfo>
                {
                    new()
                    {
                        Id = "punch-straight-r08",
                        Name = Loc.T("cs.x0874"),
                        Kind = PunchShapeKind.Straight,
                        TipRadiusMm = 0.8,
                        TipAngleDeg = 85,
                        HeightMm = 105,
                        BodyWidthMm = 26,
                        MaxTonnagePerMeter = 100
                    },
                    new()
                    {
                        Id = "punch-gooseneck-r08",
                        Name = Loc.T("cs.x0448"),
                        Kind = PunchShapeKind.Gooseneck,
                        TipRadiusMm = 0.8,
                        TipAngleDeg = 85,
                        HeightMm = 145,
                        BodyWidthMm = 50,
                        NeckDepthMm = 38,
                        NeckHeightMm = 55,
                        MaxTonnagePerMeter = 80
                    },
                    new()
                    {
                        Id = "punch-acute-30",
                        Name = Loc.T("cs.x0446"),
                        Kind = PunchShapeKind.Acute,
                        TipRadiusMm = 0.8,
                        TipAngleDeg = 30,
                        HeightMm = 115,
                        BodyWidthMm = 26,
                        MaxTonnagePerMeter = 70
                    },
                    new()
                    {
                        Id = "punch-gooseneck-deep",
                        Name = Loc.T("cs.x0449"),
                        Kind = PunchShapeKind.Gooseneck,
                        TipRadiusMm = 1.0,
                        TipAngleDeg = 85,
                        HeightMm = 180,
                        BodyWidthMm = 65,
                        NeckDepthMm = 55,
                        NeckHeightMm = 85,
                        MaxTonnagePerMeter = 65
                    }
                },
                Presses = new List<PressBrakeInfo>
                {
                    new()
                    {
                        Id = "press-uptec-31220",
                        Name = "UPTEC B-BEND 31220",
                        ControllerName = "Cybelec CybTouch 12 PS",
                        MaxForceTons = 220,
                        MaxBendLengthMm = 3100,
                        DaylightMm = 450,
                        UpperBeamHeightMm = 160,
                        UpperBeamDepthMm = 110
                    }
                }
            };
        }

        public static ToolingLibraryData Load()
        {
            if (_cache != null) return _cache;

            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath, Encoding.UTF8);
                    var data = JsonSerializer.Deserialize<ToolingLibraryData>(json);
                    if (data != null)
                    {
                        data.Dies ??= new List<FactoryDieInfo>();
                        data.Punches ??= new List<PunchToolInfo>();
                        data.Presses ??= new List<PressBrakeInfo>();

                        foreach (var d in data.Dies)
                        {
                            if (string.IsNullOrWhiteSpace(d.Id)) d.Id = Guid.NewGuid().ToString("N");
                            d.TonnageByThickness ??= new Dictionary<double, double>();
                            d.CustomProfile ??= new List<ToolPoint2D>();
                            if (d.DieAngleDeg <= 0) d.DieAngleDeg = 85;
                            if (d.DieHeightMm <= 0) d.DieHeightMm = 60;
                            if (d.DieWidthMm <= 0) d.DieWidthMm = Math.Max(55, d.V + 25);
                            if (d.MaxTonnagePerMeter <= 0) d.MaxTonnagePerMeter = 100;
                        }
                        foreach (var p in data.Punches)
                        {
                            if (string.IsNullOrWhiteSpace(p.Id)) p.Id = Guid.NewGuid().ToString("N");
                            p.CustomProfile ??= new List<ToolPoint2D>();
                            if (p.HeightMm <= 0) p.HeightMm = 105;
                            if (p.BodyWidthMm <= 0) p.BodyWidthMm = 26;
                            if (p.MaxTonnagePerMeter <= 0) p.MaxTonnagePerMeter = 100;
                        }
                        if (data.Punches.Count == 0)
                            data.Punches.AddRange(CreateFactoryDefaults().Punches);
                        if (data.Presses.Count == 0)
                            data.Presses.AddRange(CreateFactoryDefaults().Presses);

                        _cache = data;
                        return _cache;
                    }
                }
            }
            catch { }

            _cache = CreateFactoryDefaults();
            return _cache;
        }

        public static void Save(ToolingLibraryData data)
        {
            if (data == null) return;
            _cache = data;
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            var opts = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(data, opts), Encoding.UTF8);
            LibraryChanged?.Invoke();
        }

        public static ToolingLibraryData ResetToDefaults()
        {
            var def = CreateFactoryDefaults();
            Save(def);
            return def;
        }
    }
}
