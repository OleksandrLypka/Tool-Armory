using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class SolidWorksDoctorWindow : Window
    {
        private List<SwTemplateAuditRow> _templateRows = new();
        private SldmatScanResult _lastSldmatScan;

        public SolidWorksDoctorWindow()
        {
            InitializeComponent();
            Loaded += (_, _) =>
            {
                RefreshStartupDiagnostics();
                PopulateDetectedSldmatFiles();
            };
        }

        // ═══════════════════════════════════════════════════════════════
        //  TAB 1: STARTUP, PROCESSES & REGISTRY TEMPLATES
        // ═══════════════════════════════════════════════════════════════

        private void RefreshStartup_Click(object sender, RoutedEventArgs e) => RefreshStartupDiagnostics();

        private void RefreshStartupDiagnostics()
        {
            var procs = SolidWorksDoctorHelper.ScanSwProcesses();
            ProcessesGrid.ItemsSource = procs;
            ProcHeaderText.Text = $"{Loc.T("swdoc.sec.proc")} ({procs.Count})";

            string swExe = SolidWorksDoctorHelper.FindSolidWorksExePath();
            SwExePathText.Text = string.IsNullOrEmpty(swExe) ? Loc.T("swdoc.exe_not_found") : swExe;

            _templateRows = SolidWorksDoctorHelper.AuditRegistryTemplates();
            TemplatesGrid.ItemsSource = _templateRows;

            int broken = _templateRows.Count(r => !r.ExistsOnDisk);
            StartupLogText.Text = Loc.T("swdoc.scan.summary", procs.Count, _templateRows.Count, broken);
        }

        private void KillProcesses_Click(object sender, RoutedEventArgs e)
        {
            var procs = SolidWorksDoctorHelper.ScanSwProcesses();
            if (procs.Count == 0)
            {
                StartupLogText.Text = Loc.T("swdoc.kill.none");
                return;
            }

            if (MessageBox.Show(this, Loc.T("swdoc.kill.confirm", procs.Count), Title,
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            var (killed, errs) = SolidWorksDoctorHelper.KillAllSwProcesses();
            RefreshStartupDiagnostics();
            StartupLogText.Text = errs.Count == 0
                ? Loc.T("swdoc.kill.done", killed)
                : $"{Loc.T("swdoc.kill.done", killed)} | Errors: {string.Join("; ", errs)}";
        }

        private void RepairTemplates_Click(object sender, RoutedEventArgs e)
        {
            var broken = _templateRows.Where(r => !r.ExistsOnDisk).ToList();
            if (broken.Count == 0)
            {
                StartupLogText.Text = Loc.T("swdoc.tpl.all_ok");
                MessageBox.Show(this, Loc.T("swdoc.tpl.all_ok"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var fixable = broken.Where(r => !string.IsNullOrWhiteSpace(r.SuggestedPath)).ToList();
            if (fixable.Count == 0)
            {
                StartupLogText.Text = Loc.T("swdoc.tpl.no_local");
                MessageBox.Show(this, Loc.T("swdoc.tpl.no_local"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show(this, Loc.T("swdoc.tpl.confirm", fixable.Count), Title,
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            var (fixedCnt, backupPath) = SolidWorksDoctorHelper.RepairBrokenTemplatePaths(_templateRows);
            RefreshStartupDiagnostics();
            string msg = Loc.T("swdoc.tpl.done", fixedCnt, string.IsNullOrEmpty(backupPath) ? "—" : backupPath);
            StartupLogText.Text = msg;
            MessageBox.Show(this, msg, Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CleanTemp_Click(object sender, RoutedEventArgs e)
        {
            var (deleted, bytes) = SolidWorksDoctorHelper.CleanSwTempAndJournals();
            double mb = bytes / (1024.0 * 1024.0);
            string msg = Loc.T("swdoc.clean.done", deleted, $"{mb:0.00}");
            StartupLogText.Text = msg;
            MessageBox.Show(this, msg, Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void LaunchSafeMode_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string cmd = SolidWorksDoctorHelper.LaunchSolidWorksSafeMode(softwareOpenGl: false);
                StartupLogText.Text = Loc.T("swdoc.safe.launched", cmd);
            }
            catch (Exception ex)
            {
                StartupLogText.Text = ex.Message;
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackupRegistry_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Registry File (*.reg)|*.reg",
                DefaultExt = ".reg",
                FileName = $"SolidWorks_HKCU_{DateTime.Now:yyyyMMdd_HHmm}.reg"
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                string saved = SolidWorksDoctorHelper.BackupSwRegistry(dlg.FileName);
                StartupLogText.Text = Loc.T("swdoc.backup.ok", saved);
                MessageBox.Show(this, Loc.T("swdoc.backup.ok", saved), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StartupLogText.Text = ex.Message;
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  TAB 2: SHEET METAL FLAT-PATTERN DIAGNOSTICS & FIXER
        // ═══════════════════════════════════════════════════════════════

        private void DiagFlat_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var rep = SolidWorksDoctorHelper.DiagnoseActiveFlatPattern();
                DisplayFlatReport(rep);
            }
            catch (Exception ex)
            {
                AppendFlatLog($"[ERROR] {ex.Message}");
            }
        }

        private void FixFlat_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                bool leaveFlat = LeaveFlatCheck?.IsChecked == true;
                var (ok, log) = SolidWorksDoctorHelper.AutoFixActiveFlatPattern(leaveFlat);
                AppendFlatLog(log);

                var rep = SolidWorksDoctorHelper.DiagnoseActiveFlatPattern();
                DisplayFlatReport(rep);
            }
            catch (Exception ex)
            {
                AppendFlatLog($"[ERROR] {ex.Message}");
            }
        }

        private void ExportFlatDxf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var rep = SolidWorksDoctorHelper.DiagnoseActiveFlatPattern();
                if (!rep.Connected)
                {
                    DisplayFlatReport(rep);
                    return;
                }

                string defaultName = string.IsNullOrWhiteSpace(rep.PartPath)
                    ? "FlatPattern.dxf"
                    : Path.ChangeExtension(Path.GetFileName(rep.PartPath), ".dxf");
                string defaultDir = string.IsNullOrWhiteSpace(rep.PartPath) ? "" : Path.GetDirectoryName(rep.PartPath);

                var dlg = new SaveFileDialog
                {
                    Filter = "DXF (*.dxf)|*.dxf",
                    DefaultExt = ".dxf",
                    FileName = defaultName,
                    InitialDirectory = Directory.Exists(defaultDir) ? defaultDir : ""
                };
                if (dlg.ShowDialog(this) != true) return;

                bool bends = ExportBendLinesCheck?.IsChecked == true;
                var (ok, msg) = SolidWorksDoctorHelper.ExportActiveFlatPatternDxf(dlg.FileName, bends);
                AppendFlatLog(ok ? $"✅ DXF exported: {msg}" : $"❌ DXF export failed: {msg}");
                MessageBox.Show(this, ok ? Loc.T("swdoc.fp.dxf_ok", msg) : msg, Title,
                    MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                AppendFlatLog($"[ERROR] {ex.Message}");
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DisplayFlatReport(FlatPatternDiagReport rep)
        {
            if (!rep.Connected)
            {
                FlatPartTitleText.Text = Loc.T("swdoc.fp.disconnected");
                FlatMetricsText.Text = "";
                FlatFindingsText.Text = string.Join("\n", rep.Findings);
                FlatFindingsText.Foreground = new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C));
                AppendFlatLog(string.Join("\n", rep.Findings));
                return;
            }

            FlatPartTitleText.Text = $"📄 {rep.PartTitle}   (Config: {(string.IsNullOrEmpty(rep.ActiveConfig) ? "—" : rep.ActiveConfig)})";
            string bendStateStr = rep.BendState switch
            {
                1 => Loc.T("cs.x0127"),
                2 => Loc.T("cs.x0132"),
                _ => "None (0/3)"
            };
            FlatMetricsText.Text = Loc.T("swdoc.fp.metrics",
                rep.SolidBodyCount,
                rep.HasSheetMetalFeature ? "YES" : "NO",
                rep.FlatPatternCount,
                bendStateStr,
                Loc.T("cs.x0237", $"{rep.FlatLengthMm:0.#}", $"{rep.FlatWidthMm:0.#}", $"{rep.FlatThickMm:0.##}"));

            FlatFindingsText.Text = string.Join("\n", rep.Findings);
            FlatFindingsText.Foreground = rep.IsHealthy
                ? new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D))
                : new SolidColorBrush(Color.FromRgb(0xB4, 0x53, 0x09));

            var sb = new StringBuilder();
            sb.AppendLine($"[{DateTime.Now:HH:mm:ss}] Diagnose: {rep.PartTitle}");
            sb.AppendLine($"  {FlatMetricsText.Text}");
            foreach (var f in rep.Findings) sb.AppendLine($"  • {f}");
            AppendFlatLog(sb.ToString().TrimEnd());
        }

        private void AppendFlatLog(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            if (!string.IsNullOrEmpty(FlatLogBox.Text))
                FlatLogBox.AppendText(Environment.NewLine + Environment.NewLine);
            FlatLogBox.AppendText(line);
            FlatLogBox.ScrollToEnd();
        }

        // ═══════════════════════════════════════════════════════════════
        //  TAB 3: SOLIDWORKS MATERIAL DATABASE (.SLDMAT) CLEANER
        // ═══════════════════════════════════════════════════════════════

        private void PopulateDetectedSldmatFiles()
        {
            if (SldmatFileCombo == null) return;
            var found = SolidWorksSldmatCleaner.DiscoverInstalledSldmatFiles();
            SldmatFileCombo.ItemsSource = found;
            if (found.Count > 0 && string.IsNullOrWhiteSpace(SldmatFileCombo.Text))
                SldmatFileCombo.SelectedIndex = 0;
        }

        private void BrowseSldmat_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("sldmat.btn.browse"),
                Filter = "SolidWorks Material Database (*.sldmat)|*.sldmat|XML (*.xml)|*.xml|All (*.*)|*.*"
            };
            string cur = SldmatFileCombo?.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(cur) && File.Exists(cur))
                dlg.InitialDirectory = Path.GetDirectoryName(cur);

            if (dlg.ShowDialog(this) == true)
            {
                SldmatFileCombo.Text = dlg.FileName;
                RunSldmatScan();
            }
        }

        private void ScanSldmat_Click(object sender, RoutedEventArgs e) => RunSldmatScan();

        private void RunSldmatScan()
        {
            string path = SldmatFileCombo?.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                MessageBox.Show(this, Loc.T("sldmat.err.no_file"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                bool crossCat = SldmatCrossCatCheck?.IsChecked == true;
                bool fuzzy = SldmatFuzzyCheck?.IsChecked == true;
                _lastSldmatScan = SolidWorksSldmatCleaner.ScanFile(path, crossCat, fuzzy);
                SldmatGrid.ItemsSource = _lastSldmatScan.Rows;

                int marked = _lastSldmatScan.Rows.Count(r => r.DeleteChecked);
                SldmatStatusText.Text = Loc.T("sldmat.status.scanned",
                    _lastSldmatScan.TotalMaterials,
                    _lastSldmatScan.DuplicateGroupsCount,
                    marked,
                    _lastSldmatScan.EmptyCategoriesCount);
            }
            catch (Exception ex)
            {
                SldmatStatusText.Text = ex.Message;
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void SldmatSelectDups_Click(object sender, RoutedEventArgs e)
        {
            if (_lastSldmatScan == null) return;
            foreach (var r in _lastSldmatScan.Rows)
                r.DeleteChecked = !r.IsRecommendedKeep;
        }

        private void SldmatUnselectAll_Click(object sender, RoutedEventArgs e)
        {
            if (_lastSldmatScan == null) return;
            foreach (var r in _lastSldmatScan.Rows)
                r.DeleteChecked = false;
        }

        private void SldmatCleanInPlace_Click(object sender, RoutedEventArgs e)
        {
            if (_lastSldmatScan == null)
            {
                RunSldmatScan();
                if (_lastSldmatScan == null) return;
            }
            ExecuteSldmatSave(_lastSldmatScan.FilePath);
        }

        private void SldmatSaveCopy_Click(object sender, RoutedEventArgs e)
        {
            if (_lastSldmatScan == null)
            {
                RunSldmatScan();
                if (_lastSldmatScan == null) return;
            }
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("sldmat.btn.save_copy"),
                Filter = "SolidWorks Material Database (*.sldmat)|*.sldmat",
                FileName = Path.GetFileNameWithoutExtension(_lastSldmatScan.FilePath) + "_clean.sldmat",
                InitialDirectory = Path.GetDirectoryName(_lastSldmatScan.FilePath)
            };
            if (dlg.ShowDialog(this) == true)
                ExecuteSldmatSave(dlg.FileName);
        }

        private void ExecuteSldmatSave(string targetPath)
        {
            bool remEmpty = SldmatRemoveEmptyCatCheck?.IsChecked == true;
            int selectedCnt = _lastSldmatScan.Rows.Count(r => r.DeleteChecked);
            if (selectedCnt == 0 && (!remEmpty || _lastSldmatScan.EmptyCategoriesCount == 0))
            {
                MessageBox.Show(this, Loc.T("sldmat.status.nothing"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show(this, Loc.T("sldmat.confirm.clean", selectedCnt, Path.GetFileName(targetPath)),
                    Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                var (remMats, remCats, bak) = SolidWorksSldmatCleaner.ApplyCleanup(_lastSldmatScan, targetPath, remEmpty);
                string bakInfo = string.IsNullOrEmpty(bak) ? "—" : Path.GetFileName(bak);
                string msg = Loc.T("sldmat.status.done", remMats, remCats, bakInfo);
                SldmatStatusText.Text = msg;
                MessageBox.Show(this, msg, Title, MessageBoxButton.OK, MessageBoxImage.Information);

                // Re-scan target file so the grid shows updated state immediately
                SldmatFileCombo.Text = targetPath;
                RunSldmatScan();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
