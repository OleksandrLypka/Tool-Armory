using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Printing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ToolArmory
{
    public class PrintJobItem : INotifyPropertyChanged
    {
        private bool _isEnabled = true;
        private string _presetName = "Власний";
        private string _printerName = "";
        private string _paperSize = "Auto";
        private string _paperSource = "Auto";
        private string _orientation = "Auto";
        private bool _scaleToFit = true;
        private int _copies = 1;
        private string _statusText = Loc.T("swmacro.status.pending");
        private string _details = "";
        private BitmapSource _thumbnail;

        public int Index { get; set; }
        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";
        public string FolderPath => string.IsNullOrWhiteSpace(FilePath) ? "" : (Path.GetDirectoryName(FilePath) ?? "");
        public BitmapSource FileIcon => SolidWorksThumbnailHelper.GetFileIcon(FilePath);
        public string DetectedSheetFormat { get; set; } = "";

        public bool IsEnabled { get => _isEnabled; set { _isEnabled = value; OnChanged(nameof(IsEnabled)); } }
        public string PresetName { get => _presetName; set { _presetName = value; OnChanged(nameof(PresetName)); } }
        public string PrinterName
        {
            get => _printerName;
            set
            {
                if (_printerName == value) return;
                _printerName = value;
                OnChanged(nameof(PrinterName));
                var sources = AvailablePaperSources;
                OnChanged(nameof(AvailablePaperSources));
                if (!sources.Contains(_paperSource, StringComparer.OrdinalIgnoreCase))
                    PaperSource = "Auto";
            }
        }
        public List<string> AvailablePaperSources => PrinterPaperSourceHelper.GetPaperSourceNamesForPrinter(_printerName);
        public string PaperSize { get => _paperSize; set { _paperSize = value; OnChanged(nameof(PaperSize)); } }
        public string PaperSource { get => _paperSource; set { _paperSource = value; OnChanged(nameof(PaperSource)); } }
        public string Orientation { get => _orientation; set { _orientation = value; OnChanged(nameof(Orientation)); } }
        public bool ScaleToFit { get => _scaleToFit; set { _scaleToFit = value; OnChanged(nameof(ScaleToFit)); } }
        public int Copies { get => _copies; set { _copies = Math.Max(1, value); OnChanged(nameof(Copies)); } }
        public string StatusText { get => _statusText; set { _statusText = value; OnChanged(nameof(StatusText)); } }
        public string Details { get => _details; set { _details = value; OnChanged(nameof(Details)); } }
        public BitmapSource Thumbnail { get => _thumbnail; set { _thumbnail = value; OnChanged(nameof(Thumbnail)); } }

        internal object InMemoryDoc { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));

        public void UpdateFilePath(string newPath)
        {
            if (string.IsNullOrWhiteSpace(newPath)) return;
            FilePath = newPath;
            FileName = Path.GetFileName(newPath);
            Thumbnail = null;
            StatusText = File.Exists(newPath) ? Loc.T("swmacro.status.pending") : Loc.T("cs.x1478");
            OnChanged(nameof(FilePath));
            OnChanged(nameof(FileName));
            OnChanged(nameof(FolderPath));
            OnChanged(nameof(FileIcon));
        }

        public void ApplyPreset(PrintPreset preset)
        {
            if (preset == null) return;
            PresetName = preset.Name;
            if (!string.IsNullOrWhiteSpace(preset.PrinterName))
                PrinterName = preset.PrinterName;
            PaperSize = preset.PaperSize;
            var sources = AvailablePaperSources;
            PaperSource = !string.IsNullOrWhiteSpace(preset.PaperSource) && sources.Contains(preset.PaperSource, StringComparer.OrdinalIgnoreCase)
                ? preset.PaperSource
                : "Auto";
            Orientation = preset.Orientation;
            ScaleToFit = preset.ScaleToFit;
            Copies = Math.Max(1, preset.Copies);
        }
    }

    public class PrintProgressInfo
    {
        public int Current { get; set; }
        public int Total { get; set; }
        public string Message { get; set; } = "";
    }

    public class PrintPipelineSummary
    {
        public int Total { get; set; }
        public int Printed { get; set; }
        public int Skipped { get; set; }
        public int Errors { get; set; }
        public bool Cancelled { get; set; }
    }

    public class PrinterDisplayItem
    {
        public string Name { get; set; } = "";
        public string StatusLabel { get; set; } = "";
        public Brush StatusBrush { get; set; } = Brushes.Gray;
        public string DisplayName => string.IsNullOrWhiteSpace(StatusLabel) ? Name : $"{Name}  ({StatusLabel})";
        public override string ToString() => DisplayName;
    }

    public static class SolidWorksPrintPipeline
    {
        private const int SwDocDrawing = 3;
        private const int SwOpenDocOptionsSilent = 1;
        public const string PdfExportPrinterName = "[PDF] Зберегти у файл (.pdf)";

        public static readonly string[] PaperSizes = { "Auto", "A4", "A3", "A2", "A1", "A0", "Letter" };
        public static readonly string[] PaperSources = PrinterPaperSourceHelper.DefaultPaperSources;
        public static readonly string[] Orientations = { "Auto", "Альбомна", "Книжкова" };

        public static List<string> GetInstalledPrinters()
        {
            var list = new List<string>();
            try
            {
                using var server = new LocalPrintServer();
                foreach (PrintQueue pq in server.GetPrintQueues(new[] { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections }))
                {
                    if (!string.IsNullOrWhiteSpace(pq.FullName) && !list.Contains(pq.FullName))
                        list.Add(pq.FullName);
                }
            }
            catch { }

            list.Sort(StringComparer.CurrentCultureIgnoreCase);
            return list;
        }

        private static readonly Brush BrushReady = CreateFrozenBrush(22, 163, 74);     // #16A34A Green
        private static readonly Brush BrushPdf = CreateFrozenBrush(2, 132, 199);      // #0284C7 Blue
        private static readonly Brush BrushWarn = CreateFrozenBrush(217, 119, 6);     // #D97706 Amber
        private static readonly Brush BrushError = CreateFrozenBrush(220, 38, 38);    // #DC2626 Red
        private static readonly Brush BrushGray = CreateFrozenBrush(100, 116, 139);   // #64748B Slate

        private static Brush CreateFrozenBrush(byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }

        public static List<PrinterDisplayItem> GetInstalledPrinterInfos()
        {
            var list = new List<PrinterDisplayItem>
            {
                new PrinterDisplayItem { Name = PdfExportPrinterName, StatusLabel = Loc.T("cs.x0354"), StatusBrush = BrushPdf }
            };

            var printers = new List<PrinterDisplayItem>();
            try
            {
                using var server = new LocalPrintServer();
                foreach (PrintQueue pq in server.GetPrintQueues(new[] { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections }))
                {
                    if (string.IsNullOrWhiteSpace(pq.FullName)) continue;
                    if (printers.Any(p => p.Name.Equals(pq.FullName, StringComparison.OrdinalIgnoreCase))) continue;

                    var (label, brush) = FormatPrinterStatus(pq);
                    printers.Add(new PrinterDisplayItem
                    {
                        Name = pq.FullName,
                        StatusLabel = label,
                        StatusBrush = brush
                    });
                }
            }
            catch { }

            printers.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            list.AddRange(printers);
            return list;
        }

        private static (string Label, Brush Brush) FormatPrinterStatus(PrintQueue pq)
        {
            try
            {
                var st = pq.QueueStatus;
                if (pq.IsOffline || st.HasFlag(PrintQueueStatus.Offline) || PrinterPaperSourceHelper.IsPrinterWorkOffline(pq.FullName))
                    return (Loc.T("cs.x0764"), BrushWarn);
                if (pq.IsPaperJammed || st.HasFlag(PrintQueueStatus.PaperJam)) return (Loc.T("cs.x0527"), BrushError);
                if (pq.IsOutOfPaper || st.HasFlag(PrintQueueStatus.PaperOut)) return (Loc.T("cs.x0718"), BrushWarn);
                if (st.HasFlag(PrintQueueStatus.DoorOpen)) return (Loc.T("cs.x0420"), BrushWarn);
                if (pq.IsInError || st.HasFlag(PrintQueueStatus.Error)) return (Loc.T("swmacro.status.error"), BrushError);
                if (pq.IsPaused || st.HasFlag(PrintQueueStatus.Paused)) return (Loc.T("cs.x0773"), BrushWarn);
                if (pq.IsPrinting || st.HasFlag(PrintQueueStatus.Printing)) return (Loc.T("cs.x0487"), BrushPdf);
                if (pq.IsBusy || st.HasFlag(PrintQueueStatus.Busy)) return (Loc.T("cs.x0513"), BrushWarn);
                if (st.HasFlag(PrintQueueStatus.NotAvailable)) return (Loc.T("cs.x0715"), BrushWarn);
                if (pq.NumberOfJobs > 0) return (Loc.T("cs.x1057", pq.NumberOfJobs), BrushPdf);
                return (Loc.T("cs.x0447"), BrushReady);
            }
            catch
            {
                return ("", BrushGray);
            }
        }

        public static string GetDefaultPrinter()
        {
            try
            {
                using var server = new LocalPrintServer();
                return server.DefaultPrintQueue?.FullName ?? "";
            }
            catch
            {
                return "";
            }
        }

        #region IDispatch COM Helpers

        private static object ComCall(object target, string name, params object[] args) => SolidWorksComHelper.Call(target, name, args);
        private static void ComSetProp(object target, string name, object value) => SolidWorksComHelper.SetProp(target, name, value);
        private static int ComCallInt(object target, string name, params object[] args) => SolidWorksComHelper.CallInt(target, name, args);
        private static string ComCallString(object target, string name, params object[] args) => SolidWorksComHelper.CallString(target, name, args);
        private static object ComOpenDrawing(object swApp, string path, out int errors) => SolidWorksComHelper.OpenDoc6(swApp, path, SwDocDrawing, out errors);
        private static void ComActivateDoc(object swApp, string title) => SolidWorksComHelper.ActivateDoc(swApp, title);

        #endregion

        public static List<PrintJobItem> CollectOpenDrawings(string defaultPrinter)
        {
            object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(false);
            var list = new List<PrintJobItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            object[] docs = ComCall(swApp, "GetDocuments") as object[];
            if (docs == null) return list;

            int idx = 1;
            foreach (object doc in docs)
            {
                if (doc == null) continue;
                if (ComCallInt(doc, "GetType") != SwDocDrawing) continue;

                string path = ComCallString(doc, "GetPathName");
                if (string.IsNullOrWhiteSpace(path)) continue;
                if (!seen.Add(path)) continue;

                list.Add(new PrintJobItem
                {
                    Index = idx++,
                    FileName = Path.GetFileName(path),
                    FilePath = path,
                    PrinterName = defaultPrinter,
                    InMemoryDoc = doc
                });
            }
            return list;
        }

        public static PrintPipelineSummary PrintAll(
            List<PrintJobItem> items,
            bool launchIfNotRunning,
            IProgress<PrintProgressInfo> progress,
            CancellationToken ct,
            string pdfOutputFolder = "",
            int pdfOutputMode = 0,
            bool preservePdfSubfolders = true)
        {
            var summary = new PrintPipelineSummary { Total = items.Count };
            if (items.Count == 0) return summary;

            string commonRoot = ComputeCommonRootFolder(items.Where(x => x.IsEnabled));
            int enabledTotal = items.Count(x => x.IsEnabled);
            int processedEnabled = 0;

            object swApp = null;
            string origTitle = "";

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
                    if (!item.IsEnabled)
                    {
                        item.StatusText = Loc.T("cs.x0860");
                        summary.Skipped++;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(item.PrinterName))
                    {
                        item.StatusText = Loc.T("cs.x1473");
                        item.Details = Loc.T("cs.x0739");
                        summary.Errors++;
                        continue;
                    }

                    bool isPdfExport = item.PrinterName.Equals(PdfExportPrinterName, StringComparison.OrdinalIgnoreCase);
                    bool isInputPdf = item.FilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

                    processedEnabled++;
                    progress?.Report(new PrintProgressInfo
                    {
                        Current = processedEnabled,
                        Total = Math.Max(1, enabledTotal),
                        Message = isPdfExport
                            ? Loc.T("cs.x0497", processedEnabled, enabledTotal, item.FileName)
                            : Loc.T("cs.x0486", processedEnabled, enabledTotal, item.FileName, item.PrinterName)
                    });

                    // Ready PDF files are printed directly without launching SolidWorks
                    if (isInputPdf)
                    {
                        try
                        {
                            if (isPdfExport)
                            {
                                string dest = BuildPdfPath(item.FilePath, pdfOutputFolder, pdfOutputMode, preservePdfSubfolders, commonRoot);
                                if (!string.Equals(Path.GetFullPath(item.FilePath), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                                {
                                    File.Copy(item.FilePath, dest, overwrite: true);
                                    item.StatusText = Loc.T("cs.x1460");
                                    item.Details = dest;
                                    summary.Printed++;
                                }
                                else
                                {
                                    item.StatusText = Loc.T("cs.x0863");
                                    summary.Skipped++;
                                }
                            }
                            else
                            {
                                PdfPrintHelper.PrintPdf(
                                    item.FilePath,
                                    item.PrinterName,
                                    item.PaperSize,
                                    item.Orientation,
                                    item.ScaleToFit,
                                    item.Copies,
                                    item.PaperSource);
                                item.StatusText = Loc.T("cs.x1459");
                                item.Details = Loc.T("cs.x0234", item.PrinterName, item.PaperSize, item.Orientation, item.Copies);
                                summary.Printed++;
                            }
                        }
                        catch (Exception ex)
                        {
                            item.StatusText = Loc.T("cs.x1474");
                            item.Details = ex.Message;
                            summary.Errors++;
                        }
                        continue;
                    }

                    if (swApp == null)
                    {
                        swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(launchIfNotRunning);
                        try
                        {
                            object orig = ComCall(swApp, "ActiveDoc");
                            if (orig != null) origTitle = ComCallString(orig, "GetTitle");
                        }
                        catch { }
                    }

                    object doc = item.InMemoryDoc;
                    bool openedByUs = false;

                    try
                    {
                        if (doc == null)
                        {
                            doc = ComCall(swApp, "GetOpenDocumentByName", item.FilePath);
                            if (doc == null)
                            {
                                doc = ComOpenDrawing(swApp, item.FilePath, out int err);
                                if (doc == null)
                                    throw new InvalidOperationException(Loc.T("cs.x0700", err));
                                openedByUs = true;
                            }
                        }

                        string title = ComCallString(doc, "GetTitle");
                        ComActivateDoc(swApp, title);

                        // Exit "Edit Sheet Format" mode if active — otherwise SolidWorks prints only the border/title block!
                        try { ComCall(doc, "EditSheet"); } catch { }

                        // Apply PageSetup (PaperSize, Orientation, ScaleToFit)
                        if (!isPdfExport)
                        {
                            try { ComSetProp(doc, "Printer", item.PrinterName); } catch { }
                        }

                        object pageSetup = ComCall(doc, "PageSetup");
                        if (pageSetup != null)
                        {
                            int dmPaper = MapPaperSizeToDmPaper(item.PaperSize);
                            if (dmPaper > 0)
                            {
                                try { ComSetProp(pageSetup, "PrinterPaperSize", dmPaper); } catch { }
                            }

                            if (!isPdfExport)
                            {
                                int binId = PrinterPaperSourceHelper.ResolveBinId(item.PrinterName, item.PaperSource);
                                if (binId > 0)
                                {
                                    try { ComSetProp(pageSetup, "PrinterPaperSource", binId); } catch { }
                                }
                            }

                            int orient = MapOrientation(item.Orientation);
                            if (orient > 0)
                            {
                                try { ComSetProp(pageSetup, "Orientation", orient); } catch { }
                            }

                            try { ComSetProp(pageSetup, "ScaleToFit", item.ScaleToFit); } catch { }
                        }

                        object ext = ComCall(doc, "Extension");
                        if (ext == null)
                            throw new InvalidOperationException(Loc.T("cs.x0706"));

                        if (isPdfExport)
                        {
                            string pdfPath = BuildPdfPath(item.FilePath, pdfOutputFolder, pdfOutputMode, preservePdfSubfolders, commonRoot);
                            ExportDrawingToPdf(swApp, doc, ext, pdfPath);
                            item.StatusText = Loc.T("cs.x1458");
                            item.Details = pdfPath;
                            summary.Printed++;
                        }
                        else
                        {
                            string printToFile = item.PrinterName.Contains("Print to PDF", StringComparison.OrdinalIgnoreCase)
                                ? BuildPdfPath(item.FilePath, pdfOutputFolder, pdfOutputMode, preservePdfSubfolders, commonRoot)
                                : "";

                            PrintDocument(doc, ext, item.Copies, item.PrinterName, printToFile);
                            item.StatusText = Loc.T("cs.x1467");
                            item.Details = Loc.T("cs.x0233", item.PrinterName, item.PaperSize, item.PaperSource, item.Orientation, item.Copies);
                            summary.Printed++;
                        }
                    }
                    catch (Exception ex)
                    {
                        var realEx = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                        item.StatusText = Loc.T("cs.x1474");
                        item.Details = realEx.Message;
                        summary.Errors++;
                    }
                    finally
                    {
                        if (openedByUs && doc != null)
                        {
                            try { ComCall(swApp, "CloseDoc", ComCallString(doc, "GetTitle")); } catch { }
                        }
                    }
                }
            }
            finally
            {
                if (swApp != null && !string.IsNullOrWhiteSpace(origTitle))
                {
                    try { ComActivateDoc(swApp, origTitle); } catch { }
                }
            }

            return summary;
        }

        /// <summary>
        /// Computes the deepest common parent directory across all queued items.
        /// </summary>
        public static string ComputeCommonRootFolder(IEnumerable<PrintJobItem> items)
        {
            var dirs = items?
                .Select(i => string.IsNullOrWhiteSpace(i?.FilePath) ? "" : Path.GetDirectoryName(i.FilePath))
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Select(d => Path.GetFullPath(d).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (dirs == null || dirs.Count == 0) return "";
            if (dirs.Count == 1) return dirs[0];

            string[] firstParts = dirs[0].Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            int commonLen = firstParts.Length;

            for (int i = 1; i < dirs.Count; i++)
            {
                string[] parts = dirs[i].Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                commonLen = Math.Min(commonLen, parts.Length);
                for (int k = 0; k < commonLen; k++)
                {
                    if (!string.Equals(firstParts[k], parts[k], StringComparison.OrdinalIgnoreCase))
                    {
                        commonLen = k;
                        break;
                    }
                }
                if (commonLen == 0) return "";
            }

            string joined = string.Join(Path.DirectorySeparatorChar.ToString(), firstParts.Take(commonLen));
            if (joined.Length == 2 && joined[1] == ':')
                joined += Path.DirectorySeparatorChar;
            return joined;
        }

        public static string ResolveEffectivePdfFolder(IEnumerable<PrintJobItem> items, string customFolder, int pdfOutputMode)
        {
            string commonRoot = ComputeCommonRootFolder(items);
            if (pdfOutputMode == 2 && !string.IsNullOrWhiteSpace(customFolder))
                return customFolder.Trim();
            if (pdfOutputMode == 0 && !string.IsNullOrWhiteSpace(commonRoot))
                return Path.Combine(commonRoot, "PDF");
            return commonRoot;
        }

        private static string BuildPdfPath(
            string drawingPath,
            string pdfOutputFolder,
            int pdfOutputMode = 0,
            bool preservePdfSubfolders = true,
            string commonRoot = "")
        {
            string baseName = Path.GetFileNameWithoutExtension(drawingPath) + ".pdf";
            string srcDir = Path.GetDirectoryName(drawingPath) ?? "";

            // Mode 1: Save directly next to each drawing
            if (pdfOutputMode == 1)
                return Path.ChangeExtension(drawingPath, ".pdf");

            // Mode 2: Custom folder; Mode 0: Subfolder \PDF under common root (or next to drawing if no root)
            string targetBaseDir;
            if (pdfOutputMode == 2)
            {
                if (string.IsNullOrWhiteSpace(pdfOutputFolder))
                    return Path.ChangeExtension(drawingPath, ".pdf");
                targetBaseDir = pdfOutputFolder.Trim();
            }
            else
            {
                string rootForSub = !string.IsNullOrWhiteSpace(commonRoot) ? commonRoot : srcDir;
                targetBaseDir = string.IsNullOrWhiteSpace(rootForSub) ? "" : Path.Combine(rootForSub, "PDF");
            }

            if (string.IsNullOrWhiteSpace(targetBaseDir))
                return Path.ChangeExtension(drawingPath, ".pdf");

            string finalDir = targetBaseDir;
            if (preservePdfSubfolders && !string.IsNullOrWhiteSpace(commonRoot) && !string.IsNullOrWhiteSpace(srcDir))
            {
                try
                {
                    string rel = Path.GetRelativePath(commonRoot, srcDir);
                    if (!string.IsNullOrWhiteSpace(rel) && rel != "." && !rel.StartsWith("..", StringComparison.Ordinal))
                        finalDir = Path.Combine(targetBaseDir, rel);
                }
                catch { }
            }

            Directory.CreateDirectory(finalDir);
            return Path.Combine(finalDir, baseName);
        }

        private static int[] GetSheetPageArray(object doc)
        {
            try
            {
                int count = ComCallInt(doc, "GetSheetCount");
                if (count > 0)
                    return Enumerable.Range(1, count).ToArray();
            }
            catch { }

            try
            {
                if (ComCall(doc, "GetSheetNames") is object[] names && names.Length > 0)
                    return Enumerable.Range(1, names.Length).ToArray();
            }
            catch { }

            return null;
        }

        private static void PrintDocument(object doc, object ext, int copies, string printerName, string printToFile)
        {
            // NOTE: Passing an empty int[0] to SolidWorks PrintOut3 causes 0 pages to be printed without throwing!
            // Passing [1..sheetCount] (or null) prints all sheets.
            int[] pages = GetSheetPageArray(doc);

            try
            {
                ComCall(ext, "PrintOut3", pages, copies, true, printerName, printToFile ?? "", false);
                return;
            }
            catch { }

            if (pages != null)
            {
                try
                {
                    ComCall(ext, "PrintOut3", null, copies, true, printerName, printToFile ?? "", false);
                    return;
                }
                catch { }
            }

            ComCall(ext, "PrintOut2", pages, copies, true, printerName, printToFile ?? "");
        }

        private static void ExportDrawingToPdf(object swApp, object doc, object ext, string pdfPath)
        {
            string outDir = Path.GetDirectoryName(pdfPath);
            if (!string.IsNullOrEmpty(outDir))
                Directory.CreateDirectory(outDir);

            // Prepare IExportPdfData: export all sheets silently without opening PDF viewer after save
            object exportPdfData = null;
            try
            {
                exportPdfData = ComCall(swApp, "GetExportFileData", 1); // swExportPdfData = 1
                if (exportPdfData != null)
                {
                    try { ComCall(exportPdfData, "SetSheets", 1, null); } catch { } // swExportData_ExportAllSheets = 1
                    try { ComSetProp(exportPdfData, "ViewPdfAfterSaving", false); } catch { }
                }
            }
            catch { exportPdfData = null; }

            Exception lastEx = null;
            int lastErr = 0;

            // Attempt 1: IModelDocExtension.SaveAs3 with DispatchWrapper(exportPdfData) + DispatchWrapper(null)
            // SolidWorks 2024-2026 requires explicit VT_DISPATCH wrappers; raw C# null sends VT_EMPTY and throws DISP_E_TYPEMISMATCH.
            if (exportPdfData != null)
            {
                if (TryInvokeSaveAs3(ext, pdfPath, exportPdfData, out int err1, out Exception ex1))
                    return;
                lastErr = err1;
                lastEx = ex1;
            }

            // Attempt 2: IModelDocExtension.SaveAs3 with null ExportData (uses SolidWorks built-in PDF settings)
            if (TryInvokeSaveAs3(ext, pdfPath, null, out int err2, out Exception ex2))
                return;
            if (err2 != 0) lastErr = err2;
            if (ex2 != null) lastEx = ex2;

            // Attempt 3: IModelDocExtension.SaveAs2 with DispatchWrapper(exportPdfData)
            try
            {
                object[] args = { pdfPath, 0, 1, new DispatchWrapper(exportPdfData), false, 0, 0 };
                var pmod = new ParameterModifier(7);
                pmod[5] = true;
                pmod[6] = true;
                object res = ext.GetType().InvokeMember("SaveAs2", BindingFlags.InvokeMethod, null, ext, args, new[] { pmod }, null, null);
                if (res != null && Convert.ToBoolean(res))
                    return;
                int err = args[5] != null ? Convert.ToInt32(args[5]) : 0;
                if (err != 0) lastErr = err;
            }
            catch (Exception ex)
            {
                lastEx = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
            }

            // Attempt 4: IModelDoc2.SaveAs4 (zero IDispatch params, universal fallback across all SW versions)
            try
            {
                object[] args4 = { pdfPath, 0, 1, 0, 0 };
                var pmod4 = new ParameterModifier(5);
                pmod4[3] = true;
                pmod4[4] = true;
                object res4 = doc.GetType().InvokeMember("SaveAs4", BindingFlags.InvokeMethod, null, doc, args4, new[] { pmod4 }, null, null);
                if (res4 != null && Convert.ToBoolean(res4))
                    return;
                int err4 = args4[3] != null ? Convert.ToInt32(args4[3]) : 0;
                if (err4 != 0) lastErr = err4;
            }
            catch (Exception ex)
            {
                lastEx = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
            }

            if (lastErr != 0)
                throw new InvalidOperationException(Loc.T("cs.x0194", lastErr));
            if (lastEx != null)
                throw new InvalidOperationException(Loc.T("cs.x0703") + " (" + lastEx.Message + ")", lastEx);
            throw new InvalidOperationException(Loc.T("cs.x0703"));
        }

        private static bool TryInvokeSaveAs3(object ext, string pdfPath, object exportPdfData, out int errCode, out Exception error)
        {
            errCode = 0;
            error = null;
            try
            {
                object[] args = { pdfPath, 0, 1, new DispatchWrapper(exportPdfData), new DispatchWrapper(null), 0, 0 };
                var pmod = new ParameterModifier(7);
                pmod[5] = true;
                pmod[6] = true;
                object res = ext.GetType().InvokeMember("SaveAs3", BindingFlags.InvokeMethod, null, ext, args, new[] { pmod }, null, null);
                if (res != null && Convert.ToBoolean(res))
                    return true;
                errCode = args[5] != null ? Convert.ToInt32(args[5]) : 0;
                return false;
            }
            catch (Exception ex)
            {
                error = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                return false;
            }
        }

        /// <summary>
        /// Finds .SLDDRW drawings for all components in an assembly (even when parts live in other folders).
        /// </summary>
        public static List<string> CollectDrawingsFromAssembly(
            string assemblyPath,
            bool launchIfNotRunning,
            IEnumerable<string> extraSearchFolders = null)
        {
            var compPaths = SolidWorksDxfExporter.CollectAssemblyComponentPaths(assemblyPath, launchIfNotRunning);
            var found = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var searchDirs = new List<string>();
            if (!string.IsNullOrWhiteSpace(assemblyPath))
            {
                string asmDir = Path.GetDirectoryName(assemblyPath);
                if (!string.IsNullOrWhiteSpace(asmDir) && Directory.Exists(asmDir))
                    searchDirs.Add(asmDir);
            }
            if (extraSearchFolders != null)
            {
                foreach (string d in extraSearchFolders)
                {
                    if (!string.IsNullOrWhiteSpace(d) && Directory.Exists(d) && !searchDirs.Contains(d, StringComparer.OrdinalIgnoreCase))
                        searchDirs.Add(d);
                }
            }

            foreach (string comp in compPaths)
            {
                if (string.IsNullOrWhiteSpace(comp)) continue;
                string drwSameDir = Path.ChangeExtension(comp, ".slddrw");
                if (File.Exists(drwSameDir))
                {
                    if (seen.Add(drwSameDir))
                        found.Add(drwSameDir);
                    continue;
                }

                // Fallback: search by base name in assembly folder & extra folders (including subfolders)
                string targetName = Path.GetFileNameWithoutExtension(comp) + ".slddrw";
                foreach (string dir in searchDirs)
                {
                    try
                    {
                        foreach (string match in Directory.EnumerateFiles(dir, targetName, SearchOption.AllDirectories))
                        {
                            if (!Path.GetFileName(match).StartsWith("~$", StringComparison.OrdinalIgnoreCase) && seen.Add(match))
                            {
                                found.Add(match);
                                break;
                            }
                        }
                    }
                    catch { }
                }
            }

            return found;
        }

        private static int MapPaperSizeToDmPaper(string paperSize)
        {
            return (paperSize ?? "").ToUpperInvariant() switch
            {
                "LETTER" => 1,
                "A3" => 8,
                "A4" => 9,
                "A2" => 66,
                "A1" => 25,
                "A0" => 24,
                _ => 0 // Auto
            };
        }

        private static int MapOrientation(string orient)
        {
            if (string.IsNullOrWhiteSpace(orient)) return 0;
            if (orient.StartsWith(Loc.T("cs.x0581"), StringComparison.OrdinalIgnoreCase) || orient.Equals("Portrait", StringComparison.OrdinalIgnoreCase))
                return 1; // swPageSetupOrient_Portrait
            if (orient.StartsWith(Loc.T("cs.x0325"), StringComparison.OrdinalIgnoreCase) || orient.Equals("Landscape", StringComparison.OrdinalIgnoreCase))
                return 2; // swPageSetupOrient_Landscape
            return 0; // Auto
        }
    }
}
