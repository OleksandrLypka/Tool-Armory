using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ToolArmory
{
    /// <summary>
    /// Stores and manages built-in batch tools and user-installed SolidWorks macros (.swp/.swb/.dll)
    /// under %AppData%\ToolArmory\Macros\.
    /// </summary>
    public static class SolidWorksMacroStore
    {
        public static readonly string MacrosDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory", "Macros");

        private static readonly string RegistryPath = Path.Combine(MacrosDirectory, "macros.json");
        public static readonly string PropertyPresetsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToolArmory", "property_presets.json");

        public static List<MacroDefinition> GetAllMacros()
        {
            var result = GetBuiltInMacros();
            result.AddRange(LoadInstalledMacros());
            return result;
        }

        public static List<MacroDefinition> GetBuiltInMacros()
        {
            return new List<MacroDefinition>
            {
                new MacroDefinition
                {
                    Id = "builtin-properties",
                    Name = Loc.T("swmacro.builtin.props.name"),
                    Category = Loc.T("swmacro.cat.properties"),
                    Description = Loc.T("swmacro.builtin.props.desc"),
                    Kind = MacroKind.BuiltInProperties,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-rebuild-save",
                    Name = Loc.T("swmacro.builtin.rebuild.name"),
                    Category = Loc.T("swmacro.cat.general"),
                    Description = Loc.T("swmacro.builtin.rebuild.desc"),
                    Kind = MacroKind.BuiltInRebuildSave,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-iso-zoom",
                    Name = Loc.T("swmacro.builtin.isozoom.name"),
                    Category = Loc.T("swmacro.cat.view"),
                    Description = Loc.T("swmacro.builtin.isozoom.desc"),
                    Kind = MacroKind.BuiltInIsometricZoom,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-export-pdf-step",
                    Name = Loc.T("swmacro.builtin.export.name"),
                    Category = Loc.T("swmacro.cat.export"),
                    Description = Loc.T("swmacro.builtin.export.desc"),
                    Kind = MacroKind.BuiltInExportPdfStep,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-save-prev-version",
                    Name = Loc.T("swmacro.builtin.prevver.name"),
                    Category = Loc.T("swmacro.cat.export"),
                    Description = Loc.T("swmacro.builtin.prevver.desc"),
                    Kind = MacroKind.BuiltInSavePreviousVersion,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-launch-print",
                    Name = Loc.T("swmacro.builtin.print.name"),
                    Category = Loc.T("swmacro.cat.export"),
                    Description = Loc.T("swmacro.builtin.print.desc"),
                    Kind = MacroKind.BuiltInLaunchPrint,
                    IsBuiltIn = true,
                    SupportsPrt = false,
                    SupportsAsm = false,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-launch-dxf",
                    Name = Loc.T("swmacro.builtin.dxf.name"),
                    Category = Loc.T("swmacro.cat.export"),
                    Description = Loc.T("swmacro.builtin.dxf.desc"),
                    Kind = MacroKind.BuiltInLaunchDxf,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-sheetmetal-replace",
                    Name = Loc.T("swmacro.builtin.sheetmetal.name"),
                    Category = Loc.T("swmacro.cat.general"),
                    Description = Loc.T("swmacro.builtin.sheetmetal.desc"),
                    Kind = MacroKind.BuiltInSheetMetalThickness,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = false,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-prop-merge",
                    Name = Loc.T("swmacro.builtin.propmerge.name"),
                    Category = Loc.T("swmacro.cat.properties"),
                    Description = Loc.T("swmacro.builtin.propmerge.desc"),
                    Kind = MacroKind.BuiltInLaunchPropMerge,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-renumber",
                    Name = Loc.T("swmacro.builtin.renumber.name"),
                    Category = Loc.T("swmacro.cat.general"),
                    Description = Loc.T("swmacro.builtin.renumber.desc"),
                    Kind = MacroKind.BuiltInLaunchRenumber,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-drw-check",
                    Name = Loc.T("swmacro.builtin.drwcheck.name"),
                    Category = Loc.T("swmacro.cat.general"),
                    Description = Loc.T("swmacro.builtin.drwcheck.desc"),
                    Kind = MacroKind.BuiltInLaunchDrwCheck,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-replace-sheetformat",
                    Name = Loc.T("swmacro.builtin.sheetfmt.name"),
                    Category = Loc.T("swmacro.cat.drawings"),
                    Description = Loc.T("swmacro.builtin.sheetfmt.desc"),
                    Kind = MacroKind.BuiltInReplaceSheetFormat,
                    IsBuiltIn = true,
                    SupportsPrt = false,
                    SupportsAsm = false,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-find-replace-notes",
                    Name = Loc.T("swmacro.builtin.findnotes.name"),
                    Category = Loc.T("swmacro.cat.drawings"),
                    Description = Loc.T("swmacro.builtin.findnotes.desc"),
                    Kind = MacroKind.BuiltInFindReplaceNotes,
                    IsBuiltIn = true,
                    SupportsPrt = false,
                    SupportsAsm = false,
                    SupportsDrw = true
                },
                new MacroDefinition
                {
                    Id = "builtin-hide-sketches",
                    Name = Loc.T("swmacro.builtin.hideent.name"),
                    Category = Loc.T("swmacro.cat.view"),
                    Description = Loc.T("swmacro.builtin.hideent.desc"),
                    Kind = MacroKind.BuiltInHideSketchesPlanes,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-image-quality",
                    Name = Loc.T("swmacro.builtin.imgqual.name"),
                    Category = Loc.T("swmacro.cat.general"),
                    Description = Loc.T("swmacro.builtin.imgqual.desc"),
                    Kind = MacroKind.BuiltInImageQuality,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-mass-bbox",
                    Name = Loc.T("swmacro.builtin.massbbox.name"),
                    Category = Loc.T("swmacro.cat.properties"),
                    Description = Loc.T("swmacro.builtin.massbbox.desc"),
                    Kind = MacroKind.BuiltInMassAndBBox,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-mates-tool",
                    Name = Loc.T("swmacro.builtin.mates.name"),
                    Category = Loc.T("swmacro.cat.general"),
                    Description = Loc.T("swmacro.builtin.mates.desc"),
                    Kind = MacroKind.BuiltInMatesTool,
                    IsBuiltIn = true,
                    SupportsPrt = false,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-comp-count",
                    Name = Loc.T("swmacro.builtin.compcount.name"),
                    Category = Loc.T("swmacro.cat.properties"),
                    Description = Loc.T("swmacro.builtin.compcount.desc"),
                    Kind = MacroKind.BuiltInComponentCount,
                    IsBuiltIn = true,
                    SupportsPrt = false,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-delete-empty-folders",
                    Name = Loc.T("swmacro.builtin.emptyfolders.name"),
                    Category = Loc.T("swmacro.cat.general"),
                    Description = Loc.T("swmacro.builtin.emptyfolders.desc"),
                    Kind = MacroKind.BuiltInDeleteEmptyFolders,
                    IsBuiltIn = true,
                    SupportsPrt = false,
                    SupportsAsm = false,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-insert-block-center",
                    Name = Loc.T("swmacro.builtin.blockcenter.name"),
                    Category = Loc.T("swmacro.cat.general"),
                    Description = Loc.T("swmacro.builtin.blockcenter.desc"),
                    Kind = MacroKind.BuiltInInsertBlockCenter,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = true,
                    SupportsDrw = false
                },
                new MacroDefinition
                {
                    Id = "builtin-hole-wizard-engrave",
                    Name = Loc.T("swmacro.builtin.holewzd.name"),
                    Category = Loc.T("swmacro.cat.export"),
                    Description = Loc.T("swmacro.builtin.holewzd.desc"),
                    Kind = MacroKind.BuiltInHoleWizardEngrave,
                    IsBuiltIn = true,
                    SupportsPrt = true,
                    SupportsAsm = false,
                    SupportsDrw = false
                }
            };
        }

        public static List<MacroDefinition> LoadInstalledMacros()
        {
            try
            {
                if (!File.Exists(RegistryPath))
                    return new List<MacroDefinition>();

                string json = File.ReadAllText(RegistryPath, Encoding.UTF8);
                var list = JsonSerializer.Deserialize<List<MacroDefinition>>(json);
                var result = list?.Where(m => m != null && !m.IsBuiltIn).ToList() ?? new List<MacroDefinition>();
                foreach (var m in result)
                    m.Parameters ??= new List<MacroParameterItem>();
                return result;
            }
            catch
            {
                return new List<MacroDefinition>();
            }
        }

        public static void SaveInstalledMacros(IEnumerable<MacroDefinition> macros)
        {
            Directory.CreateDirectory(MacrosDirectory);
            var customOnly = macros.Where(m => m != null && !m.IsBuiltIn).ToList();
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(RegistryPath, JsonSerializer.Serialize(customOnly, opts), Encoding.UTF8);
        }

        public static MacroDefinition InstallMacroFile(
            string sourceFilePath,
            string name,
            string category,
            string description,
            string moduleName,
            string procedureName,
            bool supportsPrt,
            bool supportsAsm,
            bool supportsDrw,
            bool copyToLibrary = true)
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
                throw new FileNotFoundException("Macro file not found.", sourceFilePath);

            Directory.CreateDirectory(MacrosDirectory);

            string targetPath = sourceFilePath;
            if (copyToLibrary)
            {
                string fileName = Path.GetFileName(sourceFilePath);
                string dest = Path.Combine(MacrosDirectory, fileName);
                if (!string.Equals(Path.GetFullPath(sourceFilePath), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(dest))
                    {
                        string stem = Path.GetFileNameWithoutExtension(fileName);
                        string ext = Path.GetExtension(fileName);
                        dest = Path.Combine(MacrosDirectory, $"{stem}_{DateTime.Now:yyyyMMdd_HHmmss}{ext}");
                    }
                    File.Copy(sourceFilePath, dest, overwrite: false);
                }
                targetPath = dest;
            }

            var macro = new MacroDefinition
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = string.IsNullOrWhiteSpace(name) ? Path.GetFileNameWithoutExtension(sourceFilePath) : name.Trim(),
                Category = string.IsNullOrWhiteSpace(category) ? "Custom" : category.Trim(),
                Description = description?.Trim() ?? "",
                Kind = MacroKind.ExternalSwMacro,
                IsBuiltIn = false,
                FilePath = targetPath,
                ModuleName = string.IsNullOrWhiteSpace(moduleName) ? "Main" : moduleName.Trim(),
                ProcedureName = string.IsNullOrWhiteSpace(procedureName) ? "main" : procedureName.Trim(),
                SupportsPrt = supportsPrt,
                SupportsAsm = supportsAsm,
                SupportsDrw = supportsDrw,
                PatchSwbConsts = true,
                Parameters = ExternalMacroParamHelper.ScanParametersFromFile(targetPath),
                InstalledAt = DateTime.UtcNow
            };

            var existing = LoadInstalledMacros();
            existing.Add(macro);
            SaveInstalledMacros(existing);
            return macro;
        }

        public static void DeleteInstalledMacro(string id)
        {
            var existing = LoadInstalledMacros();
            var target = existing.FirstOrDefault(m => m.Id == id);
            if (target == null) return;

            existing.Remove(target);
            SaveInstalledMacros(existing);

            // Delete copied file only if it lives inside MacrosDirectory
            try
            {
                if (!string.IsNullOrWhiteSpace(target.FilePath) && File.Exists(target.FilePath))
                {
                    string fullMacroDir = Path.GetFullPath(MacrosDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    string fullFile = Path.GetFullPath(target.FilePath);
                    if (fullFile.StartsWith(fullMacroDir, StringComparison.OrdinalIgnoreCase))
                        File.Delete(fullFile);
                }
            }
            catch { }
        }

        #region Property Rule Presets

        public static PropertyRulePreset CreateEskdNormalizationPreset(SwPropertyDictionary d = null)
        {
            d ??= SwPropertyDictionary.Current;
            return new PropertyRulePreset
            {
                Name = Loc.T("swmacro.props.preset.eskd_norm"),
                IsBuiltIn = true,
                Rules = new List<PropertyRuleItem>
                {
                    new() { Action = PropertyActionType.MoveToConfigs, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Title, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToConfigs, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Code, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToConfigs, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Format, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToConfigs, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Weight, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToConfigs, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Material, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToConfigs, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Section, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToCustom, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.DocCode, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToCustom, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.AuthorMigration, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToCustom, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Checker, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToCustom, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Organization, PropertyValue = "" },
                    new() { Action = PropertyActionType.MoveToCustom, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Litera, PropertyValue = "" }
                }
            };
        }

        public static PropertyRulePreset CreateEskdEmptyDocInitPreset(SwPropertyDictionary d = null)
        {
            d ??= SwPropertyDictionary.Current;
            return new PropertyRulePreset
            {
                Name = Loc.T("swmacro.props.preset.eskd_init"),
                IsBuiltIn = true,
                Rules = new List<PropertyRuleItem>
                {
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Code, PropertyValue = "{SwFileName}" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Title, PropertyValue = "{SwFileName}" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Format, PropertyValue = "" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Material, PropertyValue = "{SwMaterialFormula}" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Weight, PropertyValue = "{SwMassFormula}" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.AllConfigurations, PropertyName = d.Section, PropertyValue = "" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.CustomOnly, PropertyName = d.DocCode, PropertyValue = "" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.CustomOnly, PropertyName = d.AuthorMigration, PropertyValue = "" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Checker, PropertyValue = "" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Organization, PropertyValue = "" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Litera, PropertyValue = "" },
                    new() { Action = PropertyActionType.SetIfEmpty, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Date, PropertyValue = "{Date}" }
                }
            };
        }

        public static (HashSet<string> ConfigProps, Dictionary<string, string> ConfigRenames, HashSet<string> CustomProps) GetNormalizationSchema(SwPropertyDictionary d = null)
        {
            d ??= SwPropertyDictionary.Current;
            var configProps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                d.Title, d.Code, d.Format, d.Weight, d.Material, d.Section
            };
            var configRenames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(d.TitleSynonym) && !d.TitleSynonym.Equals(d.Title, StringComparison.OrdinalIgnoreCase))
                configRenames[d.TitleSynonym] = d.Title;

            var customProps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                d.DocCode, d.AuthorMigration, d.Author, d.Checker, d.Organization, d.Litera
            };
            return (configProps, configRenames, customProps);
        }

        public static List<PropertyRulePreset> GetBuiltInPropertyPresets()
        {
            var d = SwPropertyDictionary.Current;
            return new List<PropertyRulePreset>
            {
                CreateEskdNormalizationPreset(d),
                CreateEskdEmptyDocInitPreset(d),
                new PropertyRulePreset
                {
                    Name = Loc.T("swmacro.props.preset.eskd"),
                    IsBuiltIn = true,
                    Rules = new List<PropertyRuleItem>
                    {
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Code, PropertyValue = "$PRP:\"SW-File Name\"" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Title, PropertyValue = "$PRP:\"SW-File Name\"" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Material, PropertyValue = "\"SW-Material\"" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Weight, PropertyValue = "\"SW-Mass\"" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Author, PropertyValue = "" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Checker, PropertyValue = "" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Date, PropertyValue = "{Date}" }
                    }
                },
                new PropertyRulePreset
                {
                    Name = Loc.T("swmacro.props.preset.dynname"),
                    IsBuiltIn = true,
                    Rules = new List<PropertyRuleItem>
                    {
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Title, PropertyValue = "$PRP:\"SW-File Name\"" }
                    }
                },
                new PropertyRulePreset
                {
                    Name = Loc.T("swmacro.props.preset.matmass"),
                    IsBuiltIn = true,
                    Rules = new List<PropertyRuleItem>
                    {
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Material, PropertyValue = "\"SW-Material\"" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Weight, PropertyValue = "\"SW-Mass\"" }
                    }
                },
                new PropertyRulePreset
                {
                    Name = Loc.T("swmacro.props.preset.codedate"),
                    IsBuiltIn = true,
                    Rules = new List<PropertyRuleItem>
                    {
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Code, PropertyValue = "$PRP:\"SW-File Name\"" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Title, PropertyValue = "$PRP:\"SW-File Name\"" },
                        new() { Action = PropertyActionType.SetOrAdd, Scope = PropertyScopeType.CustomOnly, PropertyName = d.Date, PropertyValue = "{Date}" }
                    }
                }
            };
        }

        public static List<PropertyRulePreset> LoadUserPropertyPresets()
        {
            try
            {
                if (!File.Exists(PropertyPresetsPath))
                {
                    var defaults = GetBuiltInPropertyPresets();
                    SettingsStore.Update(s =>
                    {
                        s.HasSeededEskdNormPreset = true;
                        s.HasSeededEskdInitPreset = true;
                    });
                    return defaults;
                }
                string json = File.ReadAllText(PropertyPresetsPath, Encoding.UTF8);
                var list = JsonSerializer.Deserialize<List<PropertyRulePreset>>(json);
                var clean = list?.Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name)).ToList() ?? new List<PropertyRulePreset>();
                foreach (var p in clean)
                {
                    p.IsBuiltIn = false;
                    p.Rules ??= new List<PropertyRuleItem>();
                }

                // One-time seeding of new built-in ESKD presets for existing users without overwriting their custom presets
                var settings = SettingsStore.Load();
                bool changed = false;
                if (!settings.HasSeededEskdNormPreset)
                {
                    var normPreset = CreateEskdNormalizationPreset();
                    normPreset.IsBuiltIn = false;
                    if (!clean.Any(p => p.Name.Equals(normPreset.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        clean.Insert(0, normPreset);
                        changed = true;
                    }
                }
                if (!settings.HasSeededEskdInitPreset)
                {
                    var initPreset = CreateEskdEmptyDocInitPreset();
                    initPreset.IsBuiltIn = false;
                    if (!clean.Any(p => p.Name.Equals(initPreset.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        clean.Insert(Math.Min(1, clean.Count), initPreset);
                        changed = true;
                    }
                }
                if (!settings.HasSeededEskdNormPreset || !settings.HasSeededEskdInitPreset)
                {
                    if (changed) SaveUserPropertyPresets(clean);
                    SettingsStore.Update(s =>
                    {
                        s.HasSeededEskdNormPreset = true;
                        s.HasSeededEskdInitPreset = true;
                    });
                }

                return clean;
            }
            catch
            {
                return GetBuiltInPropertyPresets();
            }
        }

        public static void SaveUserPropertyPresets(IEnumerable<PropertyRulePreset> presets)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PropertyPresetsPath));
            var all = (presets ?? Enumerable.Empty<PropertyRulePreset>())
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name))
                .ToList();
            foreach (var p in all) p.IsBuiltIn = false;
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(PropertyPresetsPath, JsonSerializer.Serialize(all, opts), Encoding.UTF8);
        }

        public static List<PropertyRulePreset> ResetPropertyPresetsToDefaults()
        {
            var defs = GetBuiltInPropertyPresets();
            SaveUserPropertyPresets(defs);
            SettingsStore.Update(s =>
            {
                s.HasSeededEskdNormPreset = true;
                s.HasSeededEskdInitPreset = true;
            });
            return defs;
        }

        public static List<PropertyRulePreset> GetAllPropertyPresets()
        {
            return LoadUserPropertyPresets();
        }

        public static void ExportPropertyPresetToFile(string path, PropertyRulePreset preset)
        {
            if (string.IsNullOrWhiteSpace(path) || preset == null) return;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(path, JsonSerializer.Serialize(preset, opts), Encoding.UTF8);
        }

        public static PropertyRulePreset ImportPropertyPresetFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new FileNotFoundException(path);

            string json = File.ReadAllText(path, Encoding.UTF8);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                var rules = JsonSerializer.Deserialize<List<PropertyRuleItem>>(json) ?? new List<PropertyRuleItem>();
                return new PropertyRulePreset
                {
                    Name = Path.GetFileNameWithoutExtension(path),
                    IsBuiltIn = false,
                    Rules = rules
                };
            }

            var preset = JsonSerializer.Deserialize<PropertyRulePreset>(json);
            if (preset == null)
                throw new InvalidDataException("Invalid property preset JSON.");
            preset.IsBuiltIn = false;
            preset.Rules ??= new List<PropertyRuleItem>();
            if (string.IsNullOrWhiteSpace(preset.Name))
                preset.Name = Path.GetFileNameWithoutExtension(path);
            return preset;
        }

        #endregion
    }
}
