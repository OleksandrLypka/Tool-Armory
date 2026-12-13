using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media.Imaging;

namespace ToolArmory
{
    public enum DxfSourceMode
    {
        OpenParts = 0,
        Assembly = 1,
        SelectedInAssembly = 2,
        Folder = 3
    }

    public enum DxfItemStatus
    {
        Pending,
        Exported,
        SkippedExists,
        SkippedNotSheetMetal,
        SkippedUnsaved,
        Error
    }

    public class DxfExportOptions
    {
        public DxfSourceMode SourceMode { get; set; } = DxfSourceMode.OpenParts;
        public string AssemblyPath { get; set; } = "";
        public string FolderPath { get; set; } = "";
        public bool IncludeSubfolders { get; set; } = false;
        public string OutputFolder { get; set; } = "";
        public bool SkipExistingDxf { get; set; } = true;
        public bool SheetMetalOnly { get; set; } = true;
        public bool LaunchIfNotRunning { get; set; } = true;
        public int ScanFilterMode { get; set; } = 0; // 0=All, 1=Without DXF, 2=Missing or newer than DXF
        public string ExcludeMask { get; set; } = "";

        // SolidWorks ExportToDWG2 SheetMetalOptions bitmask
        public bool IncludeBendLines { get; set; } = false;      // bit 4
        public bool IncludeSketches { get; set; } = false;       // bit 8
        public bool IncludeFormingTools { get; set; } = false;   // bit 64
        public bool IncludeHiddenEdges { get; set; } = false;    // bit 2
        public bool MergeCoplanarFaces { get; set; } = false;    // bit 16
        public bool IncludeBoundingBox { get; set; } = false;    // bit 128

        public int BuildSheetMetalOptionsMask()
        {
            int mask = 1; // bit 0: Export flat pattern geometry
            if (IncludeHiddenEdges) mask |= 2;
            if (IncludeBendLines) mask |= 4;
            if (IncludeSketches) mask |= 8;
            if (MergeCoplanarFaces) mask |= 16;
            if (IncludeFormingTools) mask |= 64;
            if (IncludeBoundingBox) mask |= 128;
            return mask;
        }
    }

    public class DxfExportItem : INotifyPropertyChanged
    {
        private bool _isSelected = true;
        private BitmapSource _thumbnail;
        private DxfItemStatus _status = DxfItemStatus.Pending;
        private string _statusText = Loc.T("swmacro.status.pending");
        private string _details = "";

        public int Index { get; set; }
        public bool IsSelected { get => _isSelected; set { _isSelected = value; OnChanged(nameof(IsSelected)); } }
        public string PartName { get; set; } = "";
        public string PartPath { get; set; } = "";
        public string FolderPath => string.IsNullOrWhiteSpace(PartPath) ? "" : (Path.GetDirectoryName(PartPath) ?? "");
        public BitmapSource FileIcon => SolidWorksThumbnailHelper.GetFileIcon(PartPath);
        public string DxfPath { get; set; } = "";
        public bool HasExistingDxf => !string.IsNullOrWhiteSpace(DxfPath) && File.Exists(DxfPath);
        public bool IsPartNewerThanDxf
        {
            get
            {
                if (string.IsNullOrWhiteSpace(PartPath) || string.IsNullOrWhiteSpace(DxfPath)) return false;
                if (!File.Exists(PartPath) || !File.Exists(DxfPath)) return false;
                try
                {
                    return File.GetLastWriteTimeUtc(PartPath) > File.GetLastWriteTimeUtc(DxfPath).AddSeconds(2);
                }
                catch { return false; }
            }
        }
        public DxfItemStatus Status { get => _status; set { _status = value; OnChanged(nameof(Status)); } }
        public string StatusText { get => _statusText; set { _statusText = value; OnChanged(nameof(StatusText)); } }
        public string Details { get => _details; set { _details = value; OnChanged(nameof(Details)); } }
        public BitmapSource Thumbnail { get => _thumbnail; set { _thumbnail = value; OnChanged(nameof(Thumbnail)); } }

        // Used when an open unsaved part is in memory
        internal object InMemoryDoc { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    public class DxfExportProgress
    {
        public int Current { get; set; }
        public int Total { get; set; }
        public string Message { get; set; } = "";
        public DxfExportItem UpdatedItem { get; set; }
    }

    public class DxfExportSummary
    {
        public int Total { get; set; }
        public int Exported { get; set; }
        public int SkippedExists { get; set; }
        public int SkippedNotSheetMetal { get; set; }
        public int Errors { get; set; }
        public bool Cancelled { get; set; }
    }

    public static class SolidWorksDxfExporter
    {
        // SolidWorks API constants
        private const int SwDocPart = 1;
        private const int SwDocAssembly = 2;
        private const int SwOpenDocOptionsSilent = 1;
        private const int SwSolidBody = 0;
        private const int SwComponentSuppressed = 0;
        private const int SwSelComponents = 20;
        private const int SwExportToDwgSheetMetal = 1;

        #region IDispatch COM helpers (avoids .NET 8 DLR TYPE_E_ELEMENTNOTFOUND on SolidWorks)

        private static object ComCall(object target, string name, params object[] args) => SolidWorksComHelper.Call(target, name, args);
        private static void ComSetProp(object target, string name, object value) => SolidWorksComHelper.SetProp(target, name, value);
        private static int ComCallInt(object target, string name, params object[] args) => SolidWorksComHelper.CallInt(target, name, args);
        private static bool ComCallBool(object target, string name, params object[] args) => SolidWorksComHelper.CallBool(target, name, args);
        private static string ComCallString(object target, string name, params object[] args) => SolidWorksComHelper.CallString(target, name, args);
        private static object ComOpenDoc6(object swApp, string path, int docType, out int errors) => SolidWorksComHelper.OpenDoc6(swApp, path, docType, out errors);
        private static void ComActivateDoc(object swApp, string title) => SolidWorksComHelper.ActivateDoc(swApp, title);

        #endregion

        public static string TryGetActiveAssemblyPath()
        {
            object swApp = SolidWorksComHelper.TryGetActiveSolidWorks();
            if (swApp == null) return "";
            try
            {
                object doc = ComCall(swApp, "ActiveDoc");
                if (doc != null && ComCallInt(doc, "GetType") == SwDocAssembly)
                    return ComCallString(doc, "GetPathName");
            }
            catch { }
            return "";
        }

        public static List<DxfExportItem> CollectParts(DxfExportOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));

            List<DxfExportItem> items;
            // Folder mode can scan disk without even touching SolidWorks during preview
            if (options.SourceMode == DxfSourceMode.Folder)
            {
                items = CollectPartsFromFolder(options);
            }
            else
            {
                bool needLaunch = options.SourceMode == DxfSourceMode.Assembly && !string.IsNullOrWhiteSpace(options.AssemblyPath);
                object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(needLaunch && options.LaunchIfNotRunning);

                items = options.SourceMode switch
                {
                    DxfSourceMode.OpenParts => CollectFromOpenParts(swApp, options),
                    DxfSourceMode.Assembly => CollectFromAssembly(swApp, options),
                    DxfSourceMode.SelectedInAssembly => CollectFromSelectedInAssembly(swApp, options),
                    _ => new List<DxfExportItem>()
                };
            }

            // Apply ExcludeMask and ScanFilterMode uniformly across all source modes
            var excludeTokens = QueueHelper.ParseExcludeTokens(options.ExcludeMask);
            if (excludeTokens.Length > 0)
            {
                items = items.Where(x => !QueueHelper.IsExcludedByMask(
                    string.IsNullOrWhiteSpace(x.PartPath) ? x.PartName : x.PartPath,
                    excludeTokens)).ToList();
            }

            if (options.ScanFilterMode == 1) // Only without existing DXF
            {
                items = items.Where(x => !x.HasExistingDxf).ToList();
            }
            else if (options.ScanFilterMode == 2) // Only missing DXF or .SLDPRT newer than .DXF
            {
                items = items.Where(x => !x.HasExistingDxf || x.IsPartNewerThanDxf).ToList();
            }

            for (int i = 0; i < items.Count; i++)
                items[i].Index = i + 1;

            return items;
        }

        private static List<DxfExportItem> CollectPartsFromFolder(DxfExportOptions options)
        {
            var folders = (options.FolderPath ?? "")
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(Directory.Exists)
                .ToList();

            if (folders.Count == 0)
                throw new DirectoryNotFoundException(Loc.T("cs.x0405"));

            var searchOption = options.IncludeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var items = new List<DxfExportItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int idx = 1;

            foreach (string folder in folders)
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*.sldprt", searchOption))
                {
                    string fileName = Path.GetFileName(file);
                    if (fileName.StartsWith("~$", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!seen.Add(file)) continue;

                    items.Add(CreateItem(idx++, file, options));
                }
            }

            return items;
        }

        /// <summary>
        /// Collects all unique non-suppressed component paths (.SLDPRT and .SLDASM) from an assembly
        /// (plus the assembly itself), regardless of which folders on disk they live in.
        /// </summary>
        public static List<string> CollectAssemblyComponentPaths(string assemblyPath, bool launchIfNotRunning = true)
        {
            object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(launchIfNotRunning);
            object assyDoc = null;
            bool openedByUs = false;

            if (!string.IsNullOrWhiteSpace(assemblyPath))
            {
                if (!File.Exists(assemblyPath))
                    throw new FileNotFoundException(Loc.T("cs.x1071"), assemblyPath);

                assyDoc = ComCall(swApp, "GetOpenDocumentByName", assemblyPath);
                if (assyDoc == null)
                {
                    assyDoc = ComOpenDoc6(swApp, assemblyPath, SwDocAssembly, out int err);
                    if (assyDoc == null)
                        throw new InvalidOperationException(Loc.T("cs.x0699", err));
                    openedByUs = true;
                }
            }
            else
            {
                assyDoc = ComCall(swApp, "ActiveDoc");
                if (assyDoc == null || ComCallInt(assyDoc, "GetType") != SwDocAssembly)
                    throw new InvalidOperationException(Loc.T("cs.x1053"));
                assemblyPath = ComCallString(assyDoc, "GetPathName");
            }

            try
            {
                var result = new List<string>();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (!string.IsNullOrWhiteSpace(assemblyPath) && seen.Add(assemblyPath))
                    result.Add(assemblyPath);

                object[] comps = ComCall(assyDoc, "GetComponents", false) as object[];
                if (comps != null)
                {
                    foreach (object comp in comps)
                    {
                        if (comp == null) continue;
                        if (ComCallInt(comp, "GetSuppression2") == SwComponentSuppressed) continue;

                        string path = ComCallString(comp, "GetPathName");
                        if (string.IsNullOrWhiteSpace(path)) continue;
                        if (seen.Add(path))
                            result.Add(path);
                    }
                }
                return result;
            }
            finally
            {
                if (openedByUs && assyDoc != null)
                {
                    try { ComCall(swApp, "CloseDoc", ComCallString(assyDoc, "GetTitle")); } catch { }
                }
            }
        }

        private static List<DxfExportItem> CollectFromOpenParts(object swApp, DxfExportOptions options)
        {
            var items = new List<DxfExportItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            object[] docs = ComCall(swApp, "GetDocuments") as object[];
            if (docs == null) return items;

            int idx = 1;
            foreach (object doc in docs)
            {
                if (doc == null) continue;
                if (ComCallInt(doc, "GetType") != SwDocPart) continue;

                string path = ComCallString(doc, "GetPathName");
                if (string.IsNullOrWhiteSpace(path))
                {
                    string title = ComCallString(doc, "GetTitle");
                    if (string.IsNullOrWhiteSpace(title)) title = $"Part_{idx}";
                    items.Add(new DxfExportItem
                    {
                        Index = idx++,
                        PartName = Path.GetFileNameWithoutExtension(title),
                        PartPath = Loc.T("cs.x0043"),
                        DxfPath = "",
                        Status = DxfItemStatus.SkippedUnsaved,
                        StatusText = Loc.T("cs.x0860"),
                        Details = Loc.T("cs.x0461"),
                        InMemoryDoc = doc
                    });
                    continue;
                }

                if (!seen.Add(path)) continue;
                var item = CreateItem(idx++, path, options);
                item.InMemoryDoc = doc;
                items.Add(item);
            }

            return items;
        }

        private static List<DxfExportItem> CollectFromAssembly(object swApp, DxfExportOptions options)
        {
            object assyDoc = null;
            bool openedByUs = false;

            if (!string.IsNullOrWhiteSpace(options.AssemblyPath))
            {
                if (!File.Exists(options.AssemblyPath))
                    throw new FileNotFoundException(Loc.T("cs.x1071"), options.AssemblyPath);

                assyDoc = ComCall(swApp, "GetOpenDocumentByName", options.AssemblyPath);
                if (assyDoc == null)
                {
                    assyDoc = ComOpenDoc6(swApp, options.AssemblyPath, SwDocAssembly, out int err);
                    if (assyDoc == null)
                        throw new InvalidOperationException(Loc.T("cs.x0699", err));
                    openedByUs = true;
                }
            }
            else
            {
                assyDoc = ComCall(swApp, "ActiveDoc");
                if (assyDoc == null || ComCallInt(assyDoc, "GetType") != SwDocAssembly)
                    throw new InvalidOperationException(Loc.T("cs.x1054"));
            }

            try
            {
                var items = new List<DxfExportItem>();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                object[] comps = ComCall(assyDoc, "GetComponents", false) as object[];
                if (comps == null) return items;

                int idx = 1;
                foreach (object comp in comps)
                {
                    if (comp == null) continue;
                    if (ComCallInt(comp, "GetSuppression2") == SwComponentSuppressed) continue;

                    string path = ComCallString(comp, "GetPathName");
                    if (string.IsNullOrWhiteSpace(path)) continue;
                    if (!path.EndsWith(".sldprt", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!seen.Add(path)) continue;

                    items.Add(CreateItem(idx++, path, options));
                }

                return items;
            }
            finally
            {
                if (openedByUs && assyDoc != null)
                {
                    try { ComCall(swApp, "CloseDoc", ComCallString(assyDoc, "GetTitle")); } catch { }
                }
            }
        }

        private static List<DxfExportItem> CollectFromSelectedInAssembly(object swApp, DxfExportOptions options)
        {
            object activeDoc = ComCall(swApp, "ActiveDoc");
            if (activeDoc == null || ComCallInt(activeDoc, "GetType") != SwDocAssembly)
                throw new InvalidOperationException(Loc.T("cs.x0465"));

            object selMgr = ComCall(activeDoc, "SelectionManager");
            if (selMgr == null) return new List<DxfExportItem>();

            int count = ComCallInt(selMgr, "GetSelectedObjectCount2", -1);
            if (count <= 0)
                throw new InvalidOperationException(Loc.T("cs.x1055"));

            var items = new List<DxfExportItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int idx = 1;

            for (int i = 1; i <= count; i++)
            {
                object comp = null;
                int selType = ComCallInt(selMgr, "GetSelectedObjectType3", i, -1);

                if (selType == SwSelComponents)
                {
                    comp = ComCall(selMgr, "GetSelectedObject6", i, -1);
                }
                else
                {
                    // Allows selecting a face/edge/body directly in the 3D viewport
                    try { comp = ComCall(selMgr, "GetSelectedObjectsComponent4", i, -1); } catch { }
                }

                if (comp == null) continue;
                if (ComCallInt(comp, "GetSuppression2") == SwComponentSuppressed) continue;

                string path = ComCallString(comp, "GetPathName");
                if (string.IsNullOrWhiteSpace(path)) continue;
                if (!path.EndsWith(".sldprt", StringComparison.OrdinalIgnoreCase)) continue;
                if (!seen.Add(path)) continue;

                items.Add(CreateItem(idx++, path, options));
            }

            return items;
        }

        internal static DxfExportItem CreateItem(int index, string partPath, DxfExportOptions options)
        {
            string partName = Path.GetFileNameWithoutExtension(partPath);
            string dxfPath = string.IsNullOrWhiteSpace(options.OutputFolder)
                ? ""
                : Path.Combine(options.OutputFolder, partName + ".dxf");

            bool exists = !string.IsNullOrEmpty(dxfPath) && File.Exists(dxfPath);
            bool partNewer = false;
            if (exists && !string.IsNullOrEmpty(partPath) && File.Exists(partPath))
            {
                try { partNewer = File.GetLastWriteTimeUtc(partPath) > File.GetLastWriteTimeUtc(dxfPath).AddSeconds(2); }
                catch { }
            }

            bool skipExisting = options.SkipExistingDxf && exists && !(options.ScanFilterMode == 2 && partNewer);
            string statusText = skipExisting
                ? Loc.T("cs.x0861")
                : (partNewer ? Loc.T("swd.status.outdated") : Loc.T("swmacro.status.pending"));

            return new DxfExportItem
            {
                Index = index,
                PartName = partName,
                PartPath = partPath,
                DxfPath = dxfPath,
                Status = skipExisting ? DxfItemStatus.SkippedExists : DxfItemStatus.Pending,
                StatusText = statusText,
                Details = exists ? dxfPath : ""
            };
        }

        public static DxfExportSummary ExportAll(
            List<DxfExportItem> items,
            DxfExportOptions options,
            IProgress<DxfExportProgress> progress,
            CancellationToken ct)
        {
            var summary = new DxfExportSummary { Total = items.Count };
            if (items.Count == 0) return summary;

            if (string.IsNullOrWhiteSpace(options.OutputFolder))
                throw new InvalidOperationException(Loc.T("cs.x0734"));

            Directory.CreateDirectory(options.OutputFolder);

            object swApp = null;
            string origActiveTitle = "";
            int smMask = options.BuildSheetMetalOptionsMask();

            try
            {
            for (int i = 0; i < items.Count; i++)
            {
                if (ct.IsCancellationRequested)
                {
                    summary.Cancelled = true;
                    break;
                }

                var item = items[i];
                item.DxfPath = Path.Combine(options.OutputFolder, item.PartName + ".dxf");

                progress?.Report(new DxfExportProgress
                {
                    Current = i + 1,
                    Total = items.Count,
                    Message = Loc.T("cs.x0743", i + 1, items.Count, item.PartName)
                });

                if (item.Status == DxfItemStatus.SkippedUnsaved)
                {
                    summary.Errors++;
                    progress?.Report(new DxfExportProgress { Current = i + 1, Total = items.Count, UpdatedItem = item });
                    continue;
                }

                bool shouldSkipExisting = options.SkipExistingDxf && File.Exists(item.DxfPath)
                    && !(options.ScanFilterMode == 2 && item.IsPartNewerThanDxf);
                if (shouldSkipExisting)
                {
                    item.Status = DxfItemStatus.SkippedExists;
                    item.StatusText = Loc.T("cs.x0862");
                    item.Details = item.DxfPath;
                    summary.SkippedExists++;
                    progress?.Report(new DxfExportProgress { Current = i + 1, Total = items.Count, UpdatedItem = item });
                    continue;
                }

                if (swApp == null)
                {
                    swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(options.LaunchIfNotRunning);
                    try
                    {
                        object origDoc = ComCall(swApp, "ActiveDoc");
                        if (origDoc != null) origActiveTitle = ComCallString(origDoc, "GetTitle");
                    }
                    catch { }
                }

                object partDoc = item.InMemoryDoc;
                bool openedByUs = false;
                bool wasVisible = false;

                try
                {
                    if (partDoc == null)
                    {
                        partDoc = ComCall(swApp, "GetOpenDocumentByName", item.PartPath);
                        if (partDoc == null)
                        {
                            partDoc = ComOpenDoc6(swApp, item.PartPath, SwDocPart, out int err);
                            if (partDoc == null)
                                throw new InvalidOperationException(Loc.T("cs.x0698", err));
                            openedByUs = true;
                        }
                    }

                    try { wasVisible = ComCallBool(partDoc, "Visible"); } catch { }

                    if (options.SheetMetalOnly && !IsSheetMetalPart(partDoc))
                    {
                        item.Status = DxfItemStatus.SkippedNotSheetMetal;
                        item.StatusText = Loc.T("cs.x0713");
                        item.Details = Loc.T("cs.x0864");
                        summary.SkippedNotSheetMetal++;
                    }
                    else
                    {
                        string title = ComCallString(partDoc, "GetTitle");
                        ComActivateDoc(swApp, title);

                        string modelPath = ComCallString(partDoc, "GetPathName");
                        if (string.IsNullOrWhiteSpace(modelPath))
                            modelPath = item.PartPath;

                        bool ok = ComCallBool(
                            partDoc,
                            "ExportToDWG2",
                            item.DxfPath,
                            modelPath,
                            SwExportToDwgSheetMetal,
                            true,
                            null,
                            false,
                            false,
                            smMask,
                            null);

                        if (!ok || !File.Exists(item.DxfPath))
                        {
                            // Fallback: ExportFlatPatternView (0 = with bend lines, 1 = remove bend lines)
                            int fpOpt = options.IncludeBendLines ? 0 : 1;
                            try
                            {
                                ok = ComCallBool(partDoc, "ExportFlatPatternView", item.DxfPath, fpOpt);
                            }
                            catch { }
                        }

                        if (ok && File.Exists(item.DxfPath))
                        {
                            item.Status = DxfItemStatus.Exported;
                            item.StatusText = Loc.T("cs.x1464");
                            item.Details = item.DxfPath;
                            summary.Exported++;
                        }
                        else
                        {
                            item.Status = DxfItemStatus.Error;
                            item.StatusText = Loc.T("cs.x1475");
                            item.Details = Loc.T("cs.x0701");
                            summary.Errors++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    item.Status = DxfItemStatus.Error;
                    item.StatusText = Loc.T("cs.x1474");
                    item.Details = ex.Message;
                    summary.Errors++;
                }
                finally
                {
                    if ((openedByUs || !wasVisible) && partDoc != null)
                    {
                        try { ComCall(swApp, "CloseDoc", ComCallString(partDoc, "GetTitle")); } catch { }
                    }
                }

                progress?.Report(new DxfExportProgress { Current = i + 1, Total = items.Count, UpdatedItem = item });
            }
            }
            finally
            {
                if (swApp != null && !string.IsNullOrWhiteSpace(origActiveTitle))
                {
                    try { ComActivateDoc(swApp, origActiveTitle); } catch { }
                }
            }

            return summary;
        }

        private static bool IsSheetMetalPart(object partDoc)
        {
            try
            {
                object[] bodies = ComCall(partDoc, "GetBodies2", SwSolidBody, true) as object[];
                if (bodies != null)
                {
                    foreach (object body in bodies)
                    {
                        if (body != null && ComCallBool(body, "IsSheetMetal"))
                            return true;
                    }
                }
            }
            catch { }

            try
            {
                object feat = ComCall(partDoc, "FirstFeature");
                while (feat != null)
                {
                    string typeName = ComCallString(feat, "GetTypeName2");
                    if (typeName.Equals("SheetMetal", StringComparison.OrdinalIgnoreCase) ||
                        typeName.Equals("FlatPattern", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                    feat = ComCall(feat, "GetNextFeature");
                }
            }
            catch { }

            return false;
        }
    }
}
