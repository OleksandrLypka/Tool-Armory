using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ToolArmory
{
    public class BlockCenterPreset
    {
        public string Name { get; set; } = "";
        public string BlockFilePath { get; set; } = "";
        public double Scale { get; set; } = 1.0;
        public double AngleDegrees { get; set; } = 0.0;
        public bool LinkToFile { get; set; } = false;
        public bool HealInsertionPoint { get; set; } = true;
        public HealedBlockSaveMode SaveHealedMode { get; set; } = HealedBlockSaveMode.AskAfterInsert;
        public bool LockPosition { get; set; } = true;
    }

    public class SheetFormatPreset
    {
        public string Name { get; set; } = "";
        public string TemplatePath { get; set; } = "";
        public bool AllSheets { get; set; } = true;
    }

    public class FindReplaceNotesPreset
    {
        public string Name { get; set; } = "";
        public string FindText { get; set; } = "";
        public string ReplaceText { get; set; } = "";
        public bool MatchCase { get; set; } = false;
        public bool IncludeSheetFormat { get; set; } = true;
    }

    public class RenumberPreset
    {
        public string Name { get; set; } = "";
        public string Prefix { get; set; } = "";
        public string MinNo { get; set; } = "1";
        public string MaxNo { get; set; } = "50";
        public string Shift { get; set; } = "1";
        public bool IncludeSubfolders { get; set; } = false;
        public string ExtraMaps { get; set; } = "";
    }

    public class MacroPresetsData
    {
        public List<BlockCenterPreset> BlockPresets { get; set; } = new();
        public List<SheetFormatPreset> SheetFormatPresets { get; set; } = new();
        public List<FindReplaceNotesPreset> FindReplacePresets { get; set; } = new();
        public List<RenumberPreset> RenumberPresets { get; set; } = new();
    }

    /// <summary>
    /// Persists user presets for SolidWorks batch tools (blocks, sheet formats, find/replace, renumbering)
    /// under %AppData%\ToolArmory\macro_presets.json, with portable JSON export/import helpers.
    /// </summary>
    public static class MacroPresetsStore
    {
        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory", "macro_presets.json");

        public static MacroPresetsData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath, Encoding.UTF8);
                    var data = JsonSerializer.Deserialize<MacroPresetsData>(json);
                    if (data != null)
                    {
                        data.BlockPresets ??= new();
                        data.SheetFormatPresets ??= new();
                        data.FindReplacePresets ??= new();
                        data.RenumberPresets ??= new();
                        return data;
                    }
                }
            }
            catch { }

            return new MacroPresetsData();
        }

        public static void Save(MacroPresetsData data)
        {
            if (data == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(data, opts), Encoding.UTF8);
        }

        public static void Update(Action<MacroPresetsData> mutator)
        {
            if (mutator == null) return;
            try
            {
                var d = Load();
                mutator(d);
                Save(d);
            }
            catch { }
        }

        public static void ExportToFile<T>(string path, T payload)
        {
            if (string.IsNullOrWhiteSpace(path) || payload == null) return;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(path, JsonSerializer.Serialize(payload, opts), Encoding.UTF8);
        }

        /// <summary>
        /// Imports either a single preset object or a JSON array of presets.
        /// </summary>
        public static List<T> ImportPresetsFromFile<T>(string path) where T : class
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new FileNotFoundException(path);

            string json = File.ReadAllText(path, Encoding.UTF8);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                return JsonSerializer.Deserialize<List<T>>(json)?.Where(x => x != null).ToList() ?? new List<T>();
            }

            var single = JsonSerializer.Deserialize<T>(json);
            return single != null ? new List<T> { single } : new List<T>();
        }
    }
}
