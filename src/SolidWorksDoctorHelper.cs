using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace ToolArmory
{
    public sealed class SwProcessInfo
    {
        public int Pid { get; set; }
        public string Name { get; set; } = "";
        public double MemoryMb { get; set; }
        public bool Responding { get; set; }
        public string StatusText => Responding ? "OK" : "NOT RESPONDING";
    }

    public sealed class SwTemplateAuditRow
    {
        public string SwVersion { get; set; } = "";
        public string Kind { get; set; } = ""; // Part / Assembly / Drawing / Folder
        public string RegistryValueName { get; set; } = "";
        public string RegistrySubKey { get; set; } = "";
        public string CurrentPath { get; set; } = "";
        public bool ExistsOnDisk { get; set; }
        public string SuggestedPath { get; set; } = "";
        public string StatusIcon => ExistsOnDisk ? "✅ OK" : "❌ BROKEN";
    }

    public sealed class FlatPatternDiagReport
    {
        public bool Connected { get; set; }
        public string PartTitle { get; set; } = "";
        public string PartPath { get; set; } = "";
        public string ActiveConfig { get; set; } = "";
        public int SolidBodyCount { get; set; }
        public bool HasSheetMetalFeature { get; set; }
        public int FlatPatternCount { get; set; }
        public bool FlatPatternSuppressed { get; set; }
        public int FlatPatternErrorCode { get; set; }
        public int BendState { get; set; } // 1=Bent, 2=Flattened, 3=None
        public List<string> ErroredFeatures { get; set; } = new();
        public List<string> SuppressedBendFeatures { get; set; } = new();
        public List<string> Findings { get; set; } = new();
        public double FlatLengthMm { get; set; }
        public double FlatWidthMm { get; set; }
        public double FlatThickMm { get; set; }
        public bool IsHealthy => Connected && HasSheetMetalFeature && FlatPatternCount > 0 && FlatPatternErrorCode == 0 && ErroredFeatures.Count == 0;
    }

    /// <summary>
    /// Diagnostics & safe repair helper for SolidWorks startup/template issues
    /// and Sheet Metal flat-pattern bugs.
    /// </summary>
    public static class SolidWorksDoctorHelper
    {
        private static readonly string[] SwProcessNames =
        {
            "SLDWORKS",
            "sldworks_fs",
            "SLDWORKS_CrashReporter",
            "swvbaserver",
            "sldbgproc",
            "sldProcMon",
            "swcefsubproc",
            "sldworks_s"
        };

        // ═══════════════════════════════════════════════════════════════
        //  TAB 1: PROCESSES, REGISTRY TEMPLATES, TEMP CLEANUP, SAFE MODE
        // ═══════════════════════════════════════════════════════════════

        public static List<SwProcessInfo> ScanSwProcesses()
        {
            var list = new List<SwProcessInfo>();
            foreach (string procName in SwProcessNames)
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName(procName))
                    {
                        try
                        {
                            list.Add(new SwProcessInfo
                            {
                                Pid = p.Id,
                                Name = p.ProcessName,
                                MemoryMb = Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1),
                                Responding = SafeResponding(p)
                            });
                        }
                        catch { }
                        finally { p.Dispose(); }
                    }
                }
                catch { }
            }
            return list.OrderByDescending(x => x.MemoryMb).ToList();
        }

        private static bool SafeResponding(Process p)
        {
            try { return p.Responding; } catch { return true; }
        }

        public static (int killed, List<string> errors) KillAllSwProcesses()
        {
            int killed = 0;
            var errs = new List<string>();
            foreach (string procName in SwProcessNames)
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName(procName))
                    {
                        try
                        {
                            p.Kill(entireProcessTree: true);
                            p.WaitForExit(3000);
                            killed++;
                        }
                        catch (Exception ex)
                        {
                            errs.Add($"{procName} (PID {p.Id}): {ex.Message}");
                        }
                        finally { p.Dispose(); }
                    }
                }
                catch { }
            }
            return (killed, errs);
        }

        public static string FindSolidWorksExePath()
        {
            // 1. Check HKLM\SOFTWARE\SolidWorks\Applications\... or LocalServer32 of SldWorks.Application
            try
            {
                using var clsidKey = Registry.ClassesRoot.OpenSubKey(@"SldWorks.Application\CLSID");
                string clsid = clsidKey?.GetValue("") as string;
                if (!string.IsNullOrWhiteSpace(clsid))
                {
                    using var srv = Registry.ClassesRoot.OpenSubKey($@"CLSID\{clsid}\LocalServer32");
                    string raw = (srv?.GetValue("") as string ?? "").Trim().Trim('"');
                    int exeIdx = raw.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                    if (exeIdx > 0)
                    {
                        string path = raw.Substring(0, exeIdx + 4).Trim('"');
                        if (File.Exists(path)) return path;
                    }
                }
            }
            catch { }

            // 2. Fallback scan Program Files
            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };
            foreach (var r in roots.Where(x => !string.IsNullOrEmpty(x)))
            {
                string direct = Path.Combine(r, "SOLIDWORKS Corp", "SOLIDWORKS", "SLDWORKS.exe");
                if (File.Exists(direct)) return direct;
                try
                {
                    string corp = Path.Combine(r, "SOLIDWORKS Corp");
                    if (Directory.Exists(corp))
                    {
                        var found = Directory.EnumerateFiles(corp, "SLDWORKS.exe", SearchOption.AllDirectories).FirstOrDefault();
                        if (!string.IsNullOrEmpty(found)) return found;
                    }
                }
                catch { }
            }
            return "";
        }

        public static List<SwTemplateAuditRow> AuditRegistryTemplates()
        {
            var rows = new List<SwTemplateAuditRow>();
            var discoveredTemplates = DiscoverLocalTemplates();

            try
            {
                using var swRoot = Registry.CurrentUser.OpenSubKey(@"Software\SolidWorks");
                if (swRoot == null) return rows;

                var verNames = swRoot.GetSubKeyNames()
                    .Where(n => n.StartsWith("SOLIDWORKS ", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (string ver in verNames)
                {
                    string genSubKey = $@"Software\SolidWorks\{ver}\General";
                    using var genKey = Registry.CurrentUser.OpenSubKey(genSubKey);
                    if (genKey == null) continue;

                    CheckTemplateValue(rows, ver, genSubKey, genKey, "Part", "Default Template - Part", ".prtdot", discoveredTemplates);
                    CheckTemplateValue(rows, ver, genSubKey, genKey, "Assembly", "Default Template - Assembly", ".asmdot", discoveredTemplates);
                    CheckTemplateValue(rows, ver, genSubKey, genKey, "Drawing", "Default Template - Drawing", ".drwdot", discoveredTemplates);

                    // Also check Document Templates folder list
                    string locSubKey = $@"Software\SolidWorks\{ver}\ExtReferences";
                    using var locKey = Registry.CurrentUser.OpenSubKey(locSubKey);
                    if (locKey != null)
                    {
                        string foldersVal = locKey.GetValue("SolidWorks Document Template Folders") as string ?? "";
                        var dirs = foldersVal.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                        bool anyValidDir = dirs.Any(Directory.Exists);
                        string bestDir = discoveredTemplates.Select(Path.GetDirectoryName)
                            .Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d))
                            .GroupBy(d => d, StringComparer.OrdinalIgnoreCase)
                            .OrderByDescending(g => g.Count())
                            .Select(g => g.Key)
                            .FirstOrDefault() ?? "";

                        rows.Add(new SwTemplateAuditRow
                        {
                            SwVersion = ver,
                            Kind = "Templates Folder",
                            RegistrySubKey = locSubKey,
                            RegistryValueName = "SolidWorks Document Template Folders",
                            CurrentPath = foldersVal,
                            ExistsOnDisk = anyValidDir,
                            SuggestedPath = bestDir
                        });
                    }
                }
            }
            catch { }

            return rows;
        }

        private static void CheckTemplateValue(
            List<SwTemplateAuditRow> rows,
            string ver,
            string subKey,
            RegistryKey genKey,
            string kind,
            string valName,
            string ext,
            List<string> discovered)
        {
            string cur = genKey.GetValue(valName) as string ?? "";
            bool exists = !string.IsNullOrWhiteSpace(cur) && File.Exists(cur);
            string suggested = "";

            if (!exists)
            {
                // Prefer template matching the SW year if possible, else first found with matching extension
                string yearToken = ver.Replace("SOLIDWORKS", "", StringComparison.OrdinalIgnoreCase).Trim();
                suggested = discovered.FirstOrDefault(f =>
                                f.EndsWith(ext, StringComparison.OrdinalIgnoreCase) &&
                                f.Contains(yearToken, StringComparison.OrdinalIgnoreCase))
                            ?? discovered.FirstOrDefault(f => f.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                            ?? "";
            }
            else
            {
                suggested = cur;
            }

            rows.Add(new SwTemplateAuditRow
            {
                SwVersion = ver,
                Kind = kind,
                RegistrySubKey = subKey,
                RegistryValueName = valName,
                CurrentPath = cur,
                ExistsOnDisk = exists,
                SuggestedPath = suggested
            });
        }

        public static List<string> DiscoverLocalTemplates()
        {
            var found = new List<string>();
            var roots = new List<string>
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SOLIDWORKS"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "SOLIDWORKS Corp")
            };

            string[] exts = { ".prtdot", ".asmdot", ".drwdot" };
            foreach (string root in roots.Where(Directory.Exists))
            {
                try
                {
                    foreach (string dir in Directory.EnumerateDirectories(root, "*template*", SearchOption.AllDirectories))
                    {
                        try
                        {
                            foreach (string f in Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories))
                            {
                                string ext = Path.GetExtension(f);
                                if (exts.Contains(ext, StringComparer.OrdinalIgnoreCase))
                                    found.Add(f);
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }

            // Prioritize non-tutorial / standard templates (shortest path, avoiding "Tutorial")
            return found
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(f => f.Contains("tutorial", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ThenBy(f => f.Length)
                .ToList();
        }

        public static string BackupSwRegistry(string targetPath = null)
        {
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ToolArmory", "SW_Backups");
                Directory.CreateDirectory(dir);
                targetPath = Path.Combine(dir, $"SolidWorks_HKCU_{DateTime.Now:yyyyMMdd_HHmmss}.reg");
            }

            var psi = new ProcessStartInfo
            {
                FileName = "reg.exe",
                Arguments = $"export \"HKCU\\Software\\SolidWorks\" \"{targetPath}\" /y",
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var proc = Process.Start(psi);
            proc?.WaitForExit(15000);
            if (proc == null || proc.ExitCode != 0 || !File.Exists(targetPath))
            {
                string err = proc?.StandardError.ReadToEnd() ?? "Unknown error";
                throw new InvalidOperationException($"reg.exe export failed: {err}");
            }
            return targetPath;
        }

        public static (int fixedCount, string backupPath) RepairBrokenTemplatePaths(IList<SwTemplateAuditRow> rows)
        {
            string backup = "";
            try { backup = BackupSwRegistry(); } catch { }

            int fixedCount = 0;
            foreach (var row in rows)
            {
                if (row.ExistsOnDisk || string.IsNullOrWhiteSpace(row.SuggestedPath)) continue;
                try
                {
                    using var key = Registry.CurrentUser.OpenSubKey(row.RegistrySubKey, writable: true);
                    if (key == null) continue;
                    key.SetValue(row.RegistryValueName, row.SuggestedPath, RegistryValueKind.String);
                    fixedCount++;
                }
                catch { }
            }
            return (fixedCount, backup);
        }

        public static (int deletedFiles, long freedBytes) CleanSwTempAndJournals()
        {
            int count = 0;
            long bytes = 0;

            void TryDeleteFile(string path)
            {
                try
                {
                    var fi = new FileInfo(path);
                    long len = fi.Exists ? fi.Length : 0;
                    File.Delete(path);
                    count++;
                    bytes += len;
                }
                catch { }
            }

            void TryDeleteDir(string dir)
            {
                try
                {
                    foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                        TryDeleteFile(f);
                    Directory.Delete(dir, true);
                }
                catch { }
            }

            // 1. %TEMP%\swx*
            string temp = Path.GetTempPath();
            if (Directory.Exists(temp))
            {
                try
                {
                    foreach (var d in Directory.EnumerateDirectories(temp, "swx*"))
                        TryDeleteDir(d);
                    foreach (var f in Directory.EnumerateFiles(temp, "swx*"))
                        TryDeleteFile(f);
                }
                catch { }
            }

            // 2. %APPDATA%\SOLIDWORKS\*\swxJRNL.swj (corrupted journal files often block SW launch)
            string swAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SOLIDWORKS");
            if (Directory.Exists(swAppData))
            {
                try
                {
                    foreach (var f in Directory.EnumerateFiles(swAppData, "swxJRNL*.swj", SearchOption.AllDirectories))
                        TryDeleteFile(f);
                }
                catch { }
            }

            return (count, bytes);
        }

        public static string LaunchSolidWorksSafeMode(bool softwareOpenGl)
        {
            string exe = FindSolidWorksExePath();
            if (string.IsNullOrWhiteSpace(exe))
                throw new FileNotFoundException(Loc.T("cs.x0193"));

            // /SafeMode skips add-ins & user customization; software OpenGL flag is /m or handled via SW Rx,
            // standard SLDWORKS.exe supports /SafeMode (SW 2018+)
            string args = softwareOpenGl ? "/SafeMode /r" : "/SafeMode";
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args,
                UseShellExecute = true
            });
            return $"{exe} {args}";
        }

        // ═══════════════════════════════════════════════════════════════
        //  TAB 2: SHEET METAL FLAT-PATTERN DIAGNOSTICS & AUTO-FIXER
        // ═══════════════════════════════════════════════════════════════

        private const int SwDocPart = 1;
        private const int SwSolidBody = 0;
        private const int SwExportToDwgSheetMetal = 1;

        public static FlatPatternDiagReport DiagnoseActiveFlatPattern()
        {
            var rep = new FlatPatternDiagReport();
            object swApp = SolidWorksComHelper.TryGetActiveSolidWorks();
            if (swApp == null)
            {
                rep.Connected = false;
                rep.Findings.Add(Loc.T("swdoc.fp.no_sw"));
                return rep;
            }

            object doc = SolidWorksComHelper.Call(swApp, "ActiveDoc");
            if (doc == null)
            {
                rep.Connected = false;
                rep.Findings.Add(Loc.T("swdoc.fp.no_doc"));
                return rep;
            }

            int docType = SolidWorksComHelper.CallInt(doc, "GetType");
            if (docType != SwDocPart)
            {
                rep.Connected = false;
                rep.Findings.Add(Loc.T("swdoc.fp.not_part"));
                return rep;
            }

            rep.Connected = true;
            rep.PartTitle = SolidWorksComHelper.CallString(doc, "GetTitle");
            rep.PartPath = SolidWorksComHelper.CallString(doc, "GetPathName");
            try
            {
                object cfg = SolidWorksComHelper.Call(doc, "GetActiveConfiguration");
                if (cfg != null) rep.ActiveConfig = SolidWorksComHelper.CallString(cfg, "Name");
            }
            catch { }

            try
            {
                object bodiesObj = SolidWorksComHelper.Call(doc, "GetBodies2", SwSolidBody, true);
                if (bodiesObj is object[] arr) rep.SolidBodyCount = arr.Length;
            }
            catch { }

            try { rep.BendState = SolidWorksComHelper.CallInt(doc, "GetBendState"); } catch { }

            // Walk feature tree
            object feat = SolidWorksComHelper.Call(doc, "FirstFeature");
            while (feat != null)
            {
                string fName = "";
                string fType = "";
                try { fName = SolidWorksComHelper.CallString(feat, "Name"); } catch { }
                try { fType = SolidWorksComHelper.CallString(feat, "GetTypeName2"); } catch { }

                bool isSuppressed = IsFeatureSuppressed(feat);
                int errCode = GetFeatureErrorCode(feat, out bool isWarning);

                if (fType.Equals("SheetMetal", StringComparison.OrdinalIgnoreCase) ||
                    fType.Equals("SMBaseFlange", StringComparison.OrdinalIgnoreCase) ||
                    fType.Equals("ConvertToSheetMetal", StringComparison.OrdinalIgnoreCase))
                {
                    rep.HasSheetMetalFeature = true;
                }

                if (fType.Equals("FlatPattern", StringComparison.OrdinalIgnoreCase))
                {
                    rep.FlatPatternCount++;
                    rep.FlatPatternSuppressed = isSuppressed;
                    if (errCode != 0 && !isWarning)
                        rep.FlatPatternErrorCode = errCode;
                }

                if (errCode != 0 && !isWarning)
                {
                    rep.ErroredFeatures.Add($"{fName} [{fType}] (err={errCode})");
                }

                if (isSuppressed && IsBendFeatureType(fType))
                {
                    rep.SuppressedBendFeatures.Add($"{fName} [{fType}]");
                }

                feat = SolidWorksComHelper.Call(feat, "GetNextFeature");
            }

            // Read part bounding box (meters -> mm)
            try
            {
                if (SolidWorksComHelper.Call(doc, "GetPartBox", true) is double[] box && box.Length >= 6)
                {
                    double dx = Math.Abs(box[3] - box[0]) * 1000.0;
                    double dy = Math.Abs(box[4] - box[1]) * 1000.0;
                    double dz = Math.Abs(box[5] - box[2]) * 1000.0;
                    var dims = new[] { dx, dy, dz }.OrderByDescending(v => v).ToArray();
                    rep.FlatLengthMm = Math.Round(dims[0], 1);
                    rep.FlatWidthMm = Math.Round(dims[1], 1);
                    rep.FlatThickMm = Math.Round(dims[2], 2);
                }
            }
            catch { }

            // Build human-readable findings
            if (!rep.HasSheetMetalFeature)
                rep.Findings.Add(Loc.T("swdoc.fp.find.no_sm"));
            if (rep.SolidBodyCount > 1)
                rep.Findings.Add(Loc.T("swdoc.fp.find.multibody", rep.SolidBodyCount));
            if (rep.FlatPatternCount == 0 && rep.HasSheetMetalFeature)
                rep.Findings.Add(Loc.T("swdoc.fp.find.no_fp"));
            if (rep.FlatPatternErrorCode != 0)
                rep.Findings.Add(Loc.T("swdoc.fp.find.fp_err", rep.FlatPatternErrorCode));
            if (rep.ErroredFeatures.Count > 0)
                rep.Findings.Add(Loc.T("swdoc.fp.find.feat_err", string.Join(", ", rep.ErroredFeatures.Take(6))));
            if (rep.SuppressedBendFeatures.Count > 0)
                rep.Findings.Add(Loc.T("swdoc.fp.find.supp_bends", string.Join(", ", rep.SuppressedBendFeatures.Take(6))));
            if (rep.Findings.Count == 0)
                rep.Findings.Add(Loc.T("swdoc.fp.find.ok"));

            return rep;
        }

        public static (bool success, string log) AutoFixActiveFlatPattern(bool leaveFlattened)
        {
            var log = new StringBuilder();
            object swApp = SolidWorksComHelper.TryGetActiveSolidWorks();
            if (swApp == null) return (false, Loc.T("swdoc.fp.no_sw"));

            object doc = SolidWorksComHelper.Call(swApp, "ActiveDoc");
            if (doc == null || SolidWorksComHelper.CallInt(doc, "GetType") != SwDocPart)
                return (false, Loc.T("swdoc.fp.not_part"));

            string title = SolidWorksComHelper.CallString(doc, "GetTitle");
            log.AppendLine($"▸ {title}");

            // Step 1: Full Ctrl+Q rebuild
            try
            {
                SolidWorksComHelper.Call(doc, "ForceRebuild3", false);
                log.AppendLine("  1) ForceRebuild3(Ctrl+Q) — OK");
            }
            catch (Exception ex) { log.AppendLine($"  1) ForceRebuild3 warning: {ex.Message}"); }

            // Step 2: Locate FlatPattern features and reset suppression state
            var flatFeats = new List<object>();
            object feat = SolidWorksComHelper.Call(doc, "FirstFeature");
            while (feat != null)
            {
                string fType = "";
                try { fType = SolidWorksComHelper.CallString(feat, "GetTypeName2"); } catch { }
                if (fType.Equals("FlatPattern", StringComparison.OrdinalIgnoreCase))
                    flatFeats.Add(feat);
                feat = SolidWorksComHelper.Call(feat, "GetNextFeature");
            }

            if (flatFeats.Count == 0)
            {
                log.AppendLine("  ❌ FlatPattern feature not found. Ensure the part is converted to Sheet Metal.");
                return (false, log.ToString());
            }

            foreach (var fp in flatFeats)
            {
                string name = SolidWorksComHelper.CallString(fp, "Name");
                try
                {
                    // Toggle Suppress (0) -> Unsuppress (1) in current config (2 = swThisConfiguration)
                    SolidWorksComHelper.Call(fp, "SetSuppression2", 0, 2, null);
                    SolidWorksComHelper.Call(doc, "ForceRebuild3", false);
                    SolidWorksComHelper.Call(fp, "SetSuppression2", 1, 2, null);
                    SolidWorksComHelper.Call(doc, "ForceRebuild3", false);
                    log.AppendLine($"  2) Reset suppression on '{name}' (Suppress → Unsuppress) — OK");
                }
                catch (Exception ex)
                {
                    log.AppendLine($"  2) SetSuppression2 on '{name}': {ex.Message}");
                }
            }

            // Step 3: SetBendState(2 = Flattened)
            try
            {
                int bendRes = SolidWorksComHelper.CallInt(doc, "SetBendState", 2);
                SolidWorksComHelper.Call(doc, "ForceRebuild3", false);
                log.AppendLine($"  3) SetBendState(Flattened) returned {bendRes}");
            }
            catch (Exception ex) { log.AppendLine($"  3) SetBendState warning: {ex.Message}"); }

            // Step 4: Verify flat pattern health & bounding box
            var post = DiagnoseActiveFlatPattern();
            log.AppendLine(Loc.T("cs.x0012", $"{post.FlatLengthMm:0.#}", $"{post.FlatWidthMm:0.#}", $"{post.FlatThickMm:0.##}", post.BendState));

            if (!leaveFlattened)
            {
                try
                {
                    SolidWorksComHelper.CallInt(doc, "SetBendState", 1); // Fold back
                    SolidWorksComHelper.Call(doc, "ForceRebuild3", false);
                    log.AppendLine("  5) Folded back to Bent state (SetBendState=1).");
                }
                catch { }
            }

            if (post.FlatPatternErrorCode != 0 || post.ErroredFeatures.Count > 0)
            {
                log.AppendLine("  ⚠ Remaining feature errors:");
                foreach (var ef in post.ErroredFeatures)
                    log.AppendLine($"     • {ef}");
                return (false, log.ToString());
            }

            log.AppendLine("  ✅ FlatPattern rebuilt cleanly without errors.");
            return (true, log.ToString());
        }

        public static (bool ok, string message) ExportActiveFlatPatternDxf(string dxfPath, bool includeBendLines)
        {
            object swApp = SolidWorksComHelper.TryGetActiveSolidWorks();
            if (swApp == null) return (false, Loc.T("swdoc.fp.no_sw"));

            object doc = SolidWorksComHelper.Call(swApp, "ActiveDoc");
            if (doc == null || SolidWorksComHelper.CallInt(doc, "GetType") != SwDocPart)
                return (false, Loc.T("swdoc.fp.not_part"));

            string modelPath = SolidWorksComHelper.CallString(doc, "GetPathName");
            if (string.IsNullOrWhiteSpace(modelPath))
                return (false, Loc.T("swdoc.fp.save_first"));

            int smMask = 1 | (includeBendLines ? 4 : 0);
            bool ok = false;
            try
            {
                ok = SolidWorksComHelper.CallBool(
                    doc,
                    "ExportToDWG2",
                    dxfPath,
                    modelPath,
                    SwExportToDwgSheetMetal,
                    true,
                    null,
                    false,
                    false,
                    smMask,
                    null);
            }
            catch { }

            if (!ok || !File.Exists(dxfPath))
            {
                try
                {
                    ok = SolidWorksComHelper.CallBool(doc, "ExportFlatPatternView", dxfPath, includeBendLines ? 0 : 1);
                }
                catch { }
            }

            return (ok && File.Exists(dxfPath))
                ? (true, dxfPath)
                : (false, Loc.T("swdoc.fp.dxf_fail"));
        }

        private static bool IsFeatureSuppressed(object feat)
        {
            try
            {
                // IsSuppressed2(1 = swThisConfiguration, 0, null) returns bool[]
                if (SolidWorksComHelper.Call(feat, "IsSuppressed2", 1, 0, null) is bool[] arr && arr.Length > 0)
                    return arr[0];
            }
            catch { }
            try { return SolidWorksComHelper.CallBool(feat, "IsSuppressed"); } catch { }
            return false;
        }

        private static int GetFeatureErrorCode(object feat, out bool isWarning)
        {
            isWarning = false;
            try
            {
                object[] args = { false };
                var pmod = new ParameterModifier(1);
                pmod[0] = true;
                object res = feat.GetType().InvokeMember(
                    "GetErrorCode2",
                    BindingFlags.InvokeMethod,
                    null,
                    feat,
                    args,
                    new[] { pmod },
                    null,
                    null);
                if (args[0] is bool w) isWarning = w;
                return res != null ? Convert.ToInt32(res) : 0;
            }
            catch { return 0; }
        }

        private static bool IsBendFeatureType(string fType) =>
            fType.Equals("EdgeFlange", StringComparison.OrdinalIgnoreCase) ||
            fType.Equals("Hem", StringComparison.OrdinalIgnoreCase) ||
            fType.Equals("SketchedBend", StringComparison.OrdinalIgnoreCase) ||
            fType.Equals("Jog", StringComparison.OrdinalIgnoreCase) ||
            fType.Equals("OneBend", StringComparison.OrdinalIgnoreCase) ||
            fType.Equals("ProcessBends", StringComparison.OrdinalIgnoreCase);
    }
}
