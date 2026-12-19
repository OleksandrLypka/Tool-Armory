using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace ToolArmory
{
    public class MacroRunResult
    {
        public int Total { get; set; }
        public int Succeeded { get; set; }
        public int Skipped { get; set; }
        public int Failed { get; set; }
    }

    public class ReadPropertyEntry
    {
        public string Scope { get; set; } = "";
        public string Name { get; set; } = "";
        public string Value { get; set; } = "";
        public string ResolvedValue { get; set; } = "";
    }

    public static class SolidWorksMacroRunner
    {
        private const int SwDocPART = 1;
        private const int SwDocASSEMBLY = 2;
        private const int SwDocDRAWING = 3;

        public static int GetDocTypeFromPath(string path)
        {
            string ext = Path.GetExtension(path ?? "").ToLowerInvariant();
            return ext switch
            {
                ".sldprt" or ".prtdot" => SwDocPART,
                ".sldasm" or ".asmdot" => SwDocASSEMBLY,
                ".slddrw" or ".drwdot" => SwDocDRAWING,
                _ => 0
            };
        }

        public static string GetDocTypeLabel(string path)
        {
            string ext = Path.GetExtension(path ?? "").ToLowerInvariant();
            return ext switch
            {
                ".sldprt" => "PRT",
                ".sldasm" => "ASM",
                ".slddrw" => "DRW",
                ".prtdot" => "PRTDOT",
                ".asmdot" => "ASMDOT",
                ".drwdot" => "DRWDOT",
                _ => "?"
            };
        }

        public static List<string> GetOpenDocumentPaths()
        {
            var result = new List<string>();
            object swApp = SolidWorksComHelper.TryGetActiveSolidWorks();
            if (swApp == null) return result;

            try
            {
                object docsObj = SolidWorksComHelper.Call(swApp, "GetDocuments");
                if (docsObj is Array arr)
                {
                    foreach (object doc in arr)
                    {
                        if (doc == null) continue;
                        string path = SolidWorksComHelper.CallString(doc, "GetPathName");
                        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path) && GetDocTypeFromPath(path) != 0)
                        {
                            if (!result.Contains(path, StringComparer.OrdinalIgnoreCase))
                                result.Add(path);
                        }
                    }
                }
            }
            catch { }

            return result;
        }

        public static List<string> GetActiveAssemblyFilePaths(bool includeAssemblyItself = true)
        {
            var result = new List<string>();
            object swApp = SolidWorksComHelper.TryGetActiveSolidWorks();
            if (swApp == null) return result;

            try
            {
                object activeDoc = SolidWorksComHelper.Call(swApp, "ActiveDoc");
                if (activeDoc == null) return result;

                int docType = SolidWorksComHelper.CallInt(activeDoc, "GetType");
                string asmPath = SolidWorksComHelper.CallString(activeDoc, "GetPathName");
                if (docType != SwDocASSEMBLY)
                {
                    if (!string.IsNullOrWhiteSpace(asmPath) && File.Exists(asmPath))
                        result.Add(asmPath);
                    return result;
                }

                if (includeAssemblyItself && !string.IsNullOrWhiteSpace(asmPath) && File.Exists(asmPath))
                    result.Add(asmPath);

                object compsObj = SolidWorksComHelper.Call(activeDoc, "GetComponents", false);
                if (compsObj is Array comps)
                {
                    foreach (object comp in comps)
                    {
                        if (comp == null) continue;
                        string path = SolidWorksComHelper.CallString(comp, "GetPathName");
                        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path) && GetDocTypeFromPath(path) != 0)
                        {
                            if (!result.Contains(path, StringComparer.OrdinalIgnoreCase))
                                result.Add(path);
                        }
                    }
                }
            }
            catch { }

            return result;
        }

        public static List<ReadPropertyEntry> ReadPropertiesFromFile(string filePath, bool launchIfNeeded)
        {
            var list = new List<ReadPropertyEntry>();
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return list;

            int docType = GetDocTypeFromPath(filePath);
            if (docType == 0) return list;

            object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(launchIfNeeded);
            bool wasAlreadyOpen = IsDocumentOpen(swApp, filePath, out object doc, out string title);

            if (doc == null)
            {
                doc = SolidWorksComHelper.OpenDoc6(swApp, filePath, docType, out _);
                if (doc == null) return list;
                title = SolidWorksComHelper.CallString(doc, "GetTitle");
            }

            try
            {
                ReadPropsFromScope(doc, "", Loc.T("swmacro.scope.custom"), list);

                foreach (string cfg in GetConfigurationNames(doc))
                {
                    ReadPropsFromScope(doc, cfg, cfg, list);
                }
            }
            finally
            {
                if (!wasAlreadyOpen && !string.IsNullOrWhiteSpace(title))
                {
                    try { SolidWorksComHelper.Call(swApp, "CloseDoc", title); } catch { }
                }
            }

            return list;
        }

        private static void ReadPropsFromScope(object doc, string configName, string scopeLabel, List<ReadPropertyEntry> target)
        {
            object propMgr = GetCustomPropertyManager(doc, configName);
            if (propMgr == null) return;

            object namesObj = SolidWorksComHelper.Call(propMgr, "GetNames");
            if (namesObj is not Array names) return;

            foreach (object nObj in names)
            {
                string name = nObj?.ToString();
                if (string.IsNullOrWhiteSpace(name)) continue;

                string val = GetPropertyRawAndResolved(propMgr, name, out string resolved);
                target.Add(new ReadPropertyEntry
                {
                    Scope = scopeLabel,
                    Name = name,
                    Value = val ?? "",
                    ResolvedValue = resolved ?? ""
                });
            }
        }

        public static MacroRunResult RunBatch(
            MacroDefinition macro,
            IReadOnlyList<MacroQueueItem> items,
            IReadOnlyList<PropertyRuleItem> propertyRules,
            MacroRunOptions options,
            Action<MacroQueueItem, string> onItemUpdated,
            Action<string> onLog,
            Action<int, int> onProgress,
            CancellationToken ct)
        {
            if (macro != null && macro.Kind == MacroKind.BuiltInDeleteEmptyFolders)
            {
                return RunDeleteEmptyFolders(options.DeleteEmptyFoldersOptions, onLog, onProgress, ct);
            }
            if (macro != null && macro.Kind == MacroKind.BuiltInSavePreviousVersion)
            {
                return RunSavePreviousVersionBatch(items, options, onItemUpdated, onLog, onProgress, ct);
            }

            var result = new MacroRunResult { Total = items.Count };
            if (macro == null || items.Count == 0)
                return result;

            object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(options.LaunchSwIfNotRunning);
            onLog?.Invoke(Loc.T("swmacro.log.connected"));

            for (int i = 0; i < items.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var item = items[i];
                onProgress?.Invoke(i, items.Count);

                int docType = GetDocTypeFromPath(item.FilePath);
                if (docType == 0 || !IsExtensionSupported(macro, docType))
                {
                    result.Skipped++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.skipped"));
                    onLog?.Invoke($"[SKIP] {item.FileName}");
                    continue;
                }

                if (!File.Exists(item.FilePath))
                {
                    result.Failed++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.notfound"));
                    onLog?.Invoke($"[ERR] {item.FileName}: file not found");
                    continue;
                }

                bool wasAlreadyOpen = false;
                string title = "";
                try
                {
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.running"));

                    wasAlreadyOpen = IsDocumentOpen(swApp, item.FilePath, out object doc, out title);
                    if (doc == null)
                    {
                        doc = SolidWorksComHelper.OpenDoc6(swApp, item.FilePath, docType, out int openErr);
                        if (doc == null)
                            throw new InvalidOperationException($"OpenDoc6 failed (code {openErr})");
                        title = SolidWorksComHelper.CallString(doc, "GetTitle");
                    }

                    SolidWorksComHelper.ActivateDoc(swApp, title);

                    switch (macro.Kind)
                    {
                        case MacroKind.BuiltInProperties:
                            int propChanges = ApplyPropertyRules(doc, docType, item.FilePath, propertyRules, options, onLog);
                            if (propChanges > 0 && options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            else if (propChanges == 0)
                                onLog?.Invoke($"    -> {item.FileName}: no property changes needed");
                            break;

                        case MacroKind.BuiltInRebuildSave:
                            SolidWorksComHelper.Call(doc, "ForceRebuild3", false);
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInIsometricZoom:
                            try { SolidWorksComHelper.Call(doc, "ShowNamedView2", "*Isometric", 7); } catch { }
                            try { SolidWorksComHelper.Call(doc, "ViewZoomtofit2"); } catch { }
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInExportPdfStep:
                            ExportDocument(doc, docType, item.FilePath, options.ExportOptions);
                            break;

                        case MacroKind.BuiltInSheetMetalThickness:
                            ApplySheetMetalThicknessAndRadius(doc, options.SheetMetalOptions);
                            SolidWorksComHelper.CallBool(doc, "EditRebuild3");
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInReplaceSheetFormat:
                            ReplaceSheetFormat(doc, options.SheetFormatOptions, onLog);
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInFindReplaceNotes:
                            int replaced = FindAndReplaceNotes(doc, options.FindReplaceOptions);
                            onLog?.Invoke($"    -> replaced {replaced} note(s)");
                            if (replaced > 0 && options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInHideSketchesPlanes:
                            HideSketchesAndPlanes(doc, options.HideEntitiesOptions);
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInImageQuality:
                            OptimizeImageQuality(doc, options.ImageQualityOptions);
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInMassAndBBox:
                            WriteMassAndBoundingBox(doc, docType, options.MassBBoxOptions, onLog);
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInMatesTool:
                            RunMatesTool(doc, options.MatesOptions, onLog);
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.BuiltInComponentCount:
                            RunComponentCount(doc, item.FilePath, options.ComponentCountOptions, onLog);
                            break;

                        case MacroKind.BuiltInHoleWizardEngrave:
                            RunHoleWizardEngrave(doc, options.HoleWizardOptions, onLog);
                            SolidWorksComHelper.CallBool(doc, "EditRebuild3");
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;

                        case MacroKind.ExternalSwMacro:
                            RunExternalMacro(swApp, macro, onLog);
                            if (options.SaveModifiedDocs)
                                SaveDocSilent(doc);
                            break;
                    }

                    result.Succeeded++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.ok"));
                    onLog?.Invoke($"[OK] {item.FileName}");
                }
                catch (Exception ex)
                {
                    Exception root = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                    string errText = root is COMException cex
                        ? $"{root.Message} (0x{cex.HResult:X8})"
                        : root.Message;
                    result.Failed++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.error") + ": " + errText);
                    onLog?.Invoke($"[ERR] {item.FileName}: {errText}");
                }
                finally
                {
                    if (!wasAlreadyOpen && options.CloseOpenedDocs && !string.IsNullOrWhiteSpace(title))
                    {
                        try { SolidWorksComHelper.Call(swApp, "CloseDoc", title); } catch { }
                    }
                }
            }

            onProgress?.Invoke(items.Count, items.Count);
            return result;
        }

        /// <summary>
        /// Simulates property rules across queued documents without modifying or saving any SolidWorks files.
        /// </summary>
        public static List<PropertyDryRunEntry> RunPropertiesDryRun(
            IReadOnlyList<MacroQueueItem> items,
            IReadOnlyList<PropertyRuleItem> propertyRules,
            MacroRunOptions options,
            Action<string> onLog,
            Action<int, int> onProgress,
            CancellationToken ct)
        {
            var entries = new List<PropertyDryRunEntry>();
            if (items == null || items.Count == 0)
                return entries;
            if (propertyRules == null || propertyRules.Count == 0)
                throw new InvalidOperationException(Loc.T("swmacro.err.norules"));

            options ??= new MacroRunOptions();
            object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(options.LaunchSwIfNotRunning);
            onLog?.Invoke(Loc.T("swmacro.log.connected") + " [DRY-RUN]");

            for (int i = 0; i < items.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var item = items[i];
                onProgress?.Invoke(i, items.Count);

                int docType = GetDocTypeFromPath(item.FilePath);
                if (docType == 0 || !File.Exists(item.FilePath))
                {
                    onLog?.Invoke($"[DRY-RUN SKIP] {item.FileName}");
                    continue;
                }

                bool wasAlreadyOpen = false;
                string title = "";
                try
                {
                    wasAlreadyOpen = IsDocumentOpen(swApp, item.FilePath, out object doc, out title);
                    if (doc == null)
                    {
                        doc = SolidWorksComHelper.OpenDoc6(swApp, item.FilePath, docType, out int openErr);
                        if (doc == null)
                        {
                            onLog?.Invoke($"[DRY-RUN ERR] {item.FileName}: OpenDoc6 failed (code {openErr})");
                            continue;
                        }
                        title = SolidWorksComHelper.CallString(doc, "GetTitle");
                    }

                    EvaluatePropertyRules(doc, docType, item.FilePath, propertyRules, options, dryRun: true, onLog, entries);
                }
                catch (Exception ex)
                {
                    onLog?.Invoke($"[DRY-RUN ERR] {item.FileName}: {ex.Message}");
                }
                finally
                {
                    if (!wasAlreadyOpen && options.CloseOpenedDocs && !string.IsNullOrWhiteSpace(title))
                    {
                        try { SolidWorksComHelper.Call(swApp, "CloseDoc", title); } catch { }
                    }
                }
            }

            onProgress?.Invoke(items.Count, items.Count);
            return entries;
        }

        private static bool IsExtensionSupported(MacroDefinition macro, int docType)
        {
            return docType switch
            {
                SwDocPART => macro.SupportsPrt,
                SwDocASSEMBLY => macro.SupportsAsm,
                SwDocDRAWING => macro.SupportsDrw,
                _ => false
            };
        }

        private static bool IsDocumentOpen(object swApp, string fullPath, out object foundDoc, out string title)
        {
            foundDoc = null;
            title = "";
            try
            {
                object docsObj = SolidWorksComHelper.Call(swApp, "GetDocuments");
                if (docsObj is Array arr)
                {
                    string target = Path.GetFullPath(fullPath);
                    foreach (object d in arr)
                    {
                        if (d == null) continue;
                        string p = SolidWorksComHelper.CallString(d, "GetPathName");
                        if (!string.IsNullOrWhiteSpace(p) &&
                            string.Equals(Path.GetFullPath(p), target, StringComparison.OrdinalIgnoreCase))
                        {
                            foundDoc = d;
                            title = SolidWorksComHelper.CallString(d, "GetTitle");
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private static int ApplyPropertyRules(
            object doc,
            int docType,
            string filePath,
            IReadOnlyList<PropertyRuleItem> rules,
            MacroRunOptions options,
            Action<string> onLog)
        {
            return EvaluatePropertyRules(doc, docType, filePath, rules, options, dryRun: false, onLog, dryRunEntries: null);
        }

        private static Dictionary<string, Dictionary<string, string>> SnapshotDocumentProperties(
            object doc,
            IReadOnlyList<string> configs)
        {
            var snapshot = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            var scopes = new List<string> { "" };
            if (configs != null)
                scopes.AddRange(configs);

            foreach (string scope in scopes.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                object propMgr = GetCustomPropertyManager(doc, scope);
                if (propMgr != null)
                {
                    object namesObj = SolidWorksComHelper.Call(propMgr, "GetNames");
                    if (namesObj is Array names)
                    {
                        foreach (object nObj in names)
                        {
                            string propName = nObj?.ToString();
                            if (string.IsNullOrWhiteSpace(propName)) continue;
                            if (TryGetPropertyRawAndResolved(propMgr, propName, out string raw, out _))
                                table[propName] = raw ?? "";
                        }
                    }
                }
                snapshot[scope] = table;
            }
            return snapshot;
        }

        private static string FormatScopeLabel(string scope) =>
            string.IsNullOrEmpty(scope) ? Loc.T("swmacro.scope.custom") : scope;

        private static string FormatActionLabel(PropertyActionType action) => action switch
        {
            PropertyActionType.SetOrAdd => Loc.T("swmacro.action.set"),
            PropertyActionType.Delete => Loc.T("swmacro.action.delete"),
            PropertyActionType.Rename => Loc.T("swmacro.action.rename"),
            PropertyActionType.SetIfEmpty => Loc.T("swmacro.action.setifempty"),
            PropertyActionType.MoveToConfigs => Loc.T("swmacro.action.movetoconfigs"),
            PropertyActionType.MoveToCustom => Loc.T("swmacro.action.movetocustom"),
            _ => action.ToString()
        };

        private static int EvaluatePropertyRules(
            object doc,
            int docType,
            string filePath,
            IReadOnlyList<PropertyRuleItem> rules,
            MacroRunOptions options,
            bool dryRun,
            Action<string> onLog,
            List<PropertyDryRunEntry> dryRunEntries)
        {
            if (rules == null || rules.Count == 0)
                throw new InvalidOperationException(Loc.T("swmacro.err.norules"));

            string fileName = Path.GetFileName(filePath);
            bool isDrawing = docType == SwDocDRAWING;
            var configs = isDrawing ? new List<string>() : GetConfigurationNames(doc);
            string activeConfig = isDrawing ? "" : GetActiveConfigurationName(doc, configs);

            // Keep an in-memory mirror so dry-run and chained rules see sequential updates accurately
            var state = SnapshotDocumentProperties(doc, configs);
            int changes = 0;

            bool TryRead(string scope, string name, out string raw)
            {
                raw = null;
                if (!state.TryGetValue(scope ?? "", out var tbl)) return false;
                return tbl.TryGetValue(name, out raw);
            }

            void WriteProp(string scope, string name, string newVal, string actionLabel, string note = "", bool isWarning = false)
            {
                string key = scope ?? "";
                if (!state.TryGetValue(key, out var tbl))
                {
                    tbl = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    state[key] = tbl;
                }
                bool existed = tbl.TryGetValue(name, out string oldVal);
                string beforeText = existed ? oldVal : Loc.T("swmacro.dryrun.absent");

                if (!existed || !string.Equals(oldVal, newVal, StringComparison.Ordinal))
                {
                    changes++;
                    if (!dryRun)
                    {
                        object propMgr = GetCustomPropertyManager(doc, key);
                        if (propMgr != null)
                        {
                            // 30 = swCustomInfoText, 1 = swCustomPropertyDeleteAndAdd
                            SolidWorksComHelper.CallInt(propMgr, "Add3", name, 30, newVal ?? "", 1);
                        }
                    }
                    tbl[name] = newVal ?? "";
                    dryRunEntries?.Add(new PropertyDryRunEntry
                    {
                        FileName = fileName,
                        FilePath = filePath,
                        Scope = FormatScopeLabel(key),
                        PropertyName = name,
                        BeforeValue = beforeText,
                        AfterValue = newVal ?? "",
                        ActionLabel = actionLabel,
                        Note = note,
                        IsWarning = isWarning
                    });
                }
            }

            void RemoveProp(string scope, string name, string actionLabel, string note = "")
            {
                string key = scope ?? "";
                if (!state.TryGetValue(key, out var tbl)) return;
                if (!tbl.TryGetValue(name, out string oldVal)) return;

                changes++;
                if (!dryRun)
                {
                    object propMgr = GetCustomPropertyManager(doc, key);
                    if (propMgr != null)
                        DeleteProperty(propMgr, name);
                }
                tbl.Remove(name);
                dryRunEntries?.Add(new PropertyDryRunEntry
                {
                    FileName = fileName,
                    FilePath = filePath,
                    Scope = FormatScopeLabel(key),
                    PropertyName = name,
                    BeforeValue = oldVal,
                    AfterValue = Loc.T("swmacro.dryrun.deleted"),
                    ActionLabel = actionLabel,
                    Note = note
                });
            }

            void RecordWarning(string scope, string name, string actionLabel, string message)
            {
                onLog?.Invoke($"[WARN] {fileName}: {message}");
                dryRunEntries?.Add(new PropertyDryRunEntry
                {
                    FileName = fileName,
                    FilePath = filePath,
                    Scope = FormatScopeLabel(scope),
                    PropertyName = name,
                    BeforeValue = "-",
                    AfterValue = "-",
                    ActionLabel = actionLabel,
                    Note = message,
                    IsWarning = true
                });
            }

            foreach (var rule in rules)
            {
                if (string.IsNullOrWhiteSpace(rule.PropertyName))
                    continue;

                string propName = rule.PropertyName.Trim();
                bool overwriteTarget = rule.OverwriteTarget || (options?.OverwritePropertyTargets ?? false);
                bool createMissing = options?.CreateMissingOnMigration ?? false;
                string actionLbl = FormatActionLabel(rule.Action);

                // Migration actions (MoveToConfigs / MoveToCustom)
                if (rule.Action == PropertyActionType.MoveToConfigs || rule.Action == PropertyActionType.MoveToCustom)
                {
                    if (isDrawing)
                    {
                        onLog?.Invoke($"[SKIP] {fileName}: {rule.Action} '{propName}' skipped (drawing has no configurations)");
                        dryRunEntries?.Add(new PropertyDryRunEntry
                        {
                            FileName = fileName,
                            FilePath = filePath,
                            Scope = Loc.T("swmacro.scope.custom"),
                            PropertyName = propName,
                            BeforeValue = "-",
                            AfterValue = "-",
                            ActionLabel = actionLbl,
                            Note = Loc.T("swmacro.dryrun.skip_drw"),
                            IsWarning = true
                        });
                        continue;
                    }

                    var targetConfigs = rule.Scope == PropertyScopeType.ActiveConfigurationOnly
                        ? (string.IsNullOrWhiteSpace(activeConfig) ? new List<string>() : new List<string> { activeConfig })
                        : configs;

                    if (targetConfigs.Count == 0)
                    {
                        RecordWarning("", propName, actionLbl, $"No configurations found for {rule.Action} '{propName}'.");
                        continue;
                    }

                    string dstName = string.IsNullOrWhiteSpace(rule.PropertyValue)
                        ? propName
                        : ExpandPlaceholders(rule.PropertyValue, filePath, activeConfig, out _).Trim();
                    if (string.IsNullOrWhiteSpace(dstName))
                        dstName = propName;
                    bool isRename = !string.Equals(propName, dstName, StringComparison.OrdinalIgnoreCase);

                    if (rule.Action == PropertyActionType.MoveToConfigs)
                    {
                        if (TryRead("", propName, out string customRaw))
                        {
                            foreach (string cfg in targetConfigs)
                            {
                                bool cfgHasDst = TryRead(cfg, dstName, out string cfgDstRaw);
                                bool cfgDstEmpty = !cfgHasDst || string.IsNullOrWhiteSpace(cfgDstRaw);

                                if (overwriteTarget || cfgDstEmpty)
                                {
                                    if (!string.IsNullOrWhiteSpace(customRaw) || !cfgHasDst)
                                    {
                                        string moveNote = isRename ? $"{propName} -> {dstName}" : Loc.T("swmacro.dryrun.from_custom");
                                        WriteProp(cfg, dstName, customRaw, actionLbl, moveNote);
                                    }
                                }
                                else
                                {
                                    onLog?.Invoke($"    [KEEP] {fileName} [{cfg}] '{dstName}' already populated ('{cfgDstRaw}'); removing shadowed Custom copy.");
                                }
                            }
                            RemoveProp("", propName, actionLbl, Loc.T("swmacro.dryrun.moved_to_cfg"));
                        }

                        // If synonym rename is configured, also normalize synonym copies already sitting inside target configurations
                        if (isRename)
                        {
                            foreach (string cfg in targetConfigs)
                            {
                                if (!TryRead(cfg, propName, out string cfgSrcRaw)) continue;
                                bool cfgHasDst = TryRead(cfg, dstName, out string cfgDstRaw);
                                bool cfgDstEmpty = !cfgHasDst || string.IsNullOrWhiteSpace(cfgDstRaw);
                                if (overwriteTarget || cfgDstEmpty)
                                {
                                    if (!string.IsNullOrWhiteSpace(cfgSrcRaw) || !cfgHasDst)
                                        WriteProp(cfg, dstName, cfgSrcRaw, actionLbl, $"{propName} -> {dstName}");
                                }
                                RemoveProp(cfg, propName, actionLbl, $"{propName} -> {dstName}");
                            }
                        }

                        // Optionally create missing target field in empty documents / configurations
                        if (createMissing)
                        {
                            foreach (string cfg in targetConfigs)
                            {
                                if (!TryRead(cfg, dstName, out _))
                                    WriteProp(cfg, dstName, "", actionLbl, Loc.T("swmacro.dryrun.created_missing"));
                            }
                        }
                    }
                    else // MoveToCustom
                    {
                        var cfgValues = new List<(string Config, string Raw)>();
                        foreach (string cfg in targetConfigs)
                        {
                            if (TryRead(cfg, propName, out string cfgRaw))
                                cfgValues.Add((cfg, cfgRaw ?? ""));
                        }

                        if (cfgValues.Count > 0)
                        {
                            var nonEmpty = cfgValues.Where(x => !string.IsNullOrWhiteSpace(x.Raw)).ToList();
                            var distinctNonEmpty = nonEmpty.Select(x => x.Raw).Distinct(StringComparer.Ordinal).ToList();

                            string chosenVal = "";
                            string chosenCfg = cfgValues[0].Config;
                            string divergenceNote = "";
                            bool diverged = false;

                            if (distinctNonEmpty.Count == 1)
                            {
                                chosenVal = distinctNonEmpty[0];
                                chosenCfg = nonEmpty[0].Config;
                            }
                            else if (distinctNonEmpty.Count > 1)
                            {
                                diverged = true;
                                var fromActive = nonEmpty.FirstOrDefault(x => string.Equals(x.Config, activeConfig, StringComparison.OrdinalIgnoreCase));
                                if (!string.IsNullOrEmpty(fromActive.Config))
                                {
                                    chosenVal = fromActive.Raw;
                                    chosenCfg = fromActive.Config;
                                }
                                else
                                {
                                    chosenVal = nonEmpty[0].Raw;
                                    chosenCfg = nonEmpty[0].Config;
                                }

                                string previewList = string.Join("; ", nonEmpty.Take(4).Select(x => $"{x.Config}='{x.Raw}'"));
                                divergenceNote = string.Format(Loc.T("swmacro.dryrun.diverged"), chosenCfg, previewList);
                                onLog?.Invoke($"[WARN] {fileName}: MoveToCustom '{propName}' differs across configs ({previewList}); using '{chosenVal}' from '{chosenCfg}'.");
                            }

                            bool custHasDst = TryRead("", dstName, out string custDstRaw);
                            bool custDstEmpty = !custHasDst || string.IsNullOrWhiteSpace(custDstRaw);

                            if (overwriteTarget || custDstEmpty)
                            {
                                string note = diverged
                                    ? divergenceNote
                                    : (isRename ? $"{propName} -> {dstName}" : Loc.T("swmacro.dryrun.from_cfg"));
                                WriteProp("", dstName, chosenVal, actionLbl, note, diverged);
                            }
                            else
                            {
                                onLog?.Invoke($"    [KEEP] {fileName} [Custom] '{dstName}' already populated ('{custDstRaw}'); removing config copies.");
                                if (diverged)
                                    RecordWarning("", dstName, actionLbl, divergenceNote);
                            }

                            foreach (var pair in cfgValues)
                                RemoveProp(pair.Config, propName, actionLbl, Loc.T("swmacro.dryrun.moved_to_custom"));
                        }

                        // Clean up renamed synonym in Custom if present
                        if (isRename && TryRead("", propName, out string custSrcRaw))
                        {
                            bool custHasDst = TryRead("", dstName, out string custDstRaw);
                            if (overwriteTarget || !custHasDst || string.IsNullOrWhiteSpace(custDstRaw))
                                WriteProp("", dstName, custSrcRaw, actionLbl, $"{propName} -> {dstName}");
                            RemoveProp("", propName, actionLbl, $"{propName} -> {dstName}");
                        }

                        // Optionally create missing target field in Custom for empty documents
                        if (createMissing && !TryRead("", dstName, out _))
                            WriteProp("", dstName, "", actionLbl, Loc.T("swmacro.dryrun.created_missing"));
                    }

                    continue;
                }

                // Standard scoped actions (SetOrAdd, SetIfEmpty, Delete, Rename)
                if (isDrawing && (rule.Scope == PropertyScopeType.AllConfigurations || rule.Scope == PropertyScopeType.ActiveConfigurationOnly))
                {
                    onLog?.Invoke($"[SKIP] {fileName}: rule '{propName}' ({rule.Scope}) skipped (drawing has no configurations)");
                    dryRunEntries?.Add(new PropertyDryRunEntry
                    {
                        FileName = fileName,
                        FilePath = filePath,
                        Scope = Loc.T("swmacro.scope.custom"),
                        PropertyName = propName,
                        BeforeValue = "-",
                        AfterValue = "-",
                        ActionLabel = actionLbl,
                        Note = Loc.T("swmacro.dryrun.skip_drw"),
                        IsWarning = true
                    });
                    continue;
                }

                var targetScopes = new List<string>();
                if (rule.Scope == PropertyScopeType.CustomOnly || rule.Scope == PropertyScopeType.BothCustomAndConfigs)
                    targetScopes.Add("");
                if (!isDrawing && (rule.Scope == PropertyScopeType.AllConfigurations || rule.Scope == PropertyScopeType.BothCustomAndConfigs))
                    targetScopes.AddRange(configs);
                if (!isDrawing && rule.Scope == PropertyScopeType.ActiveConfigurationOnly)
                {
                    if (!string.IsNullOrWhiteSpace(activeConfig))
                        targetScopes.Add(activeConfig);
                    else
                        RecordWarning("", propName, actionLbl, "No active configuration found.");
                }

                if (isDrawing && rule.Scope == PropertyScopeType.BothCustomAndConfigs)
                    onLog?.Invoke($"[INFO] {fileName}: drawing has no configurations; applying '{propName}' to Custom only.");

                foreach (string scope in targetScopes.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    switch (rule.Action)
                    {
                        case PropertyActionType.SetOrAdd:
                        {
                            string propVal = ExpandPlaceholders(rule.PropertyValue ?? "", filePath, scope, out bool missingCfg);
                            if (missingCfg)
                            {
                                RecordWarning(scope, propName, actionLbl, $"Skipped '{propName}' in Custom: template uses configuration placeholder.");
                                continue;
                            }
                            WriteProp(scope, propName, propVal, actionLbl);
                            break;
                        }

                        case PropertyActionType.SetIfEmpty:
                        {
                            if (TryRead(scope, propName, out string existing) && !string.IsNullOrWhiteSpace(existing))
                                break;
                            string propVal = ExpandPlaceholders(rule.PropertyValue ?? "", filePath, scope, out bool missingCfg);
                            if (missingCfg)
                            {
                                RecordWarning(scope, propName, actionLbl, $"Skipped '{propName}' in Custom: template uses configuration placeholder.");
                                continue;
                            }
                            WriteProp(scope, propName, propVal, actionLbl, Loc.T("swmacro.dryrun.was_empty"));
                            break;
                        }

                        case PropertyActionType.Delete:
                            RemoveProp(scope, propName, actionLbl);
                            break;

                        case PropertyActionType.Rename:
                        {
                            string newName = ExpandPlaceholders(rule.PropertyValue ?? "", filePath, scope, out bool missingCfg).Trim();
                            if (missingCfg)
                            {
                                RecordWarning(scope, propName, actionLbl, $"Skipped rename '{propName}' in Custom: template uses configuration placeholder.");
                                continue;
                            }
                            if (string.IsNullOrWhiteSpace(newName) ||
                                string.Equals(propName, newName, StringComparison.OrdinalIgnoreCase))
                                break;

                            if (TryRead(scope, propName, out string existingVal))
                            {
                                bool dstExists = TryRead(scope, newName, out string dstVal);
                                if (overwriteTarget || !dstExists || string.IsNullOrWhiteSpace(dstVal))
                                    WriteProp(scope, newName, existingVal, actionLbl, $"{propName} -> {newName}");
                                RemoveProp(scope, propName, actionLbl, $"{propName} -> {newName}");
                            }
                            break;
                        }
                    }
                }
            }

            return changes;
        }

        private static string ExpandPlaceholders(string template, string filePath, string configName, out bool missingConfigContext)
        {
            missingConfigContext = false;
            if (string.IsNullOrEmpty(template)) return "";

            string fileName = Path.GetFileNameWithoutExtension(filePath);
            string ext = Path.GetExtension(filePath);
            string fileNameExt = fileName + ext;
            string folderName = Path.GetFileName(Path.GetDirectoryName(filePath) ?? "");
            string cfg = configName ?? "";

            bool needsConfig = template.Contains("{ConfigName}", StringComparison.OrdinalIgnoreCase)
                || template.Contains("{SwMassFormula}", StringComparison.OrdinalIgnoreCase)
                || template.Contains("{SwMaterialFormula}", StringComparison.OrdinalIgnoreCase);

            if (needsConfig && string.IsNullOrEmpty(cfg))
                missingConfigContext = true;

            string massFormula = $"\"SW-Mass@@{cfg}@{fileNameExt}\"";
            string matFormula = $"\"SW-Material@@{cfg}@{fileNameExt}\"";

            return template
                .Replace("{SwFileName}", "$PRP:\"SW-File Name\"", StringComparison.OrdinalIgnoreCase)
                .Replace("{SwMassFormula}", massFormula, StringComparison.OrdinalIgnoreCase)
                .Replace("{SwMaterialFormula}", matFormula, StringComparison.OrdinalIgnoreCase)
                .Replace("{ConfigName}", cfg, StringComparison.OrdinalIgnoreCase)
                .Replace("{FileName}", fileName, StringComparison.OrdinalIgnoreCase)
                .Replace("{FileNameExt}", fileNameExt, StringComparison.OrdinalIgnoreCase)
                .Replace("{Folder}", folderName, StringComparison.OrdinalIgnoreCase)
                .Replace("{Date}", DateTime.Now.ToString("yyyy-MM-dd"), StringComparison.OrdinalIgnoreCase);
        }

        private static string GetActiveConfigurationName(object doc, IReadOnlyList<string> fallbackConfigs = null)
        {
            try
            {
                object cfgMgr = SolidWorksComHelper.Call(doc, "ConfigurationManager");
                if (cfgMgr != null)
                {
                    object activeCfg = SolidWorksComHelper.Call(cfgMgr, "ActiveConfiguration");
                    if (activeCfg != null)
                    {
                        string name = SolidWorksComHelper.CallString(activeCfg, "Name");
                        if (!string.IsNullOrWhiteSpace(name))
                            return name;
                    }
                }
            }
            catch { }

            try
            {
                object activeCfg = SolidWorksComHelper.Call(doc, "GetActiveConfiguration");
                if (activeCfg != null)
                {
                    string name = SolidWorksComHelper.CallString(activeCfg, "Name");
                    if (!string.IsNullOrWhiteSpace(name))
                        return name;
                }
            }
            catch { }

            return fallbackConfigs != null && fallbackConfigs.Count > 0 ? fallbackConfigs[0] : "";
        }

        private static object GetCustomPropertyManager(object doc, string configName)
        {
            object ext = SolidWorksComHelper.Call(doc, "Extension");
            if (ext == null) return null;
            return ext.GetType().InvokeMember(
                "CustomPropertyManager",
                BindingFlags.GetProperty,
                null,
                ext,
                new object[] { configName ?? "" });
        }

        private static List<string> GetConfigurationNames(object doc)
        {
            var list = new List<string>();
            try
            {
                object namesObj = SolidWorksComHelper.Call(doc, "GetConfigurationNames");
                if (namesObj is Array arr)
                {
                    foreach (object item in arr)
                    {
                        string s = item?.ToString();
                        if (!string.IsNullOrWhiteSpace(s))
                            list.Add(s);
                    }
                }
            }
            catch { }
            return list;
        }

        private static string GetPropertyRawValue(object propMgr, string name)
        {
            return TryGetPropertyRawAndResolved(propMgr, name, out string raw, out _) ? raw : null;
        }

        private static string GetPropertyRawAndResolved(object propMgr, string name, out string resolved)
        {
            return TryGetPropertyRawAndResolved(propMgr, name, out string raw, out resolved) ? raw : null;
        }

        private static bool TryGetPropertyRawAndResolved(object propMgr, string name, out string raw, out string resolved)
        {
            raw = null;
            resolved = "";
            try
            {
                object[] args = { name, false, "", "", false, false };
                var pmod = new ParameterModifier(6);
                pmod[2] = true;
                pmod[3] = true;
                pmod[4] = true;
                pmod[5] = true;
                object ret = propMgr.GetType().InvokeMember(
                    "Get6",
                    BindingFlags.InvokeMethod,
                    null,
                    propMgr,
                    args,
                    new[] { pmod },
                    null,
                    null);
                // 1 = swCustomInfoGetResult_NotPresent
                int status = ret != null ? Convert.ToInt32(ret) : 1;
                if (status == 1)
                    return false;
                raw = args[2]?.ToString() ?? "";
                resolved = args[3]?.ToString() ?? "";
                return true;
            }
            catch
            {
                try
                {
                    object[] args = { name, false, "", "", false };
                    var pmod = new ParameterModifier(5);
                    pmod[2] = true;
                    pmod[3] = true;
                    pmod[4] = true;
                    object ret = propMgr.GetType().InvokeMember(
                        "Get5",
                        BindingFlags.InvokeMethod,
                        null,
                        propMgr,
                        args,
                        new[] { pmod },
                        null,
                        null);
                    int status = ret != null ? Convert.ToInt32(ret) : 1;
                    if (status == 1)
                        return false;
                    raw = args[2]?.ToString() ?? "";
                    resolved = args[3]?.ToString() ?? "";
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        private static void DeleteProperty(object propMgr, string name)
        {
            try { SolidWorksComHelper.CallInt(propMgr, "Delete2", name); }
            catch
            {
                try { SolidWorksComHelper.CallInt(propMgr, "Delete", name); } catch { }
            }
        }

        private static void SaveDocSilent(object doc)
        {
            object[] args = { 1, 0, 0 }; // 1 = swSaveAsOptions_Silent
            var pmod = new ParameterModifier(3);
            pmod[1] = true;
            pmod[2] = true;
            object res = doc.GetType().InvokeMember(
                "Save3",
                BindingFlags.InvokeMethod,
                null,
                doc,
                args,
                new[] { pmod },
                null,
                null);
            bool ok = res != null && Convert.ToBoolean(res);
            if (!ok)
            {
                int err = args[1] != null ? Convert.ToInt32(args[1]) : 0;
                if (err != 0)
                    throw new InvalidOperationException($"Save3 error code {err}");
            }
        }

        private static void ExportDocument(object doc, int docType, string sourcePath, BatchExportOptions exportOpts)
        {
            if (exportOpts == null)
                throw new InvalidOperationException("Export options missing.");

            string outDir = string.IsNullOrWhiteSpace(exportOpts.OutputFolder)
                ? Path.GetDirectoryName(sourcePath)
                : exportOpts.OutputFolder;
            Directory.CreateDirectory(outDir);

            string format = (exportOpts.Format ?? "PDF").ToUpperInvariant();
            string ext = format switch
            {
                "STEP" => ".step",
                "IGES" => ".igs",
                _ => ".pdf"
            };

            if (format == "PDF" && docType != SwDocDRAWING)
                throw new InvalidOperationException(Loc.T("swmacro.err.pdfdrawingonly"));
            if ((format == "STEP" || format == "IGES") && docType == SwDocDRAWING)
                throw new InvalidOperationException(Loc.T("swmacro.err.stepmodelonly"));

            string outPath = Path.Combine(outDir, Path.GetFileNameWithoutExtension(sourcePath) + ext);
            if (!exportOpts.OverwriteExisting && File.Exists(outPath))
                return;

            object[] args = { outPath, 0, 1, 0, 0 }; // SaveAs4(NewName, CurrentVersion=0, Silent=1, out Err, out Warn)
            var pmod = new ParameterModifier(5);
            pmod[3] = true;
            pmod[4] = true;
            object res = doc.GetType().InvokeMember(
                "SaveAs4",
                BindingFlags.InvokeMethod,
                null,
                doc,
                args,
                new[] { pmod },
                null,
                null);

            bool ok = res != null && Convert.ToBoolean(res);
            if (!ok)
            {
                int err = args[3] != null ? Convert.ToInt32(args[3]) : 0;
                throw new InvalidOperationException($"SaveAs4 failed (code {err})");
            }
        }

        /// <summary>
        /// Batch-exports SolidWorks drawings, assemblies, and parts to a previous SOLIDWORKS release
        /// using IAdvancedSaveAsOptions.SaveAsPreviousVersion + ModifyItemsNameAndPath + IModelDocExtension.SaveAs3.
        /// Processes Drawings first, then Assemblies, then Parts so linked references stay intact and aren't exported twice.
        /// </summary>
        private static MacroRunResult RunSavePreviousVersionBatch(
            IReadOnlyList<MacroQueueItem> items,
            MacroRunOptions options,
            Action<MacroQueueItem, string> onItemUpdated,
            Action<string> onLog,
            Action<int, int> onProgress,
            CancellationToken ct)
        {
            var result = new MacroRunResult { Total = items?.Count ?? 0 };
            if (items == null || items.Count == 0)
                return result;

            options ??= new MacroRunOptions();
            var opts = options.SavePrevVersionOptions ?? new SavePreviousVersionOptions();

            object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(options.LaunchSwIfNotRunning);
            onLog?.Invoke(Loc.T("swmacro.log.connected"));

            int currentSwYear = DetectSolidWorksReleaseYear(swApp, out string revRaw);
            int targetYear = ResolvePreviousVersionYear(opts.TargetVersionMode, currentSwYear);
            int versionCode = SolidWorksYearToVersionCode(targetYear);

            onLog?.Invoke($"[INFO] Running SOLIDWORKS {currentSwYear} (rev {revRaw}) -> Target: SOLIDWORKS {targetYear} (code {versionCode})");

            if (currentSwYear > 0 && currentSwYear < 2024)
                throw new InvalidOperationException(string.Format(Loc.T("swmacro.prevver.err_oldsw"), currentSwYear));
            if (currentSwYear > 0 && targetYear >= currentSwYear)
                throw new InvalidOperationException(string.Format(Loc.T("swmacro.prevver.err_target"), targetYear, currentSwYear));
            if (currentSwYear > 0 && (currentSwYear - targetYear) > 2)
                onLog?.Invoke($"[WARN] SOLIDWORKS {currentSwYear} natively supports up to 2 prior versions ({currentSwYear - 1}, {currentSwYear - 2}). Attempting {targetYear} as requested.");

            string prefix = opts.Prefix ?? "";
            string suffix = opts.Suffix ?? "";
            bool hasNameChange = !string.IsNullOrEmpty(prefix) || !string.IsNullOrEmpty(suffix);

            string commonRoot = FindCommonRootDirectory(items.Select(x => x.FilePath));
            string outRoot = opts.OutputFolder?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(outRoot))
            {
                string baseDir = !string.IsNullOrWhiteSpace(commonRoot)
                    ? commonRoot
                    : Path.GetDirectoryName(items[0].FilePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                outRoot = Path.Combine(baseDir, $"SW_{targetYear}");
            }
            outRoot = Path.GetFullPath(outRoot);
            Directory.CreateDirectory(outRoot);
            onLog?.Invoke($"[INFO] Output folder: {outRoot}");

            // Smart order: Drawings (.SLDDRW) -> Assemblies (.SLDASM) -> Parts (.SLDPRT)
            var ordered = items
                .OrderBy(x => GetDocTypeFromPath(x.FilePath) switch
                {
                    SwDocDRAWING => 0,
                    SwDocASSEMBLY => 1,
                    SwDocPART => 2,
                    _ => 3
                })
                .ToList();

            for (int i = 0; i < ordered.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var item = ordered[i];
                onProgress?.Invoke(i, ordered.Count);

                int docType = GetDocTypeFromPath(item.FilePath);
                if (docType == 0)
                {
                    result.Skipped++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.skipped"));
                    onLog?.Invoke($"[SKIP] {item.FileName}");
                    continue;
                }

                if (!File.Exists(item.FilePath))
                {
                    result.Failed++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.notfound"));
                    onLog?.Invoke($"[ERR] {item.FileName}: file not found");
                    continue;
                }

                string srcFull = Path.GetFullPath(item.FilePath);
                string srcDir = Path.GetDirectoryName(srcFull) ?? "";
                string targetDir = ResolvePreviousVersionTargetDir(srcDir, commonRoot, outRoot, opts.PreserveSubfolders, targetYear, hasNameChange);
                string targetName = prefix + Path.GetFileNameWithoutExtension(srcFull) + suffix + Path.GetExtension(srcFull);
                string targetFull = Path.Combine(targetDir, targetName);

                if (opts.SkipExisting && File.Exists(targetFull))
                {
                    result.Skipped++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.prevver.status_exists"));
                    onLog?.Invoke($"[SKIP] {item.FileName} -> already exported ({targetName})");
                    continue;
                }

                bool wasAlreadyOpen = false;
                string title = "";
                try
                {
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.running"));

                    wasAlreadyOpen = IsDocumentOpen(swApp, srcFull, out object doc, out title);
                    if (doc == null)
                    {
                        doc = SolidWorksComHelper.OpenDoc6(swApp, srcFull, docType, out int openErr);
                        if (doc == null)
                            throw new InvalidOperationException($"OpenDoc6 failed (code {openErr})");
                        title = SolidWorksComHelper.CallString(doc, "GetTitle");
                    }

                    SolidWorksComHelper.ActivateDoc(swApp, title);

                    int refSavedCount = SaveSingleDocumentToPreviousVersion(
                        doc,
                        srcFull,
                        targetDir,
                        targetName,
                        commonRoot,
                        outRoot,
                        versionCode,
                        targetYear,
                        opts,
                        onLog);

                    result.Succeeded++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.ok"));
                    onLog?.Invoke(refSavedCount > 1
                        ? $"[OK] {item.FileName} -> SW {targetYear} ({refSavedCount} files incl. refs)"
                        : $"[OK] {item.FileName} -> SW {targetYear}");
                }
                catch (Exception ex)
                {
                    Exception root = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                    string errText = root is COMException cex
                        ? $"{root.Message} (0x{cex.HResult:X8})"
                        : root.Message;
                    result.Failed++;
                    onItemUpdated?.Invoke(item, Loc.T("swmacro.status.error") + ": " + errText);
                    onLog?.Invoke($"[ERR] {item.FileName}: {errText}");
                }
                finally
                {
                    if (!wasAlreadyOpen && options.CloseOpenedDocs && !string.IsNullOrWhiteSpace(title))
                    {
                        try { SolidWorksComHelper.Call(swApp, "CloseDoc", title); } catch { }
                    }
                }
            }

            onProgress?.Invoke(ordered.Count, ordered.Count);
            return result;
        }

        private static int SaveSingleDocumentToPreviousVersion(
            object doc,
            string sourceFullPath,
            string targetDir,
            string targetFileName,
            string commonRoot,
            string outRoot,
            int versionCode,
            int targetYear,
            SavePreviousVersionOptions opts,
            Action<string> onLog)
        {
            Directory.CreateDirectory(targetDir);
            string targetFullPath = Path.Combine(targetDir, targetFileName);

            object ext = SolidWorksComHelper.Call(doc, "Extension");
            if (ext == null)
                throw new InvalidOperationException("IModelDoc2.Extension is unavailable.");

            // swSaveWithReferencesOptions_e: 0 = None, 1 = IncludeVirtualComponents, 2 = IncludeToolBoxParts
            int refFlags = 0;
            if (opts.IncludeReferences)
            {
                refFlags |= 1;
                if (opts.IncludeToolbox)
                    refFlags |= 2;
            }

            object advOpts = ext.GetType().InvokeMember(
                "GetAdvancedSaveAsOptions",
                BindingFlags.InvokeMethod,
                null,
                ext,
                new object[] { refFlags });
            if (advOpts == null)
                throw new InvalidOperationException("GetAdvancedSaveAsOptions returned null (requires SOLIDWORKS 2020+).");

            SolidWorksComHelper.SetProp(advOpts, "SaveAllAsCopy", true);
            SolidWorksComHelper.SetProp(advOpts, "SaveAsPreviousVersion", versionCode);

            static object[] FetchItemsNameAndPath(object adv)
            {
                object[] args = { null, null, null };
                var mod = new ParameterModifier(3);
                mod[0] = true;
                mod[1] = true;
                mod[2] = true;
                adv.GetType().InvokeMember(
                    "GetItemsNameAndPath",
                    BindingFlags.InvokeMethod,
                    null,
                    adv,
                    args,
                    new[] { mod },
                    null,
                    null);
                return args;
            }

            // Initialize items list before SetPrefixSuffixToAll (matches official SolidWorks API sequence)
            object[] getArgs = FetchItemsNameAndPath(advOpts);

            string prefix = opts.Prefix ?? "";
            string suffix = opts.Suffix ?? "";
            bool hasNameChange = !string.IsNullOrEmpty(prefix) || !string.IsNullOrEmpty(suffix);
            if (hasNameChange)
            {
                SolidWorksComHelper.Call(advOpts, "SetPrefixSuffixToAll", prefix, suffix);
                getArgs = FetchItemsNameAndPath(advOpts);
            }

            int itemCount = 1;
            if (getArgs[0] is Array idsArr && idsArr.Length > 0 &&
                getArgs[1] is Array namesArr && getArgs[2] is Array pathsArr)
            {
                int n = Math.Min(idsArr.Length, Math.Min(namesArr.Length, pathsArr.Length));
                itemCount = n;

                // Preserve exact SAFEARRAY element types returned by SolidWorks (typically int[] + string[] + string[])
                var typedIds = new int[n];
                var typedNames = new string[n];
                var typedPaths = new string[n];

                for (int k = 0; k < n; k++)
                {
                    typedIds[k] = Convert.ToInt32(idsArr.GetValue(k));
                    string origName = namesArr.GetValue(k)?.ToString() ?? "";
                    string origDir = pathsArr.GetValue(k)?.ToString() ?? "";

                    static string CleanDir(string d) => d.Length > 3 ? d.TrimEnd('\\', '/') : d;

                    if (k == 0)
                    {
                        typedNames[k] = targetFileName;
                        typedPaths[k] = CleanDir(targetDir);
                    }
                    else
                    {
                        string refTargetDir = ResolvePreviousVersionTargetDir(
                            origDir,
                            commonRoot,
                            outRoot,
                            opts.PreserveSubfolders,
                            targetYear,
                            hasNameChange);
                        Directory.CreateDirectory(refTargetDir);
                        typedNames[k] = origName;
                        typedPaths[k] = CleanDir(refTargetDir);
                    }

                    // Also update the original COM-returned arrays in-place when lengths match
                    if (k < namesArr.Length) namesArr.SetValue(typedNames[k], k);
                    if (k < pathsArr.Length) pathsArr.SetValue(typedPaths[k], k);
                }

                // Prefer passing back the exact COM-returned array objects first, then typed int[]/string[] fallback
                int modStatus = SolidWorksComHelper.CallInt(advOpts, "ModifyItemsNameAndPath", idsArr, namesArr, pathsArr);
                if (modStatus != 0)
                    modStatus = SolidWorksComHelper.CallInt(advOpts, "ModifyItemsNameAndPath", typedIds, typedNames, typedPaths);
                if (modStatus != 0)
                    onLog?.Invoke($"    [WARN] ModifyItemsNameAndPath returned code {modStatus} (n={n}, types={idsArr.GetType().Name}/{namesArr.GetType().Name}/{pathsArr.GetType().Name})");
            }

            // SaveAs3(Name, Version=0, Options=Silent|Copy, ExportData=Nothing(IDispatch), AdvOpts(IDispatch), out Err, out Warn)
            // DispatchWrapper(null) marshals as VT_DISPATCH (null IDispatch*) instead of VT_EMPTY, preventing DISP_E_TYPEMISMATCH
            int saveFlags = 1 | 2; // swSaveAsOptions_Silent (1) | swSaveAsOptions_Copy (2)
            object[] saveArgs =
            {
                targetFullPath,
                0,
                saveFlags,
                new DispatchWrapper(null),
                new DispatchWrapper(advOpts),
                0,
                0
            };
            var saveMod = new ParameterModifier(7);
            saveMod[5] = true;
            saveMod[6] = true;
            object saveRes = ext.GetType().InvokeMember(
                "SaveAs3",
                BindingFlags.InvokeMethod,
                null,
                ext,
                saveArgs,
                new[] { saveMod },
                null,
                null);

            bool ok = saveRes != null && Convert.ToBoolean(saveRes);
            int errs = saveArgs[5] != null ? Convert.ToInt32(saveArgs[5]) : 0;
            int warns = saveArgs[6] != null ? Convert.ToInt32(saveArgs[6]) : 0;

            if (warns != 0)
                onLog?.Invoke($"    [WARN] SaveAs3 warnings ({warns}): {DescribeSaveWarnings(warns)}");

            if (!ok)
                throw new InvalidOperationException($"SaveAs3 failed (code {errs}): {DescribeSaveErrors(errs)}");

            return itemCount;
        }

        private static int DetectSolidWorksReleaseYear(object swApp, out string rawRevision)
        {
            rawRevision = "";
            try
            {
                rawRevision = SolidWorksComHelper.CallString(swApp, "RevisionNumber") ?? "";
                string first = rawRevision.Split('.')[0];
                if (int.TryParse(first, out int major) && major >= 10)
                    return 1992 + major; // e.g., 32 -> 2024, 33 -> 2025, 34 -> 2026
            }
            catch { }
            return 0;
        }

        private static int ResolvePreviousVersionYear(int modeOrYear, int currentSwYear)
        {
            if (modeOrYear >= 2012)
                return modeOrYear;
            int baseYear = currentSwYear >= 2024 ? currentSwYear : DateTime.Now.Year;
            return modeOrYear == 1 ? baseYear - 2 : baseYear - 1;
        }

        /// <summary>
        /// Converts a SOLIDWORKS release year (2012+) to the official ISldWorks::VersionHistory integer code
        /// expected by IAdvancedSaveAsOptions.SaveAsPreviousVersion (e.g., 2024 -> 17000, 2025 -> 18000, 2026 -> 19000).
        /// </summary>
        private static int SolidWorksYearToVersionCode(int year)
        {
            if (year >= 2012)
                return 5000 + (year - 2012) * 1000;
            return 5000;
        }

        private static string FindCommonRootDirectory(IEnumerable<string> filePaths)
        {
            var dirs = filePaths
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => Path.GetDirectoryName(Path.GetFullPath(p)) ?? "")
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (dirs.Count == 0) return "";
            if (dirs.Count == 1) return dirs[0];

            string[] firstParts = dirs[0].Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            int commonLen = firstParts.Length;
            foreach (string dir in dirs.Skip(1))
            {
                string[] parts = dir.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                commonLen = Math.Min(commonLen, parts.Length);
                int i = 0;
                while (i < commonLen && string.Equals(firstParts[i], parts[i], StringComparison.OrdinalIgnoreCase))
                    i++;
                commonLen = i;
            }
            if (commonLen <= 0) return "";
            string combined = string.Join(Path.DirectorySeparatorChar.ToString(), firstParts.Take(commonLen));
            if (combined.EndsWith(":", StringComparison.Ordinal))
                combined += Path.DirectorySeparatorChar;
            return combined;
        }

        private static string ResolvePreviousVersionTargetDir(
            string sourceDir,
            string commonRoot,
            string outRoot,
            bool preserveSubfolders,
            int targetYear,
            bool hasNameChange)
        {
            string targetDir = outRoot;
            if (preserveSubfolders &&
                !string.IsNullOrWhiteSpace(sourceDir) &&
                !string.IsNullOrWhiteSpace(commonRoot))
            {
                try
                {
                    string fullSrc = Path.GetFullPath(sourceDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    string fullRoot = Path.GetFullPath(commonRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (fullSrc.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    {
                        string rel = fullSrc.Substring(fullRoot.Length + 1);
                        if (!string.IsNullOrWhiteSpace(rel))
                            targetDir = Path.Combine(outRoot, rel);
                    }
                }
                catch { }
            }

            // Never allow saving previous version back onto the identical path & filename
            if (!hasNameChange && !string.IsNullOrWhiteSpace(sourceDir))
            {
                try
                {
                    string normTarget = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    string normSrc = Path.GetFullPath(sourceDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (string.Equals(normTarget, normSrc, StringComparison.OrdinalIgnoreCase))
                        targetDir = Path.Combine(targetDir, $"SW_{targetYear}");
                }
                catch { }
            }

            return targetDir;
        }

        private static string DescribeSaveErrors(int errMask)
        {
            if (errMask == 0) return "None";
            var parts = new List<string>();
            if ((errMask & 1) != 0) parts.Add("GenericSaveError");
            if ((errMask & 2) != 0) parts.Add("ReadOnly");
            if ((errMask & 4) != 0) parts.Add("FileNameEmpty");
            if ((errMask & 16) != 0) parts.Add("FileLock");
            if ((errMask & 32) != 0) parts.Add("FormatNotAvailable");
            if ((errMask & 64) != 0) parts.Add("RebuildError");
            if ((errMask & 128) != 0) parts.Add("DoNotOverwrite");
            if ((errMask & 256) != 0) parts.Add("InvalidExtension");
            if ((errMask & 2048) != 0) parts.Add("PathTooLong");
            if ((errMask & 4096) != 0) parts.Add("NotSupported (incompatible newer features, unsupported target version, or active subscription required)");
            if ((errMask & 8192) != 0) parts.Add("RequiresSavingReferences");
            if ((errMask & 16384) != 0) parts.Add("DetachedDrawingsNotSupported");
            return parts.Count > 0 ? string.Join(", ", parts) : $"Code {errMask}";
        }

        private static string DescribeSaveWarnings(int warnMask)
        {
            if (warnMask == 0) return "None";
            var parts = new List<string>();
            if ((warnMask & 1) != 0) parts.Add("RebuildError");
            if ((warnMask & 2) != 0) parts.Add("NeedsRebuild");
            if ((warnMask & 4) != 0) parts.Add("ViewsNeedUpdate");
            if ((warnMask & 512) != 0) parts.Add("MissingOLEObjects");
            if ((warnMask & 1024) != 0) parts.Add("OpenedViewOnly");
            return parts.Count > 0 ? string.Join(", ", parts) : $"Code {warnMask}";
        }

        private static void ApplySheetMetalThicknessAndRadius(object doc, SheetMetalReplaceOptions opts)
        {
            if (opts == null || (!opts.NewThicknessMm.HasValue && !opts.NewBendRadiusMm.HasValue))
                throw new InvalidOperationException(Loc.T("swmacro.sheetmetal.err_empty"));

            bool modified = false;
            object feat = SolidWorksComHelper.Call(doc, "FirstFeature");
            while (feat != null)
            {
                string typeName = SolidWorksComHelper.CallString(feat, "GetTypeName2");
                if (string.Equals(typeName, "SheetMetal", StringComparison.OrdinalIgnoreCase))
                {
                    object def = SolidWorksComHelper.Call(feat, "GetDefinition");
                    if (def != null)
                    {
                        double curThickMm = Convert.ToDouble(SolidWorksComHelper.Call(def, "Thickness")) * 1000.0;
                        if (opts.FilterOldThicknessMm.HasValue &&
                            Math.Abs(curThickMm - opts.FilterOldThicknessMm.Value) > 0.05)
                        {
                            return; // Thickness filter did not match
                        }

                        if (opts.NewThicknessMm.HasValue && opts.NewThicknessMm.Value > 0)
                            SolidWorksComHelper.SetProp(def, "Thickness", opts.NewThicknessMm.Value / 1000.0);

                        if (opts.NewBendRadiusMm.HasValue && opts.NewBendRadiusMm.Value >= 0)
                            SolidWorksComHelper.SetProp(def, "BendRadius", opts.NewBendRadiusMm.Value / 1000.0);

                        SolidWorksComHelper.CallBool(feat, "ModifyDefinition", def, doc, null);
                        modified = true;
                        break;
                    }
                }
                feat = SolidWorksComHelper.Call(feat, "GetNextFeature");
            }

            if (!modified)
                throw new InvalidOperationException(Loc.T("swmacro.sheetmetal.err_nofeat"));
        }

        private static void ReplaceSheetFormat(object doc, ReplaceSheetFormatOptions opts, Action<string> onLog)
        {
            if (opts == null || string.IsNullOrWhiteSpace(opts.TemplatePath) || !File.Exists(opts.TemplatePath))
                throw new FileNotFoundException(Loc.T("swmacro.sheetfmt.err_notpl"));

            var sheetNames = new List<string>();
            if (opts.AllSheets)
            {
                if (SolidWorksComHelper.Call(doc, "GetSheetNames") is Array arr)
                {
                    foreach (object s in arr)
                        if (s != null) sheetNames.Add(s.ToString());
                }
            }
            else
            {
                object curSheet = SolidWorksComHelper.Call(doc, "GetCurrentSheet");
                if (curSheet != null)
                    sheetNames.Add(SolidWorksComHelper.CallString(curSheet, "GetName"));
            }

            foreach (string sheetName in sheetNames)
            {
                if (string.IsNullOrWhiteSpace(sheetName)) continue;
                SolidWorksComHelper.CallBool(doc, "ActivateSheet", sheetName);
                object sheet = SolidWorksComHelper.Call(doc, "GetCurrentSheet");
                if (sheet == null) continue;

                double[] props = null;
                if (SolidWorksComHelper.Call(sheet, "GetProperties2") is Array pArr && pArr.Length >= 7)
                {
                    props = new double[pArr.Length];
                    for (int i = 0; i < pArr.Length; i++)
                        props[i] = Convert.ToDouble(pArr.GetValue(i));
                }

                int paperSize = props != null ? (int)props[0] : 12;
                double scale1 = props != null && props[2] > 0 ? props[2] : 1.0;
                double scale2 = props != null && props[3] > 0 ? props[3] : 1.0;
                bool firstAngle = props == null || props[4] != 0;
                double width = props != null && props[5] > 0 ? props[5] : 0.297;
                double height = props != null && props[6] > 0 ? props[6] : 0.210;

                // 12 = swDwgTemplateCustom
                SolidWorksComHelper.CallBool(doc, "SetupSheet5",
                    sheetName, paperSize, 12, scale1, scale2, firstAngle,
                    opts.TemplatePath, width, height, "Default", false);

                try { SolidWorksComHelper.Call(doc, "EditSheet"); } catch { }
                onLog?.Invoke($"    sheet [{sheetName}] format updated");
            }
        }

        private static int FindAndReplaceNotes(object doc, FindReplaceNotesOptions opts)
        {
            if (opts == null || string.IsNullOrEmpty(opts.FindText))
                throw new InvalidOperationException(Loc.T("swmacro.findnotes.err_empty"));

            var comparison = opts.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int totalReplaced = 0;

            var sheetNames = new List<string>();
            if (SolidWorksComHelper.Call(doc, "GetSheetNames") is Array arr)
            {
                foreach (object s in arr)
                    if (s != null) sheetNames.Add(s.ToString());
            }

            foreach (string sheetName in sheetNames)
            {
                SolidWorksComHelper.CallBool(doc, "ActivateSheet", sheetName);
                totalReplaced += ReplaceNotesInActiveSheetViews(doc, opts.FindText, opts.ReplaceText ?? "", comparison);

                if (opts.IncludeSheetFormat)
                {
                    try
                    {
                        SolidWorksComHelper.Call(doc, "EditTemplate");
                        totalReplaced += ReplaceNotesInActiveSheetViews(doc, opts.FindText, opts.ReplaceText ?? "", comparison);
                    }
                    catch { }
                    finally
                    {
                        try { SolidWorksComHelper.Call(doc, "EditSheet"); } catch { }
                    }
                }
            }

            return totalReplaced;
        }

        private static int ReplaceNotesInActiveSheetViews(object doc, string find, string replace, StringComparison comparison)
        {
            int count = 0;
            object view = SolidWorksComHelper.Call(doc, "GetFirstView");
            while (view != null)
            {
                object note = SolidWorksComHelper.Call(view, "GetFirstNote");
                while (note != null)
                {
                    string txt = SolidWorksComHelper.CallString(note, "GetText");
                    if (!string.IsNullOrEmpty(txt) && txt.Contains(find, comparison))
                    {
                        string updated = txt.Replace(find, replace, comparison);
                        if (!string.Equals(txt, updated, StringComparison.Ordinal))
                        {
                            SolidWorksComHelper.CallBool(note, "SetText", updated);
                            count++;
                        }
                    }
                    note = SolidWorksComHelper.Call(note, "GetNext");
                }
                view = SolidWorksComHelper.Call(view, "GetNextView");
            }
            return count;
        }

        private static void HideSketchesAndPlanes(object doc, HideEntitiesOptions opts)
        {
            if (opts == null) return;
            object ext = SolidWorksComHelper.Call(doc, "Extension");

            // Document view toggles (verified swUserPreferenceToggle_e values)
            if (ext != null)
            {
                if (opts.HideSketches)
                    try { SolidWorksComHelper.CallBool(ext, "SetUserPreferenceToggle", 196, 0, false); } catch { } // swDisplaySketches
                if (opts.HidePlanes)
                    try { SolidWorksComHelper.CallBool(ext, "SetUserPreferenceToggle", 5, 0, false); } catch { }   // swDisplayPlanes
                if (opts.HideAxesAndPoints)
                {
                    try { SolidWorksComHelper.CallBool(ext, "SetUserPreferenceToggle", 4, 0, false); } catch { }   // swDisplayAxes
                    try { SolidWorksComHelper.CallBool(ext, "SetUserPreferenceToggle", 6, 0, false); } catch { }   // swDisplayOrigins
                    try { SolidWorksComHelper.CallBool(ext, "SetUserPreferenceToggle", 13, 0, false); } catch { }  // swDisplayCoordSystems
                }
            }

            // Also blank individual unabsorbed sketches / reference geometry features
            try { SolidWorksComHelper.Call(doc, "ClearSelection2", true); } catch { }
            object feat = SolidWorksComHelper.Call(doc, "FirstFeature");
            while (feat != null)
            {
                string t = SolidWorksComHelper.CallString(feat, "GetTypeName2");
                bool isSketch = t == "ProfileFeature" || t == "3DProfileFeature" || t == "3DSplineCurve";
                bool isPlane = t == "RefPlane";
                bool isAxisOrPt = t == "RefAxis" || t == "RefPoint" || t == "CoordSys";

                if ((opts.HideSketches && isSketch) || (opts.HidePlanes && isPlane) || (opts.HideAxesAndPoints && isAxisOrPt))
                {
                    try
                    {
                        SolidWorksComHelper.CallBool(feat, "Select2", false, 0);
                        if (isSketch) SolidWorksComHelper.Call(doc, "BlankSketch");
                        else SolidWorksComHelper.Call(doc, "BlankRefGeom");
                        SolidWorksComHelper.Call(doc, "ClearSelection2", true);
                    }
                    catch { }
                }
                feat = SolidWorksComHelper.Call(feat, "GetNextFeature");
            }
        }

        private static void OptimizeImageQuality(object doc, ImageQualityOptions opts)
        {
            if (opts == null) return;
            object ext = SolidWorksComHelper.Call(doc, "Extension");
            if (ext == null) return;

            // swImageQualitySaveTesselationWithPartDoc = 255
            try { SolidWorksComHelper.CallBool(ext, "SetUserPreferenceToggle", 255, 0, !opts.DisableSaveTessellation); } catch { }

            // swImageQualityShaded = 44 (1=Coarse, 2=Fine, 3=Custom)
            // swImageQualityWireframe = 45 (1=Optimal, 2=Custom), swImageQualityWireframeValue = 46 (1..100)
            // swImageQualityShadedDeviation = 32
            double factor = opts.PresetLevel switch
            {
                0 => 0.75, // Fast / coarse (higher deviation -> fewer triangles)
                1 => 0.40, // Balanced
                _ => 0.15  // High quality (smaller deviation)
            };
            int wfVal = opts.PresetLevel switch
            {
                0 => 20,
                1 => 50,
                _ => 80
            };

            try
            {
                SolidWorksComHelper.CallBool(ext, "SetUserPreferenceInteger", 44, 0, 3); // Custom shaded
                object[] rangeArgs = { 32, 0, 0.0, 0.0 };
                var pmod = new ParameterModifier(4);
                pmod[2] = true;
                pmod[3] = true;
                ext.GetType().InvokeMember("GetUserPreferenceDoubleValueRange", BindingFlags.InvokeMethod, null, ext, rangeArgs, new[] { pmod }, null, null);
                double minDev = Convert.ToDouble(rangeArgs[2]);
                double maxDev = Convert.ToDouble(rangeArgs[3]);
                if (maxDev > minDev)
                {
                    double targetDev = minDev + (maxDev - minDev) * factor;
                    SolidWorksComHelper.CallBool(ext, "SetUserPreferenceDouble", 32, 0, targetDev);
                }
            }
            catch
            {
                try { SolidWorksComHelper.CallBool(ext, "SetUserPreferenceInteger", 44, 0, opts.PresetLevel == 0 ? 1 : 2); } catch { }
            }

            try
            {
                SolidWorksComHelper.CallBool(ext, "SetUserPreferenceInteger", 45, 0, 2); // Custom wireframe
                SolidWorksComHelper.CallBool(ext, "SetUserPreferenceInteger", 46, 0, wfVal);
            }
            catch { }
        }

        private static void WriteMassAndBoundingBox(object doc, int docType, MassAndBBoxOptions opts, Action<string> onLog)
        {
            if (opts == null) return;
            object propMgr = GetCustomPropertyManager(doc, "");
            if (propMgr == null) return;

            if (opts.WriteMass && !string.IsNullOrWhiteSpace(opts.MassPropName))
            {
                if (opts.MassAsFormula)
                {
                    SolidWorksComHelper.CallInt(propMgr, "Add3", opts.MassPropName.Trim(), 30, "\"SW-Mass\"", 1);
                }
                else
                {
                    object ext = SolidWorksComHelper.Call(doc, "Extension");
                    object mp = ext != null ? SolidWorksComHelper.Call(ext, "CreateMassProperty") : null;
                    double massKg = mp != null ? Convert.ToDouble(SolidWorksComHelper.Call(mp, "Mass")) : 0.0;
                    SolidWorksComHelper.CallInt(propMgr, "Add3", opts.MassPropName.Trim(), 30, massKg.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), 1);
                }
            }

            if (opts.WriteBBox || opts.WriteSeparateDims)
            {
                object boxObj = docType == SwDocPART
                    ? SolidWorksComHelper.Call(doc, "GetPartBox", true)
                    : SolidWorksComHelper.Call(doc, "GetBox", 0);

                if (boxObj is Array arr && arr.Length >= 6)
                {
                    double dx = Math.Abs(Convert.ToDouble(arr.GetValue(3)) - Convert.ToDouble(arr.GetValue(0))) * 1000.0;
                    double dy = Math.Abs(Convert.ToDouble(arr.GetValue(4)) - Convert.ToDouble(arr.GetValue(1))) * 1000.0;
                    double dz = Math.Abs(Convert.ToDouble(arr.GetValue(5)) - Convert.ToDouble(arr.GetValue(2))) * 1000.0;
                    var dims = new[] { Math.Round(dx, 1), Math.Round(dy, 1), Math.Round(dz, 1) };
                    Array.Sort(dims);
                    Array.Reverse(dims); // L >= W >= H

                    string bboxStr = $"{dims[0]:0.#}×{dims[1]:0.#}×{dims[2]:0.#}";
                    if (opts.WriteBBox && !string.IsNullOrWhiteSpace(opts.BBoxPropName))
                        SolidWorksComHelper.CallInt(propMgr, "Add3", opts.BBoxPropName.Trim(), 30, bboxStr, 1);

                    if (opts.WriteSeparateDims)
                    {
                        if (!string.IsNullOrWhiteSpace(opts.DimLPropName))
                            SolidWorksComHelper.CallInt(propMgr, "Add3", opts.DimLPropName.Trim(), 30, dims[0].ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), 1);
                        if (!string.IsNullOrWhiteSpace(opts.DimWPropName))
                            SolidWorksComHelper.CallInt(propMgr, "Add3", opts.DimWPropName.Trim(), 30, dims[1].ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), 1);
                        if (!string.IsNullOrWhiteSpace(opts.DimHPropName))
                            SolidWorksComHelper.CallInt(propMgr, "Add3", opts.DimHPropName.Trim(), 30, dims[2].ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), 1);
                    }
                    onLog?.Invoke(Loc.T("cs.x0002", bboxStr));
                }
            }
        }

        private static void RunMatesTool(object doc, MatesToolOptions opts, Action<string> onLog)
        {
            if (opts == null) return;
            try { SolidWorksComHelper.Call(doc, "ClearSelection2", true); } catch { }

            if (opts.Mode == MatesActionMode.FixAll || opts.Mode == MatesActionMode.FloatAll)
            {
                object compsObj = SolidWorksComHelper.Call(doc, "GetComponents", true); // top-level components
                int count = 0;
                if (compsObj is Array comps)
                {
                    foreach (object comp in comps)
                    {
                        if (comp == null) continue;
                        try
                        {
                            SolidWorksComHelper.CallBool(comp, "Select4", true, null, false);
                            count++;
                        }
                        catch { }
                    }
                }
                if (count > 0)
                {
                    if (opts.Mode == MatesActionMode.FixAll)
                        SolidWorksComHelper.Call(doc, "FixComponent");
                    else
                        SolidWorksComHelper.Call(doc, "UnfixComponent");
                    SolidWorksComHelper.Call(doc, "ClearSelection2", true);
                }
                onLog?.Invoke($"    {(opts.Mode == MatesActionMode.FixAll ? "Fixed" : "Floated")} {count} component(s)");
            }
            else if (opts.Mode == MatesActionMode.DeleteBrokenMates)
            {
                int deleted = 0;
                object feat = SolidWorksComHelper.Call(doc, "FirstFeature");
                while (feat != null)
                {
                    string t = SolidWorksComHelper.CallString(feat, "GetTypeName2");
                    if (string.Equals(t, "MateGroup", StringComparison.OrdinalIgnoreCase))
                    {
                        var toDelete = new List<object>();
                        object sub = SolidWorksComHelper.Call(feat, "GetFirstSubFeature");
                        while (sub != null)
                        {
                            try
                            {
                                object[] errArgs = { false };
                                var pmod = new ParameterModifier(1);
                                pmod[0] = true;
                                object errObj = sub.GetType().InvokeMember("GetErrorCode2", BindingFlags.InvokeMethod, null, sub, errArgs, new[] { pmod }, null, null);
                                int errCode = errObj != null ? Convert.ToInt32(errObj) : 0;
                                if (errCode != 0)
                                    toDelete.Add(sub);
                            }
                            catch { }
                            sub = SolidWorksComHelper.Call(sub, "GetNextSubFeature");
                        }

                        foreach (object broken in toDelete)
                        {
                            try
                            {
                                SolidWorksComHelper.Call(doc, "ClearSelection2", true);
                                SolidWorksComHelper.CallBool(broken, "Select2", false, 0);
                                object ext = SolidWorksComHelper.Call(doc, "Extension");
                                if (ext != null)
                                    SolidWorksComHelper.CallBool(ext, "DeleteSelection2", 0);
                                deleted++;
                            }
                            catch { }
                        }
                        break;
                    }
                    feat = SolidWorksComHelper.Call(feat, "GetNextFeature");
                }
                onLog?.Invoke($"    Deleted {deleted} broken mate(s)");
            }
        }

        private static void RunComponentCount(object doc, string asmPath, ComponentCountOptions opts, Action<string> onLog)
        {
            object compsObj = SolidWorksComHelper.Call(doc, "GetComponents", false);
            var counts = new Dictionary<string, (string Name, string Config, string Type, int Qty)>(StringComparer.OrdinalIgnoreCase);

            if (compsObj is Array comps)
            {
                foreach (object comp in comps)
                {
                    if (comp == null) continue;
                    try
                    {
                        // Skip suppressed (0 = swComponentSuppressed)
                        int supp = SolidWorksComHelper.CallInt(comp, "GetSuppression2");
                        if (supp == 0) continue;

                        string path = SolidWorksComHelper.CallString(comp, "GetPathName");
                        if (string.IsNullOrWhiteSpace(path)) continue;
                        string ext = Path.GetExtension(path).ToLowerInvariant();
                        if (ext == ".sldasm" && opts != null && !opts.IncludeSubassemblies)
                            continue;

                        string cfg = SolidWorksComHelper.CallString(comp, "ReferencedConfiguration");
                        string key = $"{path}|{cfg}";
                        if (counts.TryGetValue(key, out var existing))
                            counts[key] = (existing.Name, existing.Config, existing.Type, existing.Qty + 1);
                        else
                            counts[key] = (Path.GetFileNameWithoutExtension(path), cfg, GetDocTypeLabel(path), 1);
                    }
                    catch { }
                }
            }

            var ordered = counts.Values.OrderByDescending(v => v.Qty).ThenBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ToList();
            int totalInstances = ordered.Sum(x => x.Qty);
            onLog?.Invoke($"    BOM: {ordered.Count} unique items, {totalInstances} total instances");
            foreach (var row in ordered)
                onLog?.Invoke($"      {row.Qty,4}x  [{row.Type}] {row.Name} ({row.Config})");

            string csvPath = opts?.ExportCsvPath?.Trim();
            if (string.IsNullOrWhiteSpace(csvPath))
                csvPath = Path.Combine(Path.GetDirectoryName(asmPath) ?? "", Path.GetFileNameWithoutExtension(asmPath) + "_BOM.csv");

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Qty;Type;Name;Configuration");
            foreach (var row in ordered)
                sb.AppendLine($"{row.Qty};{row.Type};{row.Name};{row.Config}");
            File.WriteAllText(csvPath, sb.ToString(), new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            onLog?.Invoke($"    CSV saved: {csvPath}");
        }

        private static MacroRunResult RunDeleteEmptyFolders(
            DeleteEmptyFoldersOptions opts,
            Action<string> onLog,
            Action<int, int> onProgress,
            CancellationToken ct)
        {
            var result = new MacroRunResult();
            if (opts == null || string.IsNullOrWhiteSpace(opts.RootFolder) || !Directory.Exists(opts.RootFolder))
                throw new DirectoryNotFoundException(Loc.T("drwcheck.err.folder"));

            // Bottom-up directory list (deepest first)
            var dirs = Directory.GetDirectories(opts.RootFolder, "*", SearchOption.AllDirectories)
                .OrderByDescending(d => d.Length)
                .ToList();

            result.Total = dirs.Count;
            for (int i = 0; i < dirs.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                onProgress?.Invoke(i, dirs.Count);
                string dir = dirs[i];
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    bool hasSubdirs = Directory.EnumerateDirectories(dir).Any();
                    if (hasSubdirs) { result.Skipped++; continue; }

                    var files = Directory.EnumerateFiles(dir).ToList();
                    bool onlyTemp = files.All(f => Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal));
                    if (files.Count == 0 || (opts.IgnoreSwTempFiles && onlyTemp))
                    {
                        if (opts.PreviewOnly)
                        {
                            onLog?.Invoke($"[EMPTY] {dir}");
                        }
                        else
                        {
                            foreach (string tf in files)
                                try { File.Delete(tf); } catch { }
                            Directory.Delete(dir, false);
                            onLog?.Invoke($"[DEL] {dir}");
                        }
                        result.Succeeded++;
                    }
                    else
                    {
                        result.Skipped++;
                    }
                }
                catch (Exception ex)
                {
                    result.Failed++;
                    onLog?.Invoke($"[ERR] {dir}: {ex.Message}");
                }
            }

            onProgress?.Invoke(dirs.Count, dirs.Count);
            return result;
        }

        private static void RunHoleWizardEngrave(object doc, HoleWizardEngraveOptions opts, Action<string> onLog)
        {
            opts ??= new HoleWizardEngraveOptions();
            string filter = (opts.NameFilter ?? "").Trim();
            string targetCfg = string.IsNullOrWhiteSpace(opts.TargetConfigName) ? "DXF_2mm" : opts.TargetConfigName.Trim();
            double radiusM = Math.Max(0.05, opts.TargetDiameterMm * 0.5) / 1000.0; // SolidWorks API uses meters

            // Remember active configuration before making any changes
            string originalCfg = "";
            try
            {
                object activeCfgObj = SolidWorksComHelper.Call(doc, "GetActiveConfiguration");
                if (activeCfgObj != null)
                    originalCfg = SolidWorksComHelper.CallString(activeCfgObj, "Name") ?? "";
            }
            catch { }

            // Collect existing configurations (so newly created Ø1mm sketches are suppressed in all OTHER configs)
            var existingConfigs = GetConfigurationNames(doc);

            // Mode 2: Restore Hole Wizard in active config and suppress TA_Engrave_* sketches
            if (opts.Mode == 2)
            {
                var restoreHoles = new List<(object feat, string name)>();
                var restoreSketches = new List<(object feat, string name)>();
                object f0 = SolidWorksComHelper.Call(doc, "FirstFeature");
                int g0 = 0;
                while (f0 != null && ++g0 < 20000)
                {
                    string t = SolidWorksComHelper.CallString(f0, "GetTypeName2") ?? "";
                    string n = SolidWorksComHelper.CallString(f0, "Name") ?? "";
                    if ((t.Equals("HoleWzd", StringComparison.OrdinalIgnoreCase) || t.Equals("HoleSeries", StringComparison.OrdinalIgnoreCase)) &&
                        (string.IsNullOrEmpty(filter) || n.Contains(filter, StringComparison.OrdinalIgnoreCase)))
                        restoreHoles.Add((f0, n));
                    else if (t.Equals("ProfileFeature", StringComparison.OrdinalIgnoreCase) &&
                             n.StartsWith("TA_Engrave_", StringComparison.OrdinalIgnoreCase))
                        restoreSketches.Add((f0, n));
                    f0 = SolidWorksComHelper.Call(f0, "GetNextFeature");
                }

                int restored = 0;
                foreach (var (hf, hName) in restoreHoles)
                {
                    try { SolidWorksComHelper.CallBool(hf, "SetSuppression2", 1, 1, null); restored++; }
                    catch (Exception ex) { onLog?.Invoke($"    [WARN] {hName}: {ex.Message}"); }
                }
                int hiddenSk = 0;
                foreach (var (sf, _) in restoreSketches)
                {
                    try { SolidWorksComHelper.CallBool(sf, "SetSuppression2", 0, 1, null); hiddenSk++; }
                    catch { }
                }
                onLog?.Invoke($"    -> config '{originalCfg}': restored {restored} Hole Wizard(s), suppressed {hiddenSk} engraving sketch(es).");
                return;
            }

            // Mode 0 / Mode 1: Create or activate dedicated target configuration so original config (drawings) stays untouched!
            bool cfgExists = existingConfigs.Any(c => c.Equals(targetCfg, StringComparison.OrdinalIgnoreCase));
            if (!cfgExists)
            {
                bool created = false;
                try
                {
                    object cfgMgr = SolidWorksComHelper.Call(doc, "ConfigurationManager");
                    if (cfgMgr != null)
                    {
                        object newCfg = SolidWorksComHelper.Call(cfgMgr, "AddConfiguration2",
                            targetCfg, "ToolArmory Ø1mm laser engraving config", "", 0, "", "", false);
                        created = newCfg != null;
                    }
                }
                catch { }

                if (!created)
                {
                    try
                    {
                        object newCfg = SolidWorksComHelper.Call(doc, "AddConfiguration3",
                            targetCfg, "ToolArmory Ø1mm laser engraving config", "", 0);
                        created = newCfg != null;
                    }
                    catch { }
                }

                if (!created)
                    throw new InvalidOperationException(Loc.T("cs.x0710", targetCfg));

                onLog?.Invoke($"    -> created new configuration '{targetCfg}' (original '{originalCfg}' untouched).");
            }
            else
            {
                SolidWorksComHelper.CallBool(doc, "ShowConfiguration2", targetCfg);
                onLog?.Invoke($"    -> switched to existing configuration '{targetCfg}'.");
            }

            // All configurations OTHER than targetCfg (for isolating TA_Engrave sketches strictly inside targetCfg)
            var otherConfigs = GetConfigurationNames(doc)
                .Where(c => !c.Equals(targetCfg, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            // Collect Hole Wizard features in the active (targetCfg) configuration
            var holeFeatures = new List<(object feat, string name)>();
            var engraveSketches = new List<(object feat, string name)>();

            object feat = SolidWorksComHelper.Call(doc, "FirstFeature");
            int guard = 0;
            while (feat != null && ++guard < 20000)
            {
                string typeName = SolidWorksComHelper.CallString(feat, "GetTypeName2") ?? "";
                string featName = SolidWorksComHelper.CallString(feat, "Name") ?? "";

                if (typeName.Equals("HoleWzd", StringComparison.OrdinalIgnoreCase) ||
                    typeName.Equals("HoleSeries", StringComparison.OrdinalIgnoreCase) ||
                    typeName.Equals("SimpleHole", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(filter) || featName.Contains(filter, StringComparison.OrdinalIgnoreCase))
                        holeFeatures.Add((feat, featName));
                }
                else if (featName.StartsWith("TA_Engrave_", StringComparison.OrdinalIgnoreCase))
                {
                    engraveSketches.Add((feat, featName));
                }

                feat = SolidWorksComHelper.Call(feat, "GetNextFeature");
            }

            if (holeFeatures.Count == 0)
            {
                onLog?.Invoke("    -> Hole Wizard features not found.");
                if (opts.ReturnToOriginalConfig && !string.IsNullOrEmpty(originalCfg))
                    try { SolidWorksComHelper.CallBool(doc, "ShowConfiguration2", originalCfg); } catch { }
                return;
            }

            int suppressedCount = 0;
            int circlesCreated = 0;
            int sketchIndex = engraveSketches.Count + 1;

            foreach (var (hf, hName) in holeFeatures)
            {
                var centers = new List<(double x, double y)>();
                object refEntity = null;

                if (opts.Mode == 0)
                {
                    try
                    {
                        object sub = SolidWorksComHelper.Call(hf, "GetFirstSubFeature");
                        while (sub != null)
                        {
                            string subType = SolidWorksComHelper.CallString(sub, "GetTypeName2") ?? "";
                            if (subType.Equals("ProfileFeature", StringComparison.OrdinalIgnoreCase))
                            {
                                object skObj = SolidWorksComHelper.Call(sub, "GetSpecificFeature2");
                                if (skObj != null)
                                {
                                    object ptsObj = SolidWorksComHelper.Call(skObj, "GetSketchPoints2");
                                    if (ptsObj is Array ptsArr && ptsArr.Length > 0)
                                    {
                                        foreach (object pt in ptsArr)
                                        {
                                            if (pt == null) continue;
                                            try
                                            {
                                                double px = Convert.ToDouble(SolidWorksComHelper.Call(pt, "X"));
                                                double py = Convert.ToDouble(SolidWorksComHelper.Call(pt, "Y"));
                                                centers.Add((px, py));
                                            }
                                            catch { }
                                        }
                                        try
                                        {
                                            object[] refArgs = { 0 };
                                            var pmod = new ParameterModifier(1);
                                            pmod[0] = true;
                                            refEntity = skObj.GetType().InvokeMember(
                                                "GetReferenceEntity",
                                                BindingFlags.InvokeMethod,
                                                null,
                                                skObj,
                                                refArgs,
                                                new[] { pmod },
                                                null,
                                                null);
                                        }
                                        catch { }
                                        break;
                                    }
                                }
                            }
                            sub = SolidWorksComHelper.Call(sub, "GetNextSubFeature");
                        }
                    }
                    catch (Exception ex)
                    {
                        onLog?.Invoke($"    [WARN] Read centers for {hName}: {ex.Message}");
                    }
                }

                // Suppress Hole Wizard STRICTLY in THIS configuration (1 = swThisConfiguration)
                try
                {
                    SolidWorksComHelper.CallBool(hf, "SetSuppression2", 0, 1, null);
                    suppressedCount++;
                }
                catch (Exception ex)
                {
                    onLog?.Invoke($"    [WARN] Suppress {hName}: {ex.Message}");
                    continue;
                }

                // Create Ø1 mm engraving sketch ONLY active in targetCfg (suppressed in all other configs)
                if (opts.Mode == 0 && centers.Count > 0 && refEntity != null)
                {
                    try
                    {
                        SolidWorksComHelper.Call(doc, "ClearSelection2", true);
                        bool selOk = SolidWorksComHelper.CallBool(refEntity, "Select4", false, null);
                        if (selOk)
                        {
                            object skMgr = SolidWorksComHelper.Call(doc, "SketchManager");
                            SolidWorksComHelper.Call(skMgr, "InsertSketch", true);
                            foreach (var (cx, cy) in centers)
                            {
                                SolidWorksComHelper.Call(skMgr, "CreateCircleByRadius", cx, cy, 0.0, radiusM);
                                circlesCreated++;
                            }

                            object createdFeat = null;
                            if (opts.MakeThroughCut)
                            {
                                try
                                {
                                    // Cut-Extrude Through All Both (1 = swEndCondThroughAll) so it unfolds cleanly in Sheet Metal DXF
                                    object featMgr = SolidWorksComHelper.Call(doc, "FeatureManager");
                                    createdFeat = SolidWorksComHelper.Call(featMgr, "FeatureCut4",
                                        true, false, false, 1, 1, 0.01, 0.01,
                                        false, false, false, false, 0.0, 0.0,
                                        false, false, false, false, false,
                                        true, true, true, true, false, 0, 0.0, false, false);
                                }
                                catch { createdFeat = null; }
                            }

                            if (createdFeat == null)
                            {
                                SolidWorksComHelper.Call(skMgr, "InsertSketch", true);
                                try { createdFeat = SolidWorksComHelper.Call(doc, "FeatureByPositionReverse", 0); } catch { }
                            }

                            try
                            {
                                if (createdFeat != null)
                                {
                                    string prefix = opts.MakeThroughCut ? "TA_EngraveCut" : "TA_Engrave";
                                    SolidWorksComHelper.SetProp(createdFeat, "Name", $"{prefix}_{opts.TargetDiameterMm:0.#}mm_{sketchIndex++}");
                                    // Suppress this feature in all OTHER configurations (3 = swSpecifyConfiguration)
                                    if (otherConfigs.Length > 0)
                                        SolidWorksComHelper.CallBool(createdFeat, "SetSuppression2", 0, 3, otherConfigs);
                                }
                            }
                            catch { }
                        }
                    }
                    catch (Exception ex)
                    {
                        onLog?.Invoke($"    [WARN] Engraving sketch for {hName}: {ex.Message}");
                    }
                }
            }

            if (opts.ReturnToOriginalConfig && !string.IsNullOrEmpty(originalCfg) &&
                !originalCfg.Equals(targetCfg, StringComparison.OrdinalIgnoreCase))
            {
                try { SolidWorksComHelper.CallBool(doc, "ShowConfiguration2", originalCfg); } catch { }
            }

            if (opts.Mode == 0)
                onLog?.Invoke($"    -> [{targetCfg}] suppressed {suppressedCount} Hole Wizard(s), created {circlesCreated} Ø{opts.TargetDiameterMm:0.##} mm circle(s) ONLY in '{targetCfg}'.");
            else
                onLog?.Invoke($"    -> [{targetCfg}] suppressed {suppressedCount} Hole Wizard(s) ONLY in '{targetCfg}'.");
        }

        private static void RunExternalMacro(object swApp, MacroDefinition macro, Action<string> onLog)
        {
            if (string.IsNullOrWhiteSpace(macro.FilePath) || !File.Exists(macro.FilePath))
                throw new FileNotFoundException(Loc.T("swmacro.err.macrofilemissing"), macro.FilePath);

            // Always publish live UI parameters to %AppData%\ToolArmory\Macros\active_params.ini
            try
            {
                ExternalMacroParamHelper.WriteActiveParamsIni(macro);
                if (macro.Parameters != null && macro.Parameters.Count > 0)
                    onLog?.Invoke($"    -> exported {macro.Parameters.Count} UI parameter(s) to active_params.ini");
            }
            catch { }

            // For .swb text macros, also patch Const values on a temp copy automatically
            string tempSwb = ExternalMacroParamHelper.TryCreatePatchedSwbTempCopy(macro, out int patched);
            string runPath = tempSwb ?? macro.FilePath;
            if (patched > 0)
                onLog?.Invoke($"    -> patched {patched} Const value(s) in temporary .swb copy");

            try
            {
                // RunMacro2(FilePathName, ModuleName, ProcedureName, Options=2 (UnloadAfterRun), out Errors)
                object[] args = { runPath, macro.ModuleName ?? "Main", macro.ProcedureName ?? "main", 2, 0 };
                var pmod = new ParameterModifier(5);
                pmod[4] = true;
                object res = swApp.GetType().InvokeMember(
                    "RunMacro2",
                    BindingFlags.InvokeMethod,
                    null,
                    swApp,
                    args,
                    new[] { pmod },
                    null,
                    null);

                bool ok = res != null && Convert.ToBoolean(res);
                int err = args[4] != null ? Convert.ToInt32(args[4]) : 0;
                if (!ok || err != 0)
                    throw new InvalidOperationException($"RunMacro2 failed (ok={ok}, err={err})");
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempSwb))
                {
                    try { File.Delete(tempSwb); } catch { }
                }
            }
        }
    }
}
