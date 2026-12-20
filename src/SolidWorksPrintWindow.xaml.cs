using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;

namespace ToolArmory
{
    public partial class SolidWorksPrintWindow : Window
    {
        private readonly ObservableCollection<PrintJobItem> _queue = new();
        private readonly List<PrintPreset> _presets = new();
        private UndoRedoController _undo;
        private CancellationTokenSource _cts;
        private bool _isBusy;

        public List<PrinterDisplayItem> PrinterInfos { get; private set; }
        public List<string> InstalledPrinters => PrinterInfos.Select(p => p.Name).ToList();
        public string[] PaperSizes => SolidWorksPrintPipeline.PaperSizes;
        public string[] PaperSources => SolidWorksPrintPipeline.PaperSources;
        public string[] Orientations => SolidWorksPrintPipeline.Orientations;

        public SolidWorksPrintWindow()
        {
            PrinterInfos = SolidWorksPrintPipeline.GetInstalledPrinterInfos();

            InitializeComponent();
            Title = Loc.T("win.print.title");
            DataContext = this;
            QueueGrid.ItemsSource = _queue;

            PresetPrinterCombo.ItemsSource = PrinterInfos;
            string defPrinter = SolidWorksPrintPipeline.GetDefaultPrinter();
            if (!string.IsNullOrEmpty(defPrinter) && PrinterInfos.Any(p => p.Name == defPrinter))
                PresetPrinterCombo.SelectedValue = defPrinter;
            else if (PrinterInfos.Count > 0)
                PresetPrinterCombo.SelectedIndex = 0;

            PresetPaperCombo.ItemsSource = PaperSizes;
            PresetPaperCombo.SelectedIndex = 0;

            RefreshPresetPaperSources(PresetPrinterCombo.SelectedValue as string, "Auto");

            PresetOrientCombo.ItemsSource = Orientations;
            PresetOrientCombo.SelectedIndex = 0;

            LoadPresets();
            LoadSavedQueue();
            ApplyFolderGrouping();
            ApplyQueueFilter();
            UpdateMissingFilesAlert();
            QueueHelper.TrackSelectionChanges(_queue, nameof(PrintJobItem.IsEnabled), () =>
            {
                UpdateFilterCount();
                UpdatePdfTargetPreview();
            });
            UpdateFilterCount();
            UpdatePdfTargetPreview();
            _undo = UndoRedoManager.Attach(this, CaptureQueueSnapshot, RestoreQueueSnapshot);

            Closing += (_, _) => SaveQueue();
        }

        private string CaptureQueueSnapshot()
        {
            var data = _queue.Select(q => new SavedPrintQueueItem
            {
                FilePath = q.FilePath,
                IsEnabled = q.IsEnabled,
                PresetName = q.PresetName,
                PrinterName = q.PrinterName,
                PaperSize = q.PaperSize,
                PaperSource = q.PaperSource,
                Orientation = q.Orientation,
                ScaleToFit = q.ScaleToFit,
                Copies = q.Copies
            }).ToList();
            return JsonSerializer.Serialize(data);
        }

        private void RestoreQueueSnapshot(string json)
        {
            var data = JsonSerializer.Deserialize<List<SavedPrintQueueItem>>(json);
            if (data == null) return;
            _queue.Clear();
            int idx = 1;
            foreach (var saved in data)
            {
                if (string.IsNullOrWhiteSpace(saved.FilePath)) continue;
                bool exists = File.Exists(saved.FilePath);
                _queue.Add(new PrintJobItem
                {
                    Index = idx++,
                    IsEnabled = saved.IsEnabled,
                    FileName = Path.GetFileName(saved.FilePath),
                    FilePath = saved.FilePath,
                    PresetName = string.IsNullOrWhiteSpace(saved.PresetName) ? "Власний" : saved.PresetName,
                    PrinterName = saved.PrinterName ?? "",
                    PaperSize = string.IsNullOrWhiteSpace(saved.PaperSize) ? "Auto" : saved.PaperSize,
                    PaperSource = string.IsNullOrWhiteSpace(saved.PaperSource) ? "Auto" : saved.PaperSource,
                    Orientation = string.IsNullOrWhiteSpace(saved.Orientation) ? "Auto" : saved.Orientation,
                    ScaleToFit = saved.ScaleToFit,
                    Copies = Math.Max(1, saved.Copies),
                    StatusText = exists ? Loc.T("cs.x0770") : Loc.T("cs.x1478")
                });
            }
            ApplyQueueFilter();
            SaveQueue();
        }

        private void LoadPresets()
        {
            var s = SettingsStore.Load();
            _presets.Clear();
            if (s.HasInitializedPrintPresets || (s.PrintPresets != null && s.PrintPresets.Count > 0))
            {
                if (s.PrintPresets != null)
                    _presets.AddRange(s.PrintPresets);
                if (!s.HasInitializedPrintPresets)
                    PersistPresets();
            }
            else
            {
                string defPrinter = SolidWorksPrintPipeline.GetDefaultPrinter();
                _presets.Add(new PrintPreset { Name = Loc.T("cs.x0319"), PrinterName = defPrinter, PaperSize = "A4", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
                _presets.Add(new PrintPreset { Name = Loc.T("cs.x0318"), PrinterName = defPrinter, PaperSize = "A3", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
                _presets.Add(new PrintPreset { Name = Loc.T("cs.x0171"), PrinterName = SolidWorksPrintPipeline.PdfExportPrinterName, PaperSize = "A4", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
                PersistPresets();
            }
            RefreshPresetCombo(0);
        }

        private void RefreshPresetCombo(int selectIdx)
        {
            PresetCombo.ItemsSource = null;
            PresetCombo.ItemsSource = _presets.Select(p => p.Name).ToList();
            if (_presets.Count > 0)
                PresetCombo.SelectedIndex = Math.Clamp(selectIdx, 0, _presets.Count - 1);
            else
                PresetCombo.SelectedIndex = -1;
        }

        private void PersistPresets()
        {
            SettingsStore.Update(s =>
            {
                s.HasInitializedPrintPresets = true;
                s.PrintPresets = new List<PrintPreset>(_presets);
            });
        }

        private void LoadSavedQueue()
        {
            var s = SettingsStore.Load();
            PdfOutputFolderBox.Text = s.PrintPdfOutputFolder ?? "";
            int pdfMode = s.PrintPdfOutputMode;
            if (!s.HasConfiguredPdfMode && !string.IsNullOrWhiteSpace(s.PrintPdfOutputFolder))
                pdfMode = 2; // Keep existing custom folder for upgraded users
            PdfOutputModeCombo.SelectedIndex = Math.Clamp(pdfMode, 0, 2);
            PreservePdfSubfoldersCheck.IsChecked = s.PrintPdfPreserveSubfolders;
            UpdatePdfTargetPreview();
            int mode = s.PrintFolderFileMode;
            if (mode == 0 && !s.PrintIncludePdfInFolder) mode = 1;
            FolderFileModeCombo.SelectedIndex = Math.Clamp(mode, 0, 4);
            ExcludeMaskBox.Text = s.PrintExcludeMask ?? "";
            IncludeSubfoldersCheck.IsChecked = s.PrintIncludeSubfolders;
            _queue.Clear();
            if (s.PrintQueue != null && s.PrintQueue.Count > 0)
            {
                int idx = 1;
                foreach (var saved in s.PrintQueue)
                {
                    if (string.IsNullOrWhiteSpace(saved.FilePath)) continue;
                    bool exists = File.Exists(saved.FilePath);
                    _queue.Add(new PrintJobItem
                    {
                        Index = idx++,
                        IsEnabled = saved.IsEnabled,
                        FileName = Path.GetFileName(saved.FilePath),
                        FilePath = saved.FilePath,
                        PresetName = string.IsNullOrWhiteSpace(saved.PresetName) ? "Власний" : saved.PresetName,
                        PrinterName = saved.PrinterName ?? "",
                        PaperSize = string.IsNullOrWhiteSpace(saved.PaperSize) ? "Auto" : saved.PaperSize,
                        PaperSource = string.IsNullOrWhiteSpace(saved.PaperSource) ? "Auto" : saved.PaperSource,
                        Orientation = string.IsNullOrWhiteSpace(saved.Orientation) ? "Auto" : saved.Orientation,
                        ScaleToFit = saved.ScaleToFit,
                        Copies = Math.Max(1, saved.Copies),
                        StatusText = exists ? Loc.T("cs.x0770") : Loc.T("cs.x1478")
                    });
                }
            }
        }

        private void SaveQueue()
        {
            string pdfDir = PdfOutputFolderBox?.Text?.Trim() ?? "";
            var saved = _queue.Select(q => new SavedPrintQueueItem
            {
                FilePath = q.FilePath,
                IsEnabled = q.IsEnabled,
                PresetName = q.PresetName,
                PrinterName = q.PrinterName,
                PaperSize = q.PaperSize,
                PaperSource = q.PaperSource,
                Orientation = q.Orientation,
                ScaleToFit = q.ScaleToFit,
                Copies = q.Copies
            }).ToList();

            int folderMode = Math.Clamp(FolderFileModeCombo?.SelectedIndex ?? 0, 0, 4);
            bool incPdf = folderMode != 1;
            string excludeMask = ExcludeMaskBox?.Text?.Trim() ?? "";
            bool incSub = IncludeSubfoldersCheck?.IsChecked == true;
            int pdfMode = Math.Clamp(PdfOutputModeCombo?.SelectedIndex ?? 0, 0, 2);
            bool pdfPreserveSub = PreservePdfSubfoldersCheck?.IsChecked == true;
            SettingsStore.Update(s =>
            {
                s.PrintPdfOutputFolder = pdfDir;
                s.PrintPdfOutputMode = pdfMode;
                s.PrintPdfPreserveSubfolders = pdfPreserveSub;
                s.HasConfiguredPdfMode = true;
                s.PrintIncludePdfInFolder = incPdf;
                s.PrintFolderFileMode = folderMode;
                s.PrintExcludeMask = excludeMask;
                s.PrintIncludeSubfolders = incSub;
                s.PrintQueue = saved;
            });
            _undo?.Record();
        }

        private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int idx = PresetCombo.SelectedIndex;
            if (idx < 0 || idx >= _presets.Count) return;
            var p = _presets[idx];
            PresetNameBox.Text = p.Name;
            if (!string.IsNullOrWhiteSpace(p.PrinterName) && PrinterInfos.Any(pr => pr.Name.Equals(p.PrinterName, StringComparison.OrdinalIgnoreCase)))
                PresetPrinterCombo.SelectedValue = p.PrinterName;
            PresetPaperCombo.SelectedItem = PaperSizes.Contains(p.PaperSize) ? p.PaperSize : "Auto";
            RefreshPresetPaperSources(PresetPrinterCombo.SelectedValue as string, p.PaperSource);
            PresetOrientCombo.SelectedItem = Orientations.Contains(p.Orientation) ? p.Orientation : "Auto";
            PresetScaleFitCheck.IsChecked = p.ScaleToFit;
            PresetCopiesBox.Text = Math.Max(1, p.Copies).ToString();
        }

        private void PresetPrinterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            string currentSource = PresetPaperSourceCombo.SelectedItem as string ?? "Auto";
            RefreshPresetPaperSources(PresetPrinterCombo.SelectedValue as string, currentSource);
        }

        private void RefreshPrinters_Click(object sender, RoutedEventArgs e)
        {
            string selected = PresetPrinterCombo.SelectedValue as string;
            PrinterInfos = SolidWorksPrintPipeline.GetInstalledPrinterInfos();
            PresetPrinterCombo.ItemsSource = PrinterInfos;
            if (!string.IsNullOrWhiteSpace(selected) && PrinterInfos.Any(p => p.Name.Equals(selected, StringComparison.OrdinalIgnoreCase)))
                PresetPrinterCombo.SelectedValue = selected;
            else if (PrinterInfos.Count > 0)
                PresetPrinterCombo.SelectedIndex = 0;

            QueueGrid.Items.Refresh();
            StatusText.Text = Loc.T("cs.x0953");
        }

        private void RefreshPresetPaperSources(string printerName, string preferredSource)
        {
            var sources = PrinterPaperSourceHelper.GetPaperSourceNamesForPrinter(printerName);
            PresetPaperSourceCombo.ItemsSource = sources;
            if (!string.IsNullOrWhiteSpace(preferredSource) && sources.Contains(preferredSource, StringComparer.OrdinalIgnoreCase))
                PresetPaperSourceCombo.SelectedItem = sources.First(s => s.Equals(preferredSource, StringComparison.OrdinalIgnoreCase));
            else
                PresetPaperSourceCombo.SelectedIndex = 0;
        }

        private PrintPreset ReadPresetFromForm()
        {
            string name = PresetNameBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name)) name = Loc.T("cs.x0848") + (_presets.Count + 1);
            int copies = int.TryParse(PresetCopiesBox.Text?.Trim(), out int c) ? Math.Max(1, c) : 1;

            return new PrintPreset
            {
                Name = name,
                PrinterName = PresetPrinterCombo.SelectedValue as string ?? "",
                PaperSize = PresetPaperCombo.SelectedItem as string ?? "Auto",
                PaperSource = PresetPaperSourceCombo.SelectedItem as string ?? "Auto",
                Orientation = PresetOrientCombo.SelectedItem as string ?? "Auto",
                ScaleToFit = PresetScaleFitCheck.IsChecked == true,
                Copies = copies
            };
        }

        private void SavePreset_Click(object sender, RoutedEventArgs e)
        {
            var preset = ReadPresetFromForm();
            int existingIdx = _presets.FindIndex(p => p.Name.Equals(preset.Name, StringComparison.OrdinalIgnoreCase));
            if (existingIdx >= 0)
            {
                _presets[existingIdx] = preset;
                RefreshPresetCombo(existingIdx);
            }
            else
            {
                _presets.Add(preset);
                RefreshPresetCombo(_presets.Count - 1);
            }
            PersistPresets();
            StatusText.Text = Loc.T("cs.x0852", preset.Name);
        }

        private void DeletePreset_Click(object sender, RoutedEventArgs e)
        {
            int idx = PresetCombo.SelectedIndex;
            if (idx < 0 || idx >= _presets.Count) return;
            string name = _presets[idx].Name;
            if (!QueueHelper.ConfirmDelete(this, Loc.T("cs.x0394", name))) return;
            _presets.RemoveAt(idx);
            RefreshPresetCombo(Math.Max(0, idx - 1));
            if (_presets.Count == 0)
                PresetNameBox.Text = "";
            PersistPresets();
            StatusText.Text = Loc.T("cs.x0849", name);
        }

        private void ResetPresets_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, Loc.T("cat.reset.confirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            string defPrinter = SolidWorksPrintPipeline.GetDefaultPrinter();
            _presets.Clear();
            _presets.Add(new PrintPreset { Name = Loc.T("cs.x0319"), PrinterName = defPrinter, PaperSize = "A4", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
            _presets.Add(new PrintPreset { Name = Loc.T("cs.x0318"), PrinterName = defPrinter, PaperSize = "A3", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
            _presets.Add(new PrintPreset { Name = Loc.T("cs.x0171"), PrinterName = SolidWorksPrintPipeline.PdfExportPrinterName, PaperSize = "A4", Orientation = "Альбомна", ScaleToFit = true, Copies = 1 });
            PersistPresets();
            RefreshPresetCombo(0);
            StatusText.Text = Loc.T("cat.reset.done");
        }

        private void FolderOptionsCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) SaveQueue();
        }

        private void ExcludeMask_Changed(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) SaveQueue();
        }

        private void QueueFilter_Changed(object sender, EventArgs e)
        {
            if (IsLoaded) ApplyQueueFilter();
        }

        private void ClearFilter_Click(object sender, RoutedEventArgs e)
        {
            if (QueueSearchBox != null) QueueSearchBox.Text = "";
            if (QueueTypeFilterCombo != null) QueueTypeFilterCombo.SelectedIndex = 0;
            ApplyQueueFilter();
        }

        private void ApplyQueueFilter()
        {
            var view = CollectionViewSource.GetDefaultView(_queue);
            if (view == null) return;

            string query = QueueSearchBox?.Text?.Trim() ?? "";
            int typeFilter = QueueTypeFilterCombo?.SelectedIndex ?? 0;

            if (string.IsNullOrEmpty(query) && typeFilter == 0)
            {
                view.Filter = null;
            }
            else
            {
                view.Filter = obj =>
                {
                    if (obj is not PrintJobItem item) return false;
                    if (!QueueHelper.MatchesSearch(query, item.FileName, item.FolderPath, item.PresetName, item.StatusText))
                        return false;

                    return typeFilter switch
                    {
                        1 => item.FilePath.EndsWith(".slddrw", StringComparison.OrdinalIgnoreCase),
                        2 => item.FilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase),
                        3 => item.IsEnabled,
                        4 => !File.Exists(item.FilePath) || (item.StatusText?.StartsWith("✖") ?? false) || (item.StatusText?.StartsWith("⚠") ?? false),
                        _ => true
                    };
                };
            }
            UpdateFilterCount();
        }

        private void UpdateFilterCount()
        {
            if (FilterCountText == null) return;
            var view = CollectionViewSource.GetDefaultView(_queue);
            int shown = view?.Cast<object>().Count() ?? _queue.Count;
            int selected = _queue.Count(x => x.IsEnabled);
            FilterCountText.Text = Loc.T("q.shown_selected", shown, _queue.Count, selected);
        }

        private List<PrintJobItem> GetVisibleQueueItems()
        {
            var view = CollectionViewSource.GetDefaultView(_queue);
            return view != null ? view.OfType<PrintJobItem>().ToList() : _queue.ToList();
        }

        private void UpdateMatchingPreset_Click(object sender, RoutedEventArgs e)
        {
            var preset = ReadPresetFromForm();
            int updated = 0;
            foreach (var item in _queue)
            {
                if (string.Equals(item.PresetName, preset.Name, StringComparison.OrdinalIgnoreCase))
                {
                    item.ApplyPreset(preset);
                    updated++;
                }
            }
            StatusText.Text = updated > 0
                ? Loc.T("cs.x0745", updated, preset.Name)
                : Loc.T("cs.x1056", preset.Name);
            if (updated > 0) SaveQueue();
        }

        private void ApplyToSelected_Click(object sender, RoutedEventArgs e)
        {
            var preset = ReadPresetFromForm();
            var selected = QueueGrid.SelectedItems.OfType<PrintJobItem>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, Loc.T("cs.x0396"), Loc.T("cs.x0395"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            foreach (var item in selected)
                item.ApplyPreset(preset);
            SaveQueue();
            StatusText.Text = Loc.T("cs.x0850", preset.Name, selected.Count);
        }

        private void ApplyToAll_Click(object sender, RoutedEventArgs e)
        {
            var preset = ReadPresetFromForm();
            var targets = GetVisibleQueueItems();
            foreach (var item in targets)
                item.ApplyPreset(preset);
            SaveQueue();
            StatusText.Text = Loc.T("cs.x0851", preset.Name, targets.Count);
        }

        private void AddFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("cs.x0732"),
                Filter = Loc.T("cs.x0599"),
                Multiselect = true
            };
            if (dlg.ShowDialog(this) == true)
                AddPathsToQueue(dlg.FileNames);
        }

        private void AddFolder_Click(object sender, RoutedEventArgs e)
        {
            var s = SettingsStore.Load();
            var dlg = new OpenFolderDialog
            {
                Title = Loc.T("cs.x0738"),
                InitialDirectory = Directory.Exists(s.PrintLastFolder) ? s.PrintLastFolder : "",
                Multiselect = true
            };
            if (dlg.ShowDialog(this) != true) return;

            string[] folders = dlg.FolderNames != null && dlg.FolderNames.Length > 0
                ? dlg.FolderNames
                : new[] { dlg.FolderName };

            if (folders.Length > 0)
                SettingsStore.Update(st => st.PrintLastFolder = folders[0]);

            var opt = IncludeSubfoldersCheck.IsChecked == true ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            int folderMode = Math.Clamp(FolderFileModeCombo?.SelectedIndex ?? 0, 0, 4);
            string excludeMask = ExcludeMaskBox?.Text ?? "";
            var files = QueueHelper.CollectPrintFiles(folders, opt, folderMode, excludeMask);
            AddPathsToQueue(files);
        }

        private async void AddFromAssembly_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            string asmPath = "";
            string activeAsm = SolidWorksDxfExporter.TryGetActiveAssemblyPath();
            if (!string.IsNullOrWhiteSpace(activeAsm))
            {
                var res = MessageBox.Show(this,
                    Loc.T("cs.x0543", activeAsm),
                    Loc.T("cs.x0598"),
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);
                if (res == MessageBoxResult.Cancel) return;
                if (res == MessageBoxResult.Yes) asmPath = activeAsm;
            }

            if (string.IsNullOrWhiteSpace(asmPath))
            {
                var s = SettingsStore.Load();
                var dlg = new OpenFileDialog
                {
                    Title = Loc.T("cs.x0731"),
                    Filter = Loc.T("cs.x0196"),
                    InitialDirectory = Directory.Exists(s.PrintLastFolder) ? s.PrintLastFolder : ""
                };
                if (dlg.ShowDialog(this) != true) return;
                asmPath = dlg.FileName;
            }

            bool launchSw = LaunchSwCheck.IsChecked == true;
            var extraFolders = new List<string>();
            var settings = SettingsStore.Load();
            if (!string.IsNullOrWhiteSpace(settings.PrintLastFolder))
                extraFolders.Add(settings.PrintLastFolder);

            SetBusy(true, Loc.T("cs.x0845"));
            try
            {
                var found = await Task.Run(() =>
                    SolidWorksPrintPipeline.CollectDrawingsFromAssembly(asmPath, launchSw, extraFolders));
                AddPathsToQueue(found);
                StatusText.Text = Loc.T("cs.x0558", found.Count, _queue.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Loc.T("cs.x0844"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private void AddOpenDrawings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var preset = ReadPresetFromForm();
                string defPrinter = !string.IsNullOrWhiteSpace(preset.PrinterName)
                    ? preset.PrinterName
                    : SolidWorksPrintPipeline.GetDefaultPrinter();
                var open = SolidWorksPrintPipeline.CollectOpenDrawings(defPrinter);
                if (open.Count == 0)
                {
                    MessageBox.Show(this, Loc.T("cs.x1052"), "SolidWorks", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                int added = 0;
                foreach (var item in open)
                {
                    if (_queue.Any(q => q.FilePath.Equals(item.FilePath, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    item.Index = _queue.Count + 1;
                    item.ApplyPreset(preset);
                    _queue.Add(item);
                    added++;
                }
                if (ShowThumbnailsCheck.IsChecked == true)
                    _ = LoadThumbnailsAsync(_queue.ToList());
                SaveQueue();
                StatusText.Text = Loc.T("cs.x0478", added, _queue.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "SolidWorks", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AddPathsToQueue(IEnumerable<string> paths)
        {
            var preset = ReadPresetFromForm();
            int added = 0;
            foreach (string p in paths)
            {
                if (string.IsNullOrWhiteSpace(p) || !File.Exists(p)) continue;
                if (_queue.Any(q => q.FilePath.Equals(p, StringComparison.OrdinalIgnoreCase))) continue;

                var item = new PrintJobItem
                {
                    Index = _queue.Count + 1,
                    FileName = Path.GetFileName(p),
                    FilePath = p
                };
                item.ApplyPreset(preset);
                _queue.Add(item);
                added++;
            }
            if (ShowThumbnailsCheck.IsChecked == true)
                _ = LoadThumbnailsAsync(_queue.ToList());
            SaveQueue();
            StatusText.Text = Loc.T("cs.x0482", added, _queue.Count);
        }

        private void ClearQueue_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || _queue.Count == 0) return;
            if (!QueueHelper.ConfirmDelete(this, Loc.T("cs.x0768", _queue.Count))) return;
            _queue.Clear();
            SaveQueue();
            StatusText.Text = Loc.T("cs.x1097");
        }

        private void SaveQueueFile_Click(object sender, RoutedEventArgs e)
        {
            if (_queue.Count == 0)
            {
                MessageBox.Show(this, Loc.T("cs.x1095"), Loc.T("cs.x0533"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = Loc.T("cs.x0531"),
                Filter = Loc.T("cs.x1093"),
                FileName = "PrintQueue.taprint"
            };
            if (dlg.ShowDialog(this) != true) return;

            var data = _queue.Select(q => new SavedPrintQueueItem
            {
                FilePath = q.FilePath,
                IsEnabled = q.IsEnabled,
                PresetName = q.PresetName,
                PrinterName = q.PrinterName,
                PaperSize = q.PaperSize,
                PaperSource = q.PaperSource,
                Orientation = q.Orientation,
                ScaleToFit = q.ScaleToFit,
                Copies = q.Copies
            }).ToList();

            QueueHelper.SaveQueueToFile(data, dlg.FileName);
            StatusText.Text = Loc.T("cs.x1096", data.Count, dlg.FileName);
        }

        private void LoadQueueFile_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            var dlg = new OpenFileDialog
            {
                Title = Loc.T("cs.x0422"),
                Filter = Loc.T("cs.x1094")
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                var data = QueueHelper.LoadQueueFromFile<SavedPrintQueueItem>(dlg.FileName);
                if (data == null || data.Count == 0)
                {
                    MessageBox.Show(this, Loc.T("cs.x1074"), Loc.T("cs.x0503"), MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_queue.Count > 0)
                {
                    var res = MessageBox.Show(this,
                        Loc.T("cs.x0520"),
                        Loc.T("cs.x0503"),
                        MessageBoxButton.YesNoCancel,
                        MessageBoxImage.Question);
                    if (res == MessageBoxResult.Cancel) return;
                    if (res == MessageBoxResult.Yes) _queue.Clear();
                }

                int added = 0;
                foreach (var saved in data)
                {
                    if (string.IsNullOrWhiteSpace(saved.FilePath)) continue;
                    if (_queue.Any(q => q.FilePath.Equals(saved.FilePath, StringComparison.OrdinalIgnoreCase))) continue;

                    bool exists = File.Exists(saved.FilePath);
                    _queue.Add(new PrintJobItem
                    {
                        Index = _queue.Count + 1,
                        IsEnabled = saved.IsEnabled,
                        FileName = Path.GetFileName(saved.FilePath),
                        FilePath = saved.FilePath,
                        PresetName = string.IsNullOrWhiteSpace(saved.PresetName) ? "Власний" : saved.PresetName,
                        PrinterName = saved.PrinterName ?? "",
                        PaperSize = string.IsNullOrWhiteSpace(saved.PaperSize) ? "Auto" : saved.PaperSize,
                        PaperSource = string.IsNullOrWhiteSpace(saved.PaperSource) ? "Auto" : saved.PaperSource,
                        Orientation = string.IsNullOrWhiteSpace(saved.Orientation) ? "Auto" : saved.Orientation,
                        ScaleToFit = saved.ScaleToFit,
                        Copies = Math.Max(1, saved.Copies),
                        StatusText = exists ? Loc.T("swmacro.status.pending") : Loc.T("cs.x1478")
                    });
                    added++;
                }

                if (ShowThumbnailsCheck.IsChecked == true)
                    _ = LoadThumbnailsAsync(_queue.ToList());
                SaveQueue();
                StatusText.Text = Loc.T("cs.x0505", added, _queue.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("cs.x0709") + ex.Message, Loc.T("swmacro.status.error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Thumbnail_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Image img || img.DataContext is not PrintJobItem item) return;
            var hiRes = SolidWorksThumbnailHelper.GetThumbnail(item.FilePath, 1024) ?? item.Thumbnail;
            if (hiRes == null)
            {
                MessageBox.Show(this, Loc.T("cs.x0707"), Loc.T("cs.x0774"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            e.Handled = true;
            new ImagePreviewWindow(hiRes, item.FileName, startMaximized: true) { Owner = this }.ShowDialog();
        }

        private void BrowsePdfFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog
            {
                Title = Loc.T("cs.x0735")
            };
            if (Directory.Exists(PdfOutputFolderBox.Text))
                dlg.InitialDirectory = PdfOutputFolderBox.Text;
            if (dlg.ShowDialog(this) == true)
            {
                PdfOutputFolderBox.Text = dlg.FolderName;
                PdfOutputModeCombo.SelectedIndex = 2;
                UpdatePdfTargetPreview();
                SaveQueue();
            }
        }

        private void PdfOptions_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            UpdatePdfTargetPreview();
            SaveQueue();
        }

        private void PdfFolderText_Changed(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            UpdatePdfTargetPreview();
        }

        private void UpdatePdfTargetPreview()
        {
            if (PdfOutputModeCombo == null || CustomPdfFolderGrid == null || PreservePdfSubfoldersCheck == null || PdfTargetPreviewText == null)
                return;

            int mode = Math.Clamp(PdfOutputModeCombo.SelectedIndex, 0, 2);
            CustomPdfFolderGrid.Visibility = mode == 2 ? Visibility.Visible : Visibility.Collapsed;
            PreservePdfSubfoldersCheck.Visibility = mode == 1 ? Visibility.Collapsed : Visibility.Visible;

            if (mode == 1)
            {
                PdfTargetPreviewText.Text = Loc.T("swp.pdf.preview.nextto");
            }
            else
            {
                string effective = SolidWorksPrintPipeline.ResolveEffectivePdfFolder(_queue, PdfOutputFolderBox?.Text, mode);
                PdfTargetPreviewText.Text = string.IsNullOrWhiteSpace(effective)
                    ? Loc.T("swp.pdf.preview.auto")
                    : $"→ {effective}";
            }
        }

        private void OpenPdfFolder_Click(object sender, RoutedEventArgs e)
        {
            int mode = Math.Clamp(PdfOutputModeCombo?.SelectedIndex ?? 0, 0, 2);
            string target = SolidWorksPrintPipeline.ResolveEffectivePdfFolder(_queue, PdfOutputFolderBox?.Text, mode);
            if (!string.IsNullOrWhiteSpace(target) && !Directory.Exists(target))
            {
                string parent = Path.GetDirectoryName(target);
                if (!string.IsNullOrWhiteSpace(parent) && Directory.Exists(parent))
                    target = parent;
            }
            if (!string.IsNullOrWhiteSpace(target) && Directory.Exists(target))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = true
                });
            }
        }

        private void GroupByFolderCheck_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFolderGrouping();
        }

        private void CollapseAllFolders_Click(object sender, RoutedEventArgs e) =>
            QueueHelper.SetAllFolderGroupsExpanded(QueueGrid, false);

        private void ExpandAllFolders_Click(object sender, RoutedEventArgs e) =>
            QueueHelper.SetAllFolderGroupsExpanded(QueueGrid, true);

        private void FolderMoveUp_Click(object sender, RoutedEventArgs e) => MoveFolder(sender, -1);
        private void FolderMoveDown_Click(object sender, RoutedEventArgs e) => MoveFolder(sender, +1);

        private void MoveFolder(object sender, int direction)
        {
            if (_isBusy || sender is not Button btn || btn.Tag is not string folder) return;
            if (QueueHelper.MoveFolderGroup(_queue, q => q.FolderPath, (q, i) => q.Index = i, folder, direction))
            {
                QueueGrid.Items.Refresh();
                SaveQueue();
            }
        }

        private void FolderEnable_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string folder) return;
            QueueHelper.SetFolderEnabled(_queue, q => q.FolderPath, (q, v) => q.IsEnabled = v, folder, true);
            SaveQueue();
        }

        private void FolderDisable_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string folder) return;
            QueueHelper.SetFolderEnabled(_queue, q => q.FolderPath, (q, v) => q.IsEnabled = v, folder, false);
            SaveQueue();
        }

        private void FolderRemove_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || sender is not Button btn || btn.Tag is not string folder) return;
            int count = _queue.Count(q => string.Equals(q.FolderPath, folder, StringComparison.OrdinalIgnoreCase));
            if (count == 0) return;
            if (!QueueHelper.ConfirmDelete(this, Loc.T("cs.x0393", folder, count))) return;
            int removed = QueueHelper.RemoveFolder(_queue, q => q.FolderPath, (q, i) => q.Index = i, folder);
            if (removed == 0) return;

            QueueGrid.Items.Refresh();
            SaveQueue();
            StatusText.Text = Loc.T("cs.x0384", folder, removed, _queue.Count);
        }

        private void FolderRelink_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || sender is not Button btn || btn.Tag is not string folder) return;
            var targets = _queue.Where(q => string.Equals(q.FolderPath, folder, StringComparison.OrdinalIgnoreCase)).ToList();
            if (targets.Count == 0) return;
            OpenRelinkDialog(targets);
        }

        private void RelinkMissing_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            var missing = _queue.Where(q => !File.Exists(q.FilePath)).ToList();
            if (missing.Count == 0)
            {
                // If no files are missing, let the user relink selected items (or inform that all paths are valid)
                var selected = QueueGrid.SelectedItems.OfType<PrintJobItem>().ToList();
                if (selected.Count > 0)
                {
                    OpenRelinkDialog(selected);
                    return;
                }
                MessageBox.Show(this, Loc.T("swp.relink.all_ok"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            OpenRelinkDialog(missing);
        }

        private void OpenRelinkDialog(List<PrintJobItem> targets)
        {
            var dlg = new PrintQueueRelinkWindow(targets) { Owner = this };
            if (dlg.ShowDialog() != true) return;

            int updated = 0;
            foreach (var kv in dlg.ResolvedMappings)
            {
                kv.Key.UpdateFilePath(kv.Value);
                updated++;
            }

            int removed = 0;
            if (dlg.RemoveUnresolvedRequested)
            {
                foreach (var dead in dlg.UnresolvedItems)
                {
                    if (_queue.Remove(dead)) removed++;
                }
            }

            // Re-index and refresh grouping so items move cleanly into their new folder group
            for (int i = 0; i < _queue.Count; i++) _queue[i].Index = i + 1;
            ApplyFolderGrouping();
            ApplyQueueFilter();
            QueueGrid.Items.Refresh();
            if (ShowThumbnailsCheck.IsChecked == true && updated > 0)
                _ = LoadThumbnailsAsync(_queue.ToList());
            SaveQueue();
            UpdateMissingFilesAlert();
            StatusText.Text = string.Format(Loc.T("swp.relink.done"), updated, removed);
        }

        private void UpdateMissingFilesAlert()
        {
            int missing = _queue.Count(q => !File.Exists(q.FilePath));
            if (missing > 0)
            {
                StatusText.Text = string.Format(Loc.T("swp.relink.banner"), missing);
                if (RelinkBtn != null)
                {
                    RelinkBtn.Background = ThemeManager.AdaptiveBrush("#FEF3C7", "#78350F");
                    RelinkBtn.BorderBrush = ThemeManager.AdaptiveBrush("#F59E0B", "#D97706");
                }
            }
            else if (RelinkBtn != null)
            {
                RelinkBtn.ClearValue(Control.BackgroundProperty);
                RelinkBtn.ClearValue(Control.BorderBrushProperty);
            }
        }

        private void ApplyFolderGrouping()
        {
            if (QueueGrid == null) return;
            var view = CollectionViewSource.GetDefaultView(_queue);
            if (view == null) return;

            view.GroupDescriptions.Clear();
            if (GroupByFolderCheck?.IsChecked == true)
                view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(PrintJobItem.FolderPath)));
        }

        private void ShowThumbnailsCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (ThumbnailColumn == null) return;
            bool show = ShowThumbnailsCheck.IsChecked == true;
            ThumbnailColumn.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show)
                _ = LoadThumbnailsAsync(_queue.ToList());
        }

        private Task LoadThumbnailsAsync(List<PrintJobItem> items) =>
            QueueHelper.LoadThumbnailsAsync(items, x => x.Thumbnail, x => x.FilePath, (x, bmp) => x.Thumbnail = bmp);

        private void EnableAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in GetVisibleQueueItems()) item.IsEnabled = true;
            UpdateFilterCount();
            SaveQueue();
        }

        private void DisableAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in GetVisibleQueueItems()) item.IsEnabled = false;
            UpdateFilterCount();
            SaveQueue();
        }

        private void RemoveRow_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || sender is not Button btn || btn.DataContext is not PrintJobItem item) return;
            if (!QueueHelper.ConfirmDelete(this, Loc.T("cs.x0386", item.FileName))) return;
            _queue.Remove(item);
            for (int i = 0; i < _queue.Count; i++) _queue[i].Index = i + 1;
            QueueGrid.Items.Refresh();
            SaveQueue();
            StatusText.Text = Loc.T("cs.x0381", item.FileName, _queue.Count);
        }

        private void RemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            var selected = QueueGrid.SelectedItems.OfType<PrintJobItem>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, Loc.T("cs.x0397"), Loc.T("cs.x0380"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!QueueHelper.ConfirmDelete(this, Loc.T("cs.x0390", selected.Count))) return;
            foreach (var item in selected) _queue.Remove(item);
            for (int i = 0; i < _queue.Count; i++) _queue[i].Index = i + 1;
            QueueGrid.Items.Refresh();
            SaveQueue();
            StatusText.Text = Loc.T("cs.x0382", selected.Count, _queue.Count);
        }

        private void FindMissing_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            var opt = IncludeSubfoldersCheck.IsChecked == true ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            int folderMode = Math.Clamp(FolderFileModeCombo?.SelectedIndex ?? 0, 0, 4);
            string excludeMask = ExcludeMaskBox?.Text ?? "";

            var folders = _queue.Select(q => q.FolderPath)
                .Where(d => !string.IsNullOrWhiteSpace(d) && Directory.Exists(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var newFiles = QueueHelper.CollectPrintFiles(folders, opt, folderMode, excludeMask)
                .Where(f => !_queue.Any(q => q.FilePath.Equals(f, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (newFiles.Count > 0)
                AddPathsToQueue(newFiles);

            // Also enable only unprinted/skipped/error items if any exist, and report missing-on-disk
            int missingOnDisk = _queue.Count(q => !File.Exists(q.FilePath));
            int notPrinted = 0;
            foreach (var q in _queue)
            {
                bool isDone = q.StatusText.StartsWith("✔");
                if (!isDone)
                {
                    q.IsEnabled = true;
                    notPrinted++;
                }
            }

            StatusText.Text = Loc.T("cs.x0545", newFiles.Count, notPrinted) +
                              (missingOnDisk > 0 ? Loc.T("cs.x0028", missingOnDisk) : "");
        }

        private async void Print_Click(object sender, RoutedEventArgs e)
        {
            await RunPipelineAsync(forcePdf: false);
        }

        private async void ExportAllToPdf_Click(object sender, RoutedEventArgs e)
        {
            await RunPipelineAsync(forcePdf: true);
        }

        private async Task RunPipelineAsync(bool forcePdf)
        {
            if (_isBusy || _queue.Count == 0) return;

            bool launchSw = LaunchSwCheck.IsChecked == true;
            string pdfFolder = PdfOutputFolderBox.Text?.Trim() ?? "";
            int pdfMode = Math.Clamp(PdfOutputModeCombo?.SelectedIndex ?? 0, 0, 2);
            bool pdfPreserveSub = PreservePdfSubfoldersCheck?.IsChecked == true;
            SaveQueue();

            List<PrintJobItem> list;
            if (forcePdf)
            {
                list = _queue.Select(q => new PrintJobItem
                {
                    Index = q.Index,
                    IsEnabled = q.IsEnabled,
                    FileName = q.FileName,
                    FilePath = q.FilePath,
                    PresetName = q.PresetName,
                    PrinterName = SolidWorksPrintPipeline.PdfExportPrinterName,
                    PaperSize = q.PaperSize,
                    Orientation = q.Orientation,
                    ScaleToFit = q.ScaleToFit,
                    Copies = q.Copies,
                    InMemoryDoc = q.InMemoryDoc
                }).ToList();
            }
            else
            {
                list = _queue.ToList();
            }

            int enabledCount = list.Count(x => x.IsEnabled);
            if (enabledCount == 0)
            {
                MessageBox.Show(this, Loc.T("swmacro.err.noqueue"), Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _cts = new CancellationTokenSource();
            SetBusy(true, forcePdf ? Loc.T("cs.x0525") : Loc.T("cs.x0526"));
            PrintProgress.Maximum = Math.Max(1, enabledCount);
            PrintProgress.Value = 0;

            var progress = new Progress<PrintProgressInfo>(p =>
            {
                PrintProgress.Maximum = Math.Max(1, p.Total);
                PrintProgress.Value = Math.Min(p.Current, PrintProgress.Maximum);
                StatusText.Text = p.Message;
            });

            try
            {
                var summary = await Task.Run(() =>
                    SolidWorksPrintPipeline.PrintAll(list, launchSw, progress, _cts.Token, pdfFolder, pdfMode, pdfPreserveSub));

                if (forcePdf)
                {
                    for (int i = 0; i < _queue.Count && i < list.Count; i++)
                    {
                        _queue[i].StatusText = list[i].StatusText;
                        _queue[i].Details = list[i].Details;
                    }
                }

                if (!summary.Cancelled)
                    PrintProgress.Value = PrintProgress.Maximum;

                StatusText.Text = summary.Cancelled
                    ? Loc.T("cs.x0555", summary.Printed)
                    : Loc.T("cs.x0506", summary.Printed, summary.Skipped, summary.Errors);
            }
            catch (Exception ex)
            {
                StatusText.Text = Loc.T("cs.x0806") + ex.Message;
                MessageBox.Show(this, ex.Message, Loc.T("cs.x0811"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                SetBusy(false, null);
            }
        }

        private void BlankSheetPrint_Click(object sender, RoutedEventArgs e)
        {
            string preferred = PresetPrinterCombo.SelectedValue as string;
            var dlg = new BlankSheetPrintWindow(preferred) { Owner = this };
            dlg.ShowDialog();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
            CancelBtn.IsEnabled = false;
            StatusText.Text = Loc.T("cs.x0556");
        }

        private void SetBusy(bool busy, string msg)
        {
            _isBusy = busy;
            PrintBtn.IsEnabled = !busy;
            ExportPdfBtn.IsEnabled = !busy;
            CancelBtn.IsEnabled = busy;
            if (!string.IsNullOrEmpty(msg))
                StatusText.Text = msg;
        }
    }
}
