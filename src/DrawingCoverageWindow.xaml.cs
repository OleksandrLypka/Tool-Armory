using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class DrawingCoverageWindow : Window
    {
        public class CoverageRow
        {
            public bool HasDrawing { get; set; }
            public string StatusLabel { get; set; }
            public string DocType { get; set; }
            public string ModelName { get; set; }
            public string ModelPath { get; set; }
            public BitmapSource ModelIcon => SolidWorksThumbnailHelper.GetFileIcon(ModelPath);
            public string DrawingName { get; set; }
            public string DrawingPath { get; set; }
            public BitmapSource DrawingIcon => string.IsNullOrWhiteSpace(DrawingPath) ? null : SolidWorksThumbnailHelper.GetFileIcon(DrawingPath);
            public string FolderPath { get; set; }
        }

        private readonly List<CoverageRow> _allRows = new();

        public DrawingCoverageWindow(string initialFolder = null)
        {
            InitializeComponent();
            if (!string.IsNullOrWhiteSpace(initialFolder) && Directory.Exists(initialFolder))
            {
                FolderBox.Text = initialFolder;
                Loaded += (_, _) => ScanFolder_Click(this, new RoutedEventArgs());
            }
        }

        private void BrowseFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog();
            if (dlg.ShowDialog(this) == true)
                FolderBox.Text = dlg.FolderName;
        }

        private void ScanFolder_Click(object sender, RoutedEventArgs e)
        {
            string folder = FolderBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show(this, Loc.T("drwcheck.err.folder"), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var opt = SubfoldersCheck.IsChecked == true ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var allFiles = Directory.EnumerateFiles(folder, "*.*", opt)
                .Where(f => !Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal))
                .ToList();

            var models = allFiles.Where(f =>
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                return ext == ".sldprt" || ext == ".sldasm";
            }).ToList();

            var drawings = allFiles
                .Where(f => string.Equals(Path.GetExtension(f), ".slddrw", StringComparison.OrdinalIgnoreCase))
                .ToList();

            EvaluateCoverage(models, drawings);
        }

        private void ScanActiveAsm_Click(object sender, RoutedEventArgs e)
        {
            var models = SolidWorksMacroRunner.GetActiveAssemblyFilePaths(includeAssemblyItself: true);
            if (models.Count == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.noactiveasm"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Collect drawings from all unique folders (and parent folder if applicable) of models
            var folders = models
                .Select(Path.GetDirectoryName)
                .Where(d => !string.IsNullOrWhiteSpace(d) && Directory.Exists(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var drawings = new List<string>();
            foreach (string dir in folders)
            {
                drawings.AddRange(Directory.EnumerateFiles(dir, "*.slddrw", SearchOption.AllDirectories)
                    .Where(f => !Path.GetFileName(f).StartsWith("~$", StringComparison.Ordinal)));
            }
            drawings = drawings.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            EvaluateCoverage(models, drawings);
        }

        private void EvaluateCoverage(List<string> models, List<string> drawings)
        {
            _allRows.Clear();

            var drawingByDirAndStem = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var drawingByStem = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (string drw in drawings)
            {
                string dir = Path.GetDirectoryName(drw) ?? "";
                string stem = Path.GetFileNameWithoutExtension(drw);
                drawingByDirAndStem.TryAdd(Path.Combine(dir, stem), drw);
                drawingByStem.TryAdd(stem, drw);
            }

            foreach (string model in models.OrderBy(m => m, StringComparer.OrdinalIgnoreCase))
            {
                string dir = Path.GetDirectoryName(model) ?? "";
                string stem = Path.GetFileNameWithoutExtension(model);
                string key = Path.Combine(dir, stem);

                string matchedDrw = null;
                if (!drawingByDirAndStem.TryGetValue(key, out matchedDrw))
                    drawingByStem.TryGetValue(stem, out matchedDrw);

                bool hasDrw = !string.IsNullOrEmpty(matchedDrw);
                _allRows.Add(new CoverageRow
                {
                    HasDrawing = hasDrw,
                    StatusLabel = hasDrw ? Loc.T("drwcheck.status.ok") : Loc.T("drwcheck.status.missing"),
                    DocType = SolidWorksMacroRunner.GetDocTypeLabel(model),
                    ModelName = Path.GetFileName(model),
                    ModelPath = model,
                    DrawingName = hasDrw ? Path.GetFileName(matchedDrw) : "—",
                    DrawingPath = matchedDrw ?? "",
                    FolderPath = dir
                });
            }

            ApplyFilter();
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) ApplyFilter();
        }

        private void ApplyFilter()
        {
            bool onlyMissing = OnlyMissingCheck.IsChecked == true;
            var view = onlyMissing ? _allRows.Where(r => !r.HasDrawing).ToList() : _allRows.ToList();
            ResultsGrid.ItemsSource = null;
            ResultsGrid.ItemsSource = view;

            int total = _allRows.Count;
            int withDrw = _allRows.Count(r => r.HasDrawing);
            int missing = total - withDrw;
            SummaryText.Text = string.Format(Loc.T("drwcheck.summary"), total, withDrw, missing);
        }

        private void CopyMissing_Click(object sender, RoutedEventArgs e)
        {
            var missing = _allRows.Where(r => !r.HasDrawing).Select(r => r.ModelPath).ToList();
            if (missing.Count == 0) return;
            Clipboard.SetText(string.Join(Environment.NewLine, missing));
        }

        private void OpenSelectedInSw_Click(object sender, RoutedEventArgs e)
        {
            if (ResultsGrid.SelectedItem is not CoverageRow row || string.IsNullOrWhiteSpace(row.ModelPath))
                return;

            try
            {
                object swApp = SolidWorksComHelper.GetOrLaunchSolidWorks(true);
                int docType = SolidWorksMacroRunner.GetDocTypeFromPath(row.ModelPath);
                object doc = SolidWorksComHelper.OpenDoc6(swApp, row.ModelPath, docType, out _);
                if (doc != null)
                {
                    string title = SolidWorksComHelper.CallString(doc, "GetTitle");
                    SolidWorksComHelper.ActivateDoc(swApp, title);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
