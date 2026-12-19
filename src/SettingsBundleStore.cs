using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ToolArmory
{
    /// <summary>
    /// Portable backup bundle containing ALL ToolArmory settings, presets, tooling libraries,
    /// and optional project checklists from %AppData%\ToolArmory\.
    /// Rule: every window's settings and JSON store must be included here.
    /// </summary>
    public class SettingsBackupBundle
    {
        public string Format { get; set; } = "ToolArmorySettingsBundle";
        public int SchemaVersion { get; set; } = 1;
        public string AppVersion { get; set; } = "";
        public DateTime ExportedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// Map of relative path inside %AppData%\ToolArmory\ (e.g. "settings.json", "tooling.json",
        /// "macro_presets.json", "property_presets.json", "projects.json", "Macros/macros.json")
        /// to raw UTF-8 JSON text.
        /// </summary>
        public Dictionary<string, string> Files { get; set; } = new();
    }

    public static class SettingsBundleStore
    {
        public static readonly string AppDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory");

        private static readonly string[] KnownRelativeFiles =
        {
            "settings.json",
            "tooling.json",
            "property_presets.json",
            "macro_presets.json",
            "projects.json",
            "work_calendar.json",
            "catalogs.json",
            "materials.json",
            "profiles.json",
            "Macros/macros.json"
        };

        /// <summary>
        /// Exports all settings and JSON stores under %AppData%\ToolArmory\ into a single portable bundle file.
        /// </summary>
        public static int ExportAll(string targetFilePath, bool includeProjects = true)
        {
            if (string.IsNullOrWhiteSpace(targetFilePath))
                throw new ArgumentException("Target file path is empty.");

            // Ensure current settings and tooling files exist on disk so they are always captured
            try { SettingsStore.Save(SettingsStore.Load()); } catch { }
            try { ToolingStore.EnsureInitialized(); } catch { }

            var bundle = new SettingsBackupBundle
            {
                AppVersion = AppInfo.VersionText,
                ExportedAt = DateTime.Now
            };

            var captured = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Capture all known stores
            foreach (string rel in KnownRelativeFiles)
            {
                if (!includeProjects && rel.Equals("projects.json", StringComparison.OrdinalIgnoreCase))
                    continue;

                string fullPath = Path.Combine(AppDataDirectory, rel.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(fullPath))
                {
                    bundle.Files[rel] = File.ReadAllText(fullPath, Encoding.UTF8);
                    captured.Add(rel);
                }
            }

            // 2. Capture any other top-level *.json store added by future windows automatically
            if (Directory.Exists(AppDataDirectory))
            {
                foreach (string file in Directory.GetFiles(AppDataDirectory, "*.json", SearchOption.TopDirectoryOnly))
                {
                    string rel = Path.GetFileName(file);
                    if (!includeProjects && rel.Equals("projects.json", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (captured.Add(rel))
                    {
                        bundle.Files[rel] = File.ReadAllText(file, Encoding.UTF8);
                    }
                }
            }

            string dir = Path.GetDirectoryName(targetFilePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var opts = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            File.WriteAllText(targetFilePath, JsonSerializer.Serialize(bundle, opts), Encoding.UTF8);
            return bundle.Files.Count;
        }

        /// <summary>
        /// Imports all settings and JSON stores from a portable bundle (or raw settings.json).
        /// Returns the number of restored files and the newly loaded Settings object.
        /// </summary>
        public static (int restoredCount, Settings loadedSettings) ImportAll(string sourceFilePath)
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
                throw new FileNotFoundException("Backup file not found.", sourceFilePath);

            string rawJson = File.ReadAllText(sourceFilePath, Encoding.UTF8);
            Directory.CreateDirectory(AppDataDirectory);

            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("Format", out var fmtEl) &&
                string.Equals(fmtEl.GetString(), "ToolArmorySettingsBundle", StringComparison.OrdinalIgnoreCase))
            {
                var bundle = JsonSerializer.Deserialize<SettingsBackupBundle>(rawJson);
                if (bundle == null || bundle.Files == null || bundle.Files.Count == 0)
                    throw new InvalidDataException("Backup bundle contains no files.");

                int count = 0;
                foreach (var kvp in bundle.Files)
                {
                    string safeRel = (kvp.Key ?? "").Replace('\\', '/').TrimStart('/');
                    if (string.IsNullOrWhiteSpace(safeRel) || safeRel.Contains(".."))
                        continue;

                    string fullPath = Path.GetFullPath(Path.Combine(AppDataDirectory, safeRel.Replace('/', Path.DirectorySeparatorChar)));
                    string rootFull = Path.GetFullPath(AppDataDirectory);
                    if (!fullPath.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string dir = Path.GetDirectoryName(fullPath);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);

                    File.WriteAllText(fullPath, kvp.Value ?? "{}", Encoding.UTF8);
                    count++;
                }

                ToolingStore.ReloadCache();
                EditableCatalogStore.ReloadCache();
                var settings = SettingsStore.Load();
                return (count, settings);
            }

            // Fallback: allow importing a standalone settings.json file directly
            var directSettings = JsonSerializer.Deserialize<Settings>(rawJson);
            if (directSettings == null)
                throw new InvalidDataException("Unsupported settings file format.");

            SettingsStore.Save(directSettings);
            return (1, SettingsStore.Load());
        }
    }
}
