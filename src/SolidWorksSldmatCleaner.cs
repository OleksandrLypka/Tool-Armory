using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Microsoft.Win32;

namespace ToolArmory
{
    public sealed class SldmatDuplicateRow : INotifyPropertyChanged
    {
        private bool _deleteChecked;

        public int GroupId { get; set; }
        public bool DeleteChecked
        {
            get => _deleteChecked;
            set { if (_deleteChecked != value) { _deleteChecked = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DeleteChecked))); } }
        }
        public string MaterialName { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public string DensityText { get; set; } = "";
        public int PropertyCount { get; set; }
        public int RichnessScore { get; set; }
        public string MatchKindText { get; set; } = "";
        public string RecommendationText { get; set; } = "";
        public bool IsRecommendedKeep { get; set; }

        internal XElement ElementRef { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public sealed class SldmatScanResult
    {
        public string FilePath { get; set; } = "";
        public int TotalMaterials { get; set; }
        public int TotalCategories { get; set; }
        public int EmptyCategoriesCount { get; set; }
        public int DuplicateGroupsCount { get; set; }
        public List<SldmatDuplicateRow> Rows { get; set; } = new();
        internal XDocument Document { get; set; }
    }

    /// <summary>
    /// Safe XML cleaner for SolidWorks material databases (.sldmat).
    /// Detects exact duplicates, case/whitespace/Cyrillic-Latin homoglyph duplicates,
    /// and empty classifications; automatically recommends keeping the richest record
    /// and creates a timestamped .bak backup before overwriting.
    /// </summary>
    public static class SolidWorksSldmatCleaner
    {
        private static readonly Dictionary<char, char> HomoglyphMap = new()
        {
            ['а'] = 'a', ['в'] = 'b', ['с'] = 'c', ['е'] = 'e',
            ['н'] = 'h', ['і'] = 'i', ['к'] = 'k', ['м'] = 'm',
            ['о'] = 'o', ['р'] = 'p', ['т'] = 't', ['х'] = 'x',
            ['у'] = 'y'
        };

        /// <summary>
        /// Normalizes a material/profile name for fuzzy duplicate detection:
        /// lowercases, maps Cyrillic-Latin lookalikes to Latin, and strips spaces/punctuation.
        /// </summary>
        public static string NormalizeFuzzyName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var sb = new StringBuilder(raw.Length);
            foreach (char ch in raw.Trim().ToLowerInvariant())
            {
                if (char.IsWhiteSpace(ch) || ch == '-' || ch == '_' || ch == '/' || ch == '\\' || ch == '.' || ch == ',')
                    continue;
                sb.Append(HomoglyphMap.TryGetValue(ch, out char mapped) ? mapped : ch);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Discovers .sldmat files configured in SolidWorks registry paths and common custom folders.
        /// </summary>
        public static List<string> DiscoverInstalledSldmatFiles()
        {
            var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using var swRoot = Registry.CurrentUser.OpenSubKey(@"Software\SolidWorks");
                if (swRoot != null)
                {
                    foreach (string subName in swRoot.GetSubKeyNames())
                    {
                        if (!subName.StartsWith("SOLIDWORKS ", StringComparison.OrdinalIgnoreCase)) continue;
                        using var extKey = swRoot.OpenSubKey($@"{subName}\ExtReferences");
                        string rawDirs = extKey?.GetValue("SolidWorks Material Databases") as string;
                        if (!string.IsNullOrWhiteSpace(rawDirs))
                        {
                            foreach (string d in rawDirs.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                            {
                                if (Directory.Exists(d)) dirs.Add(d);
                            }
                        }
                    }
                }
            }
            catch { }

            // Also probe standard ProgramData custom materials folders
            try
            {
                string progData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SOLIDWORKS");
                if (Directory.Exists(progData))
                {
                    foreach (string verDir in Directory.GetDirectories(progData, "SOLIDWORKS*"))
                    {
                        string cm = Path.Combine(verDir, "custom materials");
                        if (Directory.Exists(cm)) dirs.Add(cm);
                    }
                }
            }
            catch { }

            var files = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string dir in dirs)
            {
                try
                {
                    foreach (string f in Directory.EnumerateFiles(dir, "*.sldmat", SearchOption.TopDirectoryOnly))
                    {
                        if (seen.Add(f)) files.Add(f);
                    }
                }
                catch { }
            }

            // Put writable custom databases first, read-only Program Files ones last
            return files
                .OrderBy(f => f.Contains("Program Files", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ThenBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static SldmatScanResult ScanFile(string filePath, bool crossCategory = true, bool fuzzyMatch = true)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("Material database file not found.", filePath);

            XDocument doc = XDocument.Load(filePath, LoadOptions.PreserveWhitespace);

            var classifications = doc.Descendants()
                .Where(el => el.Name.LocalName.Equals("classification", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var materials = doc.Descendants()
                .Where(el => el.Name.LocalName.Equals("material", StringComparison.OrdinalIgnoreCase))
                .ToList();

            int emptyCats = classifications.Count(c =>
                !c.Descendants().Any(d => d.Name.LocalName.Equals("material", StringComparison.OrdinalIgnoreCase)));

            var entries = new List<(XElement El, string Name, string Cat, string Density, int PropCnt, int Score, string ExactKey, string GroupKey)>();

            foreach (var mat in materials)
            {
                string name = (string)mat.Attribute("name") ?? "";
                var parentCat = mat.Ancestors().FirstOrDefault(a => a.Name.LocalName.Equals("classification", StringComparison.OrdinalIgnoreCase));
                string catName = (string)parentCat?.Attribute("name") ?? "—";

                var physEl = mat.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("physicalproperties", StringComparison.OrdinalIgnoreCase));
                var physProps = physEl?.Elements().ToList() ?? new List<XElement>();
                var densEl = physProps.FirstOrDefault(e => e.Name.LocalName.Equals("DENS", StringComparison.OrdinalIgnoreCase));
                string densVal = (string)densEl?.Attribute("value") ?? "";

                var customEl = mat.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("custom", StringComparison.OrdinalIgnoreCase));
                int customCnt = customEl?.Elements().Count() ?? 0;

                bool hasHatch = mat.Elements().Any(e => e.Name.LocalName.Equals("xhatch", StringComparison.OrdinalIgnoreCase));
                bool hasAppearance = mat.Elements().Any(e => e.Name.LocalName.Equals("shaders", StringComparison.OrdinalIgnoreCase));

                int propCnt = physProps.Count + customCnt;
                int score = propCnt * 10
                    + (!string.IsNullOrWhiteSpace(densVal) ? 25 : 0)
                    + (hasHatch ? 15 : 0)
                    + (hasAppearance ? 10 : 0)
                    + (customCnt > 0 ? 15 : 0);

                string exactKey = name.Trim();
                string nameKey = fuzzyMatch ? NormalizeFuzzyName(name) : exactKey.ToLowerInvariant();
                if (string.IsNullOrEmpty(nameKey)) nameKey = exactKey.ToLowerInvariant();

                string groupKey = crossCategory
                    ? nameKey
                    : $"{catName.Trim().ToLowerInvariant()}|{nameKey}";

                entries.Add((mat, name, catName, FormatDensity(densVal), propCnt, score, exactKey, groupKey));
            }

            var result = new SldmatScanResult
            {
                FilePath = filePath,
                TotalMaterials = materials.Count,
                TotalCategories = classifications.Count,
                EmptyCategoriesCount = emptyCats,
                Document = doc
            };

            int groupNum = 0;
            foreach (var grp in entries.GroupBy(e => e.GroupKey, StringComparer.OrdinalIgnoreCase))
            {
                var items = grp.ToList();
                if (items.Count < 2) continue;

                groupNum++;
                bool allExactSame = items.Select(x => x.ExactKey).Distinct(StringComparer.Ordinal).Count() == 1;
                string matchText = allExactSame ? Loc.T("sldmat.match.exact") : Loc.T("sldmat.match.fuzzy");

                // Keep the richest record (highest property score; ties keep first occurrence in file)
                int bestIdx = 0;
                for (int i = 1; i < items.Count; i++)
                {
                    if (items[i].Score > items[bestIdx].Score)
                        bestIdx = i;
                }

                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    bool keep = i == bestIdx;
                    result.Rows.Add(new SldmatDuplicateRow
                    {
                        GroupId = groupNum,
                        DeleteChecked = !keep,
                        MaterialName = it.Name,
                        CategoryName = it.Cat,
                        DensityText = it.Density,
                        PropertyCount = it.PropCnt,
                        RichnessScore = it.Score,
                        MatchKindText = matchText,
                        IsRecommendedKeep = keep,
                        RecommendationText = keep ? Loc.T("sldmat.rec.keep") : Loc.T("sldmat.rec.del"),
                        ElementRef = it.El
                    });
                }
            }

            result.DuplicateGroupsCount = groupNum;
            return result;
        }

        public static (int removedMaterials, int removedCategories, string backupPath) ApplyCleanup(
            SldmatScanResult scan,
            string targetFilePath,
            bool removeEmptyCategories)
        {
            if (scan?.Document == null)
                throw new InvalidOperationException("No scanned .sldmat document loaded.");

            string backupPath = "";
            bool overwritingOriginal = string.Equals(
                Path.GetFullPath(targetFilePath),
                Path.GetFullPath(scan.FilePath),
                StringComparison.OrdinalIgnoreCase);

            if (overwritingOriginal && File.Exists(scan.FilePath))
            {
                backupPath = $"{scan.FilePath}.bak_{DateTime.Now:yyyyMMdd_HHmmss}";
                File.Copy(scan.FilePath, backupPath, overwrite: true);
            }

            int removedMats = 0;
            foreach (var row in scan.Rows)
            {
                if (row.DeleteChecked && row.ElementRef?.Parent != null)
                {
                    row.ElementRef.Remove();
                    removedMats++;
                }
            }

            int removedCats = 0;
            if (removeEmptyCategories)
            {
                var emptyCats = scan.Document.Descendants()
                    .Where(el => el.Name.LocalName.Equals("classification", StringComparison.OrdinalIgnoreCase) &&
                                 !el.Descendants().Any(d => d.Name.LocalName.Equals("material", StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                foreach (var cat in emptyCats)
                {
                    if (cat.Parent != null)
                    {
                        cat.Remove();
                        removedCats++;
                    }
                }
            }

            string dir = Path.GetDirectoryName(targetFilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            scan.Document.Save(targetFilePath, SaveOptions.DisableFormatting);
            return (removedMats, removedCats, backupPath);
        }

        private static string FormatDensity(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "—";
            if (double.TryParse(raw.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                return $"{v:0.#}";
            return raw.Trim();
        }
    }
}
