using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace ToolArmory
{
    /// <summary>
    /// Queries Windows printer paper sources / trays (e.g. Roll, Sheet, Tray 1) via winspool.drv DeviceCapabilities.
    /// </summary>
    public static class PrinterPaperSourceHelper
    {
        private const int DC_BINS = 6;
        private const int DC_BINNAMES = 12;
        private const int PRINTER_ATTRIBUTE_WORK_OFFLINE = 0x00000400;
        private const int PRINTER_STATUS_OFFLINE = 0x00000080;

        public static string[] DefaultPaperSources => new string[] {
            "Auto",
            Loc.T("cs.x0188"),
            Loc.T("cs.x0195")
        };

        private static readonly object BinsCacheLock = new();
        private static readonly Dictionary<string, List<string>> BinsCache = new(StringComparer.OrdinalIgnoreCase);

        public static List<string> GetPaperSourceNamesForPrinter(string printerName)
        {
            if (string.IsNullOrWhiteSpace(printerName) ||
                printerName.Equals(SolidWorksPrintPipeline.PdfExportPrinterName, StringComparison.OrdinalIgnoreCase))
            {
                return new List<string> { "Auto" };
            }

            lock (BinsCacheLock)
            {
                if (BinsCache.TryGetValue(printerName, out var cached))
                    return new List<string>(cached);
            }

            var list = new List<string> { "Auto" };
            var bins = GetPrinterBins(printerName);
            foreach (var (_, name) in bins)
            {
                if (!list.Contains(name, StringComparer.OrdinalIgnoreCase))
                    list.Add(name);
            }

            lock (BinsCacheLock)
            {
                BinsCache[printerName] = list;
            }
            return new List<string>(list);
        }

        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int DeviceCapabilities(
            string pDevice,
            string pPort,
            short fwCapability,
            IntPtr pOutput,
            IntPtr pDevMode);

        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool OpenPrinter(string pPrinterName, out IntPtr phPrinter, IntPtr pDefault);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetPrinter(IntPtr hPrinter, int Level, IntPtr pPrinter, int cbBuf, out int pcbNeeded);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PRINTER_INFO_2_PARTIAL
        {
            public IntPtr pServerName;
            public IntPtr pPrinterName;
            public IntPtr pShareName;
            public IntPtr pPortName;
            public IntPtr pDriverName;
            public IntPtr pComment;
            public IntPtr pLocation;
            public IntPtr pDevMode;
            public IntPtr pSepFile;
            public IntPtr pPrintProcessor;
            public IntPtr pDatatype;
            public IntPtr pParameters;
            public IntPtr pSecurityDescriptor;
            public int Attributes;
            public int Priority;
            public int DefaultPriority;
            public int StartTime;
            public int UntilTime;
            public int Status;
            public int cJobs;
            public int AveragePPM;
        }

        /// <summary>
        /// Checks Win32 PRINTER_INFO_2 Attributes (PRINTER_ATTRIBUTE_WORK_OFFLINE) and Status (PRINTER_STATUS_OFFLINE),
        /// which detects USB/local printers like HP 1022 that are turned off even when PrintQueue.IsOffline is false.
        /// </summary>
        public static bool IsPrinterWorkOffline(string printerName)
        {
            if (string.IsNullOrWhiteSpace(printerName)) return false;
            IntPtr hPrinter = IntPtr.Zero;
            try
            {
                if (!OpenPrinter(printerName, out hPrinter, IntPtr.Zero) || hPrinter == IntPtr.Zero)
                    return false;

                GetPrinter(hPrinter, 2, IntPtr.Zero, 0, out int needed);
                if (needed <= 0) return false;

                IntPtr buf = Marshal.AllocHGlobal(needed);
                try
                {
                    if (!GetPrinter(hPrinter, 2, buf, needed, out _))
                        return false;
                    var info = Marshal.PtrToStructure<PRINTER_INFO_2_PARTIAL>(buf);
                    return (info.Attributes & PRINTER_ATTRIBUTE_WORK_OFFLINE) != 0 ||
                           (info.Status & PRINTER_STATUS_OFFLINE) != 0;
                }
                finally
                {
                    Marshal.FreeHGlobal(buf);
                }
            }
            catch
            {
                return false;
            }
            finally
            {
                if (hPrinter != IntPtr.Zero)
                    ClosePrinter(hPrinter);
            }
        }

        public static List<(short BinId, string Name)> GetPrinterBins(string printerName)
        {
            var result = new List<(short, string)>();
            if (string.IsNullOrWhiteSpace(printerName)) return result;

            try
            {
                int count = DeviceCapabilities(printerName, null, DC_BINS, IntPtr.Zero, IntPtr.Zero);
                if (count <= 0) return result;

                IntPtr binsPtr = Marshal.AllocHGlobal(count * sizeof(short));
                IntPtr namesPtr = Marshal.AllocHGlobal(count * 24 * sizeof(char));
                try
                {
                    int gotBins = DeviceCapabilities(printerName, null, DC_BINS, binsPtr, IntPtr.Zero);
                    int gotNames = DeviceCapabilities(printerName, null, DC_BINNAMES, namesPtr, IntPtr.Zero);
                    int n = Math.Min(gotBins, gotNames);
                    for (int i = 0; i < n; i++)
                    {
                        short binId = Marshal.ReadInt16(binsPtr, i * sizeof(short));
                        IntPtr nameAddr = IntPtr.Add(namesPtr, i * 24 * sizeof(char));
                        string name = Marshal.PtrToStringUni(nameAddr, 24)?.TrimEnd('\0').Trim() ?? "";
                        if (!string.IsNullOrWhiteSpace(name))
                            result.Add((binId, name));
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(binsPtr);
                    Marshal.FreeHGlobal(namesPtr);
                }
            }
            catch { }

            return result;
        }

        /// <summary>
        /// Resolves a UI paper source choice ("Auto", "Roll", "Sheet / Tray", or exact bin name)
        /// to the Windows DEVMODE dmDefaultSource integer for the given printer. Returns 0 if Auto/default.
        /// </summary>
        public static int ResolveBinId(string printerName, string paperSource)
        {
            if (string.IsNullOrWhiteSpace(paperSource) ||
                paperSource.Equals("Auto", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            var bins = GetPrinterBins(printerName);
            if (bins.Count > 0)
            {
                // Exact match first
                foreach (var (id, name) in bins)
                {
                    if (name.Equals(paperSource, StringComparison.OrdinalIgnoreCase))
                        return id;
                }

                // Roll feed match
                if (paperSource.Contains("Roll", StringComparison.OrdinalIgnoreCase) ||
                    paperSource.Contains(Loc.T("cs.x0919"), StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var (id, name) in bins)
                    {
                        if (name.Contains("Roll", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains(Loc.T("cs.x0919"), StringComparison.OrdinalIgnoreCase))
                            return id;
                    }
                    // Common HP/Canon/Epson roll bin fallback (DMBIN_FORMSOURCE = 15)
                    return 15;
                }

                // Sheet / Tray match
                if (paperSource.Contains("Sheet", StringComparison.OrdinalIgnoreCase) ||
                    paperSource.Contains(Loc.T("cs.x0655"), StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var (id, name) in bins)
                    {
                        if (name.Contains("Sheet", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("Tray", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("Cassette", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains(Loc.T("cs.x0655"), StringComparison.OrdinalIgnoreCase) ||
                            name.Contains(Loc.T("cs.x0331"), StringComparison.OrdinalIgnoreCase))
                            return id;
                    }
                    return 1; // DMBIN_UPPER / Tray 1
                }
            }

            if (paperSource.Contains("Roll", StringComparison.OrdinalIgnoreCase))
                return 15; // DMBIN_FORMSOURCE

            return 0;
        }
    }
}
